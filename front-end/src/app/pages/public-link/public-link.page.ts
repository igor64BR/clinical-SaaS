import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { DOCUMENT } from '@angular/common';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective } from '@jsverse/transloco';
import { SessionStore } from '../../core/session/session.store';
import { AppEmptyState } from '../../ui/empty-state/empty-state.component';
import { AppIcon } from '../../ui/icon/icon.component';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { publicPageUrl, qrFileName, QrCodeService } from './qr-code.service';

const COPIED_MS = 2500;

/** Admin: public link of the organization, copy, QR and PNG/SVG download. */
@Component({
  selector: 'app-public-link',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective, IonContent, IonButton, AppIcon, AppEmptyState, AppInnerHeader],
  styles: `
    .link {
      display: block;
      width: 100%;
      box-sizing: border-box;
      word-break: break-all;
      padding: var(--app-space-3);
      border: 1px solid var(--app-color-border);
      border-radius: var(--app-radius-md);
      background: var(--app-color-surface);
      color: var(--app-color-text);
      font: inherit;
      margin: var(--app-space-2) 0 var(--app-space-3);
      resize: none;
    }
    .qr {
      width: min(100%, 240px);
      aspect-ratio: 1;
      margin: var(--app-space-4) auto;
      display: block;
      border-radius: var(--app-radius-md);
    }
    .actions {
      display: flex;
      flex-wrap: wrap;
      gap: var(--app-space-2);
    }
    .actions ion-button {
      flex: 1 1 140px;
    }
    .hint {
      font: var(--app-font-caption);
      color: var(--app-color-text-muted);
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <app-inner-header [title]="t('publicLink.title')" backLink="/app/unidades" />
      <ion-content>
        <main class="app-page app-page--narrow">
          @if (url(); as link) {
            <p class="hint">{{ t('publicLink.lead') }}</p>
            <textarea
              class="link"
              data-testid="public-link"
              readonly
              rows="2"
              [attr.aria-label]="t('publicLink.title')"
              (focus)="select($event)"
              >{{ link }}</textarea
            >
            <div class="actions">
              <ion-button fill="outline" data-testid="copy-link" (click)="copy(link)">
                <app-icon slot="start" [name]="copied() ? 'check' : 'copy'" />
                {{ copied() ? t('publicLink.copied') : t('publicLink.copy') }}
              </ion-button>
              <ion-button fill="outline" [href]="link" target="_blank" rel="noopener">
                <app-icon slot="start" name="external-link" />
                {{ t('publicLink.open') }}
              </ion-button>
            </div>
            @if (copyFailed()) {
              <p class="hint" role="status">{{ t('publicLink.copyFailed') }}</p>
            }

            @if (svgDataUrl(); as src) {
              <img class="qr" data-testid="qr" [src]="src" [alt]="t('publicLink.qrAlt')" />
            }

            <div class="actions">
              <ion-button data-testid="download-png" (click)="downloadPng()">
                <app-icon slot="start" name="download" />
                {{ t('publicLink.downloadPng') }}
              </ion-button>
              <ion-button fill="outline" data-testid="download-svg" (click)="downloadSvg()">
                <app-icon slot="start" name="download" />
                {{ t('publicLink.downloadSvg') }}
              </ion-button>
            </div>
            <p class="hint">{{ t('publicLink.cacheHint') }}</p>
          } @else {
            <app-empty-state [title]="t('publicLink.unavailable')" />
          }
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class PublicLinkPage {
  private readonly session = inject(SessionStore);
  private readonly document = inject(DOCUMENT);
  private readonly qr = inject(QrCodeService);

  readonly copied = signal(false);
  readonly copyFailed = signal(false);
  private readonly svg = signal<string | null>(null);

  /** `slug` arrives in OrganizationDto with this change (task 1); read defensively. */
  readonly slug = computed(() => {
    const org = this.session.context()?.organization as { slug?: string | null } | null | undefined;
    const slug = org?.slug?.trim().toLowerCase();
    return slug ? slug : null;
  });
  readonly url = computed(() => {
    const slug = this.slug();
    return slug ? publicPageUrl(this.document.location.origin, slug) : null;
  });
  readonly svgDataUrl = computed(() => {
    const svg = this.svg();
    return svg ? `data:image/svg+xml;charset=utf-8,${encodeURIComponent(svg)}` : null;
  });

  constructor() {
    effect(() => {
      const url = this.url();
      this.svg.set(null);
      if (url) void this.qr.svg(url).then((svg) => this.url() === url && this.svg.set(svg));
    });
  }

  select(event: Event): void {
    (event.target as HTMLTextAreaElement).select();
  }

  async copy(link: string): Promise<void> {
    try {
      await navigator.clipboard.writeText(link);
      this.copyFailed.set(false);
      this.copied.set(true);
      setTimeout(() => this.copied.set(false), COPIED_MS);
    } catch {
      this.copied.set(false);
      this.copyFailed.set(true);
    }
  }

  async downloadSvg(): Promise<void> {
    const url = this.url();
    const slug = this.slug();
    if (!url || !slug) return;
    const svg = await this.qr.svg(url);
    this.save(new Blob([svg], { type: 'image/svg+xml' }), qrFileName(slug, 'svg'));
  }

  async downloadPng(): Promise<void> {
    const url = this.url();
    const slug = this.slug();
    if (!url || !slug) return;
    this.save(await this.qr.png(url, this.document), qrFileName(slug, 'png'));
  }

  private save(blob: Blob, fileName: string): void {
    const href = URL.createObjectURL(blob);
    const anchor = this.document.createElement('a');
    anchor.href = href;
    anchor.download = fileName;
    anchor.click();
    // Revoking right away cancels the download in some browsers.
    setTimeout(() => URL.revokeObjectURL(href), 1000);
  }
}

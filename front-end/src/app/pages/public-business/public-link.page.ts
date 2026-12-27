import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { DOCUMENT } from '@angular/common';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective } from '@jsverse/transloco';
import { SessionStore } from '../../core/session/session.store';
import { AppEmptyState } from '../../ui/empty-state/empty-state.component';
import { AppIcon } from '../../ui/icon/icon.component';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { drawQr, publicUrl, qrMatrix, qrSvg } from './public-business-rules';

const COPIED_MS = 2500;

/** W-BUS-02 (admin): public link of the organization and its QR code (PNG/SVG). */
@Component({
  selector: 'app-public-link',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective, IonContent, IonButton, AppIcon, AppEmptyState, AppInnerHeader],
  styles: `
    .link {
      display: block;
      word-break: break-all;
      padding: var(--app-space-3);
      border: 1px solid var(--app-color-border);
      border-radius: var(--app-radius-md);
      background: var(--app-color-surface);
      margin: var(--app-space-2) 0 var(--app-space-3);
    }
    .qr {
      width: min(100%, 240px);
      aspect-ratio: 1;
      margin: var(--app-space-4) auto;
      display: block;
      background: #fff;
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
            <code class="link" data-testid="public-link">{{ link }}</code>
            <div class="actions">
              <ion-button fill="outline" (click)="copy(link)">
                <app-icon slot="start" [name]="copied() ? 'check' : 'copy'" />
                {{ copied() ? t('publicLink.copied') : t('publicLink.copy') }}
              </ion-button>
              <ion-button fill="outline" [href]="link" target="_blank" rel="noopener">
                <app-icon slot="start" name="external-link" />
                {{ t('publicLink.open') }}
              </ion-button>
            </div>

            <img class="qr" [src]="svgDataUrl()" [alt]="t('publicLink.qrAlt')" />

            <div class="actions">
              <ion-button (click)="downloadPng()">
                <app-icon slot="start" name="download" />
                {{ t('publicLink.downloadPng') }}
              </ion-button>
              <ion-button fill="outline" (click)="downloadSvg()">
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

  readonly copied = signal(false);
  private readonly slug = computed(() => this.session.context()?.organization?.slug ?? null);
  readonly url = computed(() => {
    const slug = this.slug();
    return slug ? publicUrl(this.document.location.origin, slug) : null;
  });
  private readonly matrix = computed(() => {
    const url = this.url();
    return url ? qrMatrix(url) : null;
  });
  readonly svg = computed(() => {
    const matrix = this.matrix();
    return matrix ? qrSvg(matrix) : '';
  });
  readonly svgDataUrl = computed(
    () => `data:image/svg+xml;charset=utf-8,${encodeURIComponent(this.svg())}`,
  );

  async copy(link: string): Promise<void> {
    try {
      await navigator.clipboard.writeText(link);
      this.copied.set(true);
      setTimeout(() => this.copied.set(false), COPIED_MS);
    } catch {
      this.copied.set(false);
    }
  }

  downloadSvg(): void {
    const blob = new Blob([this.svg()], { type: 'image/svg+xml' });
    this.save(URL.createObjectURL(blob), 'svg', true);
  }

  downloadPng(): void {
    const matrix = this.matrix();
    if (!matrix) return;
    const canvas = this.document.createElement('canvas');
    drawQr(canvas, matrix);
    this.save(canvas.toDataURL('image/png'), 'png', false);
  }

  private save(href: string, extension: string, revoke: boolean): void {
    const anchor = this.document.createElement('a');
    anchor.href = href;
    anchor.download = `qr-${this.slug()}.${extension}`;
    anchor.click();
    if (revoke) setTimeout(() => URL.revokeObjectURL(href), 1000);
  }
}

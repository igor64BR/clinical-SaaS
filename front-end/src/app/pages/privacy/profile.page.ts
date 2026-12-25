import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import type { PrivacyRequestResponse } from '../../api/generated/types.gen';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppEmptyState } from '../../ui/empty-state/empty-state.component';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppIcon } from '../../ui/icon/icon.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { PrivacyActionModal } from './action-modal.component';
import { PrivacyService } from './privacy.service';
import { saveFile } from './save-file';
import {
  type RequestType,
  exportFileName,
  exportState,
  formatDate,
  hasOpenOfType,
} from './privacy-rules';
import { PrivacyRequestCard } from './request-card.component';

type Dialog = RequestType | null;

/** Perfil of the patient account. Only the Privacidade section exists so far (LGPD rights). */
@Component({
  selector: 'app-profile',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    TranslocoDirective,
    IonContent,
    IonButton,
    AppAlertBanner,
    AppEmptyState,
    AppErrorState,
    AppIcon,
    AppSkeletonList,
    PrivacyActionModal,
    PrivacyRequestCard,
  ],
  styles: `
    .page {
      display: flex;
      flex-direction: column;
      gap: var(--app-space-4);
      max-width: 720px;
    }
    .page .app-page__title,
    h2 {
      margin: 0;
    }
    h2 {
      font-size: var(--app-font-body);
      font-weight: 600;
    }
    .lead {
      margin: 0;
      color: var(--app-color-text-muted);
    }
    .actions {
      display: flex;
      flex-wrap: wrap;
      gap: var(--app-space-2);
    }
    ion-button {
      margin: 0;
    }
    ul {
      display: grid;
      gap: var(--app-space-3);
      margin: 0;
      padding: 0;
      list-style: none;
    }
    .validity {
      color: var(--app-color-text-muted);
      font-size: var(--app-font-caption);
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page page">
          <h1 class="app-page__title">{{ t('nav.perfil') }}</h1>
          <section class="page" [attr.aria-label]="t('privacy.title')">
            <h2>{{ t('privacy.title') }}</h2>
            <p class="lead">{{ t('privacy.lead') }}</p>

            @if (message(); as m) {
              <app-alert-banner [tone]="m.tone" [title]="t(m.key)" />
            }

            <div class="actions">
              <ion-button [disabled]="blocked('export')" (click)="dialog.set('export')">
                {{ t('privacy.actions.export') }}
              </ion-button>
              <ion-button
                fill="outline"
                [disabled]="blocked('correction')"
                (click)="dialog.set('correction')"
              >
                {{ t('privacy.actions.correction') }}
              </ion-button>
              <ion-button
                fill="outline"
                [disabled]="blocked('erasure')"
                (click)="dialog.set('erasure')"
              >
                {{ t('privacy.actions.erasure') }}
              </ion-button>
              <ion-button fill="clear" routerLink="/app/perfil/acessos">
                <app-icon slot="start" name="shield-check" />
                {{ t('privacy.actions.accessLog') }}
              </ion-button>
            </div>

            <h2>{{ t('privacy.requests.title') }}</h2>
            @switch (status()) {
              @case ('error') {
                <app-error-state (retry)="load()" />
              }
              @case ('ready') {
                @if (requests().length === 0) {
                  <app-empty-state
                    icon="inbox"
                    [title]="t('privacy.requests.emptyTitle')"
                    [description]="t('privacy.requests.emptyText')"
                  />
                } @else {
                  <ul>
                    @for (r of requests(); track r.id) {
                      <li>
                        <app-privacy-request-card [request]="r">
                          @switch (exportOf(r)) {
                            @case ('ready') {
                              <ion-button size="small" (click)="download(r)">
                                {{ t('privacy.export.download') }}
                              </ion-button>
                              <span class="validity">{{
                                t('privacy.export.validUntil', { date: expires(r) })
                              }}</span>
                            }
                            @case ('expired') {
                              <span class="validity">{{ t('privacy.export.expired') }}</span>
                            }
                          }
                        </app-privacy-request-card>
                      </li>
                    }
                  </ul>
                }
              }
              @default {
                <app-skeleton-list [rows]="3" />
              }
            }
          </section>
        </main>
      </ion-content>

      <app-privacy-action-modal
        [open]="dialog() === 'export'"
        [title]="t('privacy.export.dialogTitle')"
        [consequence]="t('privacy.export.dialogText')"
        [confirmLabel]="t('privacy.actions.export')"
        [busy]="busy()"
        [failed]="failure()"
        (confirmed)="open('export', '')"
        (cancelled)="close('export')"
      />
      <app-privacy-action-modal
        [open]="dialog() === 'correction'"
        [title]="t('privacy.correction.dialogTitle')"
        [consequence]="t('privacy.correction.dialogText')"
        [textLabel]="t('privacy.correction.label')"
        [confirmLabel]="t('privacy.actions.correctionSend')"
        [busy]="busy()"
        [failed]="failure()"
        (confirmed)="open('correction', $event)"
        (cancelled)="close('correction')"
      />
      <app-privacy-action-modal
        [open]="dialog() === 'erasure'"
        [title]="t('privacy.erasure.dialogTitle')"
        [consequence]="t('privacy.erasure.dialogText')"
        [bullets]="[
          t('privacy.erasure.erased'),
          t('privacy.erasure.kept'),
          t('privacy.erasure.admin'),
        ]"
        [confirmLabel]="t('privacy.actions.erasureSend')"
        [destructive]="true"
        [busy]="busy()"
        [failed]="failure()"
        (confirmed)="open('erasure', $event)"
        (cancelled)="close('erasure')"
      />
    </ng-container>
  `,
})
export class ProfilePage implements OnInit {
  private readonly privacy = inject(PrivacyService);
  private readonly transloco = inject(TranslocoService);

  protected readonly requests = signal<PrivacyRequestResponse[]>([]);
  protected readonly status = signal<'loading' | 'ready' | 'error'>('loading');
  protected readonly dialog = signal<Dialog>(null);
  protected readonly busy = signal(false);
  protected readonly failureKey = signal<string | null>(null);
  protected readonly message = signal<{ tone: 'success' | 'critical'; key: string } | null>(null);
  private readonly now = new Date();

  protected readonly failure = computed(() => {
    const key = this.failureKey();
    return key ? this.transloco.translate(key) : '';
  });

  ngOnInit(): void {
    void this.load();
  }

  async load(): Promise<void> {
    this.status.set('loading');
    const result = await this.privacy.myRequests();
    if (!result.ok) {
      this.status.set('error');
      return;
    }
    this.requests.set(result.data);
    this.status.set('ready');
  }

  protected blocked(type: RequestType): boolean {
    return hasOpenOfType(this.requests(), type);
  }

  protected exportOf(request: PrivacyRequestResponse) {
    return exportState(request, this.now);
  }

  protected expires(request: PrivacyRequestResponse): string {
    return request.exportExpiresAt ? formatDate(request.exportExpiresAt) : '';
  }

  protected close(type: RequestType): void {
    if (this.dialog() === type) this.dialog.set(null);
    this.failureKey.set(null);
  }

  /** Opens the request. The erasure sentence stays on file: the text is the optional reason. */
  protected async open(type: RequestType, details: string): Promise<void> {
    if (this.busy()) return;
    this.busy.set(true);
    this.failureKey.set(null);
    const result = await this.privacy.openOwn(type, details);
    this.busy.set(false);
    if (!result.ok) {
      this.failureKey.set(
        result.status === 409 ? 'privacy.errors.alreadyOpen' : 'privacy.errors.openFailed',
      );
      return;
    }
    this.dialog.set(null);
    this.message.set({
      tone: 'success',
      key: result.data.status === 'done' ? 'privacy.opened.exportReady' : `privacy.opened.${type}`,
    });
    await this.load();
  }

  protected async download(request: PrivacyRequestResponse): Promise<void> {
    if (!request.exportId) return;
    const result = await this.privacy.downloadExport(request.exportId);
    if (result.ok) {
      try {
        await saveFile(result.data, exportFileName(new Date()));
      } catch {
        this.message.set({ tone: 'critical', key: 'privacy.export.failed' });
        return;
      }
      this.message.set({ tone: 'success', key: 'privacy.export.downloaded' });
      return;
    }
    this.message.set({
      tone: 'critical',
      key: result.status === 410 ? 'privacy.export.expired' : 'privacy.export.failed',
    });
    if (result.status === 410) await this.load();
  }
}

import { ChangeDetectionStrategy, Component, inject, input, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective } from '@jsverse/transloco';
import type { PrivacyRequestResponse } from '../../api/generated/types.gen';
import { HasPermissionDirective } from '../../core/session/has-permission.directive';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { PrivacyActionModal } from './action-modal.component';
import { PrivacyService } from './privacy.service';
import { isOpen } from './privacy-rules';
import { PrivacyRequestCard } from './request-card.component';

type Dialog = 'resolve' | 'reject' | 'erase' | null;

/**
 * Staff view of one request: resolve with an answer, reject with a reason, or (admin only, erasure)
 * anonymize the patient after typing the name. The export content is never shown here.
 */
@Component({
  selector: 'app-privacy-request-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    TranslocoDirective,
    IonContent,
    IonButton,
    HasPermissionDirective,
    AppAlertBanner,
    AppInnerHeader,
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
    .actions {
      display: flex;
      flex-wrap: wrap;
      gap: var(--app-space-2);
    }
    ion-button {
      margin: 0;
    }
    .note {
      margin: 0;
      color: var(--app-color-text-muted);
    }
    ion-button.btn-danger {
      --background: var(--app-status-critical-bg);
      --color: var(--app-status-critical-fg);
      --border-color: var(--app-status-critical-fg);
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page page">
          <app-inner-header [title]="t('privacy.detail.title')" backLink="/app/pedidos-lgpd" />
          @if (failed()) {
            <app-alert-banner tone="critical" [title]="t('privacy.detail.notFound')" />
          } @else if (!request()) {
            <app-skeleton-list [rows]="2" />
          } @else {
            @let r = request()!;
            @if (message(); as m) {
              <app-alert-banner [tone]="m.tone" [title]="t(m.key)" />
            }
            <app-privacy-request-card [request]="r" [staff]="true" />
            <div class="actions">
              <ion-button fill="outline" [routerLink]="['/app/pacientes', r.patientId]">
                {{ t('privacy.detail.openRecord') }}
              </ion-button>
            </div>
            @if (r.type === 'export') {
              <p class="note">{{ t('privacy.detail.exportNote') }}</p>
            }
            @if (open(r)) {
              <div class="actions">
                @if (r.type === 'erasure') {
                  <ion-button
                    *hasPermission="'privacy.erase'"
                    class="btn-danger"
                    data-testid="erase-button"
                    (click)="dialog.set('erase')"
                  >
                    {{ t('privacy.detail.erase') }}
                  </ion-button>
                } @else {
                  <ion-button (click)="dialog.set('resolve')">
                    {{ t('privacy.detail.resolve') }}
                  </ion-button>
                }
                <ion-button fill="outline" (click)="dialog.set('reject')">
                  {{ t('privacy.detail.reject') }}
                </ion-button>
              </div>
            }

            <app-privacy-action-modal
              [open]="dialog() === 'resolve'"
              [title]="t('privacy.detail.resolveTitle')"
              [consequence]="t('privacy.detail.resolveText')"
              [textLabel]="t('privacy.detail.answerLabel')"
              [textMin]="3"
              [confirmLabel]="t('privacy.detail.resolve')"
              [busy]="busy()"
              [failed]="failure(t)"
              (confirmed)="resolve(r, $event)"
              (cancelled)="close('resolve')"
            />
            <app-privacy-action-modal
              [open]="dialog() === 'reject'"
              [title]="t('privacy.detail.rejectTitle')"
              [consequence]="t('privacy.detail.rejectText')"
              [textLabel]="t('privacy.detail.reasonLabel')"
              [confirmLabel]="t('privacy.detail.reject')"
              [destructive]="true"
              [busy]="busy()"
              [failed]="failure(t)"
              (confirmed)="reject(r, $event)"
              (cancelled)="close('reject')"
            />
            <app-privacy-action-modal
              [open]="dialog() === 'erase'"
              [title]="t('privacy.erase.title', { name: r.patientName })"
              [consequence]="t('privacy.erase.text')"
              [bullets]="[
                t('privacy.erasure.erased'),
                t('privacy.erasure.kept'),
                t('privacy.erase.irreversible'),
              ]"
              [confirmName]="r.patientName"
              [confirmLabel]="t('privacy.detail.erase')"
              [destructive]="true"
              [busy]="busy()"
              [failed]="failure(t)"
              (confirmed)="erase(r)"
              (cancelled)="close('erase')"
            />
          }
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class PrivacyRequestDetailPage implements OnInit {
  readonly id = input.required<string>();

  private readonly privacy = inject(PrivacyService);

  protected readonly request = signal<PrivacyRequestResponse | null>(null);
  protected readonly failed = signal(false);
  protected readonly dialog = signal<Dialog>(null);
  protected readonly busy = signal(false);
  protected readonly failureKey = signal<string | null>(null);
  protected readonly message = signal<{ tone: 'success' | 'critical'; key: string } | null>(null);

  ngOnInit(): void {
    void this.load();
  }

  async load(): Promise<void> {
    const found = await this.privacy.find(this.id());
    this.request.set(found);
    this.failed.set(!found);
  }

  protected open(request: PrivacyRequestResponse): boolean {
    return isOpen(request);
  }

  protected failure(t: (key: string) => string): string {
    const key = this.failureKey();
    return key ? t(key) : '';
  }

  protected close(dialog: Exclude<Dialog, null>): void {
    if (this.dialog() === dialog) this.dialog.set(null);
    this.failureKey.set(null);
  }

  protected resolve(request: PrivacyRequestResponse, answer: string): Promise<void> {
    return this.run(() => this.privacy.resolve(request.id, answer), 'privacy.detail.resolved');
  }

  protected reject(request: PrivacyRequestResponse, reason: string): Promise<void> {
    return this.run(() => this.privacy.reject(request.id, reason), 'privacy.detail.rejected');
  }

  protected erase(request: PrivacyRequestResponse): Promise<void> {
    return this.run(() => this.privacy.resolve(request.id, '', true), 'privacy.detail.erased');
  }

  private async run(
    call: () => Promise<{ ok: boolean; status?: number; data?: PrivacyRequestResponse }>,
    successKey: string,
  ): Promise<void> {
    if (this.busy()) return;
    this.busy.set(true);
    this.failureKey.set(null);
    const result = await call();
    this.busy.set(false);
    if (!result.ok) {
      this.failureKey.set(
        result.status === 409
          ? 'privacy.detail.alreadyClosed'
          : result.status === 403
            ? 'privacy.detail.forbidden'
            : 'privacy.detail.failed',
      );
      return;
    }
    this.dialog.set(null);
    this.request.set(result.data ?? this.request());
    this.message.set({ tone: 'success', key: successKey });
  }
}

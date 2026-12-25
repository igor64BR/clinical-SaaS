import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { IonButton } from '@ionic/angular/ion-button';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import type { PatientResponse } from '../../api/generated/types.gen';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { PrivacyActionModal } from './action-modal.component';
import { PrivacyService } from './privacy.service';
import { REQUEST_TYPES, type RequestType } from './privacy-rules';

/** Counter (desk) LGPD request on the patient record (secretary/admin). */
@Component({
  selector: 'app-patient-account-block',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective, IonButton, AppAlertBanner, PrivacyActionModal],
  styles: `
    :host {
      display: block;
    }
    section {
      margin-bottom: var(--app-space-6, 24px);
    }
    h2 {
      margin: 0 0 var(--app-space-2);
      font-size: var(--app-font-body);
      font-weight: 600;
    }
    p {
      margin: 0 0 var(--app-space-2);
      color: var(--app-color-text-muted);
    }
    app-alert-banner {
      display: block;
      margin-bottom: var(--app-space-3);
    }
    .actions {
      display: flex;
      flex-wrap: wrap;
      gap: var(--app-space-2);
    }
    ion-button {
      margin: 0;
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <section [attr.aria-label]="t('privacy.account.deskTitle')" data-testid="account-block">
        <h2>{{ t('privacy.account.deskTitle') }}</h2>
        @if (message(); as m) {
          <app-alert-banner [tone]="m.tone" [title]="t(m.key)" />
        }
        <p>{{ t('privacy.account.deskText') }}</p>
        <div class="actions">
          @for (type of types; track type) {
            <ion-button fill="outline" (click)="dialog.set(type)">
              {{ t('privacy.type.' + type) }}
            </ion-button>
          }
        </div>

        <app-privacy-action-modal
          [open]="dialog() !== null"
          [title]="dialogTitle()"
          [consequence]="t('privacy.account.deskDialogText')"
          [textLabel]="dialog() === 'correction' ? t('privacy.correction.label') : ''"
          [confirmLabel]="t('privacy.account.register')"
          [busy]="busy()"
          [failed]="failure()"
          (confirmed)="register($event)"
          (cancelled)="dialog.set(null)"
        />
      </section>
    </ng-container>
  `,
})
export class PatientAccountBlock {
  readonly patient = input.required<PatientResponse>();

  private readonly privacy = inject(PrivacyService);
  private readonly transloco = inject(TranslocoService);

  protected readonly types = REQUEST_TYPES;
  protected readonly dialog = signal<RequestType | null>(null);
  protected readonly busy = signal(false);
  protected readonly failureKey = signal<string | null>(null);
  protected readonly message = signal<{ tone: 'success' | 'critical'; key: string } | null>(null);

  protected readonly failure = computed(() => {
    const key = this.failureKey();
    return key ? this.transloco.translate(key) : '';
  });
  protected readonly dialogTitle = computed(() => {
    const type = this.dialog();
    return type
      ? this.transloco.translate('privacy.account.deskDialogTitle', {
          type: this.transloco.translate(`privacy.type.${type}`),
        })
      : '';
  });

  protected async register(details: string): Promise<void> {
    const type = this.dialog();
    if (!type || this.busy()) return;
    this.busy.set(true);
    this.failureKey.set(null);
    this.message.set(null);
    const result = await this.privacy.openForPatient(this.patient().id, type, details);
    this.busy.set(false);
    if (!result.ok) {
      this.failureKey.set(
        result.status === 409 ? 'privacy.errors.alreadyOpen' : 'privacy.errors.openFailed',
      );
      return;
    }
    this.dialog.set(null);
    this.message.set({ tone: 'success', key: 'privacy.account.registered' });
  }
}

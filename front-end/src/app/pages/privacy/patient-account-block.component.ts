import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { IonButton } from '@ionic/angular/ion-button';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import type { PatientResponse } from '../../api/generated/types.gen';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { PrivacyActionModal } from './action-modal.component';
import { PrivacyService } from './privacy.service';
import { REQUEST_TYPES, type RequestType } from './privacy-rules';

/** "Conta do paciente" on the record: link the account by e-mail and register a counter request (secretary/admin). */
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
      <section [attr.aria-label]="t('privacy.account.title')" data-testid="account-block">
        <h2>{{ t('privacy.account.title') }}</h2>
        @if (message(); as m) {
          <app-alert-banner [tone]="m.tone" [title]="t(m.key)" />
        }
        @if (patient().userId) {
          <p>{{ t('privacy.account.linked', { email: patient().email }) }}</p>
        } @else if (patient().email) {
          <p>{{ t('privacy.account.notLinked', { email: patient().email }) }}</p>
          <div class="actions">
            <ion-button fill="outline" [disabled]="busy()" (click)="link()">
              {{ t('privacy.account.link') }}
            </ion-button>
          </div>
        } @else {
          <p>{{ t('privacy.account.noEmail') }}</p>
        }

        <h2>{{ t('privacy.account.deskTitle') }}</h2>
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
  readonly changed = output<void>();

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

  /** 404 (no account with the e-mail) and 409 (already linked) show their own message in the block. */
  protected async link(): Promise<void> {
    const email = this.patient().email;
    if (!email || this.busy()) return;
    this.busy.set(true);
    const result = await this.privacy.linkAccount(this.patient().id, email);
    this.busy.set(false);
    if (result.ok) {
      this.message.set({ tone: 'success', key: 'privacy.account.linkedDone' });
      this.changed.emit();
      return;
    }
    const key =
      result.status === 404
        ? 'privacy.account.errors.notFound'
        : result.status === 409
          ? 'privacy.account.errors.conflict'
          : 'privacy.account.errors.failed';
    this.message.set({ tone: 'critical', key });
  }

  protected async register(details: string): Promise<void> {
    const type = this.dialog();
    if (!type || this.busy()) return;
    this.busy.set(true);
    this.failureKey.set(null);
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

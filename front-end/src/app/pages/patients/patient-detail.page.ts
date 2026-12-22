import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import type {
  GuardianshipResponse,
  PatientResponse,
  PatientSummary,
} from '../../api/generated/types.gen';
import { HasPermissionDirective } from '../../core/session/has-permission.directive';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { ConfirmDialogService } from '../../ui/confirm-dialog/confirm-dialog.service';
import { AppIcon } from '../../ui/icon/icon.component';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { AppStatusBadge } from '../../ui/status-badge/status-badge.component';
import { CorrectCpfModal } from './correct-cpf-modal.component';
import { GuardianPicker } from './guardian-picker.component';
import {
  ageOn,
  displayName,
  formatBirthDate,
  formatCpf,
  formatMobile,
  telHref,
  whatsAppHref,
} from './patient-rules';
import { PatientsService } from './patients.service';

const PENDING = 'pending_document';

/** Patient record: data, guardians with status, inline call / WhatsApp / edit icons and CPF correction. */
@Component({
  selector: 'app-patient-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    TranslocoDirective,
    IonButton,
    HasPermissionDirective,
    AppAlertBanner,
    AppIcon,
    AppInnerHeader,
    AppSkeletonList,
    AppStatusBadge,
    CorrectCpfModal,
    GuardianPicker,
  ],
  styles: `
    :host {
      display: block;
      max-width: 720px;
    }
    app-alert-banner {
      display: block;
      margin-bottom: var(--app-space-4);
    }
    .subtitle {
      margin: calc(var(--app-space-2) * -1) 0 var(--app-space-4);
      color: var(--app-color-text-muted);
    }
    .actions {
      display: flex;
      flex-wrap: wrap;
      gap: var(--app-space-2);
      margin-bottom: var(--app-space-4);
    }
    .actions ion-button {
      margin: 0;
    }
    section {
      margin-bottom: var(--app-space-6, 24px);
    }
    h2 {
      margin: 0 0 var(--app-space-2);
      font-size: var(--app-font-body);
      font-weight: 600;
    }
    dl {
      display: grid;
      grid-template-columns: max-content 1fr;
      gap: var(--app-space-2) var(--app-space-4);
      margin: 0;
    }
    dt {
      color: var(--app-color-text-muted);
    }
    dd {
      margin: 0;
      overflow-wrap: anywhere;
    }
    ul {
      display: grid;
      gap: var(--app-space-2);
      margin: 0 0 var(--app-space-3);
      padding: 0;
      list-style: none;
    }
    li {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: var(--app-space-2);
      padding: var(--app-space-3);
      border: 1px solid var(--app-color-border);
      border-radius: var(--app-radius-md);
    }
    li .name {
      color: var(--app-color-accent);
      flex: 1 1 160px;
      font-weight: 500;
      overflow-wrap: anywhere;
    }
    li ion-button {
      margin: 0;
    }
    .contact {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: var(--app-space-1);
    }
    .contact span {
      margin-right: var(--app-space-1);
    }
    .icon-action {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      min-width: 44px;
      min-height: 44px;
      border-radius: var(--app-radius-md);
      color: var(--app-color-accent);
    }
    .icon-action:hover {
      background: var(--app-color-primary-subtle);
    }
    .icon-action:focus-visible {
      outline: 2px solid var(--app-color-focus);
      outline-offset: 2px;
    }
    .hint {
      margin: 0 0 var(--app-space-2);
      color: var(--app-color-text-muted);
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <app-inner-header [title]="title()" backLink="/app/pacientes" />
      @if (loadFailed()) {
        <app-alert-banner tone="critical" [title]="t('patients.loadFailed')" />
      } @else if (!patient()) {
        <app-skeleton-list [rows]="4" />
      } @else {
        @let p = patient()!;
        @if (message(); as text) {
          <app-alert-banner [tone]="messageTone()" [title]="t(text)" />
        }
        @if (p.socialName) {
          <p class="subtitle">{{ t('patients.civilName', { name: p.fullName }) }}</p>
        }

        <div class="actions" *hasPermission="'patients.change-document'">
          <ion-button fill="outline" (click)="cpfOpen.set(true)">
            {{ t('patients.correctCpf.action') }}
          </ion-button>
        </div>

        <section [attr.aria-label]="t('patients.dataTitle')">
          <h2>{{ t('patients.dataTitle') }}</h2>
          <dl>
            <dt>{{ t('patients.fields.cpf') }}</dt>
            <dd>{{ cpf(p) }}</dd>
            <dt>{{ t('patients.fields.birthDate') }}</dt>
            <dd>{{ birth(p) }}</dd>
            <dt>{{ t('patients.fields.mobile') }}</dt>
            <dd class="contact">
              <span>{{ mobile(p) }}</span>
              <a class="icon-action" [href]="tel(p)" [attr.aria-label]="t('patients.callAria')">
                <app-icon name="phone" />
              </a>
              <a
                class="icon-action"
                [href]="whatsApp(p)"
                target="_blank"
                rel="noopener"
                [attr.aria-label]="t('patients.whatsAppAria')"
              >
                <app-icon name="message-circle" />
              </a>
              <a
                *hasPermission="'patients.write'"
                class="icon-action"
                [routerLink]="['/app/pacientes', p.id, 'editar']"
                queryParamsHandling="preserve"
                [attr.aria-label]="t('patients.editAria')"
              >
                <app-icon name="pencil" />
              </a>
            </dd>
            @if (p.email) {
              <dt>{{ t('patients.fields.email') }}</dt>
              <dd>{{ p.email }}</dd>
            }
            @if (address(p); as text) {
              <dt>{{ t('patients.addressTitle') }}</dt>
              <dd>{{ text }}</dd>
            }
          </dl>
        </section>

        @if (p.isMinor || p.guardians.length) {
          <section [attr.aria-label]="t('patients.guardian.listTitle')">
            <h2>{{ t('patients.guardian.listTitle') }}</h2>
            @if (!p.guardians.length) {
              <p class="hint">{{ t('patients.guardian.none') }}</p>
            }
            <ul>
              @for (g of p.guardians; track g.guardianPatientId) {
                <li>
                  <a class="name" [routerLink]="['/app/pacientes', g.guardianPatientId]">
                    {{ g.guardianName }}
                  </a>
                  @if (isPending(g)) {
                    <app-status-badge tone="warning" [label]="t('patients.guardian.pending')" />
                    <ion-button
                      *hasPermission="'patients.change-document'"
                      size="small"
                      (click)="verify(p, g)"
                    >
                      {{ t('patients.guardian.verify') }}
                    </ion-button>
                  } @else {
                    <app-status-badge tone="success" [label]="t('patients.guardian.verified')" />
                  }
                  @if (canRemove(p)) {
                    <ion-button
                      *hasPermission="'patients.write'"
                      size="small"
                      fill="outline"
                      (click)="remove(p, g)"
                    >
                      {{ t('patients.guardian.remove') }}
                    </ion-button>
                  }
                </li>
              }
            </ul>
            <ng-container *hasPermission="'patients.write'">
              @if (adding()) {
                <app-guardian-picker
                  [selected]="null"
                  [canRegister]="false"
                  [excludeId]="p.id"
                  (selectedChange)="addGuardian(p, $event)"
                />
              } @else {
                <ion-button fill="outline" (click)="adding.set(true)">
                  {{ t('patients.guardian.add') }}
                </ion-button>
              }
            </ng-container>
          </section>
        }

        <app-correct-cpf-modal
          [open]="cpfOpen()"
          (closed)="cpfOpen.set(false)"
          (submitted)="correctCpf(p, $event)"
        />
      }
    </ng-container>
  `,
})
export class PatientDetailPage {
  readonly id = input.required<string>();

  private readonly patients = inject(PatientsService);
  private readonly confirmDialog = inject(ConfirmDialogService);
  private readonly transloco = inject(TranslocoService);

  readonly patient = signal<PatientResponse | null>(null);
  readonly loadFailed = signal(false);
  readonly cpfOpen = signal(false);
  readonly adding = signal(false);
  readonly message = signal<string | null>(null);
  readonly messageTone = signal<'critical' | 'success'>('critical');
  readonly title = computed(() => {
    const p = this.patient();
    return p ? displayName(p) : this.transloco.translate('patients.title');
  });

  constructor() {
    effect(() => {
      const id = this.id();
      this.patients.version(); // reload after any change
      untracked(() => void this.load(id));
    });
  }

  async load(id: string): Promise<void> {
    const result = await this.patients.get(id);
    if (id !== this.id()) return;
    if (result.ok) {
      this.patient.set(result.data);
      this.loadFailed.set(false);
      this.patients.remember(result.data);
    } else {
      this.patient.set(null);
      this.loadFailed.set(true);
    }
  }

  tel(p: PatientResponse): string {
    return telHref(p.mobile);
  }
  whatsApp(p: PatientResponse): string {
    return whatsAppHref(p.mobile);
  }
  cpf(p: PatientResponse): string {
    return formatCpf(p.cpf);
  }
  mobile(p: PatientResponse): string {
    return formatMobile(p.mobile);
  }

  birth(p: PatientResponse): string {
    const age = ageOn(p.birthDate);
    const date = formatBirthDate(p.birthDate);
    return age === null ? date : this.transloco.translate('patients.birthWithAge', { date, age });
  }

  address(p: PatientResponse): string {
    const a = p.address;
    if (!a) return '';
    const street = [a.street, a.number, a.complement].filter(Boolean).join(', ');
    const city = [a.city, a.state].filter(Boolean).join('/');
    return [street, a.district, city, a.cep].filter(Boolean).join(' · ');
  }

  isPending(g: GuardianshipResponse): boolean {
    return g.status === PENDING;
  }

  /** The last guardian of a minor never has a remove action (RN-37). */
  canRemove(p: PatientResponse): boolean {
    return !(p.isMinor && p.guardians.length <= 1);
  }

  async verify(p: PatientResponse, g: GuardianshipResponse): Promise<void> {
    const confirmed = await this.confirm(
      this.transloco.translate('patients.guardian.verifyTitle', { name: g.guardianName }),
      'patients.guardian.verifyMessage',
      'patients.guardian.verifyConfirm',
    );
    if (!confirmed) return;
    const result = await this.patients.verifyGuardian(p.id, g.guardianPatientId);
    this.report(result.ok, 'patients.guardian.verifiedDone', 'patients.guardian.actionFailed');
  }

  async remove(p: PatientResponse, g: GuardianshipResponse): Promise<void> {
    const confirmed = await this.confirm(
      this.transloco.translate('patients.guardian.removeTitle', { name: g.guardianName }),
      'patients.guardian.removeMessage',
      'patients.guardian.removeConfirm',
    );
    if (!confirmed) return;
    const result = await this.patients.removeGuardian(p.id, g.guardianPatientId);
    this.report(result.ok, 'patients.guardian.removedDone', 'patients.guardian.actionFailed');
  }

  async addGuardian(p: PatientResponse, guardian: PatientSummary | null): Promise<void> {
    if (!guardian) return;
    const result = await this.patients.addGuardian(p.id, guardian.id);
    this.adding.set(false);
    this.report(
      result.ok,
      'patients.guardian.addedDone',
      !result.ok && result.status === 409
        ? 'patients.guardian.alreadyLinked'
        : 'patients.guardian.actionFailed',
    );
  }

  async correctCpf(p: PatientResponse, cpf: string): Promise<void> {
    this.cpfOpen.set(false);
    const confirmed = await this.confirm(
      this.transloco.translate('patients.correctCpf.confirmTitle', { name: displayName(p) }),
      'patients.correctCpf.confirmMessage',
      'patients.correctCpf.confirmAction',
    );
    if (!confirmed) return;
    const result = await this.patients.changeDocument(p.id, cpf);
    this.report(
      result.ok,
      'patients.correctCpf.done',
      !result.ok && result.status === 409
        ? 'patients.correctCpf.duplicate'
        : 'patients.correctCpf.failed',
    );
  }

  private confirm(title: string, consequence: string, confirmLabel: string): Promise<boolean> {
    return this.confirmDialog.confirm({
      title,
      consequence: this.transloco.translate(consequence),
      confirmLabel: this.transloco.translate(confirmLabel),
      cancelLabel: this.transloco.translate('common.cancel'),
    });
  }

  private report(ok: boolean, successKey: string, failureKey: string): void {
    this.messageTone.set(ok ? 'success' : 'critical');
    this.message.set(ok ? successKey : failureKey);
  }
}

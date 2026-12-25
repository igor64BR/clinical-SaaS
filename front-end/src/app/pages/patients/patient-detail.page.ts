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
import { Router, RouterLink } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import type {
  AccountLinkResponse,
  GuardianshipResponse,
  PatientResponse,
  PatientSummary,
} from '../../api/generated/types.gen';
import { HasPermissionDirective } from '../../core/session/has-permission.directive';
import { SessionStore } from '../../core/session/session.store';
import { AppContactMenu } from '../../ui/contact-menu/contact-menu.component';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { ConfirmDialogService } from '../../ui/confirm-dialog/confirm-dialog.service';
import { AppIcon } from '../../ui/icon/icon.component';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { AppStatusBadge } from '../../ui/status-badge/status-badge.component';
import { PatientAccountBlock } from '../privacy/patient-account-block.component';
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
import { PatientListItem, type PatientListEntry } from './patient-list-item.component';
import { PatientsService } from './patients.service';

const PENDING = 'pending_document';

/** Patient record: data with edit pencils, phone contact menu and guardians as list cards. */
@Component({
  selector: 'app-patient-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    TranslocoDirective,
    IonButton,
    HasPermissionDirective,
    AppAlertBanner,
    AppContactMenu,
    AppIcon,
    AppInnerHeader,
    AppSkeletonList,
    AppStatusBadge,
    CorrectCpfModal,
    GuardianPicker,
    PatientAccountBlock,
    PatientListItem,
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
    .record-button {
      margin: 0 var(--app-space-2) var(--app-space-4) 0;
    }
    .subtitle {
      margin: calc(var(--app-space-2) * -1) 0 var(--app-space-4);
      color: var(--app-color-text-muted);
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
      gap: var(--app-space-1);
      margin: 0;
    }
    .row {
      display: grid;
      grid-template-columns: minmax(6rem, max-content) 1fr;
      gap: var(--app-space-2);
      align-items: center;
      min-height: 44px;
    }
    .row--top {
      align-items: start;
      padding-block: var(--app-space-2);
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
      gap: var(--app-space-3);
      margin: 0 0 var(--app-space-3);
      padding: 0;
      list-style: none;
    }
    .value {
      display: flex;
      align-items: center;
      gap: var(--app-space-1);
    }
    .value > :first-child {
      flex: 1;
      min-width: 0;
    }
    .edit {
      display: inline-flex;
      flex: none;
      margin-left: auto;
      align-items: center;
      justify-content: center;
      min-width: 44px;
      min-height: 44px;
      border: 0;
      border-radius: var(--app-radius-md);
      background: none;
      color: var(--app-color-accent);
      cursor: pointer;
    }
    .edit:hover {
      background: var(--app-color-primary-subtle);
    }
    .edit:focus-visible {
      outline: 2px solid var(--app-color-focus);
      outline-offset: 2px;
    }
    .account ion-button {
      margin: 0 var(--app-space-2) var(--app-space-2) 0;
    }
    .account__state {
      margin: 0 0 var(--app-space-2);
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
        <ion-button
          *hasPermission="'medical-records.read'"
          class="record-button"
          fill="outline"
          [routerLink]="['/app/pacientes', p.id, 'prontuario']"
        >
          <app-icon slot="start" name="file-text" />
          {{ t('medicalRecords.open') }}
        </ion-button>
        <ion-button
          *hasPermission="'dentistry.read'"
          class="record-button"
          fill="outline"
          [routerLink]="['/app/pacientes', p.id, 'odonto']"
        >
          <app-icon slot="start" name="stethoscope" />
          {{ t('dentistry.open') }}
        </ion-button>
        @if (p.socialName) {
          <p class="subtitle">{{ t('patients.civilName', { name: p.fullName }) }}</p>
        }

        <section [attr.aria-label]="t('patients.dataTitle')">
          <h2>{{ t('patients.dataTitle') }}</h2>
          <dl>
            <div class="row">
              <dt>{{ t('patients.fields.cpf') }}</dt>
              <dd class="value">
                <span>{{ cpf(p) }}</span>
                <button
                  *hasPermission="'patients.change-document'"
                  type="button"
                  class="edit"
                  [attr.aria-label]="t('patients.editCpfAria')"
                  (click)="cpfOpen.set(true)"
                >
                  <app-icon name="pencil" />
                </button>
              </dd>
            </div>
            <div class="row">
              <dt>{{ t('patients.fields.birth') }}</dt>
              <dd class="value">
                <span>{{ birth(p) }}</span>
                <a
                  *hasPermission="'patients.write'"
                  class="edit"
                  [routerLink]="['/app/pacientes', p.id, 'editar']"
                  [queryParams]="{ focus: 'birthDate' }"
                  queryParamsHandling="merge"
                  [attr.aria-label]="t('patients.editBirthAria')"
                >
                  <app-icon name="pencil" />
                </a>
              </dd>
            </div>
            <div class="row">
              <dt>{{ t('patients.fields.mobile') }}</dt>
              <dd class="value">
                <app-contact-menu
                  [display]="mobile(p)"
                  [telHref]="tel(p)"
                  [whatsAppHref]="whatsApp(p)"
                  [copyText]="mobile(p)"
                />
                <a
                  *hasPermission="'patients.write'"
                  class="edit"
                  [routerLink]="['/app/pacientes', p.id, 'editar']"
                  [queryParams]="{ focus: 'mobile' }"
                  queryParamsHandling="merge"
                  [attr.aria-label]="t('patients.editMobileAria')"
                >
                  <app-icon name="pencil" />
                </a>
              </dd>
            </div>
            @if (p.email) {
              <div class="row row--top">
                <dt>{{ t('patients.fields.email') }}</dt>
                <dd>{{ p.email }}</dd>
              </div>
            }
            @if (address(p); as text) {
              <div class="row row--top">
                <dt>{{ t('patients.address') }}</dt>
                <dd>{{ text }}</dd>
              </div>
            }
          </dl>
        </section>

        @if (p.isMinor || p.guardians.length || p.needsGuardian) {
          <section [attr.aria-label]="t('patients.guardian.listTitle')">
            <h2>{{ t('patients.guardian.listTitle') }}</h2>
            @if (p.needsGuardian) {
              <app-alert-banner
                tone="warning"
                [title]="t('patients.guardian.needsGuardian')"
                data-testid="needs-guardian"
              />
            }
            @if (!p.guardians.length) {
              <p class="hint">{{ t('patients.guardian.none') }}</p>
            }
            <ul>
              @for (g of p.guardians; track g.guardianPatientId) {
                <li>
                  <app-patient-list-item [patient]="entry(g)" (activate)="openGuardian(g)">
                    @if (isPending(g)) {
                      <app-status-badge tone="warning" [label]="t('patients.guardian.pending')" />
                      <ion-button
                        *hasPermission="'patients.change-document'"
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
                        fill="outline"
                        (click)="remove(p, g)"
                      >
                        {{ t('patients.guardian.remove') }}
                      </ion-button>
                    }
                  </app-patient-list-item>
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

        @if (link(); as l) {
          <section class="account" [attr.aria-label]="t('patients.account.title')">
            <h2>{{ t('patients.account.title') }}</h2>
            @switch (l.status) {
              @case ('active') {
                <p class="account__state">
                  <app-status-badge tone="success" [label]="t('patients.account.active')" />
                </p>
                <p class="hint">{{ t('patients.account.activeHint') }}</p>
                <ion-button fill="outline" class="btn-danger" (click)="unlinkAccount(p)">
                  {{ t('patients.account.unlink') }}
                </ion-button>
              }
              @case ('pending') {
                <p class="account__state">
                  <app-status-badge tone="warning" [label]="t('patients.account.pending')" />
                </p>
                <p class="hint">
                  {{ t('patients.account.pendingHint', { date: expires(l) }) }}
                </p>
                @if (p.email) {
                  <ion-button fill="outline" (click)="inviteAccount(p)">
                    {{ t('patients.account.resend') }}
                  </ion-button>
                }
                <ion-button fill="outline" class="btn-danger" (click)="unlinkAccount(p)">
                  {{ t('patients.account.cancel') }}
                </ion-button>
              }
              @default {
                <p class="hint">
                  {{ t(p.email ? 'patients.account.noneHint' : 'patients.account.noEmail') }}
                </p>
                @if (p.email) {
                  <ion-button fill="outline" (click)="inviteAccount(p)">
                    {{ t('patients.account.invite') }}
                  </ion-button>
                }
              }
            }
          </section>
        }

        <app-patient-account-block *hasPermission="'privacy-requests.manage'" [patient]="p" />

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
  private readonly router = inject(Router);
  private readonly session = inject(SessionStore);

  private readonly entries = new WeakMap<GuardianshipResponse, PatientListEntry>();

  readonly patient = signal<PatientResponse | null>(null);
  readonly loadFailed = signal(false);
  readonly cpfOpen = signal(false);
  readonly adding = signal(false);
  /** App-account link; null while loading or without `privacy-requests.manage`. */
  readonly link = signal<AccountLinkResponse | null>(null);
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
      void this.loadLink(id);
    } else {
      this.patient.set(null);
      this.loadFailed.set(true);
    }
  }

  private async loadLink(id: string): Promise<void> {
    if (!this.session.permissions().has('privacy-requests.manage')) return;
    const result = await this.patients.accountLink(id);
    if (id !== this.id()) return;
    this.link.set(result.ok ? result.data : null);
  }

  expires(l: AccountLinkResponse): string {
    if (!l.expiresAt) return '';
    return new Intl.DateTimeFormat('pt-BR', { dateStyle: 'short', timeStyle: 'short' }).format(
      new Date(l.expiresAt),
    );
  }

  async inviteAccount(p: PatientResponse): Promise<void> {
    if (!p.email) return;
    const result = await this.patients.inviteAccount(p.id, p.email);
    if (result.ok) this.link.set(result.data);
    this.report(result.ok, 'patients.account.invited', this.inviteFailure(result));
  }

  private inviteFailure(result: { ok: boolean; status?: number }): string {
    if (result.ok) return '';
    if (result.status === 404) return 'patients.account.noAccount';
    if (result.status === 409) return 'patients.account.conflict';
    return 'patients.account.failed';
  }

  async unlinkAccount(p: PatientResponse): Promise<void> {
    const confirmed = await this.confirm(
      this.transloco.translate('patients.account.unlinkTitle', { name: displayName(p) }),
      'patients.account.unlinkMessage',
      'patients.account.unlinkConfirm',
    );
    if (!confirmed) return;
    const result = await this.patients.unlinkAccount(p.id);
    if (result.ok) this.link.set({ patientId: p.id, status: 'none', expiresAt: null });
    this.report(result.ok, 'patients.account.unlinked', 'patients.account.failed');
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

  /** Guardian as a list card entry (the link carries no birth date). */
  entry(g: GuardianshipResponse): PatientListEntry {
    let entry = this.entries.get(g);
    if (!entry) {
      entry = {
        id: g.guardianPatientId,
        fullName: g.guardianName,
        socialName: null,
        birthDate: null,
      };
      this.entries.set(g, entry);
    }
    return entry;
  }

  openGuardian(g: GuardianshipResponse): void {
    void this.router.navigate(['/app/pacientes', g.guardianPatientId], {
      queryParamsHandling: 'preserve',
    });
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

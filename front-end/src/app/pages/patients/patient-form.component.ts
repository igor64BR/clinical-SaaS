import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  Injector,
  computed,
  inject,
  input,
  output,
  signal,
  type OnInit,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  type AbstractControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  type ValidationErrors,
  Validators,
} from '@angular/forms';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { IonModal } from '@ionic/angular/ion-modal';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import type {
  AddressDto,
  PatientRequest,
  PatientResponse,
  PatientSummary,
  PatientUpdateRequest,
} from '../../api/generated/types.gen';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { focusAfterRender } from '../../ui/tabs/focus-after-render';
import { AppTabPanel, AppTabs, type AppTabItem } from '../../ui/tabs/tabs.component';
import { AppMask } from '../../ui/mask/mask.directive';
import { AppTextField } from '../../ui/text-field/text-field.component';
import { GuardianPicker } from './guardian-picker.component';
import {
  formatCpf,
  brDateToIso,
  isMinorBirth,
  isoDateToBr,
  isValidBirthDate,
  isValidCpf,
  isValidMobile,
  mobileToInput,
} from './patient-rules';
import { PatientsService, toSummary } from './patients.service';

type Field =
  | 'fullName'
  | 'socialName'
  | 'cpf'
  | 'birthDate'
  | 'email'
  | 'mobile'
  | 'cep'
  | 'street'
  | 'number'
  | 'complement'
  | 'district'
  | 'city'
  | 'state';

type Tab = 'personal' | 'guardian' | 'address';

/** Targets in visual order with the tab that holds them; the single source for error flags and focus. */
type Target = Field | 'guardian';
const FIELD_TAB: readonly (readonly [Target, Tab])[] = [
  ['fullName', 'personal'],
  ['socialName', 'personal'],
  ['cpf', 'personal'],
  ['birthDate', 'personal'],
  ['mobile', 'personal'],
  ['email', 'personal'],
  ['guardian', 'guardian'],
  ['cep', 'address'],
  ['state', 'address'],
  ['street', 'address'],
  ['number', 'address'],
  ['complement', 'address'],
  ['district', 'address'],
  ['city', 'address'],
];

const EMAIL = /^[^@\s]+@[^@\s]+\.[^@\s]+$/;
const UF = /^[A-Za-z]{2}$/;

const cpfValidator = (control: AbstractControl): ValidationErrors | null =>
  !control.value || isValidCpf(control.value) ? null : { cpf: true };
const mobileValidator = (control: AbstractControl): ValidationErrors | null =>
  !control.value || isValidMobile(control.value) ? null : { mobile: true };
const birthValidator = (control: AbstractControl): ValidationErrors | null =>
  !control.value || isValidBirthDate(control.value) ? null : { birthDate: true };

/** Maps ProblemDetails keys (JSON names of the request) onto form controls. */
const SERVER_FIELD: Record<string, Field | 'guardian'> = {
  fullName: 'fullName',
  socialName: 'socialName',
  cpf: 'cpf',
  birthDate: 'birthDate',
  email: 'email',
  mobile: 'mobile',
  'address.cep': 'cep',
  'address.state': 'state',
  address: 'street',
  guardianPatientId: 'guardian',
};

/** Register (no `patient`) or edit a patient. Same form is reused as overlay to register a guardian. */
@Component({
  selector: 'app-patient-form',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    TranslocoDirective,
    IonButton,
    IonContent,
    IonModal,
    AppAlertBanner,
    AppTabs,
    AppTabPanel,
    AppTextField,
    AppMask,
    GuardianPicker,
    PatientFormComponent,
  ],
  styles: `
    app-alert-banner {
      display: block;
      margin-bottom: var(--app-space-4);
    }
    form {
      display: grid;
      gap: 16px;
    }
    h2 {
      margin: 0;
      font-size: var(--app-font-body);
      font-weight: 600;
    }
    .row {
      display: grid;
      gap: 16px;
    }
    .hint {
      margin: 0;
      color: var(--app-color-text-muted);
    }
    @media (min-width: 576px) {
      .row {
        grid-template-columns: 1fr 1fr;
      }
    }
    .actions {
      display: flex;
      flex-wrap: wrap;
      gap: 8px;
    }
    @media (width < 576px) {
      .actions ion-button {
        flex: 1 1 100%;
      }
    }
    .modal-page {
      padding: var(--app-space-4);
    }
  `,
  template: `
    <ng-container *transloco="let t">
      @if (failed()) {
        <app-alert-banner tone="critical" [title]="t('patients.saveFailed')" />
      }
      <form [formGroup]="form" (ngSubmit)="save()" novalidate>
        <app-tabs
          [tabs]="tabItems()"
          [(active)]="activeTab"
          [ariaLabel]="t('patients.tabs.label')"
          [invalidLabel]="t('patients.tabs.invalid')"
        >
          <app-tab-panel tabId="personal">
            <app-text-field
              [label]="t('patients.fields.fullName')"
              [required]="true"
              [requiredLabel]="t('patients.required')"
              [error]="invalid('fullName') ? t(errorKey('fullName')) : ''"
            >
              <input formControlName="fullName" autocomplete="off" />
            </app-text-field>
            <app-text-field
              [label]="t('patients.fields.socialName')"
              [error]="invalid('socialName') ? t(errorKey('socialName')) : ''"
            >
              <input formControlName="socialName" autocomplete="off" />
            </app-text-field>
            <div class="row">
              <app-text-field
                [label]="t('patients.fields.cpf')"
                [required]="!patient()"
                [requiredLabel]="t('patients.required')"
                [readonly]="!!patient()"
                [hint]="patient() ? t('patients.hints.cpfReadonly') : ''"
                [error]="invalid('cpf') ? t(errorKey('cpf')) : ''"
              >
                <input formControlName="cpf" appMask="cpf" />
              </app-text-field>
              <app-text-field
                [label]="t('patients.fields.birthDate')"
                [hint]="t('common.dateHint')"
                [required]="true"
                [requiredLabel]="t('patients.required')"
                [error]="invalid('birthDate') ? t(errorKey('birthDate')) : ''"
              >
                <input formControlName="birthDate" appMask="date" autocomplete="bday" />
              </app-text-field>
            </div>
            <div class="row">
              <app-text-field
                [label]="t('patients.fields.mobile')"
                [required]="true"
                [requiredLabel]="t('patients.required')"
                [error]="invalid('mobile') ? t(errorKey('mobile')) : ''"
              >
                <input formControlName="mobile" appMask="phone" type="tel" />
              </app-text-field>
              <app-text-field
                [label]="t('patients.fields.email')"
                [error]="invalid('email') ? t(errorKey('email')) : ''"
              >
                <input formControlName="email" type="email" autocomplete="off" />
              </app-text-field>
            </div>
          </app-tab-panel>
          @if (needsGuardian()) {
            <app-tab-panel tabId="guardian">
              <app-guardian-picker
                [(selected)]="guardian"
                [error]="guardianError() ? t('patients.errors.guardian') : ''"
                [canRegister]="allowGuardian()"
                (register)="registerOpen.set(true)"
              />
            </app-tab-panel>
          }
          <app-tab-panel tabId="address">
            <p class="hint">{{ t('patients.tabs.addressHint') }}</p>
            <div class="row">
              <app-text-field
                [label]="t('patients.fields.cep')"
                [error]="invalid('cep') ? t(errorKey('cep')) : ''"
              >
                <input formControlName="cep" appMask="cep" />
              </app-text-field>
              <app-text-field
                [label]="t('patients.fields.state')"
                [error]="invalid('state') ? t(errorKey('state')) : ''"
              >
                <input formControlName="state" maxlength="2" autocapitalize="characters" />
              </app-text-field>
            </div>
            <app-text-field
              [label]="t('patients.fields.street')"
              [error]="invalid('street') ? t(errorKey('street')) : ''"
            >
              <input formControlName="street" />
            </app-text-field>
            <div class="row">
              <app-text-field [label]="t('patients.fields.number')">
                <input formControlName="number" />
              </app-text-field>
              <app-text-field [label]="t('patients.fields.complement')">
                <input formControlName="complement" />
              </app-text-field>
            </div>
            <div class="row">
              <app-text-field [label]="t('patients.fields.district')">
                <input formControlName="district" />
              </app-text-field>
              <app-text-field [label]="t('patients.fields.city')">
                <input formControlName="city" />
              </app-text-field>
            </div>
          </app-tab-panel>
        </app-tabs>

        <div class="actions">
          <ion-button type="submit" [disabled]="busy()">{{ t('common.save') }}</ion-button>
          <ion-button type="button" fill="outline" [disabled]="busy()" (click)="cancelled.emit()">
            {{ t('common.cancel') }}
          </ion-button>
        </div>
      </form>

      @if (allowGuardian()) {
        <ion-modal [isOpen]="registerOpen()" (didDismiss)="registerOpen.set(false)">
          <ng-template>
            <ion-content>
              <div class="modal-page">
                <h1 class="app-page__title">{{ t('patients.guardian.registerTitle') }}</h1>
                <app-patient-form
                  [allowGuardian]="false"
                  (saved)="guardianRegistered($event)"
                  (cancelled)="registerOpen.set(false)"
                />
              </div>
            </ion-content>
          </ng-template>
        </ion-modal>
      }
    </ng-container>
  `,
})
export class PatientFormComponent implements OnInit {
  /** Patient being edited; absent when registering. */
  readonly patient = input<PatientResponse | null>(null);
  /** False inside the guardian overlay: a guardian cannot be registered from another guardian. */
  readonly allowGuardian = input(true);
  /** Field to focus once the form opens (the record's pencils pass it). */
  readonly focusField = input<string | null | undefined>(null);

  readonly saved = output<PatientResponse>();
  readonly cancelled = output<void>();

  private readonly patients = inject(PatientsService);
  private readonly injector = inject(Injector);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly transloco = inject(TranslocoService);

  readonly activeTab = signal<Tab>('personal');
  /** Bumped when the form status changes or a save is tried, so the tab flags recompute. */
  private readonly statusTick = signal(0);

  readonly busy = signal(false);
  readonly failed = signal(false);
  readonly registerOpen = signal(false);
  readonly guardian = signal<PatientSummary | null>(null);
  readonly guardianError = signal(false);

  readonly form = inject(NonNullableFormBuilder).group({
    fullName: ['', [Validators.required, Validators.maxLength(200)]],
    socialName: ['', Validators.maxLength(200)],
    cpf: ['', [Validators.required, cpfValidator]],
    birthDate: ['', [Validators.required, birthValidator]],
    mobile: ['', [Validators.required, mobileValidator]],
    email: ['', [Validators.maxLength(254), Validators.pattern(EMAIL)]],
    cep: ['', Validators.pattern(/^\d{5}-?\d{3}$/)],
    street: ['', Validators.maxLength(200)],
    number: ['', Validators.maxLength(20)],
    complement: ['', Validators.maxLength(100)],
    district: ['', Validators.maxLength(100)],
    city: ['', Validators.maxLength(100)],
    state: ['', Validators.pattern(UF)],
  });

  private readonly birthDate = toSignal(this.form.controls.birthDate.valueChanges, {
    initialValue: '',
  });
  /** Guardian block only when registering a minor and the form allows it. */
  readonly needsGuardian = computed(
    () => !this.patient() && this.allowGuardian() && isMinorBirth(this.birthDate()),
  );

  /** Tabs in order; the guardian tab exists only while registering a minor. */
  readonly tabItems = computed<AppTabItem[]>(() => {
    this.statusTick();
    const label = (key: string) => this.transloco.translate(`patients.tabs.${key}`);
    const flagged = (tab: Tab) => this.tabHasError(tab);
    return [
      { id: 'personal', label: label('personal'), invalid: flagged('personal') },
      ...(this.needsGuardian()
        ? [{ id: 'guardian', label: label('guardian'), invalid: flagged('guardian') }]
        : []),
      { id: 'address', label: label('address'), invalid: flagged('address') },
    ];
  });

  constructor() {
    this.form.statusChanges.subscribe(() => this.statusTick.update((n) => n + 1));
  }

  ngOnInit(): void {
    const patient = this.patient();
    if (!patient) return;
    this.focusRequested();
    this.form.controls.cpf.disable();
    this.form.patchValue({
      fullName: patient.fullName,
      socialName: patient.socialName ?? '',
      cpf: formatCpf(patient.cpf),
      birthDate: isoDateToBr(patient.birthDate),
      mobile: mobileToInput(patient.mobile),
      email: patient.email ?? '',
      cep: patient.address?.cep ?? '',
      street: patient.address?.street ?? '',
      number: patient.address?.number ?? '',
      complement: patient.address?.complement ?? '',
      district: patient.address?.district ?? '',
      city: patient.address?.city ?? '',
      state: patient.address?.state ?? '',
    });
  }

  private focusRequested(): void {
    const requested = FIELD_TAB.find(([target]) => target === this.focusField());
    if (!requested || requested[0] === 'guardian') return;
    this.activeTab.set(requested[1]);
    this.focusTarget(requested[0]);
  }

  invalid(field: Field): boolean {
    const control = this.form.controls[field];
    return control.invalid && control.touched;
  }

  /** i18n key for the first error of a field: server error wins, then client validators. */
  errorKey(field: Field): string {
    const errors = this.form.controls[field].errors;
    if (typeof errors?.['server'] === 'string') return errors['server'] as string;
    if (errors?.['server']) return `patients.errors.${field}`;
    if (errors?.['required']) return 'patients.errors.required';
    if (errors?.['maxlength']) return 'patients.errors.tooLong';
    return `patients.errors.${field}`;
  }

  async save(): Promise<void> {
    this.form.markAllAsTouched();
    this.guardianError.set(this.needsGuardian() && !this.guardian());
    if (this.form.invalid || this.guardianError()) {
      this.revealFirstError();
      return;
    }

    this.busy.set(true);
    this.failed.set(false);
    const existing = this.patient();
    const result = existing
      ? await this.patients.update(existing.id, this.toUpdate())
      : await this.patients.create(this.toCreate());
    this.busy.set(false);

    if (result.ok) {
      this.saved.emit(result.data);
      return;
    }
    if (result.status === 409) {
      // With an app account linked the e-mail is locked; otherwise 409 is a duplicate CPF.
      if (existing && this.emailChanged(existing)) {
        this.setServerError('email', 'patients.errors.emailLinked');
      } else {
        this.setServerError('cpf');
      }
      this.revealFirstError();
      return;
    }
    if (result.status === 400 && this.applyServerErrors(result.errors)) {
      this.revealFirstError();
      return;
    }
    this.failed.set(true);
  }

  guardianRegistered(patient: PatientResponse): void {
    this.guardian.set(toSummary(patient));
    this.guardianError.set(false);
    this.registerOpen.set(false);
  }

  /** Maps ProblemDetails `errors` onto the controls. False when no field matched. */
  applyServerErrors(errors: Record<string, string[]>): boolean {
    let matched = false;
    for (const [key, messages] of Object.entries(errors)) {
      const target = SERVER_FIELD[key];
      if (!target || messages.length === 0) continue;
      if (target === 'guardian') this.guardianError.set(true);
      else this.setServerError(target);
      matched = true;
    }
    if (matched) this.revealFirstError();
    return matched;
  }

  private hasError(target: Target): boolean {
    if (target === 'guardian') return this.guardianError();
    const control = this.form.controls[target];
    return control.invalid && control.touched;
  }

  private tabHasError(tab: Tab): boolean {
    return FIELD_TAB.some(([target, owner]) => owner === tab && this.hasError(target));
  }

  /** Opens the tab of the first invalid target (visual order) and moves focus to it. */
  private revealFirstError(): void {
    this.statusTick.update((n) => n + 1);
    const first = FIELD_TAB.find(([target]) => this.hasError(target));
    if (!first) return;
    const [target, tab] = first;
    this.activeTab.set(tab);
    this.focusTarget(target);
  }

  private focusTarget(target: Target): void {
    focusAfterRender(
      this.host.nativeElement,
      target === 'guardian'
        ? 'app-guardian-picker input, app-guardian-picker button'
        : `[formcontrolname="${target}"]`,
      this.injector,
    );
  }

  /** Server errors never echo the value (CPF stays out of messages). */
  private emailChanged(existing: PatientResponse): boolean {
    const typed = this.form.getRawValue().email.trim().toLowerCase();
    return typed !== (existing.email ?? '').trim().toLowerCase();
  }

  private setServerError(field: Field, key?: string): void {
    const control = this.form.controls[field];
    control.setErrors({ ...control.errors, server: key ?? true });
    control.markAsTouched();
  }

  private address(): AddressDto | null {
    const v = this.form.getRawValue();
    const optional = (value: string) => (value.trim() === '' ? null : value.trim());
    const address: AddressDto = {
      cep: optional(v.cep),
      street: optional(v.street),
      number: optional(v.number),
      complement: optional(v.complement),
      district: optional(v.district),
      city: optional(v.city),
      state: optional(v.state)?.toUpperCase() ?? null,
    };
    return Object.values(address).every((x) => x === null) ? null : address;
  }

  private toUpdate(): PatientUpdateRequest {
    const v = this.form.getRawValue();
    return {
      fullName: v.fullName.trim(),
      socialName: v.socialName.trim() || null,
      birthDate: brDateToIso(v.birthDate),
      email: v.email.trim() || null,
      mobile: v.mobile.trim(),
      address: this.address(),
    };
  }

  private toCreate(): PatientRequest {
    return {
      ...this.toUpdate(),
      cpf: this.form.getRawValue().cpf.replace(/\D/g, ''),
      guardianPatientId: this.needsGuardian() ? (this.guardian()?.id ?? null) : null,
    };
  }
}

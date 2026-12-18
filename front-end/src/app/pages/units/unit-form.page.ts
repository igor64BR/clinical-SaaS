import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  signal,
  type OnInit,
} from '@angular/core';
import {
  type AbstractControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { Router } from '@angular/router';
import { AlertController } from '@ionic/angular/alert-controller';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { IonInput } from '@ionic/angular/ion-input';
import { IonSelect } from '@ionic/angular/ion-select';
import { IonSelectOption } from '@ionic/angular/ion-select-option';
import { ToastController } from '@ionic/angular/toast-controller';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import {
  getApiUnitsById,
  postApiUnits,
  postApiUnitsByIdDeactivate,
  putApiUnitsById,
} from '../../api/generated/sdk.gen';
import type {
  HttpValidationProblemDetails,
  UnitRequest,
  UnitResponse,
} from '../../api/generated/types.gen';
import { AppFieldError } from '../../ui/field-error/field-error.component';
import { AppIcon } from '../../ui/icon/icon.component';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { SessionStore } from '../../core/session/session.store';

/** Same UF list as the back end (UnitRequestValidator). */
export const STATES = [
  'AC',
  'AL',
  'AP',
  'AM',
  'BA',
  'CE',
  'DF',
  'ES',
  'GO',
  'MA',
  'MT',
  'MS',
  'MG',
  'PA',
  'PB',
  'PR',
  'PE',
  'PI',
  'RJ',
  'RN',
  'RS',
  'RO',
  'RR',
  'SC',
  'SP',
  'SE',
  'TO',
] as const;

const BRAZIL_TIME_ZONES = [
  'America/Sao_Paulo',
  'America/Bahia',
  'America/Fortaleza',
  'America/Recife',
  'America/Maceio',
  'America/Belem',
  'America/Araguaina',
  'America/Santarem',
  'America/Manaus',
  'America/Cuiaba',
  'America/Campo_Grande',
  'America/Porto_Velho',
  'America/Boa_Vista',
  'America/Rio_Branco',
  'America/Eirunepe',
  'America/Noronha',
];

/** Brazilian IANA zones the runtime knows (`Intl.supportedValuesOf`), São Paulo first. */
export function timeZoneOptions(): string[] {
  const supported =
    typeof Intl.supportedValuesOf === 'function'
      ? new Set(Intl.supportedValuesOf('timeZone'))
      : null;
  return BRAZIL_TIME_ZONES.filter((zone) => !supported || supported.has(zone));
}

const E164 = /^\+[1-9]\d{7,14}$/;
const CEP = /^\d{5}-?\d{3}$/;
type Field =
  | 'name'
  | 'cep'
  | 'street'
  | 'number'
  | 'complement'
  | 'district'
  | 'city'
  | 'state'
  | 'phone'
  | 'whatsApp'
  | 'timeZone';

/** W-ORG-02 without map: create and edit a unit; deactivate with confirmation. */
@Component({
  selector: 'app-unit-form',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    TranslocoDirective,
    IonContent,
    IonInput,
    IonSelect,
    IonSelectOption,
    IonButton,
    AppFieldError,
    AppIcon,
    AppInnerHeader,
  ],
  styles: `
    .app-page--form {
      max-width: 720px;
    }
    .alert {
      display: flex;
      gap: var(--app-space-2);
      color: var(--app-color-danger);
    }
    form {
      display: grid;
      gap: 16px;
    }
    .row {
      display: grid;
      gap: 16px;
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
      justify-content: space-between;
    }
    @media (width < 576px) {
      .actions ion-button {
        flex: 1 1 100%;
      }
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page app-page--form">
          <app-inner-header
            [title]="t(id() ? 'units.editTitle' : 'units.newTitle')"
            backLink="/app/unidades"
          />
          @if (failed()) {
            <p class="alert" role="alert">
              <app-icon name="circle-alert" />
              <span>{{ t('units.saveFailed') }}</span>
            </p>
          }
          <form [formGroup]="form" (ngSubmit)="save()" novalidate>
            <div class="field">
              <ion-input
                formControlName="name"
                fill="outline"
                labelPlacement="floating"
                [label]="t('units.fields.name')"
              />
              @if (invalid('name')) {
                <app-field-error [message]="t(errorKey('name'))" />
              }
            </div>
            <div class="row">
              <div class="field">
                <ion-input
                  formControlName="cep"
                  inputmode="numeric"
                  fill="outline"
                  labelPlacement="floating"
                  [label]="t('units.fields.cep')"
                  [helperText]="t('units.hints.cep')"
                />
                @if (invalid('cep')) {
                  <app-field-error [message]="t(errorKey('cep'))" />
                }
              </div>
              <div class="field">
                <ion-select
                  formControlName="state"
                  fill="outline"
                  labelPlacement="floating"
                  interface="popover"
                  [label]="t('units.fields.state')"
                >
                  @for (uf of states; track uf) {
                    <ion-select-option [value]="uf">{{ uf }}</ion-select-option>
                  }
                </ion-select>
                @if (invalid('state')) {
                  <app-field-error [message]="t(errorKey('state'))" />
                }
              </div>
            </div>
            <div class="field">
              <ion-input
                formControlName="street"
                fill="outline"
                labelPlacement="floating"
                [label]="t('units.fields.street')"
              />
              @if (invalid('street')) {
                <app-field-error [message]="t(errorKey('street'))" />
              }
            </div>
            <div class="row">
              <div class="field">
                <ion-input
                  formControlName="number"
                  fill="outline"
                  labelPlacement="floating"
                  [label]="t('units.fields.number')"
                />
                @if (invalid('number')) {
                  <app-field-error [message]="t(errorKey('number'))" />
                }
              </div>
              <div class="field">
                <ion-input
                  formControlName="complement"
                  fill="outline"
                  labelPlacement="floating"
                  [label]="t('units.fields.complement')"
                />
                @if (invalid('complement')) {
                  <app-field-error [message]="t(errorKey('complement'))" />
                }
              </div>
            </div>
            <div class="row">
              <div class="field">
                <ion-input
                  formControlName="district"
                  fill="outline"
                  labelPlacement="floating"
                  [label]="t('units.fields.district')"
                />
                @if (invalid('district')) {
                  <app-field-error [message]="t(errorKey('district'))" />
                }
              </div>
              <div class="field">
                <ion-input
                  formControlName="city"
                  fill="outline"
                  labelPlacement="floating"
                  [label]="t('units.fields.city')"
                />
                @if (invalid('city')) {
                  <app-field-error [message]="t(errorKey('city'))" />
                }
              </div>
            </div>
            <div class="row">
              <div class="field">
                <ion-input
                  formControlName="phone"
                  type="tel"
                  fill="outline"
                  labelPlacement="floating"
                  [label]="t('units.fields.phone')"
                  [helperText]="t('units.hints.phone')"
                />
                @if (invalid('phone')) {
                  <app-field-error [message]="t(errorKey('phone'))" />
                }
              </div>
              <div class="field">
                <ion-input
                  formControlName="whatsApp"
                  type="tel"
                  fill="outline"
                  labelPlacement="floating"
                  [label]="t('units.fields.whatsApp')"
                  [helperText]="t('units.hints.phone')"
                />
                @if (invalid('whatsApp')) {
                  <app-field-error [message]="t(errorKey('whatsApp'))" />
                }
              </div>
            </div>
            <div class="field">
              <ion-select
                formControlName="timeZone"
                fill="outline"
                labelPlacement="floating"
                interface="popover"
                [label]="t('units.fields.timeZone')"
              >
                @for (zone of timeZones; track zone) {
                  <ion-select-option [value]="zone">{{ zone }}</ion-select-option>
                }
              </ion-select>
              @if (invalid('timeZone')) {
                <app-field-error [message]="t(errorKey('timeZone'))" />
              }
            </div>
            <div class="actions">
              <ion-button type="submit" [disabled]="busy()">{{ t('common.save') }}</ion-button>
              @if (unit()?.isActive) {
                <ion-button
                  type="button"
                  fill="outline"
                  color="danger"
                  [disabled]="busy()"
                  (click)="deactivate()"
                >
                  {{ t('units.deactivate') }}
                </ion-button>
              }
            </div>
          </form>
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class UnitFormPage implements OnInit {
  /** Route param; absent on /unidades/nova. */
  readonly id = input<string>();

  private readonly router = inject(Router);
  private readonly session = inject(SessionStore);
  private readonly alerts = inject(AlertController);
  private readonly toasts = inject(ToastController);
  private readonly transloco = inject(TranslocoService);

  readonly states = STATES;
  readonly timeZones = timeZoneOptions();
  readonly busy = signal(false);
  readonly failed = signal(false);
  readonly unit = signal<UnitResponse | null>(null);
  readonly editing = computed(() => !!this.id());

  readonly form = inject(NonNullableFormBuilder).group({
    name: ['', [Validators.required, Validators.maxLength(200)]],
    cep: ['', [Validators.required, Validators.pattern(CEP)]],
    street: ['', [Validators.required, Validators.maxLength(200)]],
    number: ['', [Validators.required, Validators.maxLength(20)]],
    complement: ['', Validators.maxLength(100)],
    district: ['', [Validators.required, Validators.maxLength(100)]],
    city: ['', [Validators.required, Validators.maxLength(100)]],
    state: ['', Validators.required],
    phone: ['', Validators.pattern(E164)],
    whatsApp: ['', Validators.pattern(E164)],
    timeZone: ['America/Sao_Paulo', Validators.required],
  });

  async ngOnInit(): Promise<void> {
    const id = this.id();
    if (!id) return;
    const { data } = await getApiUnitsById({ path: { id } });
    if (!data) {
      this.failed.set(true);
      return;
    }
    this.unit.set(data);
    this.form.patchValue({
      ...data,
      complement: data.complement ?? '',
      phone: data.phone ?? '',
      whatsApp: data.whatsApp ?? '',
    });
  }

  invalid(field: Field): boolean {
    const control = this.form.controls[field];
    return control.invalid && control.touched;
  }

  /** i18n key for the first error of a field: server error wins, then client validators. */
  errorKey(field: Field): string {
    const errors = this.form.controls[field].errors;
    if (errors?.['server']) return `units.errors.${field}`;
    if (errors?.['required']) return 'units.errors.required';
    if (errors?.['maxlength']) return 'units.errors.tooLong';
    return `units.errors.${field}`;
  }

  async save(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.busy.set(true);
    this.failed.set(false);
    const id = this.id();
    const body = this.toRequest();
    const result = id
      ? await putApiUnitsById({ path: { id }, body })
      : await postApiUnits({ body });
    this.busy.set(false);

    if (result.data) {
      await this.session.loadContext();
      await this.toast(id ? 'units.saved' : 'units.created');
      await this.router.navigate(['/app/unidades']);
      return;
    }

    if (
      result.response?.status === 400 &&
      this.applyServerErrors(result.error as HttpValidationProblemDetails)
    )
      return;
    this.failed.set(true);
  }

  async deactivate(): Promise<void> {
    const id = this.id();
    if (!id) return;
    const t = (key: string) => this.transloco.translate(key);
    const alert = await this.alerts.create({
      header: t('units.deactivateTitle'),
      message: t('units.deactivateMessage'),
      buttons: [
        { text: t('common.cancel'), role: 'cancel' },
        { text: t('units.deactivateConfirm'), role: 'confirm' },
      ],
    });
    await alert.present();
    const { role } = await alert.onDidDismiss();
    if (role !== 'confirm') return;

    this.busy.set(true);
    const { response } = await postApiUnitsByIdDeactivate({ path: { id } });
    this.busy.set(false);
    if (!response?.ok) {
      this.failed.set(true);
      return;
    }
    await this.session.loadContext();
    await this.toast('units.deactivated');
    await this.router.navigate(['/app/unidades']);
  }

  /** Maps ProblemDetails `errors` onto the controls. False when no field matched. */
  applyServerErrors(problem: HttpValidationProblemDetails | undefined): boolean {
    let matched = false;
    for (const [key, messages] of Object.entries(problem?.errors ?? {})) {
      const control: AbstractControl | undefined = this.form.controls[key as Field];
      if (!control || messages.length === 0) continue;
      control.setErrors({ ...control.errors, server: messages[0] });
      control.markAsTouched();
      matched = true;
    }
    return matched;
  }

  private toRequest(): UnitRequest {
    const v = this.form.getRawValue();
    const optional = (value: string) => (value.trim() === '' ? null : value.trim());
    return {
      name: v.name.trim(),
      cep: v.cep.trim(),
      street: v.street.trim(),
      number: v.number.trim(),
      complement: optional(v.complement),
      district: v.district.trim(),
      city: v.city.trim(),
      state: v.state,
      latitude: this.unit()?.latitude ?? null,
      longitude: this.unit()?.longitude ?? null,
      phone: optional(v.phone),
      whatsApp: optional(v.whatsApp),
      timeZone: v.timeZone,
      specialty: 'dentistry',
    };
  }

  private async toast(key: string): Promise<void> {
    const toast = await this.toasts.create({
      message: this.transloco.translate(key),
      duration: 2500,
      position: 'bottom',
    });
    await toast.present();
  }
}

import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  Injector,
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
import { Router, RouterLink } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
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
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { ConfirmDialogService } from '../../ui/confirm-dialog/confirm-dialog.service';
import { focusAfterRender } from '../../ui/tabs/focus-after-render';
import { AppTabPanel, AppTabs, type AppTabItem } from '../../ui/tabs/tabs.component';
import { AppTextField } from '../../ui/text-field/text-field.component';
import { AppMask } from '../../ui/mask/mask.directive';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { SessionStore } from '../../core/session/session.store';
import { HasPermissionDirective } from '../../core/session/has-permission.directive';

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
type Tab = 'unit' | 'address' | 'contact';

/** Fields in visual order with the tab that holds them; drives error flags and focus. */
const FIELD_TAB: readonly (readonly [Field, Tab])[] = [
  ['name', 'unit'],
  ['timeZone', 'unit'],
  ['cep', 'address'],
  ['state', 'address'],
  ['street', 'address'],
  ['number', 'address'],
  ['complement', 'address'],
  ['district', 'address'],
  ['city', 'address'],
  ['phone', 'contact'],
  ['whatsApp', 'contact'],
];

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
    IonButton,
    AppAlertBanner,
    AppTabs,
    AppTabPanel,
    AppTextField,
    AppMask,
    AppInnerHeader,
    RouterLink,
    HasPermissionDirective,
  ],
  styles: `
    .app-page--form {
      max-width: 720px;
    }
    app-alert-banner {
      display: block;
      margin-bottom: var(--app-space-4);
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
    .destructive {
      --color: var(--app-status-critical-fg);
      --border-color: var(--app-status-critical-border);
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
            <app-alert-banner tone="critical" [title]="t('units.saveFailed')" />
          }
          <form [formGroup]="form" (ngSubmit)="save()" novalidate>
            <app-tabs
              [tabs]="tabItems()"
              [(active)]="activeTab"
              [ariaLabel]="t('units.tabs.label')"
              [invalidLabel]="t('units.tabs.invalid')"
            >
              <app-tab-panel tabId="unit">
                <app-text-field
                  [label]="t('units.fields.name')"
                  [required]="true"
                  [requiredLabel]="t('units.required')"
                  [error]="invalid('name') ? t(errorKey('name')) : ''"
                >
                  <input formControlName="name" />
                </app-text-field>
                <app-text-field
                  [label]="t('units.fields.timeZone')"
                  [required]="true"
                  [requiredLabel]="t('units.required')"
                  [error]="invalid('timeZone') ? t(errorKey('timeZone')) : ''"
                >
                  <select formControlName="timeZone">
                    @for (zone of timeZones; track zone) {
                      <option [value]="zone">{{ zone }}</option>
                    }
                  </select>
                </app-text-field>
              </app-tab-panel>
              <app-tab-panel tabId="address">
                <div class="row">
                  <app-text-field
                    [label]="t('units.fields.cep')"
                    [hint]="t('units.hints.cep')"
                    [required]="true"
                    [requiredLabel]="t('units.required')"
                    [error]="invalid('cep') ? t(errorKey('cep')) : ''"
                  >
                    <input formControlName="cep" appMask="cep" />
                  </app-text-field>
                  <app-text-field
                    [label]="t('units.fields.state')"
                    [required]="true"
                    [requiredLabel]="t('units.required')"
                    [error]="invalid('state') ? t(errorKey('state')) : ''"
                  >
                    <select formControlName="state">
                      <option value=""></option>
                      @for (uf of states; track uf) {
                        <option [value]="uf">{{ uf }}</option>
                      }
                    </select>
                  </app-text-field>
                </div>
                <app-text-field
                  [label]="t('units.fields.street')"
                  [required]="true"
                  [requiredLabel]="t('units.required')"
                  [error]="invalid('street') ? t(errorKey('street')) : ''"
                >
                  <input formControlName="street" />
                </app-text-field>
                <div class="row">
                  <app-text-field
                    [label]="t('units.fields.number')"
                    [required]="true"
                    [requiredLabel]="t('units.required')"
                    [error]="invalid('number') ? t(errorKey('number')) : ''"
                  >
                    <input formControlName="number" />
                  </app-text-field>
                  <app-text-field
                    [label]="t('units.fields.complement')"
                    [error]="invalid('complement') ? t(errorKey('complement')) : ''"
                  >
                    <input formControlName="complement" />
                  </app-text-field>
                </div>
                <div class="row">
                  <app-text-field
                    [label]="t('units.fields.district')"
                    [required]="true"
                    [requiredLabel]="t('units.required')"
                    [error]="invalid('district') ? t(errorKey('district')) : ''"
                  >
                    <input formControlName="district" />
                  </app-text-field>
                  <app-text-field
                    [label]="t('units.fields.city')"
                    [required]="true"
                    [requiredLabel]="t('units.required')"
                    [error]="invalid('city') ? t(errorKey('city')) : ''"
                  >
                    <input formControlName="city" />
                  </app-text-field>
                </div>
              </app-tab-panel>
              <app-tab-panel tabId="contact">
                <div class="row">
                  <app-text-field
                    [label]="t('units.fields.phone')"
                    [hint]="t('units.hints.phone')"
                    [error]="invalid('phone') ? t(errorKey('phone')) : ''"
                  >
                    <input formControlName="phone" type="tel" />
                  </app-text-field>
                  <app-text-field
                    [label]="t('units.fields.whatsApp')"
                    [hint]="t('units.hints.phone')"
                    [error]="invalid('whatsApp') ? t(errorKey('whatsApp')) : ''"
                  >
                    <input formControlName="whatsApp" type="tel" />
                  </app-text-field>
                </div>
              </app-tab-panel>
            </app-tabs>
            <div class="actions">
              <ion-button type="submit" [disabled]="busy()">{{ t('common.save') }}</ion-button>
              @if (id() && unit()?.isActive) {
                <ion-button
                  *hasPermission="'units.manage'"
                  type="button"
                  fill="outline"
                  [routerLink]="['/app/unidades', id(), 'politica']"
                >
                  {{ t('unitPolicy.link') }}
                </ion-button>
              }
              @if (unit()?.isActive) {
                <ion-button
                  type="button"
                  fill="outline"
                  class="destructive"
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
  private readonly confirmDialog = inject(ConfirmDialogService);
  private readonly toasts = inject(ToastController);
  private readonly transloco = inject(TranslocoService);
  private readonly injector = inject(Injector);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef, { optional: true });

  readonly states = STATES;
  readonly timeZones = timeZoneOptions();
  readonly busy = signal(false);
  readonly failed = signal(false);
  readonly unit = signal<UnitResponse | null>(null);
  readonly editing = computed(() => !!this.id());
  readonly activeTab = signal<Tab>('unit');
  /** Bumped on form status changes and save attempts so the tab flags recompute. */
  private readonly statusTick = signal(0);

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

  readonly tabItems = computed<AppTabItem[]>(() => {
    this.statusTick();
    const label = (tab: Tab) => this.transloco.translate(`units.tabs.${tab}`);
    return (['unit', 'address', 'contact'] as const).map((id) => ({
      id,
      label: label(id),
      invalid: this.tabHasError(id),
    }));
  });

  constructor() {
    this.form.statusChanges.subscribe(() => this.statusTick.update((n) => n + 1));
  }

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
      this.revealFirstError();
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
    ) {
      this.revealFirstError();
      return;
    }
    this.failed.set(true);
  }

  async deactivate(): Promise<void> {
    const id = this.id();
    if (!id) return;
    const t = (key: string) => this.transloco.translate(key);
    const confirmed = await this.confirmDialog.confirm({
      title: this.transloco.translate('units.deactivateTitle', { name: this.unit()?.name ?? '' }),
      consequence: t('units.deactivateMessage'),
      confirmLabel: t('units.deactivateConfirm'),
      cancelLabel: t('common.cancel'),
    });
    if (!confirmed) return;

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

  private tabHasError(tab: Tab): boolean {
    return FIELD_TAB.some(([field, owner]) => {
      const control = this.form.controls[field];
      return owner === tab && control.invalid && control.touched;
    });
  }

  /** Opens the tab of the first invalid field (visual order) and moves focus to it. */
  private revealFirstError(): void {
    this.statusTick.update((n) => n + 1);
    const first = FIELD_TAB.find(([field]) => {
      const control = this.form.controls[field];
      return control.invalid && control.touched;
    });
    if (!first) return;
    this.activeTab.set(first[1]);
    focusAfterRender(this.host?.nativeElement, `[formcontrolname="${first[0]}"]`, this.injector);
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

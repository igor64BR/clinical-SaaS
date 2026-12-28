import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { IonButton } from '@ionic/angular/ion-button';
import { IonCheckbox } from '@ionic/angular/ion-checkbox';
import { IonChip } from '@ionic/angular/ion-chip';
import { IonContent } from '@ionic/angular/ion-content';
import { IonItem } from '@ionic/angular/ion-item';
import { IonLabel } from '@ionic/angular/ion-label';
import { IonList } from '@ionic/angular/ion-list';
import { IonModal } from '@ionic/angular/ion-modal';
import { IonRadio } from '@ionic/angular/ion-radio';
import { IonRadioGroup } from '@ionic/angular/ion-radio-group';
import { IonToggle } from '@ionic/angular/ion-toggle';
import { ToastController } from '@ionic/angular/toast-controller';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import { ThemeService, type ThemeChoice } from '../core/theme/theme.service';
import { AppEmptyState } from '../ui/empty-state/empty-state.component';
import { AppErrorState } from '../ui/error-state/error-state.component';
import { AppIcon } from '../ui/icon/icon.component';
import { ICONS, type IconName } from '../ui/icon/icons';
import { AppSkeletonList } from '../ui/skeleton-list/skeleton-list.component';
import { AppAlertBanner } from '../ui/alert-banner/alert-banner.component';
import { ConfirmDialogService } from '../ui/confirm-dialog/confirm-dialog.service';
import {
  AppDataTable,
  type DataTableColumn,
  type DataTableState,
} from '../ui/data-table/data-table.component';
import { AppDateTimePanel } from '../ui/date-time-picker/date-time-panel.component';
import { AppDateTimePicker } from '../ui/date-time-picker/date-time-picker.component';
import { AppContactMenu } from '../ui/contact-menu/contact-menu.component';
import { AppSegmented } from '../ui/segmented/segmented.component';
import { AppTimeWheel } from '../ui/time-wheel/time-wheel.component';
import { AppTimeInput } from '../ui/time-input/time-input.component';
import { AppTimeField } from '../ui/time-field/time-field.component';
import { AppTabPanel, AppTabs } from '../ui/tabs/tabs.component';
import { AppTextField } from '../ui/text-field/text-field.component';
import { AppMask } from '../ui/mask/mask.directive';
import { AppStatusBadge } from '../ui/status-badge/status-badge.component';
import { STATUS_TONES } from '../ui/status-tone';

const COLOR_TOKENS = [
  'bg',
  'surface',
  'surface-raised',
  'text',
  'text-muted',
  'border',
  'border-strong',
  'primary',
  'on-primary',
  'accent',
  'primary-subtle',
] as const;

const COLOR_LABELS: Record<(typeof COLOR_TOKENS)[number], string> = {
  bg: 'bg',
  surface: 'surface',
  'surface-raised': 'surfaceRaised',
  text: 'text',
  'text-muted': 'textMuted',
  border: 'border',
  'border-strong': 'borderStrong',
  primary: 'primary',
  'on-primary': 'onPrimary',
  accent: 'accent',
  'primary-subtle': 'primarySubtle',
};

interface SampleRow {
  id: number;
  name: string;
  city: string;
  active: boolean;
  amount: string;
}

/** Dev-only showcase (D-97): every base component, light and dark. Route exists outside production builds. */
@Component({
  selector: 'app-design',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    TranslocoDirective,
    IonContent,
    IonButton,
    IonCheckbox,
    IonRadio,
    IonRadioGroup,
    IonToggle,
    IonChip,
    IonList,
    IonItem,
    IonLabel,
    IonModal,
    AppIcon,
    AppEmptyState,
    AppErrorState,
    AppSkeletonList,
    AppAlertBanner,
    AppDataTable,
    AppDateTimePanel,
    AppDateTimePicker,
    AppTextField,
    AppMask,
    AppStatusBadge,
    AppTabs,
    AppTabPanel,
    AppTimeWheel,
    AppTimeInput,
    AppTimeField,
    AppSegmented,
    AppContactMenu,
  ],
  styles: `
    section {
      display: grid;
      gap: var(--app-space-4);
      padding-block: var(--app-space-5);
      border-top: 1px solid var(--app-color-border);
    }
    h2 {
      margin: 0;
      font-size: var(--app-font-section);
      font-weight: 600;
      line-height: var(--app-line-section);
    }
    .row {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: var(--app-space-3);
    }
    .swatches {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(150px, 1fr));
      gap: var(--app-space-3);
    }
    .swatch {
      display: flex;
      align-items: center;
      gap: var(--app-space-2);
      font-size: var(--app-font-label);
    }
    .swatch__chip {
      flex: none;
      width: 32px;
      height: 32px;
      border: 1px solid var(--app-color-border-strong);
      border-radius: var(--app-radius-sm);
    }
    .grid {
      display: grid;
      gap: var(--app-space-4);
    }
    @media (width >= 576px) {
      .grid {
        grid-template-columns: 1fr 1fr;
      }
    }
    .t-table {
      font-size: var(--app-font-table);
    }
    .t-title {
      font-size: var(--app-font-title);
      font-weight: 600;
    }
    .t-section {
      font-size: var(--app-font-section);
      font-weight: 600;
    }
    .t-label {
      font-size: var(--app-font-label);
      font-weight: 500;
    }
    .t-caption {
      color: var(--app-color-text-muted);
      font-size: var(--app-font-caption);
    }
    p {
      margin: 0;
    }
    .card {
      padding: var(--app-space-4);
      border-radius: var(--app-radius-lg);
      background: var(--app-color-surface-raised);
      box-shadow: var(--app-shadow-floating);
    }
    .card h3 {
      margin: 0 0 var(--app-space-1);
      font-size: var(--app-font-body);
      font-weight: 600;
    }
    .picker-card {
      max-width: 420px;
    }
    .icons {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(110px, 1fr));
      gap: var(--app-space-3);
    }
    .icon {
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: var(--app-space-1);
      color: var(--app-color-text);
      font-size: var(--app-font-caption);
    }
    .sheet {
      padding: var(--app-space-5) var(--app-space-4);
    }
    .sheet h2 {
      margin-bottom: var(--app-space-3);
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page">
          <h1 class="app-page__title">{{ t('design.title') }}</h1>
          <p class="app-page__lead">{{ t('design.lead') }}</p>

          <div class="row" role="group" [attr.aria-label]="t('design.theme.label')">
            @for (choice of choices; track choice) {
              <ion-button
                [fill]="theme.choice() === choice ? 'solid' : 'outline'"
                [attr.aria-pressed]="theme.choice() === choice"
                [attr.data-theme-choice]="choice"
                (click)="theme.set(choice)"
              >
                {{ t('design.theme.' + choice) }}
              </ion-button>
            }
          </div>

          <section aria-labelledby="s-colors">
            <h2 id="s-colors">{{ t('design.colors.title') }}</h2>
            <div class="swatches">
              @for (token of colorTokens; track token) {
                <div class="swatch">
                  <span
                    class="swatch__chip"
                    [style.background-color]="'var(--app-color-' + token + ')'"
                  ></span>
                  <span>{{ t('design.colors.' + colorLabel(token)) }}</span>
                </div>
              }
            </div>
          </section>

          <section aria-labelledby="s-type">
            <h2 id="s-type">{{ t('design.type.title') }}</h2>
            <p class="t-title">{{ t('design.type.pageTitle') }}</p>
            <p class="t-section">{{ t('design.type.section') }}</p>
            <p class="app-tabular">{{ t('design.type.body') }}</p>
            <p class="t-table">{{ t('design.type.table') }}</p>
            <p class="t-label">{{ t('design.type.label') }}</p>
            <p class="t-caption">{{ t('design.type.caption') }}</p>
          </section>

          <section aria-labelledby="s-buttons">
            <h2 id="s-buttons">{{ t('design.buttons.title') }}</h2>
            <div class="row">
              <ion-button>{{ t('design.buttons.primary') }}</ion-button>
              <ion-button fill="solid" color="secondary">{{
                t('design.buttons.secondary')
              }}</ion-button>
              <ion-button fill="clear">{{ t('design.buttons.tertiary') }}</ion-button>
              <ion-button color="danger">{{ t('design.buttons.danger') }}</ion-button>
              <ion-button disabled>{{ t('design.buttons.disabled') }}</ion-button>
              <ion-button fill="outline">{{ t('design.buttons.outline') }}</ion-button>
              <ion-button fill="outline" disabled>{{
                t('design.buttons.outlineDisabled')
              }}</ion-button>
              <ion-button>
                <app-icon slot="start" name="plus" />
                {{ t('design.buttons.withIcon') }}
              </ion-button>
            </div>
          </section>

          <section aria-labelledby="s-fields">
            <h2 id="s-fields">{{ t('design.fields.title') }}</h2>
            <div class="grid">
              <app-text-field [label]="t('design.fields.empty')">
                <input />
              </app-text-field>
              <app-text-field [label]="t('design.fields.filled')">
                <input [value]="t('design.fields.filledValue')" />
              </app-text-field>
              <app-text-field
                [label]="t('design.fields.name')"
                [hint]="t('design.fields.nameHint')"
                [required]="true"
                [requiredLabel]="t('design.fields.required')"
              >
                <input />
              </app-text-field>
              <app-text-field
                [label]="t('design.fields.error')"
                [error]="t('design.fields.errorText')"
              >
                <input type="email" [formControl]="errorControl" />
              </app-text-field>
              <app-text-field [label]="t('design.fields.readonly')" [readonly]="true">
                <input [value]="t('design.fields.readonlyValue')" />
              </app-text-field>
              <app-text-field [label]="t('design.fields.cpf')">
                <input appMask="cpf" />
              </app-text-field>
              <app-text-field [label]="t('design.fields.phone')">
                <input appMask="phone" />
              </app-text-field>
              <app-text-field [label]="t('design.fields.cep')">
                <input appMask="cep" />
              </app-text-field>
              <app-text-field [label]="t('design.fields.password')">
                <input type="password" value="segredo" />
              </app-text-field>
            </div>
          </section>

          <section aria-labelledby="s-controls">
            <h2 id="s-controls">{{ t('design.controls.title') }}</h2>
            <div class="grid">
              <app-text-field [label]="t('design.controls.select')">
                <select>
                  <option value="SP">{{ t('design.controls.optionSp') }}</option>
                  <option value="RJ">{{ t('design.controls.optionRj') }}</option>
                </select>
              </app-text-field>
              <ion-checkbox labelPlacement="end" [checked]="true">{{
                t('design.controls.checkbox')
              }}</ion-checkbox>
              <ion-radio-group value="phone" [attr.aria-label]="t('design.controls.radioGroup')">
                <ion-radio
                  value="phone"
                  labelPlacement="end"
                  justify="start"
                  [attr.aria-label]="t('design.controls.radioPhone')"
                  >{{ t('design.controls.radioPhone') }}</ion-radio
                >
                <ion-radio
                  value="whatsapp"
                  labelPlacement="end"
                  justify="start"
                  [attr.aria-label]="t('design.controls.radioWhatsapp')"
                  >{{ t('design.controls.radioWhatsapp') }}</ion-radio
                >
                <ion-radio
                  value="email"
                  labelPlacement="end"
                  justify="start"
                  [attr.aria-label]="t('design.controls.radioEmail')"
                  >{{ t('design.controls.radioEmail') }}</ion-radio
                >
              </ion-radio-group>
              <ion-toggle [checked]="true">{{ t('design.controls.toggle') }}</ion-toggle>
            </div>
          </section>

          <section aria-labelledby="s-chips">
            <h2 id="s-chips">{{ t('design.chips.title') }}</h2>
            <div class="row">
              <ion-chip
                class="app-tabular"
                role="button"
                tabindex="0"
                [attr.aria-pressed]="slot() === 1"
                (click)="slot.set(1)"
                (keydown.enter)="slot.set(1)"
                >{{ t('design.chips.slot1') }}</ion-chip
              >
              <ion-chip
                class="app-tabular"
                role="button"
                tabindex="0"
                [attr.aria-pressed]="slot() === 2"
                (click)="slot.set(2)"
                (keydown.enter)="slot.set(2)"
                >{{ t('design.chips.slot2') }}</ion-chip
              >
              <ion-chip
                class="app-tabular"
                role="button"
                tabindex="0"
                [attr.aria-pressed]="slot() === 3"
                (click)="slot.set(3)"
                (keydown.enter)="slot.set(3)"
                >{{ t('design.chips.slot3') }}</ion-chip
              >
            </div>
          </section>

          <section aria-labelledby="s-status">
            <h2 id="s-status">{{ t('design.status.title') }}</h2>
            <div class="row">
              @for (tone of tones; track tone) {
                <app-status-badge [tone]="tone" [label]="t('design.status.' + tone)" />
              }
              <app-status-badge
                tone="success"
                [withIcon]="true"
                [label]="t('design.status.success')"
              />
            </div>
            <div class="grid">
              @for (tone of tones; track tone) {
                <app-alert-banner
                  [tone]="tone"
                  [title]="t('design.status.' + tone + 'Title')"
                  [body]="t('design.status.' + tone + 'Body')"
                  [dismissible]="tone !== 'critical'"
                  [dismissLabel]="t('design.status.close')"
                />
              }
            </div>
          </section>

          <section aria-labelledby="s-dialog">
            <h2 id="s-dialog">{{ t('design.dialog.title') }}</h2>
            <div class="row">
              <ion-button fill="solid" color="secondary" (click)="openConfirm(t)">{{
                t('design.dialog.open')
              }}</ion-button>
            </div>
          </section>

          <section aria-labelledby="s-table">
            <h2 id="s-table">{{ t('design.table.title') }}</h2>
            @for (state of tableStates; track state.key) {
              <h3 class="t-section">{{ t('design.table.states.' + state.key) }}</h3>
              <app-data-table
                [columns]="columns(t)"
                [rows]="rows"
                [rowKey]="rowKey"
                [state]="state.state"
                [selectable]="state.selectable"
                [caption]="t('design.table.caption')"
                [selectLabel]="t('design.table.select')"
                [emptyTitle]="t('design.table.emptyTitle')"
                [emptyDescription]="t('design.table.emptyText')"
                [skeletonRows]="3"
              />
            }
          </section>

          <section aria-labelledby="s-picker">
            <h2 id="s-picker">{{ t('design.picker.title') }}</h2>
            <h3 class="t-section">{{ t('design.picker.field') }}</h3>
            <app-date-time-picker
              [labels]="pickerLabels(t)"
              [placeholder]="t('design.picker.placeholder')"
              [ariaLabel]="t('design.picker.aria')"
              [doneLabel]="t('design.picker.done')"
              [(date)]="pickerDate"
              [(time)]="pickerTime"
              [busyTimes]="busyTimes"
              [blockedTimes]="blockedTimes"
            />
            <h3 class="t-section">{{ t('design.picker.inline') }}</h3>
            <div class="card picker-card">
              <app-date-time-panel
                [labels]="pickerLabels(t)"
                [(date)]="panelDate"
                [(time)]="panelTime"
                [busyTimes]="busyTimes"
                [blockedTimes]="blockedTimes"
                [blockedDates]="blockedDates"
                [today]="today"
              />
            </div>
          </section>

          <section aria-labelledby="s-wheel">
            <h2 id="s-wheel">{{ t('design.wheel.title') }}</h2>
            <app-time-wheel
              [times]="wheelTimes"
              [(value)]="wheelValue"
              [hourLabel]="t('agenda.slots.hour')"
              [minuteLabel]="t('agenda.slots.minute')"
              [ariaLabel]="t('design.wheel.aria')"
            />
            <p>{{ t('design.wheel.selected', { time: wheelValue() ?? '' }) }}</p>
            <h3 class="t-section">{{ t('design.wheel.input') }}</h3>
            <app-time-input
              [times]="wheelTimes"
              [(value)]="wheelValue"
              [ariaLabel]="t('design.wheel.aria')"
              [listLabel]="t('agenda.slots.label')"
              [invalidLabel]="t('agenda.slots.unavailable')"
            />
            <h3 class="t-section">{{ t('design.wheel.field') }}</h3>
            <app-time-field
              [times]="wheelTimes"
              [(value)]="wheelValue"
              [ariaLabel]="t('design.wheel.aria')"
              [hourLabel]="t('agenda.slots.hour')"
              [minuteLabel]="t('agenda.slots.minute')"
              [listLabel]="t('agenda.slots.label')"
              [invalidLabel]="t('agenda.slots.unavailable')"
            />
            <h3 class="t-section">{{ t('design.wheel.segmented') }}</h3>
            <app-segmented
              [options]="segmentedOptions(t)"
              [(value)]="segmentedValue"
              [ariaLabel]="t('agenda.viewLabel')"
            />
          </section>

          <section aria-labelledby="s-tabs">
            <h2 id="s-tabs">{{ t('design.tabs.title') }}</h2>
            <app-tabs
              [tabs]="demoTabs()"
              [(active)]="demoTab"
              [ariaLabel]="t('design.tabs.aria')"
              [invalidLabel]="t('design.tabs.invalid')"
            >
              <app-tab-panel tabId="one">
                <p>{{ t('design.tabs.panelOne') }}</p>
              </app-tab-panel>
              <app-tab-panel tabId="two">
                <p>{{ t('design.tabs.panelTwo') }}</p>
              </app-tab-panel>
              <app-tab-panel tabId="three">
                <p>{{ t('design.tabs.panelThree') }}</p>
              </app-tab-panel>
            </app-tabs>
          </section>

          <section aria-labelledby="s-contact">
            <h2 id="s-contact">{{ t('design.contact.title') }}</h2>
            <app-contact-menu
              display="(11) 91234-5678"
              telHref="tel:+5511912345678"
              whatsAppHref="https://wa.me/5511912345678"
              copyText="(11) 91234-5678"
            />
          </section>

          <section aria-labelledby="s-cards">
            <h2 id="s-cards">{{ t('design.cards.title') }}</h2>
            <div class="card">
              <h3>{{ t('design.cards.cardTitle') }}</h3>
              <p class="t-caption">{{ t('design.cards.cardText') }}</p>
            </div>
            <ion-list lines="full">
              <ion-item>
                <app-icon slot="start" name="calendar" />
                <ion-label>{{ t('design.cards.item1') }}</ion-label>
              </ion-item>
              <ion-item class="item-selected">
                <app-icon slot="start" name="users" />
                <ion-label>{{ t('design.cards.item2') }}</ion-label>
              </ion-item>
              <ion-item>
                <app-icon slot="start" name="tags" />
                <ion-label>{{ t('design.cards.item3') }}</ion-label>
              </ion-item>
            </ion-list>
          </section>

          <section aria-labelledby="s-layers">
            <h2 id="s-layers">{{ t('design.layers.title') }}</h2>
            <div class="row">
              <ion-button
                fill="solid"
                color="secondary"
                (click)="showToast(t('design.layers.toastMessage'))"
                >{{ t('design.layers.toast') }}</ion-button
              >
              <ion-button fill="solid" color="secondary" (click)="sheetOpen.set(true)">{{
                t('design.layers.sheet')
              }}</ion-button>
              <ion-button fill="solid" color="secondary" (click)="modalOpen.set(true)">{{
                t('design.layers.modal')
              }}</ion-button>
            </div>
          </section>

          <section aria-labelledby="s-states">
            <h2 id="s-states">{{ t('design.states.title') }}</h2>
            <app-empty-state
              [title]="t('design.states.emptyTitle')"
              [description]="t('design.states.emptyText')"
            />
            <app-error-state />
            <app-skeleton-list [rows]="3" />
          </section>

          <section aria-labelledby="s-icons">
            <h2 id="s-icons">{{ t('design.icons.title') }}</h2>
            <div class="icons">
              @for (name of iconNames; track name) {
                <span class="icon">
                  <app-icon [name]="name" [size]="24" />
                  <span>{{ name }}</span>
                </span>
              }
            </div>
          </section>
        </main>
      </ion-content>

      <ion-modal
        [isOpen]="sheetOpen()"
        [breakpoints]="[0, 0.5, 1]"
        [initialBreakpoint]="0.5"
        (didDismiss)="sheetOpen.set(false)"
      >
        <ng-template>
          <div class="sheet">
            <h2>{{ t('design.layers.sheetTitle') }}</h2>
            <ion-button fill="solid" color="secondary" (click)="sheetOpen.set(false)">{{
              t('design.layers.close')
            }}</ion-button>
          </div>
        </ng-template>
      </ion-modal>
      <ion-modal [isOpen]="modalOpen()" (didDismiss)="modalOpen.set(false)">
        <ng-template>
          <div class="sheet">
            <h2>{{ t('design.layers.modalTitle') }}</h2>
            <p>{{ t('design.layers.modalText') }}</p>
            <ion-button (click)="modalOpen.set(false)">{{ t('design.layers.close') }}</ion-button>
          </div>
        </ng-template>
      </ion-modal>
    </ng-container>
  `,
})
export class DesignPage {
  readonly theme = inject(ThemeService);
  private readonly toasts = inject(ToastController);
  private readonly transloco = inject(TranslocoService);

  readonly choices: ThemeChoice[] = ['system', 'light', 'dark'];
  readonly colorTokens = COLOR_TOKENS;
  readonly iconNames = Object.keys(ICONS) as IconName[];
  readonly slot = signal(1);
  readonly sheetOpen = signal(false);
  readonly demoTab = signal('one');
  readonly demoTabs = computed(() => {
    const label = (key: string) => this.transloco.translate(`design.tabs.${key}`);
    return [
      { id: 'one', label: label('one') },
      { id: 'two', label: label('two'), invalid: true },
      { id: 'three', label: label('three') },
    ];
  });
  readonly modalOpen = signal(false);
  readonly errorControl = new FormControl('x', [Validators.email]);
  readonly tones = STATUS_TONES;
  readonly today = '2026-12-20';
  readonly pickerDate = signal<string | null>(null);
  readonly wheelTimes = ['09:00', '09:30', '10:00', '14:30', '15:10'];
  readonly wheelValue = signal<string | null>('09:30');
  readonly segmentedValue = signal('dia');
  segmentedOptions(t: (key: string) => string) {
    return ['dia', 'semana', 'mes'].map((v) => ({ value: v, label: t(`agenda.views.${v}`) }));
  }
  readonly pickerTime = signal<string | null>(null);
  readonly panelDate = signal<string | null>('2026-12-22');
  readonly panelTime = signal<string | null>('09:00');
  readonly busyTimes = ['08:30', '14:00', '14:30'];
  readonly blockedTimes = ['12:00', '12:30'];
  readonly blockedDates = ['2026-12-25'];
  readonly tableStates: { key: string; state: DataTableState; selectable: boolean }[] = [
    { key: 'ready', state: 'ready', selectable: false },
    { key: 'selectable', state: 'ready', selectable: true },
    { key: 'loading', state: 'loading', selectable: false },
    { key: 'empty', state: 'empty', selectable: false },
    { key: 'error', state: 'error', selectable: false },
  ];
  readonly rows: SampleRow[] = [
    { id: 1, name: 'Unidade Centro', city: 'São Paulo', active: true, amount: 'R$ 1.250,00' },
    { id: 2, name: 'Unidade Norte', city: 'Guarulhos', active: false, amount: 'R$ 98,50' },
    { id: 3, name: 'Unidade Sul', city: 'Santo André', active: true, amount: 'R$ 12.400,90' },
  ];
  readonly rowKey = (row: SampleRow) => row.id;
  private readonly confirmDialog = inject(ConfirmDialogService);

  constructor() {
    this.errorControl.markAsTouched();
  }

  columns(t: (key: string) => string): DataTableColumn<SampleRow>[] {
    return [
      { key: 'name', header: t('design.table.name'), primary: true },
      { key: 'city', header: t('design.table.city') },
      {
        key: 'active',
        header: t('design.table.status'),
        badge: (r) => ({
          tone: r.active ? 'success' : 'neutral',
          label: t(r.active ? 'design.table.active' : 'design.table.inactive'),
        }),
      },
      { key: 'amount', header: t('design.table.amount'), kind: 'money' },
    ];
  }

  pickerLabels(t: (key: string) => string) {
    return {
      calendar: t('design.picker.calendar'),
      slots: t('design.picker.slots'),
      prevMonth: t('design.picker.prevMonth'),
      nextMonth: t('design.picker.nextMonth'),
      busy: t('design.picker.busy'),
      blocked: t('design.picker.blocked'),
      today: t('design.picker.today'),
    };
  }

  openConfirm(t: (key: string) => string): void {
    void this.confirmDialog.confirm({
      title: t('design.dialog.dialogTitle'),
      consequence: t('design.dialog.consequence'),
      confirmLabel: t('design.dialog.confirm'),
      cancelLabel: t('design.dialog.cancel'),
    });
  }

  colorLabel(token: (typeof COLOR_TOKENS)[number]): string {
    return COLOR_LABELS[token];
  }

  async showToast(message: string): Promise<void> {
    const toast = await this.toasts.create({ message, duration: 2500, position: 'bottom' });
    await toast.present();
  }
}

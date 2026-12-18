import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { IonBadge } from '@ionic/angular/ion-badge';
import { IonButton } from '@ionic/angular/ion-button';
import { IonCheckbox } from '@ionic/angular/ion-checkbox';
import { IonChip } from '@ionic/angular/ion-chip';
import { IonContent } from '@ionic/angular/ion-content';
import { IonInput } from '@ionic/angular/ion-input';
import { IonItem } from '@ionic/angular/ion-item';
import { IonLabel } from '@ionic/angular/ion-label';
import { IonList } from '@ionic/angular/ion-list';
import { IonModal } from '@ionic/angular/ion-modal';
import { IonRadio } from '@ionic/angular/ion-radio';
import { IonRadioGroup } from '@ionic/angular/ion-radio-group';
import { IonSelect } from '@ionic/angular/ion-select';
import { IonSelectOption } from '@ionic/angular/ion-select-option';
import { IonToggle } from '@ionic/angular/ion-toggle';
import { ToastController } from '@ionic/angular/toast-controller';
import { TranslocoDirective } from '@jsverse/transloco';
import { ThemeService, type ThemeChoice } from '../core/theme/theme.service';
import { AppEmptyState } from '../ui/empty-state/empty-state.component';
import { AppErrorState } from '../ui/error-state/error-state.component';
import { AppFieldError } from '../ui/field-error/field-error.component';
import { AppIcon } from '../ui/icon/icon.component';
import { ICONS, type IconName } from '../ui/icon/icons';
import { AppSkeletonList } from '../ui/skeleton-list/skeleton-list.component';

const COLOR_TOKENS = [
  'bg',
  'surface',
  'text',
  'text-muted',
  'border',
  'primary',
  'on-primary',
  'primary-subtle',
  'danger',
  'success',
  'warning',
] as const;

const COLOR_LABELS: Record<(typeof COLOR_TOKENS)[number], string> = {
  bg: 'bg',
  surface: 'surface',
  text: 'text',
  'text-muted': 'textMuted',
  border: 'border',
  primary: 'primary',
  'on-primary': 'onPrimary',
  'primary-subtle': 'primarySubtle',
  danger: 'danger',
  success: 'success',
  warning: 'warning',
};

/** Dev-only showcase (D-97): every base component, light and dark. Route exists outside production builds. */
@Component({
  selector: 'app-design',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    TranslocoDirective,
    IonContent,
    IonButton,
    IonInput,
    IonSelect,
    IonSelectOption,
    IonCheckbox,
    IonRadio,
    IonRadioGroup,
    IonToggle,
    IonChip,
    IonBadge,
    IonList,
    IonItem,
    IonLabel,
    IonModal,
    AppIcon,
    AppFieldError,
    AppEmptyState,
    AppErrorState,
    AppSkeletonList,
  ],
  styles: `
    section {
      display: grid;
      gap: var(--app-space-4);
      padding-block: var(--app-space-5);
      border-top: 1px solid var(--app-color-border-subtle);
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
      border: 1px solid var(--app-color-border);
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
    .t-large {
      font-size: var(--app-font-large-title);
      font-weight: 700;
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
      border: 1px solid var(--app-color-border-subtle);
      border-radius: var(--app-radius-md);
    }
    .card h3 {
      margin: 0 0 var(--app-space-1);
      font-size: var(--app-font-body);
      font-weight: 600;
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
            <p class="t-large">{{ t('design.type.largeTitle') }}</p>
            <p class="t-title">{{ t('design.type.pageTitle') }}</p>
            <p class="t-section">{{ t('design.type.section') }}</p>
            <p class="app-tabular">{{ t('design.type.body') }}</p>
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
              <ion-button>
                <app-icon slot="start" name="plus" />
                {{ t('design.buttons.withIcon') }}
              </ion-button>
            </div>
          </section>

          <section aria-labelledby="s-fields">
            <h2 id="s-fields">{{ t('design.fields.title') }}</h2>
            <div class="grid">
              <ion-input
                fill="outline"
                labelPlacement="floating"
                [label]="t('design.fields.empty')"
              />
              <ion-input
                fill="outline"
                labelPlacement="floating"
                [label]="t('design.fields.filled')"
                [value]="t('design.fields.filledValue')"
              />
              <ion-input
                fill="outline"
                labelPlacement="floating"
                [label]="t('design.fields.helper')"
                [helperText]="t('design.fields.helperText')"
              />
              <div>
                <ion-input
                  fill="outline"
                  labelPlacement="floating"
                  type="email"
                  [formControl]="errorControl"
                  [label]="t('design.fields.error')"
                />
                <app-field-error [message]="t('design.fields.errorText')" />
              </div>
              <ion-input
                fill="outline"
                labelPlacement="floating"
                type="password"
                value="segredo"
                [label]="t('design.fields.password')"
              />
            </div>
          </section>

          <section aria-labelledby="s-controls">
            <h2 id="s-controls">{{ t('design.controls.title') }}</h2>
            <div class="grid">
              <ion-select
                fill="outline"
                labelPlacement="floating"
                interface="popover"
                [label]="t('design.controls.select')"
              >
                <ion-select-option value="SP">{{
                  t('design.controls.optionSp')
                }}</ion-select-option>
                <ion-select-option value="RJ">{{
                  t('design.controls.optionRj')
                }}</ion-select-option>
              </ion-select>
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
            <div class="row">
              <ion-badge color="success">{{ t('design.chips.confirmed') }}</ion-badge>
              <ion-badge color="warning">{{ t('design.chips.waiting') }}</ion-badge>
              <ion-badge color="danger">{{ t('design.chips.cancelled') }}</ion-badge>
              <ion-badge>{{ t('design.chips.count') }}</ion-badge>
            </div>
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

  readonly choices: ThemeChoice[] = ['system', 'light', 'dark'];
  readonly colorTokens = COLOR_TOKENS;
  readonly iconNames = Object.keys(ICONS) as IconName[];
  readonly slot = signal(1);
  readonly sheetOpen = signal(false);
  readonly modalOpen = signal(false);
  readonly errorControl = new FormControl('x', [Validators.email]);

  constructor() {
    this.errorControl.markAsTouched();
  }

  colorLabel(token: (typeof COLOR_TOKENS)[number]): string {
    return COLOR_LABELS[token];
  }

  async showToast(message: string): Promise<void> {
    const toast = await this.toasts.create({ message, duration: 2500, position: 'bottom' });
    await toast.present();
  }
}

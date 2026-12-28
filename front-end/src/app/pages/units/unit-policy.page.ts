import { ChangeDetectionStrategy, Component, OnInit, inject, input, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective } from '@jsverse/transloco';
import { AppActionBar } from '../../ui/action-bar/action-bar.component';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { AppDurationField } from '../../ui/duration-field/duration-field.component';
import {
  MAX_NOTICE_HOURS,
  MIN_NOTICE_HOURS,
  SELF_BOOKING_MODES,
  type SelfBookingMode,
  UnitPolicyService,
} from './unit-policy.service';

type Status = 'loading' | 'ready' | 'error';

/** Politica de agenda: how patient bookings start and how late a patient may still change them. Admin only (units.manage). */
@Component({
  selector: 'app-unit-policy',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    TranslocoDirective,
    IonContent,
    IonButton,
    AppActionBar,
    AppAlertBanner,
    AppErrorState,
    AppInnerHeader,
    AppSkeletonList,
    AppDurationField,
  ],
  styles: `
    .page {
      max-width: 720px;
    }
    .body,
    form {
      display: grid;
      gap: var(--app-space-5);
    }
    fieldset {
      margin: 0;
      padding: 0;
      border: 0;
      min-width: 0;
    }
    legend {
      /* A legend is not a grid item: spacing to the options lives here. */
      margin-block-end: var(--app-space-2);
      padding: 0;
      font-weight: 600;
    }
    .modes {
      display: grid;
      gap: var(--app-space-3);
    }
    .unit-select {
      display: grid;
      gap: var(--app-space-2);
      font-weight: 600;
    }
    .unit-select select {
      min-height: 44px;
      padding: 0 var(--app-space-3);
      font: inherit;
      font-weight: 400;
      border: 1px solid var(--app-color-border);
      border-radius: var(--app-radius-md);
      background: var(--app-color-surface);
      color: inherit;
    }
    .mode {
      display: flex;
      align-items: flex-start;
      gap: var(--app-space-3);
      min-height: 44px;
      padding: var(--app-space-3);
      border-radius: var(--app-radius-lg);
      background: var(--app-color-surface-raised);
      box-shadow: var(--app-shadow-floating);
      cursor: pointer;
    }
    .mode:has(input:checked) {
      box-shadow:
        inset 0 0 0 2px var(--app-color-accent),
        var(--app-shadow-floating);
    }
    .mode:has(input:focus-visible) {
      outline: 2px solid var(--app-color-focus);
      outline-offset: 2px;
    }
    .mode input {
      margin-top: 4px;
      accent-color: var(--app-color-accent);
    }
    .mode span {
      display: grid;
    }
    .mode small {
      color: var(--app-color-text-muted);
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page page">
          <app-inner-header [title]="t('unitPolicy.title')" [backLink]="'/app/unidades/' + id()" />
          @switch (status()) {
            @case ('loading') {
              <app-skeleton-list [rows]="3" />
            }
            @case ('error') {
              <app-error-state (retry)="load()" />
            }
            @default {
              <div class="body">
                @if (saved()) {
                  <app-alert-banner tone="success" [title]="t('unitPolicy.saved')" />
                }
                @if (failed()) {
                  <app-alert-banner tone="critical" [title]="t('unitPolicy.failed')" />
                }
                @if (unitOptions().length > 1) {
                  <label class="unit-select">
                    <span>{{ t('unitPolicy.unit') }}</span>
                    <select [value]="selected()" (change)="selectUnit($any($event.target).value)">
                      @for (u of unitOptions(); track u.id) {
                        <option [value]="u.id" [selected]="u.id === selected()">
                          {{ u.name }}
                        </option>
                      }
                    </select>
                  </label>
                }
                <form id="unit-policy-form" [formGroup]="form" (ngSubmit)="save()" novalidate>
                  <fieldset>
                    <legend>{{ t('unitPolicy.mode.label') }}</legend>
                    <div class="modes">
                      @for (mode of modes; track mode) {
                        <label class="mode">
                          <input type="radio" formControlName="mode" [value]="mode" />
                          <span>
                            <strong>{{ t('unitPolicy.mode.' + mode) }}</strong>
                            <small>{{ t('unitPolicy.mode.' + mode + 'Hint') }}</small>
                          </span>
                        </label>
                      }
                    </div>
                  </fieldset>
                  <app-duration-field
                    formControlName="hours"
                    [label]="t('unitPolicy.notice.label')"
                    [hint]="t('unitPolicy.notice.hint')"
                    [amountLabel]="t('unitPolicy.notice.amount')"
                    [unitLabel]="t('unitPolicy.notice.unit')"
                    [unitNames]="{
                      hours: t('unitPolicy.notice.hours'),
                      days: t('unitPolicy.notice.days'),
                    }"
                    [min]="minNotice"
                    [max]="maxNotice"
                  />
                </form>
              </div>
            }
          }
        </main>
      </ion-content>
      @if (status() === 'ready') {
        <app-action-bar [ariaLabel]="t('unitPolicy.actions')" contentWidth="720px">
          <ion-button type="submit" form="unit-policy-form" [disabled]="busy()">{{
            t('common.save')
          }}</ion-button>
        </app-action-bar>
      }
    </ng-container>
  `,
})
export class UnitPolicyPage implements OnInit {
  /** Route param: the unit. */
  readonly id = input.required<string>();

  private readonly policy = inject(UnitPolicyService);

  protected readonly modes = SELF_BOOKING_MODES;
  protected readonly minNotice = MIN_NOTICE_HOURS;
  protected readonly maxNotice = MAX_NOTICE_HOURS;
  protected readonly unitOptions = signal<{ id: string; name: string }[]>([]);
  /** Unit being edited: starts at the route unit and follows the selector. */
  protected readonly selected = signal('');
  protected readonly status = signal<Status>('loading');
  protected readonly busy = signal(false);
  protected readonly saved = signal(false);
  protected readonly failed = signal(false);

  protected readonly form = inject(NonNullableFormBuilder).group({
    mode: ['AwaitingConfirmation' as SelfBookingMode, Validators.required],
    hours: [
      24 as number | null,
      [
        Validators.required,
        Validators.min(MIN_NOTICE_HOURS),
        Validators.max(MAX_NOTICE_HOURS),
        // Whole hours only: the back end stores an integer.
        (control) => (Number.isInteger(control.value) ? null : { integer: true }),
      ],
    ],
  });

  async ngOnInit(): Promise<void> {
    this.selected.set(this.id());
    const [units] = await Promise.all([this.policy.units(), this.load()]);
    this.unitOptions.set(units);
  }

  protected async selectUnit(unitId: string): Promise<void> {
    if (!unitId || unitId === this.selected()) return;
    this.selected.set(unitId);
    this.saved.set(false);
    this.failed.set(false);
    await this.load();
  }

  async load(): Promise<void> {
    this.status.set('loading');
    const result = await this.policy.get(this.selected() || this.id());
    if (!result.ok) {
      this.status.set('error');
      return;
    }
    this.form.setValue({
      mode: result.data.selfBookingMode as SelfBookingMode,
      hours: Number(result.data.minNoticeHours),
    });
    this.status.set('ready');
  }

  protected async save(): Promise<void> {
    this.saved.set(false);
    this.failed.set(false);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const { mode, hours } = this.form.getRawValue();
    this.busy.set(true);
    const result = await this.policy.save(this.selected() || this.id(), mode, hours as number);
    this.busy.set(false);
    if (result.ok) this.saved.set(true);
    else this.failed.set(true);
  }
}

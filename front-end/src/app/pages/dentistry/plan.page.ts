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
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective } from '@jsverse/transloco';
import type {
  PlanResponse,
  PlanSummaryResponse,
  ProcedureResponse,
} from '../../api/generated/types.gen';
import { SessionStore } from '../../core/session/session.store';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppFieldError } from '../../ui/field-error/field-error.component';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { AppStatusBadge } from '../../ui/status-badge/status-badge.component';
import { MedicalRecordsNoAccess } from '../medical-records/medical-records-no-access.component';
import { WRITE_PERMISSION } from './dentistry-rules';
import { DentistryService } from './dentistry.service';
import {
  PLAN_STATUS_TONE,
  canCreateVersion,
  canEditDraft,
  defaultPlan,
  formatMoney,
  groupByStage,
  isStale,
  lineTotal,
  rowOfItem,
  rowsTotal,
  toItemsRequest,
  validateRow,
  type DraftRow,
  type RowError,
} from './plan-rules';

type Failure = 'no-access' | 'not-found' | 'error';

/** Treatment plan of a patient: versions, items by stage, total; the author edits and activates a draft. */
@Component({
  selector: 'app-plan-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    TranslocoDirective,
    RouterLink,
    IonButton,
    IonContent,
    AppAlertBanner,
    AppErrorState,
    AppFieldError,
    AppInnerHeader,
    AppSkeletonList,
    AppStatusBadge,
    MedicalRecordsNoAccess,
  ],
  styleUrls: ['../agenda/agenda-form.styles.scss', './plan.page.scss'],
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <div class="page">
          @if (failure() === 'no-access') {
            <app-medical-records-no-access />
          } @else {
            <app-inner-header
              [title]="t('dentistry.plan.title')"
              [backLink]="'/app/pacientes/' + id() + '/odonto'"
            />
            @if (notice(); as key) {
              <app-alert-banner tone="success" [title]="t(key)" />
            }
            @if (stale()) {
              <app-alert-banner tone="warning" [title]="t('dentistry.plan.stale')">
                <ion-button size="small" fill="outline" (click)="reload()">
                  {{ t('dentistry.plan.reload') }}
                </ion-button>
              </app-alert-banner>
            }
            @if (problem(); as key) {
              <app-alert-banner tone="critical" [title]="t(key)" />
            }
            @if (failure() === 'not-found') {
              <app-alert-banner tone="warning" [title]="t('dentistry.notFound')" />
            } @else if (failure() === 'error') {
              <app-error-state [title]="t('dentistry.plan.loadFailed')" (retry)="reload()" />
            } @else if (loading()) {
              <app-skeleton-list [rows]="4" />
            } @else if (!plans().length) {
              <section class="empty">
                <p>{{ t('dentistry.plan.empty') }}</p>
                @if (canWrite()) {
                  <ion-button [disabled]="busy()" (click)="create(null)">
                    {{ t('dentistry.plan.createDraft') }}
                  </ion-button>
                }
              </section>
            } @else {
              <section [attr.aria-label]="t('dentistry.plan.versions')">
                <h2>{{ t('dentistry.plan.versions') }}</h2>
                <ul class="versions">
                  @for (p of plans(); track p.id) {
                    <li>
                      <button
                        type="button"
                        [attr.aria-pressed]="p.id === selectedId()"
                        (click)="select(p.id)"
                      >
                        <strong>{{ t('dentistry.plan.version', { n: p.version }) }}</strong>
                        <app-status-badge
                          [tone]="tones[p.status] ?? 'neutral'"
                          [label]="t('dentistry.plan.status.' + p.status)"
                        />
                        <span class="meta">{{ p.authorName }} · {{ money(p.total) }}</span>
                      </button>
                    </li>
                  }
                </ul>
                @if (canNewVersion()) {
                  <ion-button fill="outline" [disabled]="busy()" (click)="create(selectedId())">
                    {{ t('dentistry.plan.newVersion') }}
                  </ion-button>
                }
              </section>

              @if (selected(); as plan) {
                <section [attr.aria-label]="t('dentistry.plan.items')">
                  <h2>{{ t('dentistry.plan.version', { n: plan.version }) }}</h2>
                  @if (plan.status === 'draft' && !editable()) {
                    <p class="muted">
                      {{ t('dentistry.plan.othersDraft', { name: plan.authorName }) }}
                    </p>
                  }
                  @if (detailLoading()) {
                    <app-skeleton-list [rows]="3" />
                  } @else if (!rows().length) {
                    <p class="muted">{{ t('dentistry.plan.noItems') }}</p>
                  } @else {
                    @for (group of groups(); track group.stage) {
                      <h3>{{ t('dentistry.plan.stage', { n: group.stage }) }}</h3>
                      <ul class="items">
                        @for (row of group.rows; track row.key) {
                          <li>
                            <div class="line">
                              <strong>{{ row.name }}</strong>
                              @if (row.tooth !== null) {
                                <span class="meta">{{
                                  t('dentistry.plan.tooth', { tooth: row.tooth })
                                }}</span>
                              }
                              <span class="meta">
                                {{ row.quantity }} × {{ money(row.unitPrice) }} =
                                {{ money(lineOf(row)) }}
                              </span>
                              @if (row.done) {
                                <app-status-badge
                                  tone="success"
                                  [withIcon]="true"
                                  [label]="t('dentistry.plan.done')"
                                />
                              }
                            </div>
                            @if (editable() && !row.done) {
                              <ion-button
                                size="small"
                                fill="clear"
                                [attr.aria-label]="t('dentistry.plan.remove', { name: row.name })"
                                (click)="remove(row.key)"
                              >
                                {{ t('dentistry.plan.removeShort') }}
                              </ion-button>
                            }
                          </li>
                        }
                      </ul>
                    }
                    <p class="total">
                      <span>{{ t('dentistry.plan.total') }}</span>
                      <strong>{{ money(total()) }}</strong>
                    </p>
                  }

                  @if (editable()) {
                    <form class="form add" novalidate (submit)="$event.preventDefault(); add()">
                      <h3>{{ t('dentistry.plan.addTitle') }}</h3>
                      <label class="field">
                        <span>{{ t('dentistry.plan.fields.procedure') }}</span>
                        <select
                          [value]="draft().procedureId"
                          [attr.aria-invalid]="has('procedure') ? 'true' : null"
                          (change)="pick($any($event.target).value)"
                        >
                          <option value="">{{ t('dentistry.plan.fields.choose') }}</option>
                          @for (p of procedures(); track p.id) {
                            <option [value]="p.id">{{ p.name }}</option>
                          }
                        </select>
                        @if (has('procedure')) {
                          <app-field-error [message]="t('dentistry.plan.errors.procedure')" />
                        }
                      </label>
                      <div class="pair">
                        <label class="field">
                          <span>{{ t('dentistry.plan.fields.stage') }}</span>
                          <input
                            type="text"
                            inputmode="numeric"
                            [value]="draft().stage"
                            [attr.aria-invalid]="has('stage') ? 'true' : null"
                            (input)="patch('stage', $any($event.target).value)"
                          />
                          @if (has('stage')) {
                            <app-field-error [message]="t('dentistry.plan.errors.stage')" />
                          }
                        </label>
                        <label class="field">
                          <span>{{ t('dentistry.plan.fields.tooth') }}</span>
                          <input
                            type="text"
                            inputmode="numeric"
                            [value]="draft().tooth"
                            [attr.aria-invalid]="has('tooth') ? 'true' : null"
                            (input)="patch('tooth', $any($event.target).value)"
                          />
                          @if (has('tooth')) {
                            <app-field-error [message]="t('dentistry.plan.errors.tooth')" />
                          }
                        </label>
                      </div>
                      <div class="pair">
                        <label class="field">
                          <span>{{ t('dentistry.plan.fields.quantity') }}</span>
                          <input
                            type="text"
                            inputmode="numeric"
                            [value]="draft().quantity"
                            [attr.aria-invalid]="has('quantity') ? 'true' : null"
                            (input)="patch('quantity', $any($event.target).value)"
                          />
                          @if (has('quantity')) {
                            <app-field-error [message]="t('dentistry.plan.errors.quantity')" />
                          }
                        </label>
                        <label class="field">
                          <span>{{ t('dentistry.plan.fields.price') }}</span>
                          <input
                            type="text"
                            inputmode="decimal"
                            [value]="draft().unitPrice"
                            [attr.aria-invalid]="has('price') ? 'true' : null"
                            (input)="patch('unitPrice', $any($event.target).value)"
                          />
                          @if (has('price')) {
                            <app-field-error [message]="t('dentistry.plan.errors.price')" />
                          }
                        </label>
                      </div>
                      <ion-button type="submit" fill="outline">{{
                        t('dentistry.plan.add')
                      }}</ion-button>
                    </form>
                    <div class="actions">
                      <ion-button [disabled]="busy() || !dirty()" (click)="save()">
                        {{ t(busy() ? 'dentistry.plan.saving' : 'dentistry.plan.save') }}
                      </ion-button>
                      <ion-button
                        fill="outline"
                        [disabled]="busy() || dirty() || !rows().length"
                        (click)="activate()"
                      >
                        {{ t('dentistry.plan.activate') }}
                      </ion-button>
                    </div>
                    @if (dirty()) {
                      <p class="muted">{{ t('dentistry.plan.saveFirst') }}</p>
                    }
                  }
                </section>
              }
            }
            <a class="back" [routerLink]="['/app/pacientes', id(), 'odonto']">
              {{ t('dentistry.plan.backToChart') }}
            </a>
          }
        </div>
      </ion-content>
    </ng-container>
  `,
})
export class PlanPage {
  readonly id = input.required<string>();

  private readonly service = inject(DentistryService);
  private readonly session = inject(SessionStore);

  protected readonly tones = PLAN_STATUS_TONE;
  protected readonly money = formatMoney;
  protected readonly lineOf = lineTotal;

  protected readonly plans = signal<PlanSummaryResponse[]>([]);
  protected readonly procedures = signal<ProcedureResponse[]>([]);
  protected readonly selectedId = signal<string | null>(null);
  protected readonly detail = signal<PlanResponse | null>(null);
  protected readonly rows = signal<DraftRow[]>([]);
  protected readonly failure = signal<Failure | null>(null);
  protected readonly loading = signal(true);
  protected readonly detailLoading = signal(false);
  protected readonly busy = signal(false);
  protected readonly stale = signal(false);
  protected readonly problem = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);
  protected readonly errors = signal<RowError[]>([]);
  protected readonly draft = signal({
    procedureId: '',
    tooth: '',
    quantity: '1',
    unitPrice: '',
    stage: '1',
  });
  private saved = '[]';
  private nextKey = 1;

  protected readonly canWrite = computed(() => this.session.permissions().has(WRITE_PERMISSION));
  protected readonly selected = computed(
    () => this.plans().find((p) => p.id === this.selectedId()) ?? null,
  );
  protected readonly editable = computed(() => {
    const plan = this.selected();
    return this.canWrite() && !!plan && canEditDraft(plan, this.session.context()?.user.id);
  });
  protected readonly canNewVersion = computed(() =>
    canCreateVersion(this.plans(), this.canWrite()),
  );
  protected readonly groups = computed(() => groupByStage(this.rows()));
  protected readonly total = computed(() => rowsTotal(this.rows()));
  protected readonly dirty = computed(() => this.fingerprint(this.rows()) !== this.saved);

  constructor() {
    effect(() => {
      const id = this.id();
      this.session.activeUnit(); // changing unit reloads: scope may differ
      untracked(() => void this.load(id));
    });
  }

  reload(): void {
    void this.load(this.id());
  }

  protected has(error: RowError): boolean {
    return this.errors().includes(error);
  }

  protected patch(field: 'tooth' | 'quantity' | 'unitPrice' | 'stage', value: string): void {
    this.draft.update((d) => ({ ...d, [field]: value }));
  }

  protected pick(procedureId: string): void {
    const price = this.procedures().find((p) => p.id === procedureId)?.defaultPrice;
    this.draft.update((d) => ({
      ...d,
      procedureId,
      unitPrice: price === undefined ? d.unitPrice : String(price).replace('.', ','),
    }));
  }

  protected add(): void {
    const fields = this.draft();
    const errors = validateRow(fields);
    this.errors.set(errors);
    if (errors.length) return;
    const procedure = this.procedures().find((p) => p.id === fields.procedureId)!;
    this.rows.update((list) => [
      ...list,
      {
        key: this.nextKey++,
        procedureId: procedure.id,
        name: procedure.name,
        tooth: fields.tooth.trim() ? Number(fields.tooth) : null,
        faces: [],
        quantity: Number(fields.quantity),
        unitPrice: Number(fields.unitPrice.replace(',', '.')),
        stage: Number(fields.stage),
        done: false,
      },
    ]);
    this.draft.update((d) => ({ ...d, procedureId: '', tooth: '', unitPrice: '' }));
  }

  protected remove(key: number): void {
    this.rows.update((list) => list.filter((r) => r.key !== key));
  }

  protected async select(planId: string): Promise<void> {
    this.selectedId.set(planId);
    this.clearMessages();
    await this.open(planId);
  }

  protected async create(basedOn: string | null): Promise<void> {
    const created = await this.run(() => this.service.createPlan(this.id(), basedOn));
    if (!created) return;
    this.notice.set('dentistry.plan.created');
    await this.load(this.id(), created.plan.id);
  }

  protected async save(): Promise<void> {
    const plan = this.selected();
    const detail = this.detail();
    if (!plan || !detail) return;
    const done = await this.run(() =>
      this.service.replaceItems(
        this.id(),
        plan.id,
        Number(detail.plan.revision),
        toItemsRequest(this.rows()),
      ),
    );
    if (!done) return;
    this.notice.set('dentistry.plan.saved');
    await this.load(this.id(), plan.id);
  }

  protected async activate(): Promise<void> {
    const plan = this.selected();
    if (!plan) return;
    if (!(await this.run(() => this.service.activate(this.id(), plan.id)))) return;
    this.notice.set('dentistry.plan.activated');
    await this.load(this.id(), plan.id);
  }

  /** Runs a write: conflicts show the reload banner, a 403 shows no access, anything else a message. */
  private async run(
    call: () => ReturnType<DentistryService['plan']>,
  ): Promise<PlanResponse | null> {
    if (this.busy()) return null;
    this.busy.set(true);
    this.clearMessages();
    try {
      const result = await call();
      if (result.ok) return result.data;
      if (result.status === 403) this.failure.set('no-access');
      else if (isStale(result.status)) this.stale.set(true);
      else
        this.problem.set(
          result.status === 400 ? 'dentistry.plan.invalid' : 'dentistry.plan.writeFailed',
        );
      return null;
    } finally {
      this.busy.set(false);
    }
  }

  private clearMessages(): void {
    this.stale.set(false);
    this.problem.set(null);
    this.notice.set(null);
  }

  private async load(id: string, keep?: string): Promise<void> {
    const notice = this.notice();
    this.loading.set(true);
    this.stale.set(false);
    this.problem.set(null);
    const [plans, procedures] = await Promise.all([
      this.service.plans(id),
      this.procedures().length ? null : this.service.procedures(),
    ]);
    if (id !== this.id()) return;
    if (!plans.ok) {
      this.failure.set(
        plans.status === 403 ? 'no-access' : plans.status === 404 ? 'not-found' : 'error',
      );
      this.loading.set(false);
      return;
    }
    if (procedures?.ok) this.procedures.set(procedures.data.filter((p) => p.active));
    this.failure.set(null);
    this.plans.set(plans.data);
    this.notice.set(notice);
    const target =
      plans.data.find((p) => p.id === (keep ?? this.selectedId())) ??
      defaultPlan(plans.data, this.session.context()?.user.id);
    this.selectedId.set(target?.id ?? null);
    this.loading.set(false);
    if (target) await this.open(target.id);
    else this.setDetail(null);
  }

  private async open(planId: string): Promise<void> {
    this.detailLoading.set(true);
    const result = await this.service.plan(this.id(), planId);
    if (this.selectedId() !== planId) return;
    if (result.ok) this.setDetail(result.data);
    else {
      this.setDetail(null);
      this.problem.set(result.status === 403 ? null : 'dentistry.plan.loadFailed');
      if (result.status === 403) this.failure.set('no-access');
    }
    this.detailLoading.set(false);
  }

  private setDetail(detail: PlanResponse | null): void {
    this.detail.set(detail);
    const rows = (detail?.items ?? []).map((i) => rowOfItem(i, this.nextKey++));
    this.rows.set(rows);
    this.saved = this.fingerprint(rows);
    this.errors.set([]);
  }

  private fingerprint(rows: DraftRow[]): string {
    return JSON.stringify(
      rows.map((r) => [r.procedureId, r.tooth, r.faces, r.quantity, r.unitPrice, r.stage]),
    );
  }
}

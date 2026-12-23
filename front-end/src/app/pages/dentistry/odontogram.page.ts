import {
  ChangeDetectionStrategy,
  Component,
  HostListener,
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
import { IonModal } from '@ionic/angular/ion-modal';
import { ToastController } from '@ionic/angular/toast-controller';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import type {
  EntryItemRequest,
  LegendResponse,
  OdontogramResponse,
  ProcedureResponse,
} from '../../api/generated/types.gen';
import { ConfirmDialogService } from '../../ui/confirm-dialog/confirm-dialog.service';
import { SessionStore } from '../../core/session/session.store';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppDateTimePicker } from '../../ui/date-time-picker/date-time-picker.component';
import { todayIso } from '../../ui/date-time-picker/date-utils';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { AppStatusBadge } from '../../ui/status-badge/status-badge.component';
import { FALLBACK_TIME_ZONE } from '../agenda/scheduling-rules';
import { SchedulingService } from '../agenda/scheduling.service';
import { MedicalRecordsNoAccess } from '../medical-records/medical-records-no-access.component';
import { MedicalRecordsService } from '../medical-records/medical-records.service';
import {
  CONDITION_TONE,
  archesOf,
  WRITE_PERMISSION,
  dentitionOfTooth,
  instantOf,
  historyOf,
  markOfEntry,
  markOfPending,
  markOfPlanned,
  type Choice,
  type Dentition,
  type Labeler,
  type MarkView,
  type PendingMark,
  splitRestorable,
  toRequestItem,
} from './dentistry-rules';
import { DentistryService } from './dentistry.service';
import { OdontogramDraftService } from './odontogram-draft.service';
import { EvolutionSheet } from './evolution-sheet.component';
import { OdontogramChart } from './odontogram-chart.component';
import { OdontogramList } from './odontogram-list.component';
import type { HasPendingMarks } from './pending-changes.guard';
import { ToothSheet } from './tooth-sheet.component';
import { VoidEntryDialog, type VoidError } from './void-entry-dialog.component';

type Failure = 'no-access' | 'not-found' | 'error';
type ViewMode = 'chart' | 'list';

/** Odontogram of a patient: drawing or list, tooth sheet, pending marks saved with an evolution. */
@Component({
  selector: 'app-odontogram-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    TranslocoDirective,
    RouterLink,
    IonButton,
    IonContent,
    IonModal,
    AppAlertBanner,
    AppDateTimePicker,
    AppErrorState,
    AppInnerHeader,
    AppSkeletonList,
    AppStatusBadge,
    EvolutionSheet,
    MedicalRecordsNoAccess,
    OdontogramChart,
    OdontogramList,
    ToothSheet,
    VoidEntryDialog,
  ],
  providers: [OdontogramDraftService],
  styleUrl: './odontogram.page.scss',
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <div class="page">
          @if (failure() === 'no-access') {
            <app-medical-records-no-access />
          } @else {
            <app-inner-header
              [title]="t('dentistry.title')"
              [backLink]="'/app/pacientes/' + id()"
            />
            @if (notice(); as key) {
              <app-alert-banner tone="success" [title]="t(key)" />
            }
            @if (draft.offered(); as offered) {
              <app-alert-banner
                tone="info"
                [title]="
                  t(
                    offered.items.length === 1
                      ? 'dentistry.draft.bannerOne'
                      : 'dentistry.draft.bannerMany',
                    { count: offered.items.length, when: formatWhen(offered.updatedAt) }
                  )
                "
              >
                <div class="draft-actions">
                  <ion-button size="small" (click)="restore()">{{
                    t('dentistry.draft.restore')
                  }}</ion-button>
                  <ion-button size="small" fill="outline" (click)="discardOffered()">{{
                    t('dentistry.draft.discard')
                  }}</ion-button>
                </div>
              </app-alert-banner>
            }
            @if (draft.conflict()) {
              <app-alert-banner
                tone="warning"
                [title]="t('dentistry.draft.conflict')"
                [dismissible]="true"
                [dismissLabel]="t('dentistry.draft.close')"
                (dismissed)="draft.clearConflict()"
              />
            }
            @if (restoredNote(); as note) {
              <app-alert-banner
                tone="info"
                [title]="t(note.key, { count: note.count })"
                [dismissible]="true"
                [dismissLabel]="t('dentistry.draft.close')"
                (dismissed)="restoredNote.set(null)"
              />
            }
            @if (failure() === 'not-found') {
              <app-alert-banner tone="warning" [title]="t('dentistry.notFound')" />
            } @else if (failure() === 'error') {
              <app-error-state [title]="t('dentistry.loadFailed')" (retry)="reload()" />
            } @else {
              <div class="toolbar">
                <div
                  class="segmented"
                  role="group"
                  [attr.aria-label]="t('dentistry.dentition.label')"
                >
                  @for (d of dentitions; track d) {
                    <button
                      type="button"
                      [attr.aria-pressed]="dentition() === d"
                      (click)="dentition.set(d)"
                    >
                      {{ t('dentistry.dentition.' + d) }}
                    </button>
                  }
                </div>
                <div class="segmented" role="group" [attr.aria-label]="t('dentistry.view.label')">
                  @for (v of views; track v) {
                    <button type="button" [attr.aria-pressed]="view() === v" (click)="view.set(v)">
                      {{ t('dentistry.view.' + v) }}
                    </button>
                  }
                </div>
                <ion-button
                  size="small"
                  fill="outline"
                  [routerLink]="['/app/pacientes', id(), 'odonto', 'plano']"
                >
                  {{ t('dentistry.plan.open') }}
                </ion-button>
                <div class="at">
                  <span id="at-label">{{ t('dentistry.at.label') }}</span>
                  <app-date-time-picker
                    [labels]="pickerLabels()"
                    [(date)]="atDate"
                    [(time)]="atTime"
                    [max]="today"
                    [placeholder]="t('dentistry.at.now')"
                    [ariaLabel]="t('dentistry.at.label')"
                    [doneLabel]="t('dentistry.at.picker.done')"
                  />
                  @if (atDate()) {
                    <ion-button size="small" fill="outline" (click)="backToNow()">
                      {{ t('dentistry.at.back') }}
                    </ion-button>
                  }
                </div>
              </div>

              @if (readOnly()) {
                <app-alert-banner tone="info" [title]="t('dentistry.at.readOnly')" />
              }

              @if (loading()) {
                <app-skeleton-list [rows]="4" />
              } @else {
                @if (view() === 'chart') {
                  <app-odontogram-chart
                    [dentition]="dentition()"
                    [marks]="marks()"
                    [selected]="selected()"
                    (pick)="open($event)"
                  />
                } @else {
                  <app-odontogram-list
                    [marks]="marks()"
                    [teeth]="teeth()"
                    [zone]="zone()"
                    (pick)="open($event)"
                  />
                }
                @if (pending().length && !readOnly()) {
                  <div
                    class="pending"
                    role="region"
                    [attr.aria-label]="t('dentistry.pending.title')"
                  >
                    <span>{{
                      t(
                        pending().length === 1
                          ? 'dentistry.pending.countOne'
                          : 'dentistry.pending.countMany',
                        { count: pending().length }
                      )
                    }}</span>
                    @if (draft.unsynced()) {
                      <app-status-badge tone="warning" [label]="t('dentistry.draft.unsynced')" />
                    }
                    <ion-button size="small" fill="outline" (click)="discard()">
                      {{ t('dentistry.pending.discard') }}
                    </ion-button>
                    <ion-button size="small" (click)="saving.set(true)">{{
                      t('dentistry.pending.save')
                    }}</ion-button>
                  </div>
                }
                <section class="legend" [attr.aria-label]="t('dentistry.legend.title')">
                  <h2>{{ t('dentistry.legend.title') }}</h2>
                  @if (legend()?.isProvisional) {
                    <p class="muted">{{ t('dentistry.legend.provisional') }}</p>
                  }
                  <ul>
                    @for (c of conditionChoices(); track c.id) {
                      <li>
                        <app-status-badge
                          [tone]="tones[c.code] ?? 'neutral'"
                          [label]="c.abbr + ' · ' + c.name"
                        />
                      </li>
                    }
                    <li>
                      <app-status-badge tone="success" [label]="t('dentistry.legend.procedure')" />
                    </li>
                  </ul>
                  <p class="muted">{{ t('dentistry.legend.states') }}</p>
                </section>
              }
            }
          }
        </div>
      </ion-content>

      <ion-modal
        [isOpen]="selected() !== null"
        [breakpoints]="[0, 0.7, 1]"
        [initialBreakpoint]="0.7"
        [expandToScroll]="false"
        (didDismiss)="selected.set(null)"
      >
        <ng-template>
          <ion-content>
            @if (selected(); as tooth) {
              <app-tooth-sheet
                [tooth]="tooth"
                [marks]="toothMarks()"
                [history]="history()"
                [historyFailed]="historyFailed()"
                [choices]="choices()"
                [faceList]="legend()?.faces ?? ['M', 'D', 'O', 'V', 'L']"
                [readOnly]="readOnly()"
                [zone]="zone()"
                (added)="add($event)"
                (remove)="removePending($event)"
                [userId]="userId()"
                [voidAlert]="voidAlert()"
                (voidRequested)="askVoid($event)"
              />
            }
          </ion-content>
        </ng-template>
      </ion-modal>

      <ion-modal class="confirm-modal" [isOpen]="voiding() !== null" (didDismiss)="closeVoid()">
        <ng-template>
          @if (voiding(); as mark) {
            <app-void-entry-dialog
              [mark]="mark"
              [zone]="zone()"
              [busy]="voidBusy()"
              [error]="voidError()"
              (confirmed)="confirmVoid(mark, $event)"
              (cancelled)="closeVoid()"
            />
          }
        </ng-template>
      </ion-modal>

      <ion-modal [isOpen]="saving()" (didDismiss)="saving.set(false)">
        <ng-template>
          <ion-content>
            <app-evolution-sheet
              [count]="pending().length"
              [busy]="busy()"
              [failed]="saveFailed()"
              (submitted)="save($event)"
              (dismissed)="saving.set(false)"
            />
          </ion-content>
        </ng-template>
      </ion-modal>
    </ng-container>
  `,
})
export class OdontogramPage implements HasPendingMarks {
  readonly id = input.required<string>();

  private readonly service = inject(DentistryService);
  private readonly records = inject(MedicalRecordsService);
  private readonly scheduling = inject(SchedulingService);
  private readonly session = inject(SessionStore);
  private readonly transloco = inject(TranslocoService);
  private readonly toasts = inject(ToastController);
  private readonly confirmDialog = inject(ConfirmDialogService);
  protected readonly draft = inject(OdontogramDraftService);
  protected readonly restoredNote = signal<{ key: string; count: number } | null>(null);
  private localId = 1_000_000;

  protected readonly dentitions: Dentition[] = ['permanent', 'deciduous'];
  protected readonly views: ViewMode[] = ['chart', 'list'];
  protected readonly tones = CONDITION_TONE;
  protected readonly today = todayIso();

  protected readonly dentition = signal<Dentition>('permanent');
  protected readonly view = signal<ViewMode>('chart');
  protected readonly atDate = signal<string | null>(null);
  protected readonly atTime = signal<string | null>(null);
  protected readonly zone = signal(FALLBACK_TIME_ZONE);
  protected readonly legend = signal<LegendResponse | null>(null);
  protected readonly procedures = signal<ProcedureResponse[]>([]);
  protected readonly data = signal<OdontogramResponse | null>(null);
  protected readonly failure = signal<Failure | null>(null);
  protected readonly loading = signal(true);
  protected readonly pending = signal<PendingMark[]>([]);
  protected readonly selected = signal<number | null>(null);
  protected readonly history = signal<MarkView[] | null>(null);
  protected readonly historyFailed = signal(false);
  protected readonly userId = computed(() => this.session.userId());
  protected readonly voiding = signal<MarkView | null>(null);
  protected readonly voidBusy = signal(false);
  protected readonly voidError = signal<VoidError>(null);
  protected readonly voidAlert = signal<string | null>(null);
  protected readonly saving = signal(false);
  protected readonly busy = signal(false);
  protected readonly saveFailed = signal(false);
  protected readonly notice = signal<string | null>(null);
  /** Evolution created by a save whose batch failed: a retry reuses it instead of creating another. */
  private evolutionId: string | null = null;

  protected readonly readOnly = computed(
    () => !!this.atDate() || !this.session.permissions().has(WRITE_PERMISSION),
  );

  private readonly labeler: Labeler = {
    name: (kind, code, procedureId) =>
      kind === 'procedure'
        ? (this.procedures().find((p) => p.id === procedureId)?.name ?? code)
        : this.transloco.translate(`dentistry.conditions.${code}.name`),
    abbr: (kind, code) =>
      this.transloco.translate(
        kind === 'procedure' ? 'dentistry.procedureAbbr' : `dentistry.conditions.${code}.abbr`,
      ),
  };

  protected readonly conditionChoices = computed<Choice[]>(() => {
    const legend = this.legend();
    return (legend?.conditions ?? []).map((code) => ({
      id: `c:${code}`,
      kind: 'condition' as const,
      code,
      procedureId: null,
      name: this.labeler.name('condition', code, null),
      abbr: this.labeler.abbr('condition', code),
      whole: legend!.wholeToothOnly.includes(code),
    }));
  });
  protected readonly choices = computed<Choice[]>(() => [
    ...this.conditionChoices(),
    ...this.procedures()
      .filter((p) => p.active)
      .map((p) => ({
        id: `p:${p.id}`,
        kind: 'procedure' as const,
        code: p.code,
        procedureId: p.id,
        name: p.name,
        abbr: this.labeler.abbr('procedure', p.code),
        whole: false,
      })),
  ]);

  protected readonly marks = computed<MarkView[]>(() => {
    const data = this.data();
    if (!data) return [];
    const pending = this.readOnly() ? [] : this.pending();
    const dentition = this.dentition();
    return [
      ...data.teeth.flatMap((t) => t.marks.map((m) => markOfEntry(m, this.labeler))),
      ...data.planned.map((p) => markOfPlanned(p, this.labeler)),
      ...pending.filter((p) => dentitionOfTooth(p.tooth) === dentition).map(markOfPending),
    ];
  });
  protected readonly teeth = computed(() => {
    const { upper, lower } = archesOf(this.dentition());
    return [...upper, ...lower].flat().sort((a, b) => a - b);
  });
  protected readonly toothMarks = computed(() =>
    this.marks().filter((m) => m.tooth === this.selected()),
  );

  protected readonly pickerLabels = computed(() => {
    const t = (key: string) => this.transloco.translate(`dentistry.at.picker.${key}`);
    return {
      calendar: t('calendar'),
      slots: t('slots'),
      prevMonth: t('prevMonth'),
      nextMonth: t('nextMonth'),
      busy: t('busy'),
      blocked: t('blocked'),
      today: t('today'),
    };
  });

  constructor() {
    effect(() => {
      const id = this.id();
      const canWrite = this.session.permissions().has(WRITE_PERMISSION);
      if (canWrite) untracked(() => void this.draft.open(id));
    });
    effect(() => {
      const items = this.pending().map(toRequestItem);
      untracked(() => this.draft.schedule(items));
    });
    effect(() => {
      const remote = this.draft.remote();
      if (!remote) return;
      untracked(() => {
        this.pending.set(remote.map((i) => this.pendingOfItem(i)));
        this.draft.clearRemote();
      });
    });
    effect(() => {
      const id = this.id();
      const dentition = this.dentition();
      const date = this.atDate();
      const time = this.atTime();
      this.session.activeUnit(); // changing unit reloads: scope may differ
      untracked(
        () => void this.load(id, dentition, date ? instantOf(date, time, this.zone()) : undefined),
      );
    });
    effect(() => {
      const unitId = this.session.activeUnit()?.id;
      if (unitId)
        untracked(() => void this.scheduling.timeZoneOf(unitId).then((z) => this.zone.set(z)));
    });
  }

  hasPendingMarks(): boolean {
    return this.pending().length > 0 && this.draft.unsynced();
  }

  @HostListener('window:beforeunload', ['$event'])
  protected warnOnUnload(event: BeforeUnloadEvent): void {
    if (this.hasPendingMarks()) event.preventDefault();
  }

  reload(): void {
    void this.load(this.id(), this.dentition(), this.atInstant());
  }

  protected backToNow(): void {
    this.atDate.set(null);
    this.atTime.set(null);
  }

  protected async open(tooth: number): Promise<void> {
    this.selected.set(tooth);
    this.voidAlert.set(null);
    this.history.set(null);
    this.historyFailed.set(false);
    const result = await this.service.history(this.id(), tooth);
    if (this.selected() !== tooth) return;
    if (result.ok) this.history.set(historyOf(result.data.entries, this.labeler));
    else this.historyFailed.set(true);
  }

  protected askVoid(mark: MarkView): void {
    this.voidAlert.set(null);
    this.voidError.set(null);
    this.voiding.set(mark);
  }

  protected closeVoid(): void {
    if (this.voidBusy()) return;
    this.voiding.set(null);
    this.voidError.set(null);
  }

  /** 400 keeps the dialog with a field error; network keeps it to retry; 403/404/409 close and reload. */
  protected async confirmVoid(mark: MarkView, reason: string): Promise<void> {
    if (this.voidBusy()) return;
    this.voidBusy.set(true);
    this.voidError.set(null);
    let result;
    try {
      result = await this.service.voidEntry(this.id(), mark.key, reason);
    } finally {
      this.voidBusy.set(false);
    }
    if (!result.ok && result.status === 400) return this.voidError.set('reason');
    if (!result.ok && ![403, 404, 409].includes(result.status))
      return this.voidError.set('network');
    this.voiding.set(null);
    if (result.ok) {
      await this.toast('dentistry.void.done');
      this.reload();
    } else {
      this.voidAlert.set(
        result.status === 403 ? 'dentistry.void.forbidden' : 'dentistry.void.gone',
      );
    }
    const alert = this.voidAlert();
    await this.open(mark.tooth);
    this.voidAlert.set(alert);
  }

  private async toast(key: string): Promise<void> {
    const toast = await this.toasts.create({
      message: this.transloco.translate(key),
      duration: 2500,
      position: 'bottom',
    });
    await toast.present();
  }

  protected add(mark: PendingMark): void {
    this.pending.update((list) => [...list, mark]);
  }

  protected removePending(id: number): void {
    this.pending.update((list) => list.filter((p) => p.id !== id));
  }

  /** Asks first, then clears the marks and the server draft. */
  protected async discard(): Promise<void> {
    if (!(await this.confirmDiscard())) return;
    this.pending.set([]);
    this.evolutionId = null;
    await this.draft.discard();
  }

  protected async discardOffered(): Promise<void> {
    if (await this.confirmDiscard()) await this.draft.discard();
  }

  /** Brings the offered draft back as pending marks, dropping those already recorded. */
  protected async restore(): Promise<void> {
    const offered = this.draft.offered();
    if (!offered) return;
    const active = await this.activeMarks(offered.items.map((i) => Number(i.tooth)));
    const { restore, alreadyRecorded } = splitRestorable(offered.items, active);
    this.pending.set(restore.map((i) => this.pendingOfItem(i)));
    this.draft.accept();
    this.restoredNote.set(
      alreadyRecorded.length
        ? {
            key:
              alreadyRecorded.length === 1
                ? 'dentistry.draft.alreadyOne'
                : 'dentistry.draft.alreadyMany',
            count: alreadyRecorded.length,
          }
        : null,
    );
  }

  protected formatWhen(iso: string): string {
    return new Intl.DateTimeFormat('pt-BR', {
      dateStyle: 'short',
      timeStyle: 'short',
      timeZone: this.zone(),
    }).format(new Date(iso));
  }

  private confirmDiscard(): Promise<boolean> {
    return this.confirmDialog.confirm({
      title: this.transloco.translate('dentistry.draft.discardTitle'),
      consequence: this.transloco.translate('dentistry.draft.discardMessage'),
      confirmLabel: this.transloco.translate('dentistry.draft.discardConfirm'),
      cancelLabel: this.transloco.translate('dentistry.draft.discardCancel'),
    });
  }

  /** Active saved marks (now, not "ver em") of the dentitions the items belong to. */
  private async activeMarks(teeth: number[]) {
    const dentitions = [...new Set(teeth.map(dentitionOfTooth))];
    const results = await Promise.all(dentitions.map((d) => this.service.odontogram(this.id(), d)));
    return results.flatMap((r) =>
      r.ok
        ? r.data.teeth.flatMap((t) =>
            t.marks
              .filter((m) => !m.voided)
              .map((m) => ({ tooth: Number(m.tooth), faces: m.faces ?? [], code: m.code ?? '' })),
          )
        : [],
    );
  }

  private pendingOfItem(i: EntryItemRequest): PendingMark {
    const kind = i.kind === 'procedure' ? 'procedure' : 'condition';
    const code = i.code ?? '';
    const procedureId = i.procedureId ?? null;
    return {
      id: ++this.localId,
      tooth: Number(i.tooth),
      faces: i.faces ?? [],
      kind,
      code,
      procedureId,
      name: this.labeler.name(kind, code, procedureId),
      abbr: this.labeler.abbr(kind, code),
    };
  }

  /** Creates the evolution (once), then sends the batch. Any failure keeps the marks pending. */
  protected async save(text: string): Promise<void> {
    if (this.busy()) return;
    this.busy.set(true);
    this.saveFailed.set(false);
    try {
      if (!this.evolutionId) {
        const created = await this.records.createEvolution(this.id(), {
          text,
          appointmentId: null,
          specialtyPayload: null,
        });
        if (!created.ok) return this.failSave(created.status);
        this.evolutionId = created.data.id;
      }
      const sent = await this.service.saveEntries(this.id(), {
        evolutionId: this.evolutionId,
        items: this.pending().map(toRequestItem),
      });
      if (!sent.ok) return this.failSave(sent.status);
      this.draft.saved();
      this.pending.set([]);
      this.evolutionId = null;
      this.saving.set(false);
      this.notice.set('dentistry.save.done');
      this.reload();
    } finally {
      this.busy.set(false);
    }
  }

  private failSave(status: number): void {
    if (status === 403) {
      this.saving.set(false);
      this.failure.set('no-access');
    } else {
      this.saveFailed.set(true);
    }
  }

  private atInstant(): string | undefined {
    const date = this.atDate();
    return date ? instantOf(date, this.atTime(), this.zone()) : undefined;
  }

  private async load(id: string, dentition: Dentition, at: string | undefined): Promise<void> {
    this.loading.set(true);
    const [legend, procedures, odontogram] = await Promise.all([
      this.legend() ? null : this.service.legend(),
      this.procedures().length ? null : this.service.procedures(),
      this.service.odontogram(id, dentition, at),
    ]);
    if (id !== this.id()) return;
    if (odontogram.ok) {
      if (legend?.ok) this.legend.set(legend.data);
      if (procedures?.ok) this.procedures.set(procedures.data);
      this.data.set(odontogram.data);
      this.failure.set(null);
    } else {
      this.data.set(null);
      this.failure.set(
        odontogram.status === 403 ? 'no-access' : odontogram.status === 404 ? 'not-found' : 'error',
      );
    }
    this.loading.set(false);
  }
}

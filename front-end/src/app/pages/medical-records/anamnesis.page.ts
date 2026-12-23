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
import { Router } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import type {
  AnamnesisFieldResponse,
  AnamnesisTemplateResponse,
  AnamnesisVersionResponse,
} from '../../api/generated/types.gen';
import { SessionStore } from '../../core/session/session.store';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppFieldError } from '../../ui/field-error/field-error.component';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { AppStatusBadge } from '../../ui/status-badge/status-badge.component';
import { AnamnesisSummary } from './anamnesis-summary.component';
import { MedicalRecordsNoAccess } from './medical-records-no-access.component';
import {
  cleanAnswers,
  fieldErrors,
  READ_PERMISSION,
  type AnswerMap,
  type LoadFailure,
} from './medical-records-rules';
import { MedicalRecordsService } from './medical-records.service';
import { UnitClock } from './unit-clock';

/** Anamnesis form generated from the template. Saving always creates a new version. */
@Component({
  selector: 'app-anamnesis',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    TranslocoDirective,
    IonButton,
    AnamnesisSummary,
    AppAlertBanner,
    AppErrorState,
    AppFieldError,
    AppInnerHeader,
    AppSkeletonList,
    AppStatusBadge,
    MedicalRecordsNoAccess,
  ],
  styleUrls: ['../agenda/agenda-form.styles.scss', './record.styles.scss'],
  template: `
    <ng-container *transloco="let t">
      @if (!canRead() || failure() === 'no-access') {
        <app-medical-records-no-access />
      } @else {
        <app-inner-header
          [title]="t('medicalRecords.anamnesis.title')"
          [backLink]="'/app/pacientes/' + id() + '/prontuario'"
        />
        @if (loading()) {
          <app-skeleton-list [rows]="5" />
        } @else if (failure() || !template()) {
          <app-error-state [title]="t('medicalRecords.anamnesis.loadFailed')" (retry)="reload()" />
        } @else {
          @let tpl = template()!;
          @if (tpl.isProvisional) {
            <app-alert-banner
              tone="info"
              [title]="t('medicalRecords.anamnesis.provisional')"
              [body]="t('medicalRecords.anamnesis.provisionalHint')"
            />
          }
          @if (message(); as key) {
            <app-alert-banner
              [tone]="key === 'conflict' ? 'warning' : 'critical'"
              [title]="t('medicalRecords.anamnesis.' + key)"
            />
          }
          <form class="form" novalidate (submit)="$event.preventDefault(); save()">
            @for (f of tpl.fields; track f.key) {
              @switch (f.type) {
                @case ('MultiChoice') {
                  <fieldset class="field">
                    <legend>{{ label(f) }} {{ flags(f) }}</legend>
                    @for (o of f.options; track o) {
                      <label class="check">
                        <input
                          type="checkbox"
                          [checked]="chosen(f.key, o)"
                          (change)="toggle(f.key, o)"
                        />
                        {{ t('medicalRecords.anamnesis.options.' + o) }}
                      </label>
                    }
                    @if (errors()[f.key]) {
                      <app-field-error [message]="t('medicalRecords.anamnesis.fieldInvalid')" />
                    }
                  </fieldset>
                }
                @default {
                  <div class="field">
                    <label [attr.for]="'f-' + f.key">{{ label(f) }} {{ flags(f) }}</label>
                    @switch (f.type) {
                      @case ('Text') {
                        <textarea
                          [id]="'f-' + f.key"
                          rows="2"
                          [value]="text(f.key)"
                          [attr.aria-invalid]="errors()[f.key] ? 'true' : null"
                          (input)="set(f.key, $any($event.target).value)"
                        ></textarea>
                      }
                      @case ('Boolean') {
                        <select
                          [id]="'f-' + f.key"
                          [value]="bool(f.key)"
                          (change)="setBool(f.key, $any($event.target).value)"
                        >
                          <option value="">{{ t('medicalRecords.anamnesis.notInformed') }}</option>
                          <option value="true">{{ t('medicalRecords.anamnesis.yes') }}</option>
                          <option value="false">{{ t('medicalRecords.anamnesis.no') }}</option>
                        </select>
                      }
                      @default {
                        <select
                          [id]="'f-' + f.key"
                          [value]="text(f.key)"
                          (change)="set(f.key, $any($event.target).value)"
                        >
                          <option value="">{{ t('medicalRecords.anamnesis.notInformed') }}</option>
                          @for (o of f.options; track o) {
                            <option [value]="o">
                              {{ t('medicalRecords.anamnesis.options.' + o) }}
                            </option>
                          }
                        </select>
                      }
                    }
                    @if (errors()[f.key]) {
                      <app-field-error
                        [message]="
                          t(
                            'medicalRecords.anamnesis.' +
                              (f.required ? 'fieldRequired' : 'fieldInvalid')
                          )
                        "
                      />
                    }
                  </div>
                }
              }
              @if (f.isAlert) {
                <app-status-badge
                  tone="warning"
                  [label]="t('medicalRecords.anamnesis.alertField')"
                />
              }
            }
            <label class="field">
              <span>{{ t('medicalRecords.anamnesis.alertNote') }}</span>
              <textarea
                rows="2"
                maxlength="300"
                [value]="alertNote()"
                (input)="alertNote.set($any($event.target).value)"
              ></textarea>
              <span class="meta">{{ t('medicalRecords.anamnesis.alertNoteHint') }}</span>
            </label>
            <p class="meta">{{ t('medicalRecords.anamnesis.saveHint') }}</p>
            <div class="actions">
              <ion-button type="submit" [disabled]="busy()">
                {{
                  t(busy() ? 'medicalRecords.anamnesis.saving' : 'medicalRecords.anamnesis.save')
                }}
              </ion-button>
            </div>
          </form>

          <section class="block" [attr.aria-label]="t('medicalRecords.anamnesis.history')">
            <h2>{{ t('medicalRecords.anamnesis.history') }}</h2>
            @for (v of previous(); track v.id) {
              <details>
                <summary>
                  {{
                    t('medicalRecords.anamnesis.historyItem', {
                      version: v.version,
                      date: clock.at(v.createdAt, v.unitId),
                    })
                  }}
                </summary>
                <app-anamnesis-summary [answers]="v.answers" />
                @if (v.alertNote) {
                  <p class="meta">{{ v.alertNote }}</p>
                }
              </details>
            } @empty {
              <p class="meta">{{ t('medicalRecords.anamnesis.historyEmpty') }}</p>
            }
          </section>
        }
      }
    </ng-container>
  `,
})
export class AnamnesisPage {
  readonly id = input.required<string>();

  private readonly service = inject(MedicalRecordsService);
  private readonly session = inject(SessionStore);
  private readonly router = inject(Router);
  private readonly transloco = inject(TranslocoService);
  protected readonly clock = new UnitClock();

  protected readonly template = signal<AnamnesisTemplateResponse | null>(null);
  protected readonly versions = signal<AnamnesisVersionResponse[]>([]);
  protected readonly answers = signal<AnswerMap>({});
  protected readonly alertNote = signal('');
  protected readonly errors = signal<Record<string, string>>({});
  protected readonly failure = signal<LoadFailure | null>(null);
  protected readonly message = signal<'conflict' | 'saveFailed' | null>(null);
  protected readonly loading = signal(true);
  protected readonly busy = signal(false);

  protected readonly canRead = computed(() => this.session.permissions().has(READ_PERMISSION));
  /** Versions come newest first; the current one is the form's starting point. */
  protected readonly previous = computed(() => this.versions().slice(1));

  constructor() {
    effect(() => {
      const id = this.id();
      this.session.activeUnit();
      if (this.canRead()) untracked(() => void this.load(id));
    });
  }

  reload(): void {
    void this.load(this.id());
  }

  protected label(f: AnamnesisFieldResponse): string {
    return this.transloco.translate(`medicalRecords.anamnesis.fields.${f.key}`);
  }

  protected flags(f: AnamnesisFieldResponse): string {
    return f.required ? `(${this.transloco.translate('medicalRecords.anamnesis.required')})` : '';
  }

  protected text(key: string): string {
    const value = this.answers()[key];
    return typeof value === 'string' ? value : '';
  }

  protected bool(key: string): string {
    const value = this.answers()[key];
    return typeof value === 'boolean' ? String(value) : '';
  }

  protected chosen(key: string, option: string): boolean {
    const value = this.answers()[key];
    return Array.isArray(value) && value.includes(option);
  }

  protected set(key: string, value: unknown): void {
    this.answers.update((a) => ({ ...a, [key]: value }));
    this.errors.update((e) => Object.fromEntries(Object.entries(e).filter(([k]) => k !== key)));
  }

  protected setBool(key: string, value: string): void {
    this.set(key, value === '' ? null : value === 'true');
  }

  protected toggle(key: string, option: string): void {
    const current = this.answers()[key];
    const list = Array.isArray(current) ? (current as string[]) : [];
    this.set(key, list.includes(option) ? list.filter((o) => o !== option) : [...list, option]);
  }

  protected async save(): Promise<void> {
    const answers = cleanAnswers(this.answers());
    const missing = (this.template()?.fields ?? []).filter(
      (f) => f.required && !(f.key in answers),
    );
    this.errors.set(Object.fromEntries(missing.map((f) => [f.key, 'required'])));
    this.message.set(null);
    if (missing.length || this.busy()) return;
    this.busy.set(true);
    const result = await this.service.saveAnamnesis(this.id(), {
      answers,
      alertNote: this.alertNote().trim() || null,
    });
    this.busy.set(false);
    if (result.ok) {
      await this.router.navigate(['/app/pacientes', this.id(), 'prontuario']);
    } else if (result.status === 403) {
      this.failure.set('no-access');
    } else if (result.status === 409) {
      await this.load(this.id());
      this.message.set('conflict');
    } else if (result.status === 400 && Object.keys(result.errors).length) {
      this.errors.set(fieldErrors(result.errors));
    } else {
      this.message.set('saveFailed');
    }
  }

  private async load(id: string): Promise<void> {
    this.loading.set(true);
    const [template, versions] = await Promise.all([
      this.service.template(),
      this.service.anamnesisVersions(id),
    ]);
    if (id !== this.id()) return;
    const denied = [template, versions].find((r) => !r.ok && r.status === 403);
    this.failure.set(denied ? 'no-access' : template.ok && versions.ok ? null : 'error');
    if (template.ok && versions.ok) {
      this.template.set(template.data);
      this.versions.set(versions.data);
      const current = versions.data[0];
      this.answers.set((current?.answers as AnswerMap | undefined) ?? {});
      this.alertNote.set(current?.alertNote ?? '');
      this.errors.set({});
      await this.clock.load(versions.data.map((v) => v.unitId));
    }
    this.loading.set(false);
  }
}

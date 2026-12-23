import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslocoDirective } from '@jsverse/transloco';
import { answerEntries } from './medical-records-rules';

/** Read-only list of the answered fields of an anamnesis version. */
@Component({
  selector: 'app-anamnesis-summary',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective],
  styles: `
    dl {
      display: grid;
      gap: var(--app-space-1);
      margin: 0;
    }
    .row {
      display: grid;
      grid-template-columns: minmax(7rem, 11rem) 1fr;
      gap: var(--app-space-2);
      padding-block: var(--app-space-1);
    }
    dt {
      color: var(--app-color-text-muted);
    }
    dd {
      margin: 0;
      overflow-wrap: anywhere;
    }
  `,
  template: `
    <dl *transloco="let t">
      @for (e of entries(); track e.key) {
        <div class="row">
          <dt>{{ t('medicalRecords.anamnesis.fields.' + e.key) }}</dt>
          <dd>
            @switch (e.view.kind) {
              @case ('text') {
                {{ e.view.text }}
              }
              @case ('boolean') {
                {{
                  t(e.view.value ? 'medicalRecords.anamnesis.yes' : 'medicalRecords.anamnesis.no')
                }}
              }
              @case ('options') {
                @for (o of e.view.options; track o; let last = $last) {
                  {{ t('medicalRecords.anamnesis.options.' + o) }}{{ last ? '' : ', ' }}
                }
              }
            }
          </dd>
        </div>
      }
    </dl>
  `,
})
export class AnamnesisSummary {
  readonly answers = input<unknown>(null);
  protected readonly entries = computed(() => answerEntries(this.answers()));
}

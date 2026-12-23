import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { TranslocoService } from '@jsverse/transloco';
import {
  archesOf,
  facePosition,
  faceCode,
  marksByTooth,
  type Dentition,
  type FacePosition,
  type MarkView,
} from './dentistry-rules';

const CELL_WIDTH = 48;
const CELL_HEIGHT = 74;
const MAX_ABBRS = 3;

/** Face polygons of the five-part tooth diagram, in a 30 x 30 box. */
const SHAPES: Record<FacePosition, string> = {
  top: '0,0 30,0 22,8 8,8',
  bottom: '0,30 30,30 22,22 8,22',
  left: '0,0 8,8 8,22 0,30',
  right: '30,0 22,8 22,22 30,30',
  center: '8,8 22,8 22,22 8,22',
};
const POSITIONS = Object.keys(SHAPES) as FacePosition[];

interface ToothCell {
  tooth: number;
  x: number;
  faces: Partial<Record<FacePosition, MarkView>>;
  abbrs: string;
  missing: boolean;
  label: string;
}

/** Odontogram drawing: one SVG per quadrant, each tooth a >= 44 px button with number, faces and text. */
@Component({
  selector: 'app-odontogram-chart',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './odontogram-chart.component.scss',
  template: `
    @for (arch of arches(); track $index) {
      <div class="arch" tabindex="-1">
        @for (quadrant of arch; track $index) {
          <svg
            class="quadrant"
            [attr.width]="quadrant.length * cellWidth"
            [attr.height]="cellHeight"
            [attr.viewBox]="'0 0 ' + quadrant.length * cellWidth + ' ' + cellHeight"
          >
            @for (cell of quadrant; track cell.tooth) {
              <g
                class="tooth"
                role="button"
                tabindex="0"
                [class.tooth--selected]="cell.tooth === selected()"
                [attr.aria-label]="cell.label"
                [attr.transform]="'translate(' + cell.x + ' 0)'"
                (click)="pick.emit(cell.tooth)"
                (keydown.enter)="pick.emit(cell.tooth)"
                (keydown.space)="$event.preventDefault(); pick.emit(cell.tooth)"
              >
                <rect
                  class="hit"
                  x="1"
                  y="1"
                  [attr.width]="cellWidth - 2"
                  [attr.height]="cellHeight - 2"
                  rx="6"
                />
                <text class="number" [attr.x]="cellWidth / 2" y="15">{{ cell.tooth }}</text>
                <g transform="translate(9 22)" [class.diagram--missing]="cell.missing">
                  @for (position of positions; track position) {
                    @let mark = cell.faces[position];
                    <polygon
                      class="face"
                      [class.face--pending]="mark?.state === 'pending'"
                      [class.face--planned]="mark?.state === 'planned'"
                      [attr.points]="shapes[position]"
                      [style.fill]="mark ? 'var(--app-status-' + mark.tone + '-bg)' : 'none'"
                      [style.stroke]="mark ? 'var(--app-status-' + mark.tone + '-fg)' : null"
                    />
                  }
                  @if (cell.missing) {
                    <path class="cross" d="M2 2 L28 28 M28 2 L2 28" />
                  }
                </g>
                <text class="abbr" [attr.x]="cellWidth / 2" y="66">{{ cell.abbrs }}</text>
              </g>
            }
          </svg>
        }
      </div>
    }
  `,
})
export class OdontogramChart {
  readonly dentition = input.required<Dentition>();
  readonly marks = input.required<MarkView[]>();
  readonly selected = input<number | null>(null);
  readonly pick = output<number>();

  private readonly transloco = inject(TranslocoService);
  protected readonly cellWidth = CELL_WIDTH;
  protected readonly cellHeight = CELL_HEIGHT;
  protected readonly positions = POSITIONS;
  protected readonly shapes = SHAPES;

  protected readonly arches = computed(() => {
    const byTooth = marksByTooth(this.marks());
    const { upper, lower } = archesOf(this.dentition());
    const build = (quadrant: number[]): ToothCell[] =>
      quadrant.map((tooth, i) => this.cellOf(tooth, i * CELL_WIDTH, byTooth.get(tooth) ?? []));
    return [upper, lower].map((arch) => arch.map(build));
  });

  private cellOf(tooth: number, x: number, marks: MarkView[]): ToothCell {
    const faces: ToothCell['faces'] = {};
    for (const mark of marks)
      for (const face of mark.faces) faces[facePosition(face, tooth)] = mark;
    const abbrs = [...new Set(marks.map((m) => m.abbr))];
    const shown = abbrs.slice(0, MAX_ABBRS).join(' ') + (abbrs.length > MAX_ABBRS ? ' +' : '');
    return {
      tooth,
      x,
      faces,
      abbrs: shown,
      missing: marks.some((m) => m.code === 'missing'),
      label: this.labelOf(tooth, marks),
    };
  }

  private labelOf(tooth: number, marks: MarkView[]): string {
    const t = (key: string, params?: Record<string, unknown>) =>
      this.transloco.translate(key, params);
    if (!marks.length) return t('dentistry.chart.toothEmpty', { tooth });
    const described = marks.map((m) => {
      const faces = m.faces.map((f) => t(`dentistry.faces.${faceCode(f, tooth)}`)).join(', ');
      const state = t(`dentistry.state.${m.state}`);
      return `${m.name}${faces ? ` (${faces})` : ''}, ${state}`;
    });
    return t('dentistry.chart.tooth', { tooth, marks: described.join('; ') });
  }
}

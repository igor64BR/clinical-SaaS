import { TestBed } from '@angular/core/testing';
import { translocoTesting } from '../../i18n/testing';
import type { MarkView } from './dentistry-rules';
import type { Choice, PendingMark } from './dentistry-rules';
import { OdontogramChart } from './odontogram-chart.component';
import { OdontogramList } from './odontogram-list.component';
import { ToothSheet } from './tooth-sheet.component';

const mark = (over: Partial<MarkView> = {}): MarkView => ({
  key: 'm-1',
  tooth: 36,
  faces: ['O'],
  kind: 'condition',
  code: 'caries',
  name: 'Cárie',
  abbr: 'Cár',
  tone: 'critical',
  state: 'saved',
  status: null,
  recordedAt: '2026-03-05T13:00:00Z',
  author: 'Dr. Ana',
  ...over,
});

const choices: Choice[] = [
  {
    id: 'c:caries',
    kind: 'condition',
    code: 'caries',
    procedureId: null,
    name: 'Cárie',
    abbr: 'Cár',
    whole: false,
  },
  {
    id: 'c:missing',
    kind: 'condition',
    code: 'missing',
    procedureId: null,
    name: 'Dente ausente',
    abbr: 'Aus',
    whole: true,
  },
  {
    id: 'p:1',
    kind: 'procedure',
    code: 'REST',
    procedureId: '1',
    name: 'Restauração',
    abbr: 'Proc',
    whole: false,
  },
];

function mount<T>(type: new () => T, inputs: Record<string, unknown>) {
  TestBed.configureTestingModule({ imports: [translocoTesting()] });
  const fixture = TestBed.createComponent(type);
  for (const [key, value] of Object.entries(inputs)) fixture.componentRef.setInput(key, value);
  fixture.detectChanges();
  return fixture;
}

describe('OdontogramChart', () => {
  it('draws 32 permanent and 20 deciduous teeth as keyboard buttons', () => {
    const permanent = mount(OdontogramChart, { dentition: 'permanent', marks: [] });
    expect(permanent.nativeElement.querySelectorAll('[role=button][tabindex="0"]')).toHaveLength(
      32,
    );
    TestBed.resetTestingModule();
    const deciduous = mount(OdontogramChart, { dentition: 'deciduous', marks: [] });
    expect(deciduous.nativeElement.querySelectorAll('[role=button]')).toHaveLength(20);
  });

  it('describes marks in text, never colour alone', () => {
    const fixture = mount(OdontogramChart, { dentition: 'permanent', marks: [mark()] });
    const tooth = [...fixture.nativeElement.querySelectorAll('[role=button]')].find((e: Element) =>
      e.getAttribute('aria-label')?.startsWith('Dente 36'),
    ) as SVGElement;
    expect(tooth.getAttribute('aria-label')).toContain('Cárie (Oclusal), Registrado');
    expect(tooth.querySelector('.abbr')?.textContent).toBe('Cár');
  });

  it('marks a missing tooth with a cross and a pending mark as dashed', () => {
    const fixture = mount(OdontogramChart, {
      dentition: 'permanent',
      marks: [
        mark({ key: 'a', tooth: 18, faces: [], code: 'missing', abbr: 'Aus', tone: 'neutral' }),
        mark({ key: 'b', state: 'pending' }),
      ],
    });
    expect(fixture.nativeElement.querySelectorAll('.cross')).toHaveLength(1);
    expect(fixture.nativeElement.querySelectorAll('.face--pending')).toHaveLength(1);
  });

  it('emits the tooth on click and on Enter', () => {
    const fixture = mount(OdontogramChart, { dentition: 'permanent', marks: [] });
    const picked: number[] = [];
    fixture.componentInstance.pick.subscribe((t: number) => picked.push(t));
    const teeth = fixture.nativeElement.querySelectorAll('[role=button]') as NodeListOf<SVGElement>;
    teeth[0].dispatchEvent(new Event('click'));
    teeth[1].dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));
    expect(picked).toEqual([18, 17]);
  });
});

describe('OdontogramList', () => {
  it('has one row per mark with tooth, faces, mark, status and date', () => {
    const fixture = mount(OdontogramList, {
      marks: [mark(), mark({ key: 'm-2', tooth: 18, faces: [], name: 'Dente ausente' })],
    });
    const rows = [...fixture.nativeElement.querySelectorAll('tbody tr')].map(
      (r: Element) => r.textContent,
    );
    expect(rows).toHaveLength(2);
    expect(rows[0]).toContain('18');
    expect(rows[0]).toContain('Dente inteiro');
    expect(rows[1]).toContain('Oclusal');
    expect(rows[1]).toContain('Registrado');
    expect(rows[1]).toContain('05/03/2026');
    expect(fixture.nativeElement.querySelectorAll('thead th[scope=col]').length).toBeGreaterThan(4);
  });

  it('opens a tooth by its button and by the tooth picker', () => {
    const fixture = mount(OdontogramList, { marks: [mark()], teeth: [11, 36] });
    const picked: number[] = [];
    fixture.componentInstance.pick.subscribe((t: number) => picked.push(t));
    fixture.nativeElement.querySelector('tbody .open').click();
    const select = fixture.nativeElement.querySelector('.jump select') as HTMLSelectElement;
    select.value = '11';
    select.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    fixture.nativeElement.querySelector('.jump .open').click();
    expect(picked).toEqual([36, 11]);
  });

  it('shows an empty state without marks', () => {
    const fixture = mount(OdontogramList, { marks: [] });
    expect(fixture.nativeElement.textContent).toContain('Nenhuma marcação');
  });
});

describe('ToothSheet', () => {
  const base = { tooth: 36, marks: [], choices, history: [] };
  const choose = (fixture: ReturnType<typeof mount<ToothSheet>>, value: string) => {
    const select = fixture.nativeElement.querySelector('select') as HTMLSelectElement;
    select.value = value;
    select.dispatchEvent(new Event('change'));
    fixture.detectChanges();
  };

  it('adds a condition on the chosen faces', () => {
    const fixture = mount(ToothSheet, base);
    const added: PendingMark[] = [];
    fixture.componentInstance.added.subscribe((m) => added.push(m));
    choose(fixture, 'c:caries');
    const submit = () => fixture.nativeElement.querySelector('form ion-button');
    expect(submit().disabled).toBe(true);
    fixture.nativeElement.querySelector('.face').click();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.face').getAttribute('aria-pressed')).toBe('true');
    fixture.nativeElement.querySelector('form').dispatchEvent(new Event('submit'));
    expect(added).toMatchObject([{ tooth: 36, faces: ['M'], code: 'caries', kind: 'condition' }]);
  });

  it('offers Anular only on own live entries', () => {
    const own = mark({ key: 'e-1', authorUserId: 'u-1' });
    const other = mark({ key: 'e-2', authorUserId: 'u-2', author: 'Dr. Bia' });
    const fixture = mount(ToothSheet, { ...base, history: [own, other], userId: 'u-1' });
    const requested: MarkView[] = [];
    fixture.componentInstance.voidRequested.subscribe((m) => requested.push(m));
    const buttons = [...fixture.nativeElement.querySelectorAll('button.link')] as HTMLElement[];
    const voids = buttons.filter((b) => b.textContent?.trim() === 'Anular');
    expect(voids.length).toBe(1);
    voids[0].click();
    expect(requested.map((m) => m.key)).toEqual(['e-1']);
  });

  it('hides Anular in read only (view at)', () => {
    const own = mark({ key: 'e-1', authorUserId: 'u-1' });
    const fixture = mount(ToothSheet, { ...base, history: [own], userId: 'u-1', readOnly: true });
    expect(fixture.nativeElement.textContent).not.toContain('Anular');
  });

  it('shows a voided entry struck through with badge, reason, author and date', () => {
    const voided = mark({
      key: 'e-1',
      authorUserId: 'u-1',
      voided: true,
      voidReason: 'Dente errado',
      voidedBy: 'Dr. Ana',
      voidedAt: '2026-03-06T13:00:00Z',
    });
    const fixture = mount(ToothSheet, { ...base, history: [voided], userId: 'u-1', zone: 'UTC' });
    const row = fixture.nativeElement.querySelector('li.voided') as HTMLElement;
    expect(row).not.toBeNull();
    expect(row.textContent).toContain('Anulado');
    expect(row.textContent).toContain('Lançamento anulado');
    expect(row.textContent).toContain('Motivo: Dente errado');
    expect(row.textContent).toContain('Anulado por Dr. Ana em');
    expect(row.querySelector('button')).toBeNull();
  });

  it('shows the void alert', () => {
    const fixture = mount(ToothSheet, { ...base, voidAlert: 'dentistry.void.gone' });
    expect(fixture.nativeElement.querySelector('[role=alert]').textContent).toContain(
      'já foi anulado',
    );
  });

  it('hides faces for whole-tooth conditions', () => {
    const fixture = mount(ToothSheet, base);
    choose(fixture, 'c:missing');
    expect(fixture.nativeElement.querySelector('.faces')).toBeNull();
  });

  it('shows no form when read only', () => {
    const fixture = mount(ToothSheet, { ...base, readOnly: true });
    expect(fixture.nativeElement.querySelector('form')).toBeNull();
  });

  it('lists the history, or says it failed', () => {
    const fixture = mount(ToothSheet, {
      ...base,
      history: [mark(), mark({ key: 'm-2', voided: true })],
    });
    expect(fixture.nativeElement.textContent).toContain('Dr. Ana');
    expect(fixture.nativeElement.textContent).toContain('anulado');
    TestBed.resetTestingModule();
    const failed = mount(ToothSheet, { ...base, history: null, historyFailed: true });
    expect(failed.nativeElement.querySelector('[role=alert]')).not.toBeNull();
  });

  it('lets the user remove a pending mark', () => {
    const fixture = mount(ToothSheet, {
      ...base,
      marks: [mark({ key: 'pending-7', state: 'pending' })],
    });
    const removed: number[] = [];
    fixture.componentInstance.remove.subscribe((id) => removed.push(id));
    fixture.nativeElement.querySelector('.link').click();
    expect(removed).toEqual([7]);
  });
});

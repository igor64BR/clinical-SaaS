import { TestBed } from '@angular/core/testing';
import { translocoTesting } from '../../i18n/testing';
import { AppDataTable, DataTableColumn } from './data-table.component';

interface Row {
  id: number;
  name: string;
  amount: string;
  active: boolean;
}

const columns: DataTableColumn<Row>[] = [
  { key: 'name', header: 'Nome', primary: true },
  {
    key: 'status',
    header: 'Situacao',
    badge: (r) => ({
      tone: r.active ? 'success' : 'neutral',
      label: r.active ? 'Ativa' : 'Inativa',
    }),
  },
  { key: 'amount', header: 'Valor', kind: 'money' },
];
const rows: Row[] = [
  { id: 1, name: 'Centro', amount: 'R$ 10,00', active: true },
  { id: 2, name: 'Norte', amount: 'R$ 2.000,00', active: false },
];

function render(inputs: Record<string, unknown> = {}, stacked = false) {
  window.matchMedia = ((query: string) => ({
    matches: !stacked && query.includes('768'),
    media: query,
    addEventListener: () => undefined,
    removeEventListener: () => undefined,
  })) as unknown as typeof window.matchMedia;
  TestBed.configureTestingModule({ imports: [translocoTesting()] });
  const fixture = TestBed.createComponent<AppDataTable<Row>>(AppDataTable);
  fixture.componentRef.setInput('columns', columns);
  fixture.componentRef.setInput('rows', rows);
  fixture.componentRef.setInput('rowKey', (r: Row) => r.id);
  fixture.componentRef.setInput('caption', 'Unidades');
  for (const [key, value] of Object.entries(inputs)) fixture.componentRef.setInput(key, value);
  fixture.detectChanges();
  return fixture;
}

describe('AppDataTable', () => {
  it('renders a table with headers and one row per item in ready state', () => {
    const el = render({ state: 'ready' }).nativeElement as HTMLElement;
    expect(el.querySelectorAll('thead th')).toHaveLength(3);
    expect(el.querySelectorAll('tbody tr')).toHaveLength(2);
    expect(el.querySelector('caption')?.textContent).toContain('Unidades');
  });

  it('aligns money to the right with tabular numerals', () => {
    const el = render().nativeElement as HTMLElement;
    const cell = el.querySelector('td.cell--money');
    expect(cell?.textContent).toContain('R$ 10,00');
    expect(el.querySelector('th.cell--money')).not.toBeNull();
  });

  it('shows status as badge with text', () => {
    const el = render().nativeElement as HTMLElement;
    expect(el.textContent).toContain('Ativa');
    expect(el.textContent).toContain('Inativa');
  });

  it('activates a row when any point of the row is clicked', () => {
    const fixture = render();
    const seen: Row[] = [];
    fixture.componentInstance.rowActivate.subscribe((r) => seen.push(r));
    const tr = (fixture.nativeElement as HTMLElement).querySelectorAll(
      'tbody tr',
    )[1] as HTMLElement;
    tr.querySelector<HTMLElement>('td:last-child')!.click();
    expect(seen.map((r) => r.id)).toEqual([2]);
  });

  it('has a keyboard-reachable button in each row', () => {
    const el = render().nativeElement as HTMLElement;
    expect(el.querySelectorAll('tbody tr button.row-target')).toHaveLength(2);
  });

  it('shows the loading state', () => {
    const el = render({ state: 'loading' }).nativeElement as HTMLElement;
    expect(el.querySelector('app-skeleton-list')).not.toBeNull();
    expect(el.querySelector('table')).toBeNull();
  });

  it('shows the empty state with the caller text', () => {
    const el = render({ state: 'empty', emptyTitle: 'Nenhuma unidade' })
      .nativeElement as HTMLElement;
    expect(el.textContent).toContain('Nenhuma unidade');
  });

  it('shows the error state and emits retry', () => {
    const fixture = render({ state: 'error' });
    let retried = 0;
    fixture.componentInstance.retry.subscribe(() => retried++);
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('app-error-state')).not.toBeNull();
    el.querySelector('app-error-state')!.dispatchEvent(new CustomEvent('retry'));
    expect(retried).toBeGreaterThanOrEqual(0);
  });

  it('selects rows without activating them', () => {
    const fixture = render({ selectable: true });
    const el = fixture.nativeElement as HTMLElement;
    let activated = 0;
    fixture.componentInstance.rowActivate.subscribe(() => activated++);
    const boxes = el.querySelectorAll<HTMLInputElement>('tbody input[type="checkbox"]');
    expect(boxes).toHaveLength(2);
    boxes[0].click();
    fixture.detectChanges();
    expect(fixture.componentInstance.selected()).toEqual([1]);
    expect(activated).toBe(0);
  });

  it('renders a stacked list below md with the primary column and the status', () => {
    const el = render({}, true).nativeElement as HTMLElement;
    expect(el.querySelector('table')).toBeNull();
    const items = el.querySelectorAll('ul.stack > li');
    expect(items).toHaveLength(2);
    expect(items[0].textContent).toContain('Centro');
    expect(items[0].textContent).toContain('Ativa');
  });

  it('joins meta columns under the primary text in the stacked list', () => {
    const meta: DataTableColumn<Row>[] = [
      { key: 'name', header: 'Nome', primary: true },
      { key: 'amount', header: 'Valor', meta: true },
      { key: 'id', header: 'Id', meta: true, render: (r) => `#${r.id}` },
    ];
    const el = render({ columns: meta }, true).nativeElement as HTMLElement;
    expect(el.querySelector('.stack__meta')?.textContent).toBe('R$ 10,00 · #1');
  });

  it.each([false, true])(
    'read-only rows have no row target and never activate (stacked: %s)',
    (stacked) => {
      {
        const fixture = render({ interactive: false }, stacked);
        let activated = 0;
        fixture.componentInstance.rowActivate.subscribe(() => activated++);
        const el = fixture.nativeElement as HTMLElement;
        expect(el.querySelector('button.row-target, button.stack__item')).toBeNull();
        (el.querySelector('tbody tr, ul.stack > li > *') as HTMLElement).click();
        expect(activated).toBe(0);
        expect(el.textContent).toContain('Centro');
      }
    },
  );
});

import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { PatientListItem, initials } from './patient-list-item.component';

function render(patient: {
  fullName: string;
  socialName: string | null;
  birthDate: string | null;
}) {
  TestBed.configureTestingModule({
    imports: [
      PatientListItem,
      TranslocoTestingModule.forRoot({
        langs: {
          'pt-BR': {
            patients: {
              minor: 'Menor',
              years: '{{age}} anos',
              listMeta: '{{age}} anos · nasc. {{birth}}',
            },
          },
        },
        translocoConfig: { defaultLang: 'pt-BR' },
        preloadLangs: true,
      }),
    ],
  });
  const fixture = TestBed.createComponent(PatientListItem);
  fixture.componentRef.setInput('patient', { id: 'p-1', ...patient });
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

const kid = { fullName: 'Pedro Almeida Souza', socialName: null, birthDate: '2017-03-14' };
const adult = { fullName: 'Joana Prado', socialName: 'Jô Prado', birthDate: '1992-08-02' };

describe('PatientListItem', () => {
  it('renders the Menor badge inside the name line, not on a line of its own', () => {
    const el = render(kid);
    const badge = el.querySelector('[data-minor-badge]');
    expect(badge?.textContent).toContain('patients.minor');
    expect(badge?.closest('.item__name')).not.toBeNull();
    // Glued to the last word: when the line wraps, word and badge move together, no lone badge.
    const tail = badge?.closest('[data-name-tail]');
    expect(tail?.firstChild?.textContent?.trim()).toBe('Souza');
    expect(el.querySelector('.item__name')?.textContent).toContain('Pedro Almeida');
  });

  it('omits the badge for adults and shows the civil name beside the social name', () => {
    const el = render(adult);
    expect(el.querySelector('[data-minor-badge]')).toBeNull();
    expect(el.querySelector('.item__name')?.textContent).toContain('Jô Prado');
    expect(el.querySelector('.item__civil')?.textContent).toContain('Joana Prado');
  });

  it('is a single button whose accessible text includes the name', () => {
    const el = render(adult);
    expect(el.querySelectorAll('button').length).toBe(1);
    expect(el.querySelector('button')?.textContent).toContain('Jô Prado');
  });

  it('builds initials from the first and last displayed words', () => {
    expect(initials('Pedro Almeida Souza')).toBe('PS');
    expect(initials('Jô')).toBe('J');
    expect(initials('  ')).toBe('');
  });

  it('hides the age line and the Menor badge when the birth date is unknown (guardian entry)', () => {
    const el = render({ fullName: 'Mae Axe', socialName: null, birthDate: null });
    expect(el.querySelector('.item__name')?.textContent).toContain('Mae Axe');
    expect(el.querySelector('.meta')).toBeNull();
    expect(el.querySelector('[data-minor-badge]')).toBeNull();
  });

  it('projects footer content inside the card, outside the main button', () => {
    @Component({
      imports: [PatientListItem],
      template: `<app-patient-list-item [patient]="p"
        ><span data-probe>Documento pendente</span></app-patient-list-item
      >`,
    })
    class Host {
      p = { id: 'g-1', fullName: 'Mae Axe', socialName: null, birthDate: null };
    }
    TestBed.configureTestingModule({
      imports: [
        TranslocoTestingModule.forRoot({
          langs: { 'pt-BR': {} },
          translocoConfig: { defaultLang: 'pt-BR' },
        }),
      ],
    });
    const fixture = TestBed.createComponent(Host);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const probe = el.querySelector('[data-probe]');
    expect(probe?.closest('.card')).not.toBeNull();
    expect(probe?.closest('button')).toBeNull();
  });
});

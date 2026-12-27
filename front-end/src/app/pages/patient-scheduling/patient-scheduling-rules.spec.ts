import type { SelfUnitOption } from '../../api/generated/types.gen';
import {
  bookedKey,
  cliniciansFor,
  isChangeable,
  past,
  serviceChoices,
  unitsOffering,
  upcoming,
} from './patient-scheduling-rules';
import { selfAppointment } from '../../../testing/msw/patient-scheduling';

const NOW = new Date('2026-12-27T12:00:00Z');

const units: SelfUnitOption[] = [
  {
    id: 'u-1',
    name: 'Centro',
    timeZone: 'America/Sao_Paulo',
    services: [
      {
        id: 's-2',
        name: 'Restauração',
        durationMinutes: 60,
        clinicians: [{ id: 'c-1', name: 'Bia' }],
      },
      {
        id: 's-1',
        name: 'Limpeza',
        durationMinutes: 30,
        clinicians: [{ id: 'c-2', name: 'Caio' }],
      },
    ],
  },
  {
    id: 'u-2',
    name: 'Bairro',
    timeZone: 'America/Manaus',
    services: [
      {
        id: 's-1',
        name: 'Limpeza',
        durationMinutes: 30,
        clinicians: [{ id: 'c-3', name: 'Dani' }],
      },
    ],
  },
];

describe('patient scheduling rules', () => {
  it('splits upcoming (soonest first) from past and cancelled (latest first)', () => {
    const list = [
      selfAppointment({
        id: 'late',
        startsAt: '2027-01-10T12:00:00Z',
        endsAt: '2027-01-10T12:30:00Z',
      }),
      selfAppointment({ id: 'soon' }),
      selfAppointment({
        id: 'old',
        startsAt: '2026-12-01T12:00:00Z',
        endsAt: '2026-12-01T12:30:00Z',
      }),
      selfAppointment({ id: 'gone', status: 'CancelledByPatient' }),
    ];
    expect(upcoming(list, NOW).map((a) => a.id)).toEqual(['soon', 'late']);
    expect(past(list, NOW).map((a) => a.id)).toEqual(['gone', 'old']);
  });

  it('allows changes until changeableUntil, inclusive', () => {
    expect(isChangeable(selfAppointment(), NOW)).toBe(true);
    expect(isChangeable(selfAppointment({ changeableUntil: '2026-12-27T11:59:00Z' }), NOW)).toBe(
      false,
    );
  });

  it('lists distinct services by name, units offering one and its clinicians', () => {
    expect(serviceChoices(units).map((s) => s.id)).toEqual(['s-1', 's-2']);
    expect(unitsOffering(units, 's-2').map((u) => u.id)).toEqual(['u-1']);
    expect(cliniciansFor(units, 'u-2', 's-1').map((c) => c.id)).toEqual(['c-3']);
    expect(cliniciansFor(units, 'u-2', 's-2')).toEqual([]);
  });

  it('tells confirmed from awaiting confirmation', () => {
    expect(bookedKey('Confirmed')).toContain('doneConfirmed');
    expect(bookedKey('AwaitingConfirmation')).toContain('doneAwaiting');
  });
});

import {
  archesOf,
  canAdd,
  dentitionOfTooth,
  faceCode,
  facePosition,
  instantOf,
  pendingOf,
  toRequestItem,
  toggleFace,
  type Choice,
} from './dentistry-rules';

const condition = (over: Partial<Choice> = {}): Choice => ({
  id: 'c:caries',
  kind: 'condition',
  code: 'caries',
  procedureId: null,
  name: 'Caries',
  abbr: 'C',
  whole: false,
  ...over,
});

describe('dentistry rules', () => {
  it('lists 16 permanent teeth per arch, midline in the middle', () => {
    const { upper, lower } = archesOf('permanent');
    expect(upper.flat()).toHaveLength(16);
    expect(upper[0].slice(-1)).toEqual([11]);
    expect(upper[1][0]).toBe(21);
    expect(lower[0][0]).toBe(48);
    expect(lower[1].slice(-1)).toEqual([38]);
  });

  it('lists 10 deciduous teeth per arch from 51 to 85', () => {
    const { upper, lower } = archesOf('deciduous');
    expect(upper.flat()).toEqual([55, 54, 53, 52, 51, 61, 62, 63, 64, 65]);
    expect(lower.flat()).toEqual([85, 84, 83, 82, 81, 71, 72, 73, 74, 75]);
    expect(dentitionOfTooth(36)).toBe('permanent');
    expect(dentitionOfTooth(51)).toBe('deciduous');
  });

  it('points mesial to the midline on both sides of the drawing', () => {
    expect(facePosition('M', 11)).toBe('right');
    expect(facePosition('M', 21)).toBe('left');
    expect(facePosition('D', 36)).toBe('right');
    expect(facePosition('O', 36)).toBe('center');
  });

  it('draws vestibular outward on both arches', () => {
    expect(facePosition('V', 16)).toBe('top');
    expect(facePosition('V', 36)).toBe('bottom');
    expect(facePosition('L', 36)).toBe('top');
  });

  it('reads O as I on anterior teeth only', () => {
    expect(faceCode('O', 11)).toBe('I');
    expect(faceCode('O', 53)).toBe('I');
    expect(faceCode('O', 36)).toBe('O');
    expect(faceCode('M', 11)).toBe('M');
  });

  it('needs a face for a condition on faces, but not for whole-tooth ones or procedures', () => {
    expect(canAdd(undefined, ['O'])).toBe(false);
    expect(canAdd(condition(), [])).toBe(false);
    expect(canAdd(condition(), ['O'])).toBe(true);
    expect(canAdd(condition({ whole: true }), [])).toBe(true);
    expect(canAdd(condition({ kind: 'procedure' }), [])).toBe(true);
  });

  it('drops faces of a whole-tooth condition and sends done procedures only', () => {
    const whole = pendingOf(18, condition({ code: 'missing', whole: true }), ['O']);
    expect(whole.faces).toEqual([]);
    expect(toRequestItem(whole)).toMatchObject({
      kind: 'condition',
      procedureId: null,
      status: null,
    });
    const proc = pendingOf(
      36,
      condition({ kind: 'procedure', code: 'REST', procedureId: 'pr-1' }),
      ['O'],
    );
    expect(toRequestItem(proc)).toMatchObject({
      procedureId: 'pr-1',
      status: 'done',
      faces: ['O'],
    });
  });

  it('toggles faces on and off', () => {
    expect(toggleFace([], 'M')).toEqual(['M']);
    expect(toggleFace(['M', 'D'], 'M')).toEqual(['D']);
  });

  it('turns a unit-local date and time into a UTC instant', () => {
    expect(instantOf('2026-03-05', '10:30', 'America/Sao_Paulo')).toBe('2026-03-05T13:30:00.000Z');
    expect(instantOf('2026-03-05', null, 'America/Sao_Paulo')).toBe('2026-03-06T02:59:59.000Z');
  });
});

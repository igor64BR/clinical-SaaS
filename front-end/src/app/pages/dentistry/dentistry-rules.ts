import type { EntryResponse, PlannedMark } from '../../api/generated/types.gen';
import type { StatusTone } from '../../ui/status-tone';
import { addDays, startOfDayUtc } from '../agenda/scheduling-rules';

export const READ_PERMISSION = 'dentistry.read';
export const WRITE_PERMISSION = 'dentistry.write';

export type Dentition = 'permanent' | 'deciduous';
export type FacePosition = 'top' | 'bottom' | 'left' | 'right' | 'center';
export type MarkState = 'saved' | 'pending' | 'planned';

/** Teeth of each quadrant in on-screen order (patient's right on the left, midline in the middle). */
const ARCHES: Record<Dentition, { upper: [number[], number[]]; lower: [number[], number[]] }> = {
  permanent: {
    upper: [seq(18, 11), seq(21, 28)],
    lower: [seq(48, 41), seq(31, 38)],
  },
  deciduous: {
    upper: [seq(55, 51), seq(61, 65)],
    lower: [seq(85, 81), seq(71, 75)],
  },
};

function seq(from: number, to: number): number[] {
  const step = from <= to ? 1 : -1;
  return Array.from({ length: Math.abs(to - from) + 1 }, (_, i) => from + i * step);
}

export function archesOf(dentition: Dentition) {
  return ARCHES[dentition];
}

export function dentitionOfTooth(tooth: number): Dentition {
  return tooth >= 51 && tooth <= 85 ? 'deciduous' : 'permanent';
}

const quadrantOf = (tooth: number) => Math.floor(tooth / 10);
export const isUpper = (tooth: number) => [1, 2, 5, 6].includes(quadrantOf(tooth));
/** Anterior teeth (incisors and canines) show "I" (incisal) where posteriors show "O" (occlusal). */
export const isAnterior = (tooth: number) => tooth % 10 <= 3;
/** True when the quadrant is drawn on the left of the screen (mesial faces then point right). */
const drawnLeft = (tooth: number) => [1, 4, 5, 8].includes(quadrantOf(tooth));

/** Where a face is drawn inside the five-part tooth diagram. */
export function facePosition(face: string, tooth: number): FacePosition {
  if (face === 'O') return 'center';
  if (face === 'V') return isUpper(tooth) ? 'top' : 'bottom';
  if (face === 'L') return isUpper(tooth) ? 'bottom' : 'top';
  const towardMidline = face === 'M';
  return towardMidline === drawnLeft(tooth) ? 'right' : 'left';
}

/** Stored face code to the code shown to the user (O of an anterior tooth reads I). */
export function faceCode(face: string, tooth: number): string {
  return face === 'O' && isAnterior(tooth) ? 'I' : face;
}

export const CONDITION_TONE: Record<string, StatusTone> = {
  caries: 'critical',
  fracture: 'critical',
  'root-canal': 'warning',
  'extraction-indicated': 'warning',
  sealant: 'success',
  restoration: 'info',
  crown: 'info',
  implant: 'info',
  prosthesis: 'info',
  missing: 'neutral',
};

export interface MarkView {
  key: string;
  tooth: number;
  faces: string[];
  kind: string;
  code: string;
  name: string;
  abbr: string;
  tone: StatusTone;
  state: MarkState;
  status: string | null;
  recordedAt?: string;
  author?: string;
  authorUserId?: string;
  planItemId?: string | null;
  voided?: boolean;
  voidReason?: string | null;
  voidedBy?: string;
  voidedAt?: string;
}

/** A mark chosen by the clinician and not yet sent. */
export interface PendingMark {
  id: number;
  tooth: number;
  faces: string[];
  kind: 'condition' | 'procedure';
  code: string;
  procedureId: string | null;
  name: string;
  abbr: string;
}

export interface Labeler {
  name(kind: string, code: string, procedureId: string | null): string;
  abbr(kind: string, code: string): string;
}

export function toneOf(kind: string, code: string, state: MarkState): StatusTone {
  if (state === 'planned') return 'info';
  return kind === 'procedure' ? 'success' : (CONDITION_TONE[code] ?? 'neutral');
}

export function markOfEntry(e: EntryResponse, labels: Labeler): MarkView {
  return {
    key: e.id,
    tooth: Number(e.tooth),
    faces: e.faces,
    kind: e.kind,
    code: e.code,
    name: labels.name(e.kind, e.code, e.procedureId),
    abbr: labels.abbr(e.kind, e.code),
    tone: toneOf(e.kind, e.code, 'saved'),
    state: 'saved',
    status: e.status,
    recordedAt: e.recordedAt,
    author: e.authorName,
    authorUserId: e.authorUserId,
    planItemId: e.planItemId,
    voided: e.voided,
  };
}

/** Bounds of the void reason, after trim (mirrors the API). */
export const VOID_REASON_MIN = 5;
export const VOID_REASON_MAX = 300;

export function isValidVoidReason(reason: string): boolean {
  const length = reason.trim().length;
  return length >= VOID_REASON_MIN && length <= VOID_REASON_MAX;
}

/**
 * History rows of a tooth: one per original entry, in order. Void entries are folded into the
 * entry they void (reason, who and when), so the voided entry shows once, struck through.
 */
export function historyOf(entries: EntryResponse[], labels: Labeler): MarkView[] {
  const voids = new Map(
    entries.filter((e) => e.voidsEntryId).map((e) => [e.voidsEntryId as string, e]),
  );
  return entries
    .filter((e) => !e.voidsEntryId)
    .map((e) => {
      const mark = markOfEntry(e, labels);
      const voidEntry = voids.get(e.id);
      if (!voidEntry) return mark;
      return {
        ...mark,
        voided: true,
        voidReason: voidEntry.voidReason,
        voidedBy: voidEntry.authorName,
        voidedAt: voidEntry.recordedAt,
      };
    });
}

/** Only the author voids, a live saved entry, with write access, outside the "view at" mode. */
export function canVoid(mark: MarkView, userId: string | null, readOnly: boolean): boolean {
  return (
    !readOnly && !!userId && mark.state === 'saved' && !mark.voided && mark.authorUserId === userId
  );
}

export function markOfPlanned(p: PlannedMark, labels: Labeler): MarkView {
  return {
    key: p.planItemId,
    tooth: Number(p.tooth),
    faces: p.faces,
    kind: 'procedure',
    code: p.code,
    name: labels.name('procedure', p.code, p.procedureId),
    abbr: labels.abbr('procedure', p.code),
    tone: toneOf('procedure', p.code, 'planned'),
    state: 'planned',
    status: 'planned',
  };
}

export function markOfPending(p: PendingMark): MarkView {
  return {
    key: `pending-${p.id}`,
    tooth: p.tooth,
    faces: p.faces,
    kind: p.kind,
    code: p.code,
    name: p.name,
    abbr: p.abbr,
    tone: toneOf(p.kind, p.code, 'pending'),
    state: 'pending',
    status: p.kind === 'procedure' ? 'done' : null,
  };
}

export function marksByTooth(marks: MarkView[]): Map<number, MarkView[]> {
  const map = new Map<number, MarkView[]>();
  for (const m of marks) map.set(m.tooth, [...(map.get(m.tooth) ?? []), m]);
  return map;
}

/** Batch item for the API; conditions carry no status and no procedure. */
export function toRequestItem(p: PendingMark) {
  return {
    tooth: p.tooth,
    faces: p.faces,
    kind: p.kind,
    code: p.code,
    procedureId: p.kind === 'procedure' ? p.procedureId : null,
    status: p.kind === 'procedure' ? 'done' : null,
  };
}

export function toggleFace(faces: string[], face: string): string[] {
  return faces.includes(face) ? faces.filter((f) => f !== face) : [...faces, face];
}

/** UTC instant of `date` + `time` (HH:mm, end of day when empty) in the unit time zone. */
export function instantOf(date: string, time: string | null, timeZone: string): string {
  const day = startOfDayUtc(date, timeZone);
  if (!time)
    return new Date(Date.parse(startOfDayUtc(addDays(date, 1), timeZone)) - 1000).toISOString();
  const [h, m] = time.split(':').map(Number);
  return new Date(Date.parse(day) + (h * 60 + m) * 60_000).toISOString();
}

/** One selectable condition or catalog procedure in the tooth sheet. */
export interface Choice {
  id: string;
  kind: 'condition' | 'procedure';
  code: string;
  procedureId: string | null;
  name: string;
  abbr: string;
  /** Applies to the whole tooth: faces are not offered. */
  whole: boolean;
}

/** Whether `choice` can be added to `faces` (conditions on faces need at least one face). */
export function canAdd(choice: Choice | undefined, faces: string[]): boolean {
  if (!choice) return false;
  if (choice.whole) return true;
  return choice.kind === 'procedure' || faces.length > 0;
}

let pendingId = 0;
export function pendingOf(tooth: number, choice: Choice, faces: string[]): PendingMark {
  return {
    id: ++pendingId,
    tooth,
    faces: choice.whole ? [] : faces,
    kind: choice.kind,
    code: choice.code,
    procedureId: choice.procedureId,
    name: choice.name,
    abbr: choice.abbr,
  };
}

interface DraftItemLike {
  tooth: unknown;
  faces?: string[] | null;
  code: string | null;
}

/**
 * Splits draft items into those to restore and those already recorded: an item is already
 * recorded when its tooth has the same active code on every one of its faces (or on the whole tooth).
 */
export function splitRestorable<T extends DraftItemLike>(
  items: T[],
  active: { tooth: number; faces: string[]; code: string }[],
): { restore: T[]; alreadyRecorded: T[] } {
  const restore: T[] = [];
  const alreadyRecorded: T[] = [];
  for (const item of items) {
    const same = active.filter((m) => m.tooth === Number(item.tooth) && m.code === item.code);
    const faces = item.faces ?? [];
    const covered = faces.length
      ? faces.every((f) => same.some((m) => m.faces.includes(f)))
      : same.some((m) => m.faces.length === 0);
    (covered ? alreadyRecorded : restore).push(item);
  }
  return { restore, alreadyRecorded };
}

import type {
  PlanItemRequest,
  PlanItemResponse,
  PlanSummaryResponse,
} from '../../api/generated/types.gen';
import type { StatusTone } from '../../ui/status-tone';
import { archesOf } from './dentistry-rules';

/** One line of a draft being edited. `key` identifies the row on screen only. */
export interface DraftRow {
  key: number;
  procedureId: string;
  name: string;
  tooth: number | null;
  faces: string[];
  quantity: number;
  unitPrice: number;
  stage: number;
  done: boolean;
}

export interface StageGroup<T> {
  stage: number;
  rows: T[];
}

export const PLAN_STATUS_TONE: Record<string, StatusTone> = {
  draft: 'warning',
  active: 'success',
  superseded: 'neutral',
};

const brl = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });

export const formatMoney = (value: number | string): string => brl.format(Number(value));

export function groupByStage<T extends { stage: number | string }>(rows: T[]): StageGroup<T>[] {
  const groups = new Map<number, T[]>();
  for (const row of rows) {
    const stage = Number(row.stage);
    groups.set(stage, [...(groups.get(stage) ?? []), row]);
  }
  return [...groups.entries()]
    .sort(([a], [b]) => a - b)
    .map(([stage, list]) => ({ stage, rows: list }));
}

export const lineTotal = (row: { quantity: number; unitPrice: number }): number =>
  Math.round(row.quantity * row.unitPrice * 100) / 100;

export const rowsTotal = (rows: DraftRow[]): number =>
  Math.round(rows.reduce((sum, r) => sum + lineTotal(r), 0) * 100) / 100;

export function rowOfItem(item: PlanItemResponse, key: number): DraftRow {
  return {
    key,
    procedureId: item.procedureId,
    name: item.procedureName,
    tooth: item.tooth === null ? null : Number(item.tooth),
    faces: item.faces,
    quantity: Number(item.quantity),
    unitPrice: Number(item.unitPrice),
    stage: Number(item.stage),
    done: item.status === 'done',
  };
}

export function toItemsRequest(rows: DraftRow[]): PlanItemRequest[] {
  return rows.map((r) => ({
    procedureId: r.procedureId,
    tooth: r.tooth,
    faces: r.faces,
    quantity: r.quantity,
    unitPrice: r.unitPrice,
    stage: r.stage,
  }));
}

/** The plan the page opens on: the user's own draft, else the active one, else any draft, else the newest. */
export function defaultPlan(
  plans: PlanSummaryResponse[],
  userId?: string,
): PlanSummaryResponse | undefined {
  return (
    plans.find((p) => p.status === 'draft' && p.authorUserId === userId) ??
    plans.find((p) => p.status === 'active') ??
    plans.find((p) => p.status === 'draft') ??
    plans[0]
  );
}

export const hasDraft = (plans: PlanSummaryResponse[]): boolean =>
  plans.some((p) => p.status === 'draft');

/** Only the author edits or activates a draft. */
export const canEditDraft = (plan: PlanSummaryResponse, userId: string | undefined): boolean =>
  plan.status === 'draft' && !!userId && plan.authorUserId === userId;

/** A new version needs the previous draft gone (activated) first. */
export const canCreateVersion = (plans: PlanSummaryResponse[], canWrite: boolean): boolean =>
  canWrite && plans.length > 0 && !hasDraft(plans);

/** Conflict statuses of the If-Match flow: the draft changed under the user. */
export const isStale = (status: number): boolean => [409, 412, 428].includes(status);

const VALID_TEETH = new Set(
  (['permanent', 'deciduous'] as const).flatMap((d) => {
    const { upper, lower } = archesOf(d);
    return [...upper, ...lower].flat();
  }),
);

export interface RowFields {
  procedureId: string;
  tooth: string;
  quantity: string;
  unitPrice: string;
  stage: string;
}

export type RowError = 'procedure' | 'tooth' | 'quantity' | 'price' | 'stage';

export function validateRow(f: RowFields): RowError[] {
  const errors: RowError[] = [];
  if (!f.procedureId) errors.push('procedure');
  if (f.tooth.trim() && !VALID_TEETH.has(Number(f.tooth))) errors.push('tooth');
  if (!Number.isInteger(Number(f.quantity)) || Number(f.quantity) < 1) errors.push('quantity');
  if (!f.unitPrice.trim() || !(Number(f.unitPrice.replace(',', '.')) >= 0)) errors.push('price');
  if (!Number.isInteger(Number(f.stage)) || Number(f.stage) < 1) errors.push('stage');
  return errors;
}

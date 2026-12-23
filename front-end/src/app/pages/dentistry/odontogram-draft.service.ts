import { Injectable, inject, signal } from '@angular/core';
import type { DraftResponse, EntryItemRequest } from '../../api/generated/types.gen';
import { DentistryService } from './dentistry.service';

export const AUTOSAVE_DELAY_MS = 1000;

type Item = EntryItemRequest;

/** Stable comparison key, so an unchanged list is never sent twice. */
export function draftKey(items: Item[]): string {
  return JSON.stringify(
    items.map((i) => [Number(i.tooth), [...(i.faces ?? [])].sort(), i.kind, i.code, i.procedureId]),
  );
}

/**
 * Autosave of pending marks to the server draft (one per author and patient).
 * Marks live only in memory and on the server: nothing touches web storage (LGPD).
 * Provide it per page; it holds no state beyond the screen's lifetime.
 */
@Injectable()
export class OdontogramDraftService {
  /** Draft found on open, waiting for Restore/Discard. While set, nothing is saved over it. */
  readonly offered = signal<DraftResponse | null>(null);
  /** Last autosave failed or is waiting/in flight: pending marks are not on the server yet. */
  readonly unsynced = signal(false);
  /** The server draft changed elsewhere (412); `remote` holds the version to show. */
  readonly conflict = signal(false);
  readonly remote = signal<Item[] | null>(null);

  private readonly api = inject(DentistryService);
  private patientId = '';
  private version: string | null = null;
  private lastKey = draftKey([]);
  private latest: Item[] = [];
  private timer: ReturnType<typeof setTimeout> | null = null;
  private running = false;
  private again = false;

  /** Looks for a draft when the odontogram opens. 404 and errors mean no draft to offer. */
  async open(patientId: string): Promise<void> {
    this.reset();
    this.patientId = patientId;
    const result = await this.api.draft(patientId);
    if (patientId !== this.patientId || !result.ok || !result.data?.items?.length) return;
    this.version = String(result.data.version);
    this.lastKey = draftKey(result.data.items);
    this.offered.set(result.data);
  }

  /** User chose Restore: autosave may overwrite from now on. */
  accept(): void {
    this.offered.set(null);
  }

  /** User chose Discard (already confirmed). */
  async discard(): Promise<void> {
    this.offered.set(null);
    this.cancelTimer();
    const result = await this.api.deleteDraft(this.patientId);
    if (result.ok || result.status === 404) {
      this.version = null;
      this.lastKey = draftKey([]);
      this.unsynced.set(false);
    } else {
      this.unsynced.set(true);
    }
  }

  /** The batch was saved: the server already deleted the draft. */
  saved(): void {
    this.cancelTimer();
    this.version = null;
    this.lastKey = draftKey([]);
    this.latest = [];
    this.unsynced.set(false);
  }

  clearRemote(): void {
    this.remote.set(null);
  }

  clearConflict(): void {
    this.conflict.set(false);
    this.remote.set(null);
  }

  /** Call on every change of the pending marks. Debounced by 1 s. */
  schedule(items: Item[]): void {
    this.latest = items;
    if (this.offered()) return;
    if (draftKey(items) === this.lastKey) {
      if (!this.running && !this.timer) this.unsynced.set(false);
      return;
    }
    this.unsynced.set(true);
    this.cancelTimer();
    this.timer = setTimeout(() => void this.flush(), AUTOSAVE_DELAY_MS);
  }

  cancel(): void {
    this.cancelTimer();
  }

  private async flush(): Promise<void> {
    this.timer = null;
    if (this.running) {
      this.again = true;
      return;
    }
    this.running = true;
    try {
      const items = this.latest;
      const key = draftKey(items);
      if (key === this.lastKey) {
        this.unsynced.set(false);
        return;
      }
      const result = await this.api.saveDraft(this.patientId, items, this.version);
      if (result.ok) {
        this.version =
          !result.data || result.data.version === undefined ? null : String(result.data.version);
        this.lastKey = key;
        this.unsynced.set(draftKey(this.latest) !== key);
      } else if (result.status === 412) {
        await this.takeServerVersion();
      } else {
        this.unsynced.set(true);
      }
    } finally {
      this.running = false;
      if (this.again) {
        this.again = false;
        this.schedule(this.latest);
      }
    }
  }

  private async takeServerVersion(): Promise<void> {
    const current = await this.api.draft(this.patientId);
    if (current.ok && current.data) {
      this.version = String(current.data.version);
      this.lastKey = draftKey(current.data.items);
      this.remote.set(current.data.items);
    } else if (!current.ok && current.status === 404) {
      this.version = null;
      this.lastKey = draftKey([]);
      this.remote.set([]);
    } else {
      this.unsynced.set(true);
      return;
    }
    this.conflict.set(true);
    this.unsynced.set(false);
  }

  private cancelTimer(): void {
    if (this.timer) clearTimeout(this.timer);
    this.timer = null;
  }

  private reset(): void {
    this.cancelTimer();
    this.offered.set(null);
    this.unsynced.set(false);
    this.clearConflict();
    this.version = null;
    this.lastKey = draftKey([]);
    this.latest = [];
  }
}

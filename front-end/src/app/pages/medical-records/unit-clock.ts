import { inject, signal } from '@angular/core';
import { SessionStore } from '../../core/session/session.store';
import { FALLBACK_TIME_ZONE } from '../agenda/scheduling-rules';
import { formatDateTime } from './medical-records-rules';
import { MedicalRecordsService } from './medical-records.service';

export class UnitClock {
  private readonly session = inject(SessionStore);
  private readonly records = inject(MedicalRecordsService);
  private readonly zones = signal<Record<string, string>>({});

  async load(unitIds: Iterable<string>): Promise<void> {
    const missing = [...new Set(unitIds)].filter((id) => !(id in this.zones()));
    const found = await Promise.all(missing.map(async (id) => [id, await this.records.zoneOf(id)]));
    this.zones.update((zones) => ({ ...zones, ...Object.fromEntries(found) }));
  }

  at(iso: string, unitId: string): string {
    return formatDateTime(iso, this.zones()[unitId] ?? FALLBACK_TIME_ZONE);
  }

  unitName(unitId: string): string {
    return this.session.context()?.units.find((u) => u.id === unitId)?.name ?? '';
  }
}

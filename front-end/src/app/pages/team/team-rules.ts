import type { ProfessionalRegistryMemberResponse } from '../../api/generated/types.gen';
import type { StatusTone } from '../../ui/status-tone';

export type RegistryStatus = 'pending' | 'active' | 'inactive';

export const UFS: readonly string[] = [
  'AC',
  'AL',
  'AP',
  'AM',
  'BA',
  'CE',
  'DF',
  'ES',
  'GO',
  'MA',
  'MT',
  'MS',
  'MG',
  'PA',
  'PB',
  'PR',
  'PE',
  'PI',
  'RJ',
  'RN',
  'RS',
  'RO',
  'RR',
  'SC',
  'SP',
  'SE',
  'TO',
];

export const NUMBER_PATTERN = /^\d{1,10}$/;

export function registryStatus(
  member: Pick<ProfessionalRegistryMemberResponse, 'status'>,
): RegistryStatus {
  return member.status === 'active' || member.status === 'inactive' ? member.status : 'pending';
}

export function statusTone(status: RegistryStatus): StatusTone {
  return { active: 'success', pending: 'warning', inactive: 'critical' }[status] as StatusTone;
}

/** "CRO-ES 12345", or null while no number was registered. */
export function formatRegistry(member: ProfessionalRegistryMemberResponse): string | null {
  return member.number && member.uf ? `${member.council}-${member.uf} ${member.number}` : null;
}

export function isValidNumber(value: string): boolean {
  return NUMBER_PATTERN.test(value.trim());
}

/** The admin can validate once a number is saved and the form holds nothing unsaved. */
export function canValidate(member: ProfessionalRegistryMemberResponse, dirty: boolean): boolean {
  return !!member.number && !dirty && registryStatus(member) !== 'active';
}

export function canInactivate(member: ProfessionalRegistryMemberResponse): boolean {
  return !!member.number && registryStatus(member) !== 'inactive';
}

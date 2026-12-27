import type { StatusTone } from '../../ui/status-tone';

export type InvitationStatus = 'pending' | 'accepted' | 'expired' | 'revoked';
export type InvitationRole = 'secretary' | 'clinician' | 'admin';

export const INVITATION_STATUSES: readonly InvitationStatus[] = [
  'pending',
  'accepted',
  'expired',
  'revoked',
];
export const INVITATION_ROLES: readonly InvitationRole[] = ['secretary', 'clinician', 'admin'];

export function invitationTone(status: string): StatusTone {
  if (status === 'pending') return 'warning';
  if (status === 'accepted') return 'success';
  return 'neutral';
}

export function formatDate(iso: string): string {
  return new Date(iso).toLocaleDateString('pt-BR');
}

import { registryMember } from '../../../testing/msw/team';
import {
  canInactivate,
  canValidate,
  formatRegistry,
  isValidNumber,
  registryStatus,
  statusTone,
  UFS,
} from './team-rules';

describe('team rules', () => {
  it('maps the registry status to a tone and falls back to pending', () => {
    expect(statusTone('active')).toBe('success');
    expect(statusTone('pending')).toBe('warning');
    expect(statusTone('inactive')).toBe('critical');
    expect(registryStatus({ status: 'whatever' })).toBe('pending');
  });

  it('formats the registry and accepts digits only', () => {
    expect(formatRegistry(registryMember())).toBe('CRO-ES 12345');
    expect(formatRegistry(registryMember({ number: null, uf: null }))).toBeNull();
    expect(isValidNumber('12345')).toBe(true);
    expect(isValidNumber('12a')).toBe(false);
    expect(isValidNumber('')).toBe(false);
    expect(UFS).toHaveLength(27);
  });

  it('validates only a saved, clean, not yet active registry and inactivates any other', () => {
    expect(canValidate(registryMember(), false)).toBe(true);
    expect(canValidate(registryMember(), true)).toBe(false);
    expect(canValidate(registryMember({ status: 'active' }), false)).toBe(false);
    expect(canValidate(registryMember({ number: null, uf: null }), false)).toBe(false);
    expect(canValidate(registryMember({ status: 'inactive' }), false)).toBe(true);
    expect(canInactivate(registryMember({ status: 'active' }))).toBe(true);
    expect(canInactivate(registryMember({ status: 'inactive' }))).toBe(false);
    expect(canInactivate(registryMember({ number: null, uf: null }))).toBe(false);
  });
});

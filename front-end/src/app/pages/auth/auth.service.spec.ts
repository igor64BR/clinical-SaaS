import { isPatientAccountConflict, PATIENT_ACCOUNT_CODE } from './auth.service';

describe('isPatientAccountConflict', () => {
  it('flags the patient account by the fixed code, not by the title', () => {
    expect(isPatientAccountConflict(409, { title: 'Anything', code: PATIENT_ACCOUNT_CODE })).toBe(
      true,
    );
  });

  it('ignores other conflicts even if the title mentions a patient', () => {
    expect(
      isPatientAccountConflict(409, { title: 'patient account', code: 'invitation-retry' }),
    ).toBe(false);
    expect(isPatientAccountConflict(409, { title: 'patient' })).toBe(false);
    expect(isPatientAccountConflict(409, null)).toBe(false);
  });

  it('needs a 409', () => {
    expect(isPatientAccountConflict(400, { code: PATIENT_ACCOUNT_CODE })).toBe(false);
  });
});

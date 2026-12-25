import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import {
  Router,
  type UrlTree,
  type ActivatedRouteSnapshot,
  type RouterStateSnapshot,
  provideRouter,
} from '@angular/router';
import { SessionStore } from '../../core/session/session.store';
import { consentGuard } from './consent.guard';
import { PrivacyService } from './privacy.service';
import { privacyStatus } from '../../../testing/msw/privacy';

function run(kind: string, status: unknown) {
  const privacy = {
    consentSettled: signal(false),
    status: vi.fn(async () => status),
  };
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      { provide: SessionStore, useValue: { accountKind: () => kind } },
      { provide: PrivacyService, useValue: privacy },
    ],
  });
  const result = TestBed.runInInjectionContext(() =>
    consentGuard({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot),
  );
  return { privacy, result: result as Promise<boolean | UrlTree> };
}

describe('consentGuard', () => {
  it('sends a patient without acceptance to /app/aceite', async () => {
    const { result } = run('patient', { ok: true, data: privacyStatus({ consentRequired: true }) });
    expect(TestBed.inject(Router).serializeUrl((await result) as UrlTree)).toBe('/app/aceite');
  });

  it('lets an accepted patient in and stops asking', async () => {
    const { result, privacy } = run('patient', { ok: true, data: privacyStatus() });
    expect(await result).toBe(true);
    expect(privacy.consentSettled()).toBe(true);
  });

  it('never calls the API for team accounts', async () => {
    const { result, privacy } = run('team', {
      ok: true,
      data: privacyStatus({ consentRequired: true }),
    });
    expect(await result).toBe(true);
    expect(privacy.status).not.toHaveBeenCalled();
  });

  it('lets an unlinked account through on 404 but blocks on a server failure', async () => {
    expect(await run('patient', { ok: false, status: 404, errors: {} }).result).toBe(true);
    TestBed.resetTestingModule();
    const failed = run('patient', { ok: false, status: 500, errors: {} });
    expect(TestBed.inject(Router).serializeUrl((await failed.result) as UrlTree)).toBe(
      '/app/aceite',
    );
  });
});

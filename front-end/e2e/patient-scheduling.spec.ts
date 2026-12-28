import AxeBuilder from '@axe-core/playwright';
import {
  expect as baseExpect,
  type APIRequestContext,
  type Page,
  test,
  type TestInfo,
} from '@playwright/test';
import { apiToken, auth, cancel, getJson, setUp, signIn, type Fixture } from './support';

/** The dev server compiles on demand and several runs share the machine: wait longer than the default. */
const expect = baseExpect.configure({ timeout: 45_000 });
const SHOTS = process.env['E2E_SHOTS_DIR'] ?? 'e2e/.results';
const AXE_TAGS = ['wcag2a', 'wcag2aa', 'wcag21aa', 'wcag22aa'];
const THEMES = ['light', 'dark'] as const;

/** Captures the screen in both themes (name-project-theme.png) and checks axe on each. */
async function shoot(page: Page, name: string, info: TestInfo, resize = true): Promise<void> {
  for (const theme of THEMES) {
    await page.emulateMedia({ colorScheme: theme });
    await page.waitForTimeout(700);
    const size = page.viewportSize();
    const height = await page.evaluate(() => {
      const scroller = document
        .querySelector('ion-router-outlet .ion-page:not(.ion-page-hidden) ion-content, ion-content')
        ?.shadowRoot?.querySelector('.inner-scroll');
      return scroller?.scrollHeight ?? 0;
    });
    if (resize && size && height > size.height) {
      await page.setViewportSize({ width: size.width, height: Math.min(height + 140, 8000) });
      await page.waitForTimeout(200);
    }
    await page.screenshot({ path: `${SHOTS}/${name}-${info.project.name}-${theme}.png` });
    if (resize && size) await page.setViewportSize(size);
    const { violations } = await new AxeBuilder({ page }).withTags(AXE_TAGS).analyze();
    expect(
      violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.target.join(' ')).join(' | ')}`),
      `${name} ${theme}`,
    ).toEqual([]);
  }
  await page.emulateMedia({ colorScheme: 'light' });
}

/** DS date picker: open the field, go forward to the month of `ymd`, pick the day. */
async function pickDate(page: Page, label: string, ymd: string): Promise<void> {
  await page.getByRole('button', { name: label, exact: true }).click();
  const [year, month] = ymd.split('-').map(Number);
  const today = new Date();
  const hops = (year - today.getFullYear()) * 12 + (month - 1 - today.getMonth());
  for (let i = 0; i < hops; i++) await page.getByRole('button', { name: 'Próximo mês' }).click();
  await page.locator(`[data-date="${ymd}"]`).click();
  await expect(page.locator('ion-modal.picker-sheet, ion-popover.picker-popover')).toBeHidden();
}

/** Admin acts on the active unit of the token: switch to the unit under test first. */
async function adminTokenFor(request: APIRequestContext, unitId: string): Promise<string> {
  const admin = await apiToken(request, 'admin@test.com');
  const response = await request.post('/api/auth/switch-unit', {
    headers: auth(admin),
    data: { unitId },
  });
  expect(response.ok(), await response.text()).toBe(true);
  return ((await response.json()) as { accessToken: string }).accessToken;
}

async function setPolicy(
  request: APIRequestContext,
  unitId: string,
  mode: string,
  hours: number,
): Promise<void> {
  const response = await request.put(`/api/scheduling/units/${unitId}/policy`, {
    headers: auth(await adminTokenFor(request, unitId)),
    data: { selfBookingMode: mode, minNoticeHours: hours },
  });
  expect(response.ok(), await response.text()).toBe(true);
}

/** The unit admin@ opens in (its active unit). */
async function adminUnit(request: APIRequestContext): Promise<string> {
  const admin = await apiToken(request, 'admin@test.com');
  const ctx = await getJson<{ activeUnit: { id: string } }>(request, admin, '/api/me/context');
  return ctx.activeUnit.id;
}

test.describe.configure({ mode: 'serial' });

test.describe('patient self scheduling', () => {
  let fixture: Fixture;

  test.beforeAll(async ({ request }) => {
    fixture = await setUp(request);
  });

  test('books, reschedules and cancels from the patient screens', async ({
    page,
    request,
  }, info) => {
    test.setTimeout(240_000);
    const unit = fixture.unitId;
    await setPolicy(request, unit, 'AwaitingConfirmation', 24);

    await signIn(page, 'paciente@test.com');
    await page.goto('/app/minhas-consultas');
    await expect(page.getByRole('heading', { name: 'Minhas consultas', level: 1 })).toBeVisible();
    await expect(page.getByRole('link', { name: 'Nova consulta' })).toBeVisible();

    // Nova consulta: the service is unique to this run, so unit and clinician are answered automatically.
    await page.getByRole('link', { name: 'Nova consulta' }).click();
    await expect(page.getByRole('heading', { name: 'Serviço' })).toBeVisible();
    await shoot(page, 'patient-book-service', info);
    await page.getByRole('button', { name: new RegExp(fixture.serviceName) }).click();
    await expect(page.getByText('Passo 4 de 5')).toBeVisible();
    await pickDate(page, 'Dia', fixture.day);
    const slotButtons = page.locator('app-slot-picker ul button');
    await expect(slotButtons.first()).toBeVisible();
    await slotButtons.first().click();
    await shoot(page, 'patient-book-when', info);
    await page.getByRole('button', { name: 'Revisar' }).click();
    await expect(page.getByText('Confira antes de confirmar')).toBeVisible();
    await expect(page.getByText(fixture.serviceName).first()).toBeVisible();
    await shoot(page, 'patient-book-review', info);
    await page.getByRole('button', { name: 'Confirmar consulta' }).click();
    await expect(page.getByText('A clínica vai confirmar o horário')).toBeVisible();
    await shoot(page, 'patient-book-done', info);

    await page.getByRole('link', { name: 'Ver minhas consultas' }).click();
    const card = page.locator('article').filter({ hasText: fixture.serviceName });
    await expect(card).toBeVisible();
    await expect(card.getByText('Agendada')).toBeVisible();
    await shoot(page, 'patient-my-appointments', info);

    // Remarcar: same appointment, another free time of the same day.
    await card.getByRole('link', { name: 'Remarcar' }).click();
    await expect(page.getByText('O pagamento da consulta acompanha o novo horário.')).toBeVisible();
    await expect(slotButtons.nth(1)).toBeVisible();
    await slotButtons.nth(1).click();
    await shoot(page, 'patient-reschedule', info);
    await page.getByRole('button', { name: 'Remarcar', exact: true }).click();
    await expect(page.getByText(/Consulta remarcada/)).toBeVisible();
    await expect(page.locator('article').filter({ hasText: fixture.serviceName })).toHaveCount(1);

    // Cancelar: asks first, then the appointment moves to "Anteriores".
    await page
      .locator('article')
      .filter({ hasText: fixture.serviceName })
      .getByRole('button', { name: 'Cancelar consulta' })
      .click();
    const dialog = page.getByRole('dialog');
    await expect(dialog).toBeVisible();
    // A modal must not be resized under: keep the viewport.
    await shoot(page, 'patient-cancel-dialog', info, false);
    await page.locator('ion-modal button', { hasText: 'Cancelar consulta' }).click();
    await expect(page.getByText('Consulta cancelada.')).toBeVisible();
    await expect(
      page.getByRole('region', { name: 'Anteriores' }).locator('article').filter({
        hasText: fixture.serviceName,
      }),
    ).toBeVisible();
  });

  test('inside the minimum notice the change buttons are gone and the clinic is the way out', async ({
    page,
    request,
  }, info) => {
    test.setTimeout(240_000);
    const unit = fixture.unitId;
    // Booking inside the notice is refused too: book with no notice, then raise it.
    await setPolicy(request, unit, 'Confirmed', 0);
    try {
      const patient = await apiToken(request, 'paciente@test.com');
      // Two days ahead is inside a 168 h notice.
      const near = new Date();
      near.setDate(near.getDate() + 2);
      const day = near.toISOString().slice(0, 10);
      const free = await getJson<{ slots: { startsAt: string }[] }>(
        request,
        patient,
        `/api/scheduling/me/availability?unitId=${unit}&clinicianId=${fixture.clinicianId}&serviceId=${fixture.serviceId}&from=${day}&to=${day}`,
      );
      expect(free.slots.length).toBeGreaterThan(0);
      const booked = await request.post('/api/scheduling/me/appointments', {
        headers: auth(patient),
        data: {
          unitId: unit,
          clinicianId: fixture.clinicianId,
          serviceId: fixture.serviceId,
          startsAt: free.slots[0].startsAt,
        },
      });
      expect(booked.status(), await booked.text()).toBe(201);
      const { id, status } = (await booked.json()) as { id: string; status: string };
      expect(status).toBe('Confirmed');
      await setPolicy(request, unit, 'Confirmed', 168);

      // A new booking two days ahead is now inside the notice: refused with the clinic phone.
      const second = free.slots[1] ?? free.slots[0];
      const tooSoon = await request.post('/api/scheduling/me/appointments', {
        headers: auth(patient),
        data: {
          unitId: unit,
          clinicianId: fixture.clinicianId,
          serviceId: fixture.serviceId,
          startsAt: second.startsAt,
        },
      });
      expect(tooSoon.status()).toBe(422);
      const tooSoonBody = (await tooSoon.json()) as { code?: string; unitPhone?: string | null };
      expect(tooSoonBody.code).toBe('self-service-notice');
      expect(tooSoonBody.unitPhone ?? null).not.toBe(undefined);

      await signIn(page, 'paciente@test.com');
      await page.goto('/app/minhas-consultas');
      const card = page.locator('article').filter({ hasText: fixture.serviceName });
      await expect(card.getByText('Confirmada')).toBeVisible();
      await expect(
        card.getByText('Fora do prazo para mudar pelo app. Fale com a clínica.'),
      ).toBeVisible();
      if (tooSoonBody.unitPhone) {
        await expect(card.locator('a[href^="tel:"]')).toBeVisible();
      }
      await expect(card.getByRole('link', { name: 'Remarcar' })).toHaveCount(0);
      await expect(card.getByRole('button', { name: 'Cancelar consulta' })).toHaveCount(0);
      await shoot(page, 'patient-out-of-notice', info);

      // The API agrees: the patient is refused with the notice code.
      const refused = await request.post(`/api/scheduling/me/appointments/${id}/cancel`, {
        headers: auth(patient),
        data: {},
      });
      expect(refused.status()).toBe(422);
      expect(((await refused.json()) as { code?: string }).code).toBe('self-service-notice');

      await cancel(request, await apiToken(request, 'secretaria@test.com'), id);
    } finally {
      await setPolicy(request, unit, 'AwaitingConfirmation', 24);
    }
  });
});

test.describe('unit policy', () => {
  test('admin edits the policy with 0 to 168 validation; secretary does not see it', async ({
    page,
    request,
  }, info) => {
    test.setTimeout(180_000);
    const unit = await adminUnit(request);
    await signIn(page, 'admin@test.com');
    await page.goto(`/app/unidades/${unit}`);
    await page.getByRole('link', { name: 'Política de agenda' }).click();
    await expect(page).toHaveURL(new RegExp(`/app/unidades/${unit}/politica$`));
    await expect(page.getByRole('heading', { name: 'Política de agenda' })).toBeVisible();
    await shoot(page, 'admin-policy', info);
    // With more than one administered unit the admin picks which unit the policy is for.
    const unitSelect = page.getByLabel('Unidade', { exact: true });
    if ((await unitSelect.count()) > 0) {
      await expect(unitSelect).toHaveValue(unit);
    }

    // Seeded 24 h opens as 1 day. Nothing outside 0 to 168 h can be picked.
    if (info.project.name === 'desktop-1280') {
      const amount = page.getByLabel('Quantidade', { exact: true });
      await expect(amount).toHaveValue('1');
      await page.getByLabel('Unidade de tempo').selectOption('hours');
      await amount.fill('200');
      await amount.blur();
      await expect(amount).toHaveValue('168');
      await shoot(page, 'admin-policy-clamped', info);
      await page.getByLabel('Unidade de tempo').selectOption('days');
      await amount.fill('2');
      await amount.blur();
    } else {
      const amount = page.getByRole('listbox', { name: 'Quantidade' });
      await expect(amount.getByRole('option')).toHaveCount(8);
      await amount.getByRole('option', { name: '2', exact: true }).click();
      await expect(amount.getByRole('option', { name: '2', exact: true })).toHaveAttribute(
        'aria-selected',
        'true',
      );
      await shoot(page, 'admin-policy-wheel', info);
    }
    await page.getByText('Fica confirmada na hora').click();
    await page.getByRole('button', { name: 'Salvar' }).click();
    await expect(page.getByText('Política salva.')).toBeVisible();
    const saved = await getJson<{ selfBookingMode: string; minNoticeHours: number }>(
      request,
      await apiToken(request, 'admin@test.com'),
      `/api/scheduling/units/${unit}/policy`,
    );
    expect(saved).toMatchObject({ selfBookingMode: 'Confirmed', minNoticeHours: 48 });
    await shoot(page, 'admin-policy-saved', info);
    await setPolicy(request, unit, 'AwaitingConfirmation', 24);

    await page.context().clearCookies();
    await page.evaluate(() => localStorage.clear());
    await signIn(page, 'secretaria@test.com');
    await page.goto(`/app/unidades/${unit}/politica`);
    await expect(page).not.toHaveURL(/politica/);
  });
});

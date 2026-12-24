import AxeBuilder from '@axe-core/playwright';
import { expect, type APIRequestContext, type Page, test } from '@playwright/test';

/** Dev seed password (back-end/src/Clinical.DevSeed/README.md). Dev/test only. */
const PASSWORD = process.env['E2E_PASSWORD'] ?? 'Password@123';
const SHOTS = process.env['E2E_SHOTS_DIR'] ?? 'e2e/.results';
const AXE_TAGS = ['wcag2a', 'wcag2aa', 'wcag21aa', 'wcag22aa'];
const LOGIN_RETRY_MS = 15_000;

const tokens = new Map<string, string>();

/** The API limits logins per IP (10/min): reuse tokens and wait out a 429. */
async function apiToken(request: APIRequestContext, email: string): Promise<string> {
  const cached = tokens.get(email);
  if (cached) return cached;
  for (let attempt = 0; attempt < 4; attempt++) {
    const response = await request.post('/api/auth/login', { data: { email, password: PASSWORD } });
    if (response.status() === 429) {
      await new Promise((resolve) => setTimeout(resolve, LOGIN_RETRY_MS));
      continue;
    }
    expect(response.ok()).toBe(true);
    const { accessToken } = (await response.json()) as { accessToken: string };
    tokens.set(email, accessToken);
    return accessToken;
  }
  throw new Error(`login rate limited for ${email}`);
}

function auth(token: string) {
  return { Authorization: `Bearer ${token}` };
}

async function getJson<T>(request: APIRequestContext, token: string, url: string): Promise<T> {
  const response = await request.get(url, { headers: auth(token) });
  expect(response.ok(), url).toBe(true);
  return (await response.json()) as T;
}

async function signIn(page: Page, email: string): Promise<void> {
  await page.goto('/entrar');
  for (let attempt = 0; attempt < 4; attempt++) {
    await page.getByLabel('E-mail').fill(email);
    await page.getByLabel('Senha', { exact: true }).fill(PASSWORD);
    await page.getByRole('button', { name: 'Entrar' }).click();
    try {
      await expect(page).toHaveURL(/\/app\//, { timeout: 10_000 });
      return;
    } catch {
      await page.waitForTimeout(LOGIN_RETRY_MS);
    }
  }
  await expect(page).toHaveURL(/\/app\//);
}

/** DS select (ion-select popover): open by its label and pick the option by name. */
async function choose(page: Page, label: string, option: string | RegExp): Promise<void> {
  await page.locator('app-field').filter({ hasText: label }).locator('ion-select').click();
  const popover = page.locator('ion-popover').last();
  await popover.getByRole('radio', { name: option }).click();
  await expect(popover).toBeHidden();
}

/** DS date picker: open the field, go forward to the month of `ymd`, pick the day. */
async function pickDate(page: Page, label: string, ymd: string): Promise<void> {
  await page.getByRole('button', { name: label, exact: true }).click();
  const [year, month] = ymd.split('-').map(Number);
  const today = new Date();
  const hops = (year - today.getFullYear()) * 12 + (month - 1 - today.getMonth());
  for (let i = 0; i < hops; i++) await page.getByRole('button', { name: 'Próximo mês' }).click();
  await page.locator(`[data-date="${ymd}"]`).click();
  // A day is the whole job: the picker closes. Ionic then returns focus to the trigger, so wait.
  await expect(page.locator('ion-modal.picker-sheet, ion-popover.picker-popover')).toBeHidden();
}

async function audit(page: Page, name: string, project: string): Promise<void> {
  for (const theme of ['light', 'dark'] as const) {
    await page.evaluate((dark) => {
      document.documentElement.classList.toggle('ion-palette-dark', dark);
      document.documentElement.classList.toggle('dark', dark);
    }, theme === 'dark');
    await page.waitForTimeout(500);
    await page.screenshot({
      path: `${SHOTS}/agenda-${name}-${project}-${theme}.png`,
      fullPage: true,
    });
    const result = await new AxeBuilder({ page }).withTags(AXE_TAGS).analyze();
    expect(
      result.violations.map(
        (v) => `${v.id}: ${v.help} ${v.nodes.map((n) => n.target).join(' | ')} [${theme}]`,
      ),
    ).toEqual([]);
  }
}

/** Day far ahead and random per run, so reruns never collide on the clinician's slots. */
function futureDay(): string {
  const d = new Date();
  d.setDate(d.getDate() + 30 + Math.floor(Math.random() * 300));
  return d.toISOString().slice(0, 10);
}

interface Fixture {
  unitId: string;
  clinicianId: string;
  serviceId: string;
  serviceName: string;
  patientId: string;
  patientName: string;
  day: string;
}

/** Availability set up through the real API: service, clinician link, working hours, patient. */
async function setUp(request: APIRequestContext): Promise<Fixture> {
  const admin = await apiToken(request, 'admin@test.com');
  const secretary = await apiToken(request, 'secretaria@test.com');
  const clinician = await apiToken(request, 'clinico@test.com');
  const ctx = await getJson<{ activeUnit: { id: string } }>(request, secretary, '/api/me/context');
  const me = await getJson<{ user: { id: string } }>(request, clinician, '/api/me/context');
  const unitId = ctx.activeUnit.id;
  const clinicianId = me.user.id;
  const tag = Math.floor(Math.random() * 1e6);

  const serviceName = `Avaliação E2E ${tag}`;
  const service = await request.post('/api/catalog/services', {
    headers: auth(admin),
    data: { name: serviceName, durationMinutes: 30, price: 150 },
  });
  expect(service.status()).toBe(201);
  const { id: serviceId } = (await service.json()) as { id: string };
  const link = await request.put(`/api/catalog/services/${serviceId}/clinicians`, {
    headers: auth(admin),
    data: { unitId, clinicianIds: [clinicianId] },
  });
  expect(link.ok()).toBe(true);

  const ranges = [0, 1, 2, 3, 4, 5, 6].map((dayOfWeek) => ({
    dayOfWeek,
    start: '08:00',
    end: '12:00',
  }));
  // The clinician edits their own hours (admin's active unit may be another one).
  const hours = await request.put('/api/scheduling/working-hours', {
    headers: auth(clinician),
    data: { unitId, clinicianId, ranges },
  });
  expect(hours.ok(), await hours.text()).toBe(true);

  const patientName = `Paciente Agenda ${tag}`;
  const cpfBase = String(100_000_000 + tag)
    .split('')
    .map(Number);
  const digit = (list: number[]) => {
    const sum = list.reduce((acc, n, i) => acc + n * (list.length + 1 - i), 0);
    const rest = (sum * 10) % 11;
    return rest === 10 ? 0 : rest;
  };
  const d1 = digit(cpfBase);
  const cpf = [...cpfBase, d1, digit([...cpfBase, d1])].join('');
  const patient = await request.post('/api/patients', {
    headers: auth(secretary),
    data: {
      fullName: patientName,
      socialName: null,
      cpf,
      birthDate: '1990-05-10',
      email: null,
      mobile: `119${String(10_000_000 + tag).slice(-8)}`,
      address: null,
      guardianPatientId: null,
    },
  });
  expect(patient.status(), await patient.text()).toBe(201);
  const { id: patientId } = (await patient.json()) as { id: string };

  return { unitId, clinicianId, serviceId, serviceName, patientId, patientName, day: futureDay() };
}

async function slots(request: APIRequestContext, f: Fixture, day: string): Promise<string[]> {
  const token = await apiToken(request, 'secretaria@test.com');
  const { slots: list } = await getJson<{ slots: { startsAt: string }[] }>(
    request,
    token,
    `/api/scheduling/availability?unitId=${f.unitId}&clinicianId=${f.clinicianId}&serviceId=${f.serviceId}&from=${day}&to=${day}`,
  );
  return list.map((s) => s.startsAt);
}

async function cancel(request: APIRequestContext, token: string, id: string): Promise<void> {
  const response = await request.post(`/api/scheduling/appointments/${id}/cancel`, {
    headers: auth(token),
    data: { cancelledBy: 'clinic', reason: 'Limpeza do teste' },
  });
  expect(response.ok(), await response.text()).toBe(true);
}

test.describe('Agenda ponta a ponta', () => {
  let f: Fixture;

  test.beforeAll(async ({ request }) => {
    f = await setUp(request);
  });

  test('disponibilidade vem do expediente cadastrado', async ({ request }) => {
    const free = await slots(request, f, f.day);
    // 08:00-12:00 with 30 min service: 8 slots.
    expect(free).toHaveLength(8);
  });

  test('secretario marca, remarca e cancela pela tela', async ({ page, request }, info) => {
    await signIn(page, 'secretaria@test.com');
    await page.goto('/app/agenda/nova');
    await page.locator('#patient-q').fill(f.patientName.slice(0, 20));
    await page.getByRole('button', { name: new RegExp(f.patientName) }).click();
    await choose(page, 'Serviço', new RegExp(f.serviceName));
    await choose(page, 'Profissional', /Camila Rocha/);
    // Wait for the chosen day's slots: the wheel of the default day would book the wrong date.
    const daySlots = page.waitForResponse(
      (r) => r.url().includes('/api/scheduling/availability') && r.url().includes(`from=${f.day}`),
    );
    await pickDate(page, 'Data', f.day);
    await daySlots;
    if (info.project.name === 'mobile-360') {
      const hour = page.getByRole('listbox', { name: 'Hora' });
      await expect(hour.getByRole('option', { selected: true })).toHaveText('08');
      await hour.focus();
      await page.keyboard.press('ArrowDown');
      await expect(hour.getByRole('option', { selected: true })).toHaveText('09');
    } else {
      const time = page.getByRole('combobox', { name: 'Horário' });
      await expect(time).toHaveValue('08:00');
      await time.fill('0900');
      await expect(time).toHaveValue('09:00');
    }
    await audit(page, 'nova', info.project.name);
    if (info.project.name === 'mobile-360')
      await page.getByRole('button', { name: 'Marcar consulta' }).click();
    // Desktop: Enter in the time field submits the form (button lives in the footer).
    else await page.getByRole('combobox', { name: 'Horário' }).press('Enter');

    await expect(page).toHaveURL(/\/app\/agenda\/[0-9a-f-]{36}/);
    const id = page.url().split('/').pop()!.split('?')[0];
    const context = page.getByRole('region', { name: 'Dados da consulta' });
    await expect(context).toContainText(f.patientName);
    await expect(context).toContainText('Agendada');
    // The day was picked as dd/mm/aaaa, so the booked time is 09:00 on that day.
    expect(await slots(request, f, f.day)).toHaveLength(7);
    await audit(page, 'detalhe', info.project.name);

    const sameDay = page.waitForResponse((r) => r.url().includes(`from=${f.day}`));
    await page.getByRole('button', { name: 'Remarcar', exact: true }).click();
    await sameDay;
    await page
      .getByRole('list', { name: 'Horários livres' })
      .getByRole('button', { name: '10:30' })
      .click();
    await page.getByRole('button', { name: 'Remarcar', exact: true }).last().click();
    await expect(page.getByText('Consulta remarcada.')).toBeVisible();

    const secretary = await apiToken(request, 'secretaria@test.com');
    const moved = await getJson<{ startsAt: string; status: string }>(
      request,
      secretary,
      `/api/scheduling/appointments/${id}`,
    );
    expect(moved.status).toBe('AwaitingConfirmation');
    expect(moved.startsAt.slice(0, 10)).toBe(f.day);
    expect(await slots(request, f, f.day)).not.toContain(moved.startsAt);

    await page.getByRole('button', { name: 'Cancelar', exact: true }).click();
    await page.getByRole('button', { name: 'Sim, cancelar' }).click();
    await page.getByLabel('Motivo do cancelamento').fill('Paciente pediu para desmarcar');
    await page.getByRole('button', { name: 'Cancelar consulta' }).last().click();
    await expect(page.getByText('Consulta cancelada.')).toBeVisible();
    expect(await slots(request, f, f.day)).toHaveLength(8);
  });

  test('conflito: mesmo horario duas vezes devolve 409', async ({ request }) => {
    const token = await apiToken(request, 'secretaria@test.com');
    const [first] = await slots(request, f, f.day);
    const body = {
      unitId: f.unitId,
      clinicianId: f.clinicianId,
      patientId: f.patientId,
      serviceId: f.serviceId,
      startsAt: first,
      confirmed: false,
    };
    const [a, b] = await Promise.all([
      request.post('/api/scheduling/appointments', { headers: auth(token), data: body }),
      request.post('/api/scheduling/appointments', { headers: auth(token), data: body }),
    ]);
    expect([a.status(), b.status()].sort()).toEqual([201, 409]);
    const created = (await (a.status() === 201 ? a : b).json()) as { id: string };
    await cancel(request, token, created.id);
  });

  test('clinico ve a propria agenda; outra organizacao nao ve nada', async ({
    page,
    request,
  }, info) => {
    const secretary = await apiToken(request, 'secretaria@test.com');
    const [first] = await slots(request, f, f.day);
    const created = await request.post('/api/scheduling/appointments', {
      headers: auth(secretary),
      data: {
        unitId: f.unitId,
        clinicianId: f.clinicianId,
        patientId: f.patientId,
        serviceId: f.serviceId,
        startsAt: first,
        confirmed: true,
      },
    });
    expect(created.status()).toBe(201);
    const { id } = (await created.json()) as { id: string };

    const other = await apiToken(request, 'admin2@test.com');
    expect(
      (await request.get(`/api/scheduling/appointments/${id}`, { headers: auth(other) })).status(),
    ).toBe(404);
    const otherList = await request.get(
      `/api/scheduling/appointments?unitId=${f.unitId}&clinicianId=${f.clinicianId}&from=${f.day}T00:00:00Z&to=${f.day}T23:59:59Z`,
      { headers: auth(other) },
    );
    if (otherList.ok()) {
      const items = (await otherList.json()) as { id: string }[];
      expect(items.map((i) => i.id)).not.toContain(id);
    } else {
      expect([400, 403, 404]).toContain(otherList.status());
    }

    await signIn(page, 'clinico@test.com');
    await page.goto(`/app/agenda/${id}`);
    const context = page.getByRole('region', { name: 'Dados da consulta' });
    await expect(context).toContainText(f.patientName);
    await expect(context).toContainText('Confirmada');
    // Clinical role: status actions in the bottom bar, clinical links in the middle.
    const bar = page.getByRole('group', { name: 'Ações da consulta' });
    await expect(bar.locator('ion-button')).toHaveText(['Falta', 'Marcar realizada']);
    await expect(page.getByRole('link', { name: 'Prontuário' })).toBeVisible();
    await page.goto('/app/minha-agenda');
    await expect(page.getByRole('heading', { name: 'Minha agenda' })).toBeVisible();
    await audit(page, 'minha', info.project.name);
    if (info.project.name === 'mobile-360') {
      // Opened from Minha agenda the detail keeps that tab active and back returns to it.
      await page.goto(`/app/minha-agenda/${id}`);
      await expect(page.getByRole('region', { name: 'Dados da consulta' })).toBeVisible();
      await expect(page.locator('ion-tab-button.tab-selected')).toHaveAttribute(
        'tab',
        'minha-agenda',
      );
      await page.getByRole('link', { name: 'Voltar' }).click();
      await expect(page).toHaveURL(/\/app\/minha-agenda(\?|$)/);
    }

    await cancel(request, secretary, id);
  });

  test('nova consulta: data em dd/mm/aaaa e a roda so oferece horarios livres', async ({
    page,
    request,
  }, info) => {
    await signIn(page, 'secretaria@test.com');
    await page.goto('/app/agenda/nova');
    await choose(page, 'Serviço', new RegExp(f.serviceName));
    await choose(page, 'Profissional', /Camila Rocha/);
    await pickDate(page, 'Data', f.day);
    const [y, m, d] = f.day.split('-');
    await expect(page.getByRole('button', { name: 'Data', exact: true })).toContainText(
      `${d}/${m}/${y}`,
    );
    await expect(page.locator('input[type="date"]')).toHaveCount(0);
    await expect(page.locator('select')).toHaveCount(0);

    // Free times come straight from the API: hours 08..11, half-hour steps.
    const free = (await slots(request, f, f.day)).length;
    expect(free).toBeGreaterThan(0);
    if (info.project.name !== 'mobile-360') {
      // Desktop: typed HH:mm with the same free times as a list, never a roller.
      await expect(page.getByRole('listbox', { name: 'Hora' })).toHaveCount(0);
      const time = page.getByRole('combobox', { name: 'Horário' });
      await time.fill('');
      await expect(
        page.getByRole('listbox', { name: 'Horários livres' }).getByRole('option'),
      ).toHaveCount(free);
      await time.fill('0745');
      await expect(page.getByRole('alert')).toContainText('Horário indisponível');
      await time.fill('1030');
      await expect(time).toHaveValue('10:30');
      await expect(time).toHaveAttribute('aria-invalid', 'false');
      await audit(page, 'campo-hora', info.project.name);
      return;
    }
    const hours = page.getByRole('listbox', { name: 'Hora' }).getByRole('option');
    await expect(hours).toHaveText(['08', '09', '10', '11']);
    await expect(page.getByRole('listbox', { name: 'Minuto' }).getByRole('option')).toHaveText([
      '00',
      '30',
    ]);
    await audit(page, 'roda', info.project.name);
  });

  test('barra inferior: abas de largura igual no celular', async ({ page }, info) => {
    test.skip(info.project.name !== 'mobile-360', 'bottom bar exists below 992 px');
    await signIn(page, 'secretaria@test.com');
    await page.goto('/app/agenda');
    const tabs = page.locator('ion-tab-bar ion-tab-button');
    await expect(tabs.first()).toBeVisible();
    const widths = await tabs.evaluateAll((els) =>
      els.map((e) => Math.round(e.getBoundingClientRect().width)),
    );
    expect(new Set(widths).size).toBe(1);
    const heights = await tabs.evaluateAll((els) =>
      els.map((e) => e.getBoundingClientRect().height),
    );
    for (const h of heights) expect(h).toBeGreaterThanOrEqual(44);
  });

  test('agenda 360: linha de controles usa a largura toda', async ({ page }, info) => {
    test.skip(info.project.name !== 'mobile-360', 'full-width rule is for phones');
    await signIn(page, 'clinico@test.com');
    await page.goto('/app/agenda');
    const main = await page.locator('main.app-page').boundingBox();
    const prev = await page.getByRole('button', { name: 'Anterior' }).boundingBox();
    const next = await page.getByRole('button', { name: 'Próximo' }).boundingBox();
    const seg = await page.locator('app-segmented').boundingBox();
    const pad = 20;
    expect(prev!.x - main!.x).toBeLessThan(pad);
    expect(main!.x + main!.width - (next!.x + next!.width)).toBeLessThan(pad);
    expect(seg!.width).toBeGreaterThan(main!.width - 2 * pad - 2);
  });

  test('nova consulta: Trocar na borda direita, chevron do select na direita', async ({ page }) => {
    await signIn(page, 'secretaria@test.com');
    await page.goto('/app/agenda/nova');
    await page.locator('#patient-q').fill(f.patientName.slice(0, 20));
    await page.locator('.results button').first().click();
    const row = await page.locator('.patient').boundingBox();
    const change = await page.getByRole('button', { name: 'Trocar', exact: true }).boundingBox();
    expect(row!.x + row!.width - (change!.x + change!.width)).toBeLessThan(2);
    await choose(page, 'Serviço', new RegExp(f.serviceName));
    await choose(page, 'Profissional', /Camila Rocha/);
    const select = page
      .locator('app-field')
      .filter({ hasText: 'Profissional' })
      .locator('ion-select');
    const box = await select.boundingBox();
    const icon = await select.evaluate((el) => {
      const r = el.shadowRoot!.querySelector('[part="icon"]')!.getBoundingClientRect();
      return r.x + r.width;
    });
    expect(box!.x + box!.width - icon).toBeLessThan(24);
  });

  test('nova consulta 360: acoes visiveis acima da tab bar', async ({ page }, info) => {
    test.skip(info.project.name !== 'mobile-360', 'tab bar exists below 992 px');
    await signIn(page, 'secretaria@test.com');
    await page.goto('/app/agenda/nova');
    const save = page.getByRole('button', { name: 'Marcar consulta' });
    const cancel = page
      .getByRole('link', { name: 'Cancelar' })
      .or(page.getByRole('button', { name: 'Cancelar' }));
    await expect(save).toBeVisible();
    const tabs = await page.locator('ion-tab-bar').boundingBox();
    for (const b of [await save.boundingBox(), await cancel.first().boundingBox()]) {
      expect(b!.height).toBeGreaterThanOrEqual(44);
      expect(b!.y + b!.height).toBeLessThanOrEqual(tabs!.y + 1);
    }
  });
});

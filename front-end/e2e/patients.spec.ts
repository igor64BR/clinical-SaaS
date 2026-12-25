import AxeBuilder from '@axe-core/playwright';
import { expect, type APIRequestContext, type Page, test } from '@playwright/test';

/** Dev seed password (back-end/src/Clinical.DevSeed/README.md). Dev/test only. */
const PASSWORD = process.env['E2E_PASSWORD'] ?? 'Password@123';
const SHOTS = process.env['E2E_SHOTS_DIR'] ?? 'e2e/.results';
const AXE_TAGS = ['wcag2a', 'wcag2aa', 'wcag21aa', 'wcag22aa'];
const THEMES = ['light', 'dark'] as const;

/** Valid CPF from 9 digits (check digits computed). */
function cpfFrom(seed: number): string {
  const base = String(seed).padStart(9, '0').slice(-9).split('').map(Number);
  if (new Set(base).size === 1) base[8] = (base[8] + 1) % 10;
  const digit = (list: number[]) => {
    const sum = list.reduce((acc, n, i) => acc + n * (list.length + 1 - i), 0);
    const rest = (sum * 10) % 11;
    return rest === 10 ? 0 : rest;
  };
  const d1 = digit(base);
  const d2 = digit([...base, d1]);
  return [...base, d1, d2].join('');
}

function unique(): number {
  return Math.floor(Math.random() * 900_000_000) + 100_000_000;
}

function mobile(): string {
  return `119${String(Math.floor(Math.random() * 90_000_000) + 10_000_000)}`;
}

function birthYearsAgo(years: number): string {
  const d = new Date();
  d.setFullYear(d.getFullYear() - years);
  d.setDate(d.getDate() - 30);
  return d.toISOString().slice(0, 10);
}

/** Same date typed in the form (dd/mm/aaaa mask). */
function birthBrYearsAgo(years: number): string {
  const [y, m, d] = birthYearsAgo(years).split('-');
  return `${d}${m}${y}`;
}

function maskCpf(cpf: string): string {
  return cpf.replace(/(\d{3})(\d{3})(\d{3})(\d{2})/, '$1.$2.$3-$4');
}

const tokens = new Map<string, { token: string; at: number }>();
const TOKEN_TTL_MS = 10 * 60_000;
const LOGIN_RETRY_MS = 15_000;

/** The API limits logins per IP (10/min): reuse tokens and wait out a 429 instead of failing. */
async function apiToken(request: APIRequestContext, email: string): Promise<string> {
  const cached = tokens.get(email);
  if (cached && Date.now() - cached.at < TOKEN_TTL_MS) return cached.token;
  for (let attempt = 0; attempt < 4; attempt++) {
    const response = await request.post('/api/auth/login', {
      data: { email, password: PASSWORD },
    });
    if (response.status() === 429) {
      await new Promise((resolve) => setTimeout(resolve, LOGIN_RETRY_MS));
      continue;
    }
    expect(response.ok()).toBe(true);
    const body = (await response.json()) as { accessToken: string };
    tokens.set(email, { token: body.accessToken, at: Date.now() });
    return body.accessToken;
  }
  throw new Error(`login rate limited for ${email}`);
}

interface Created {
  id: string;
  name: string;
  cpf: string;
  mobile: string;
}

/** Test data goes through the real API (no seed change, no mock). */
async function createPatient(
  request: APIRequestContext,
  token: string,
  data: { name: string; years: number; social?: string; guardianPatientId?: string },
): Promise<Created> {
  const cpf = cpfFrom(unique());
  const phone = mobile();
  const response = await request.post('/api/patients', {
    headers: { Authorization: `Bearer ${token}` },
    data: {
      fullName: data.name,
      socialName: data.social ?? null,
      cpf,
      birthDate: birthYearsAgo(data.years),
      email: null,
      mobile: phone,
      address: null,
      guardianPatientId: data.guardianPatientId ?? null,
    },
  });
  expect(response.status()).toBe(201);
  const body = (await response.json()) as { id: string };
  return { id: body.id, name: data.name, cpf, mobile: phone };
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
      // Login rate limit (429) keeps the user on /entrar: wait for the window and retry.
      await page.waitForTimeout(LOGIN_RETRY_MS);
    }
  }
  await expect(page).toHaveURL(/\/app\//);
}

async function screenshot(page: Page, name: string, project: string, theme: string): Promise<void> {
  await page.waitForTimeout(600);
  const size = page.viewportSize();
  const height = await page.evaluate(() => {
    const scroller = document
      .querySelector('ion-router-outlet .ion-page:not(.ion-page-hidden) ion-content, ion-content')
      ?.shadowRoot?.querySelector('.inner-scroll');
    return scroller?.scrollHeight ?? 0;
  });
  if (size && height > size.height) {
    await page.setViewportSize({ width: size.width, height: Math.min(height + 140, 8000) });
    await page.waitForTimeout(200);
  }
  await page.screenshot({ path: `${SHOTS}/${name}-${project}-${theme}.png` });
  if (size) await page.setViewportSize(size);
}

async function audit(page: Page, name: string, project: string, theme: string): Promise<void> {
  await screenshot(page, name, project, theme);
  const { violations } = await new AxeBuilder({ page }).withTags(AXE_TAGS).analyze();
  expect(
    violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.target.join(' ')).join(' | ')}`),
  ).toEqual([]);
}

async function search(page: Page, term: string): Promise<void> {
  await page.getByLabel('Buscar paciente').fill(term);
}

test('secretary registers a minor, registering the guardian on the spot', async ({ page }) => {
  const stamp = Date.now();
  const guardianName = `Responsavel E2E ${stamp}`;
  const minorName = `Menor E2E ${stamp}`;
  await signIn(page, 'secretaria@test.com');
  await page.goto('/app/pacientes');
  await page
    .getByRole('link', { name: 'Novo paciente' })
    .or(page.getByRole('button', { name: 'Novo paciente' }))
    .first()
    .click();
  await expect(page.getByRole('heading', { name: 'Novo paciente', level: 1 })).toBeVisible();

  await page.getByLabel('Nome completo').fill(minorName);
  await page.getByLabel('CPF', { exact: false }).first().fill(cpfFrom(unique()));
  await page.getByLabel('Celular').fill(mobile());
  await page.getByLabel('Data de nascimento').pressSequentially(birthBrYearsAgo(9));

  // Minor: the guardian tab appears; saving without one opens it with the error.
  await expect(page.getByRole('tab', { name: 'Responsável' })).toBeVisible();
  await page.getByRole('button', { name: 'Salvar' }).click();
  await expect(page.getByRole('tab', { name: /Responsável/ })).toHaveAttribute(
    'aria-selected',
    'true',
  );
  await expect(page.getByText('Escolha o responsável legal para salvar.')).toBeVisible();

  // Register the guardian in the overlay; it comes back selected.
  await page.getByRole('button', { name: 'Cadastrar responsável' }).click();
  const overlay = page.locator('ion-modal').filter({ visible: true }).last();
  await overlay.getByLabel('Nome completo').fill(guardianName);
  await overlay.getByLabel('CPF', { exact: false }).first().fill(cpfFrom(unique()));
  await overlay.getByLabel('Celular').fill(mobile());
  await overlay.getByLabel('Data de nascimento').pressSequentially(birthBrYearsAgo(40));
  await overlay.getByRole('button', { name: 'Salvar' }).click();
  await expect(
    page.getByRole('region', { name: 'Responsável legal' }).getByText(guardianName),
  ).toBeVisible();

  await page.getByRole('button', { name: 'Salvar' }).last().click();
  await expect(page.getByRole('heading', { name: minorName, level: 1 })).toBeVisible();
  await expect(page.getByText('Documento pendente')).toBeVisible();

  // One tap + confirmation turns the badge into "conferido".
  await page.getByRole('button', { name: 'Conferir documento' }).click();
  await page.getByRole('button', { name: 'Conferir', exact: true }).click();
  await expect(page.getByText('Documento conferido', { exact: true })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Remover' })).toHaveCount(0);
});

test('clinician cannot correct CPF; secretary can, with confirmation', async ({
  page,
  request,
  browser,
}) => {
  const token = await apiToken(request, 'secretaria@test.com');
  const created = await createPatient(request, token, { name: `Cpf E2E ${Date.now()}`, years: 35 });

  await signIn(page, 'clinico@test.com');
  await page.goto(`/app/pacientes/${created.id}`);
  await expect(page.getByRole('heading', { name: created.name, level: 1 })).toBeVisible();
  // Phone is a link-like trigger: no loose call/WhatsApp icons, no "Corrigir CPF" button.
  await expect(page.getByRole('link', { name: 'Ligar para o paciente' })).toHaveCount(0);
  await expect(page.getByRole('button', { name: 'Corrigir CPF', exact: true })).toHaveCount(0);
  await expect(page.getByRole('button', { name: 'Corrigir CPF do paciente' })).toHaveCount(0);
  await expect(page.getByRole('link', { name: 'Editar nascimento do paciente' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Editar celular do paciente' })).toBeVisible();
  await expect(page.getByText(maskCpf(created.cpf))).toBeVisible();

  // Fresh context: the secretary session must not share cookies with the clinician.
  const secretaryContext = await browser.newContext({
    locale: 'pt-BR',
    viewport: page.viewportSize() ?? undefined,
  });
  const secretary = await secretaryContext.newPage();
  await signIn(secretary, 'secretaria@test.com');
  await secretary.goto(`/app/pacientes/${created.id}`);
  const newCpf = cpfFrom(unique());
  await secretary.getByRole('button', { name: 'Corrigir CPF do paciente' }).click();
  await secretary
    .locator('ion-modal')
    .filter({ visible: true })
    .last()
    .getByLabel('CPF correto')
    .fill(newCpf);
  await secretary.getByRole('button', { name: 'Continuar' }).click();
  await secretary.getByRole('button', { name: 'Trocar CPF' }).click();
  await expect(secretary.getByText('CPF corrigido.')).toBeVisible();
  await expect(secretary.getByText(maskCpf(newCpf))).toBeVisible();
});

test('search by name, CPF and phone; term stays in the URL', async ({ page, request }) => {
  const token = await apiToken(request, 'secretaria@test.com');
  const stamp = Date.now();
  const created = await createPatient(request, token, {
    name: `Busca Zeferino ${stamp}`,
    years: 28,
    social: `Zé ${stamp}`,
  });

  await signIn(page, 'secretaria@test.com');
  await page.goto('/app/pacientes');
  // Empty term lists the most recent patients, newest first.
  await expect(page.getByRole('heading', { name: 'Mais recentes' })).toBeVisible();
  const row = page.getByRole('button', { name: new RegExp(`Zé ${stamp}`) }).first();
  await expect(row).toBeVisible();

  await search(page, `Zeferino ${stamp}`);
  await expect(row).toBeVisible();
  await expect(page).toHaveURL(/q=Zeferino/);

  await search(page, maskCpf(created.cpf));
  await expect(row).toBeVisible();
  await search(page, created.cpf);
  await expect(row).toBeVisible();

  await search(
    page,
    `(${created.mobile.slice(0, 2)}) ${created.mobile.slice(2, 7)}-${created.mobile.slice(7)}`,
  );
  await expect(row).toBeVisible();
  await search(page, created.mobile);
  await expect(row).toBeVisible();

  await search(page, 'ZZZ nada encontrado 000');
  await expect(page.getByText('Nenhum paciente encontrado')).toBeVisible();

  // Reload keeps the term.
  await search(page, `Zeferino ${stamp}`);
  await expect(page).toHaveURL(/q=Zeferino/);
  await page.reload();
  await expect(page.getByLabel('Buscar paciente')).toHaveValue(`Zeferino ${stamp}`);
  await row.click();
  await expect(page.getByRole('heading', { name: `Zé ${stamp}`, level: 1 })).toBeVisible();
});

test('sees duplicate CPF as a field error without the number', async ({ page, request }) => {
  const token = await apiToken(request, 'secretaria@test.com');
  const existing = await createPatient(request, token, {
    name: `Dup E2E ${Date.now()}`,
    years: 50,
  });
  await signIn(page, 'secretaria@test.com');
  await page.goto('/app/pacientes/novo');
  await page.getByLabel('Nome completo').fill('Outra Pessoa');
  await page.getByLabel('CPF').first().fill(existing.cpf);
  await page.getByLabel('Celular').fill(mobile());
  await page.getByLabel('Data de nascimento').pressSequentially(birthBrYearsAgo(30));
  await page.getByRole('button', { name: 'Salvar' }).click();
  await expect(page.getByText(/já está cadastrado/)).toBeVisible();
  await expect(page.getByLabel('Nome completo')).toHaveValue('Outra Pessoa');
  await expect(page.locator('app-field-error')).not.toContainText(existing.cpf);
});

async function expectMenuInsideViewport(page: import('@playwright/test').Page): Promise<void> {
  const link = await page.getByRole('button', { name: /^\(\d{2}\) / }).boundingBox();
  const menu = await page.getByRole('menu').boundingBox();
  const viewport = page.viewportSize();
  expect(link && menu && viewport).toBeTruthy();
  expect(menu!.x).toBeGreaterThanOrEqual(0);
  expect(menu!.y).toBeGreaterThanOrEqual(0);
  expect(menu!.x + menu!.width).toBeLessThanOrEqual(viewport!.width);
  expect(menu!.y + menu!.height).toBeLessThanOrEqual(viewport!.height);
  // anchored right below the link, left-aligned with it
  // (unless it would cross the right edge: then collision detection shifts it left)
  if (link!.x + menu!.width <= viewport!.width - 8)
    expect(Math.abs(menu!.x - link!.x)).toBeLessThanOrEqual(1);
  else expect(menu!.x + menu!.width).toBeLessThanOrEqual(viewport!.width - 7);
  expect(menu!.y).toBeGreaterThanOrEqual(link!.y + link!.height - 1);
  expect(menu!.y - (link!.y + link!.height)).toBeLessThanOrEqual(12);
}

test('phone opens the contact menu: action sheet on touch, anchored menu on desktop', async ({
  page,
  request,
}, info) => {
  const token = await apiToken(request, 'secretaria@test.com');
  const created = await createPatient(request, token, {
    name: `Fone E2E ${Date.now()}`,
    years: 41,
  });
  await signIn(page, 'secretaria@test.com');
  await page.goto(`/app/pacientes/${created.id}`);
  await page.getByRole('button', { name: /^\(\d{2}\) / }).click();

  if (info.project.name === 'mobile-360') {
    const sheet = page.locator('ion-action-sheet');
    await expect(sheet.getByRole('button', { name: 'Ligar' })).toBeVisible();
    await expect(sheet.getByRole('button', { name: 'Enviar WhatsApp' })).toBeVisible();
    await expect(page.getByRole('menuitem')).toHaveCount(0);
    return;
  }
  await expect(page.getByRole('menuitem', { name: 'Ligar' })).toHaveAttribute(
    'href',
    /^tel:\+55\d+$/,
  );
  await expect(page.getByRole('menuitem', { name: 'Enviar WhatsApp' })).toHaveAttribute(
    'href',
    /^https:\/\/wa\.me\/55\d+$/,
  );
  await expect(page.getByRole('menuitem', { name: 'Copiar número' })).toBeVisible();
  await expectMenuInsideViewport(page);
  await page.keyboard.press('Escape');
  await page.setViewportSize({ width: 1024, height: 768 });
  await page.getByRole('button', { name: /^\(\d{2}\) / }).click();
  await expectMenuInsideViewport(page);
  await page.keyboard.press('Escape');
  await expect(page.getByRole('menu')).toHaveCount(0);
});

test('form tabs: error in a hidden tab flags it and focus goes to the first invalid field', async ({
  page,
}) => {
  await signIn(page, 'secretaria@test.com');
  await page.goto('/app/pacientes/novo');
  await expect(page.getByRole('tab', { name: 'Dados pessoais' })).toHaveAttribute(
    'aria-selected',
    'true',
  );
  await page.getByRole('tab', { name: 'Endereço' }).click();
  await page.getByLabel('CEP').fill('123');
  await page.getByRole('button', { name: 'Salvar' }).click();

  // Name is empty and sits first: Dados pessoais opens with focus there; Endereço stays flagged.
  await expect(page.getByRole('tab', { name: /Dados pessoais/ })).toHaveAttribute(
    'aria-selected',
    'true',
  );
  await expect(page.getByLabel('Nome completo')).toBeFocused();
  await expect(page.getByRole('tab', { name: 'Endereço com erro' })).toBeVisible();
  await page.getByRole('tab', { name: /Dados pessoais/ }).press('ArrowRight');
  await expect(page.getByRole('tab', { name: /Endereço/ })).toHaveAttribute(
    'aria-selected',
    'true',
  );
  await expect(page.getByLabel('CEP')).toBeVisible();
});

for (const theme of THEMES) {
  test(`patients screens pass axe and are captured, tema ${theme}`, async ({
    page,
    request,
  }, info) => {
    test.slow(); // axe runs several times on a dev server
    await page.emulateMedia({ colorScheme: theme });
    const project = info.project.name;
    const token = await apiToken(request, 'secretaria@test.com');
    const stamp = Date.now();
    const guardian = await createPatient(request, token, { name: `Mae Axe ${stamp}`, years: 38 });
    const minor = await createPatient(request, token, {
      name: `Filho Axe ${stamp}`,
      years: 8,
      social: `Dudu ${stamp}`,
      guardianPatientId: guardian.id,
    });

    await signIn(page, 'secretaria@test.com');
    await page.goto('/app/pacientes');
    await expect(page.getByRole('heading', { name: 'Pacientes', level: 1 })).toBeVisible();
    await audit(page, 'patients-empty', project, theme);

    await search(page, `Axe ${stamp}`);
    await expect(
      page.getByRole('button', { name: new RegExp(`Dudu ${stamp}`) }).first(),
    ).toBeVisible();
    await audit(page, 'patients-list', project, theme);

    await page
      .getByRole('button', { name: new RegExp(`Dudu ${stamp}`) })
      .first()
      .click();
    await expect(page.getByRole('heading', { name: `Dudu ${stamp}`, level: 1 })).toBeVisible();
    await expect(page.getByText('Documento pendente')).toBeVisible();
    await audit(page, 'patient-detail-minor', project, theme);

    await page.getByRole('button', { name: /^\(\d{2}\) / }).click();
    await page.waitForTimeout(400);
    await audit(page, 'patient-detail-phone-menu', project, theme);
    if (project === 'mobile-360') await page.getByRole('button', { name: 'Cancelar' }).click();
    else await page.keyboard.press('Escape');

    await page.goto('/app/pacientes/novo');
    await page.getByLabel('Data de nascimento').pressSequentially(birthBrYearsAgo(7));
    await page.getByRole('button', { name: 'Salvar' }).click();
    await expect(page.getByText('Preencha este campo.').first()).toBeVisible();
    await audit(page, 'patient-form-minor-errors', project, theme);
    await page.getByRole('tab', { name: /Endereço/ }).click();
    await audit(page, 'patient-form-address-tab', project, theme);

    await page.goto(`/app/pacientes/${minor.id}/editar`);
    await expect(page.getByLabel('Nome completo')).toHaveValue(minor.name);
    await audit(page, 'patient-form-edit', project, theme);
  });
}

for (const theme of THEMES) {
  test(`minor whose guardian was erased shows the needs-guardian warning, tema ${theme}`, async ({
    page,
    request,
  }, info) => {
    await page.emulateMedia({ colorScheme: theme });
    const project = info.project.name;
    const token = await apiToken(request, 'secretaria@test.com');
    const stamp = Date.now();
    const guardian = await createPatient(request, token, { name: `Mae Elim ${stamp}`, years: 40 });
    const minor = await createPatient(request, token, {
      name: `Filho Elim ${stamp}`,
      years: 9,
      guardianPatientId: guardian.id,
    });
    // Erasing the guardian leaves the minor flagged (RN-37); simulate that response here.
    await page.route(`**/api/patients/${minor.id}`, async (route) => {
      if (route.request().method() !== 'GET') return route.continue();
      const response = await route.fetch();
      const body = (await response.json()) as Record<string, unknown>;
      await route.fulfill({ response, json: { ...body, guardians: [], needsGuardian: true } });
    });

    await signIn(page, 'secretaria@test.com');
    await page.goto(`/app/pacientes/${minor.id}`);
    await expect(page.getByTestId('needs-guardian')).toContainText('eliminação LGPD', {
      timeout: 30_000,
    });
    await audit(page, 'patient-detail-needs-guardian', project, theme);
  });
}

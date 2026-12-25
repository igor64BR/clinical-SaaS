import AxeBuilder from '@axe-core/playwright';
import {
  expect as baseExpect,
  type APIRequestContext,
  type Browser,
  type Page,
  test,
} from '@playwright/test';
import { apiToken, auth, signIn } from './support';

/** The dev server compiles on demand and several runs share the machine: wait longer than the default. */
const expect = baseExpect.configure({ timeout: 45_000 });
const SHOTS = process.env['E2E_SHOTS_DIR'] ?? 'e2e/.results';
const AXE_TAGS = ['wcag2a', 'wcag2aa', 'wcag21aa', 'wcag22aa'];
const THEMES = ['light', 'dark'] as const;

interface QueueItem {
  id: string;
  type: string;
  status: string;
  patientName: string;
}

/** Captures the screen in both themes (name-project-theme.png) and checks axe on each. */
async function shoot(page: Page, name: string, project: string): Promise<void> {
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
    if (size && height > size.height) {
      await page.setViewportSize({ width: size.width, height: Math.min(height + 140, 8000) });
      await page.waitForTimeout(200);
    }
    await page.screenshot({ path: `${SHOTS}/${name}-${project}-${theme}.png` });
    if (size) await page.setViewportSize(size);
    const { violations } = await new AxeBuilder({ page }).withTags(AXE_TAGS).analyze();
    expect(
      violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.target.join(' ')).join(' | ')}`),
      `${name} ${theme}`,
    ).toEqual([]);
  }
  await page.emulateMedia({ colorScheme: 'light' });
}

async function openQueue(
  request: APIRequestContext,
  token: string,
  status: string,
): Promise<QueueItem[]> {
  const response = await request.get(`/api/privacy-requests?status=${status}&pageSize=100`, {
    headers: auth(token),
  });
  expect(response.ok()).toBe(true);
  return ((await response.json()) as { items: QueueItem[] }).items;
}

/** Closes leftovers of earlier runs so the buttons of the holder are enabled again. */
async function closeOpenOfPatient(request: APIRequestContext, name: string): Promise<void> {
  const token = await apiToken(request, 'secretaria@test.com');
  for (const item of await openQueue(request, token, 'open')) {
    if (item.patientName !== name || item.type === 'erasure') continue;
    const response = await request.post(`/api/privacy-requests/${item.id}/resolve`, {
      headers: auth(token),
      data: { response: 'Encerrado pela preparação do teste.', confirm: null },
    });
    expect(response.ok()).toBe(true);
  }
}

async function staffPage(browser: Browser, email: string, project: string): Promise<Page> {
  const size =
    project === 'mobile-360' ? { width: 360, height: 780 } : { width: 1280, height: 800 };
  const context = await browser.newContext({ viewport: size, locale: 'pt-BR' });
  const page = await context.newPage();
  await signIn(page, email);
  return page;
}

function cpf(): string {
  const base = String(Math.floor(Math.random() * 900_000_000) + 100_000_000)
    .split('')
    .map(Number);
  const digit = (list: number[]) => {
    const sum = list.reduce((acc, n, i) => acc + n * (list.length + 1 - i), 0);
    const rest = (sum * 10) % 11;
    return rest === 10 ? 0 : rest;
  };
  const d1 = digit(base);
  return [...base, d1, digit([...base, d1])].join('');
}

async function createPatient(
  request: APIRequestContext,
  token: string,
  name: string,
  email: string | null,
): Promise<string> {
  const response = await request.post('/api/patients', {
    headers: auth(token),
    data: {
      fullName: name,
      socialName: null,
      cpf: cpf(),
      birthDate: '1990-05-10',
      email,
      mobile: `119${String(Math.floor(Math.random() * 90_000_000) + 10_000_000)}`,
      address: null,
      guardianPatientId: null,
    },
  });
  expect(response.status(), await response.text()).toBe(201);
  return ((await response.json()) as { id: string }).id;
}

test('titular aceita os termos, baixa a exportação e pede correção que a equipe conclui', async ({
  page,
  browser,
  request,
}, info) => {
  test.setTimeout(300_000);
  const project = info.project.name;

  // Queue with a request on file. The API always sets the deadline 15 days ahead, so the capture
  // moves two deadlines (2 days ahead and 3 days late) to show the highlight; the rule is unit-tested.
  const secretaryToken = await apiToken(request, 'secretaria@test.com');
  const queued = `Fila Prazo ${Date.now()}`;
  const queuedId = await createPatient(request, secretaryToken, queued, null);
  const counter = await request.post(`/api/patients/${queuedId}/privacy-requests`, {
    headers: auth(secretaryToken),
    data: { type: 'correction', details: 'Corrigir o endereço do cadastro.' },
  });
  expect(counter.status(), await counter.text()).toBe(201);

  const staff = await staffPage(browser, 'secretaria@test.com', project);
  await staff.route('**/api/privacy-requests?status=open*', async (route) => {
    const response = await route.fetch();
    const body = (await response.json()) as { items: Record<string, unknown>[] };
    const day = 86_400_000;
    const shifted = (item: Record<string, unknown>, id: string, days: number) => ({
      ...item,
      id,
      dueAt: new Date(Date.now() + days * day).toISOString(),
    });
    if (body.items[0]) {
      body.items = [
        shifted(body.items[0], 'late', -3),
        shifted(body.items[0], 'soon', 2),
        ...body.items,
      ];
    }
    await route.fulfill({ response, json: body });
  });
  await staff.goto('/app/pedidos-lgpd');
  await expect(staff.getByRole('heading', { name: 'Pedidos LGPD', level: 1 })).toBeVisible();
  await expect(staff.locator('app-privacy-request-card').first()).toBeVisible();
  await expect(staff.getByText(/Prazo vencido em/).first()).toBeVisible();
  await expect(staff.getByText(/Prazo vencendo:/).first()).toBeVisible();
  await shoot(staff, 'fila-pedidos', project);
  await staff.unroute('**/api/privacy-requests?status=open*');

  // The seeded account already accepted the current version: report it as pending until the
  // policy (second document) is accepted through the real consent endpoint.
  let accepted = false;
  await page.route('**/api/me/privacy', async (route) => {
    const response = await route.fetch();
    const body = (await response.json()) as Record<string, unknown>;
    if (!accepted) body['consentRequired'] = true;
    await route.fulfill({ response, json: body });
  });
  await page.route('**/api/me/privacy/consents', async (route) => {
    if (route.request().method() === 'POST' && route.request().postData()?.includes('"privacy"')) {
      accepted = true;
    }
    await route.continue();
  });

  await signIn(page, 'paciente@test.com');
  await expect(page).toHaveURL(/\/app\/aceite/);
  await expect(page.getByRole('heading', { name: 'Termos e privacidade' })).toBeVisible();
  await expect(page.getByRole('navigation')).toHaveCount(0);
  const patientName = (await page.locator('.lead').innerText()).replace(
    /^Olá, (.*)\. Para.*$/s,
    '$1',
  );
  await expect(page.getByRole('button', { name: 'Aceitar e continuar' })).toBeDisabled();
  await page.goto('/app/perfil');
  await expect(page).toHaveURL(/\/app\/aceite/); // no other route opens before accepting
  await shoot(page, 'aceite', project);

  await page.locator('#terms').check();
  await page.locator('#policy').check();
  await page.getByRole('button', { name: 'Aceitar e continuar' }).click();
  await expect(page).toHaveURL(/\/app\/perfil/);
  await expect(page.getByRole('heading', { name: 'Privacidade e dados' })).toBeVisible();

  await closeOpenOfPatient(request, patientName);
  await page.reload();
  const region = page.getByRole('region', { name: 'Privacidade e dados' });

  // The API prepares the export on the spot: the holder downloads it right away.
  await region.getByRole('button', { name: 'Exportar meus dados' }).click();
  await page.getByTestId('privacy-modal-confirm').click();
  await expect(page.getByText('Exportação pronta.')).toBeVisible();
  const download = region.getByRole('button', { name: 'Baixar (JSON)' }).first();
  await expect(download).toBeVisible();
  await expect(page.getByText(/Disponível até/).first()).toBeVisible();
  await shoot(page, 'exportacao-download', project);
  const [file] = await Promise.all([page.waitForEvent('download'), download.click()]);
  expect(file.suggestedFilename()).toMatch(/^meus-dados-\d{4}-\d{2}-\d{2}\.json$/);
  await expect(page.getByText('Arquivo baixado.')).toBeVisible();

  // Correction: needs a text; the open request disables its button.
  await region.getByRole('button', { name: 'Pedir correção' }).click();
  await expect(page.getByTestId('privacy-modal-confirm')).toBeDisabled();
  await page.getByLabel(/O que precisa mudar/).fill('Meu celular mudou para o número novo.');
  await page.getByTestId('privacy-modal-confirm').click();
  await expect(page.getByText('Pedido de correção aberto.')).toBeVisible();
  await expect(region.getByRole('button', { name: 'Pedir correção' })).toBeDisabled();
  await shoot(page, 'perfil-privacidade', project);

  // Staff concludes it from the queue.
  await staff.reload();
  const card = staff
    .locator('app-privacy-request-card')
    .filter({ hasText: patientName })
    .filter({ hasText: 'Correção de dados' })
    .first();
  await expect(card).toBeVisible();
  await card.getByRole('button').first().click();
  await expect(staff.getByRole('heading', { name: 'Pedido LGPD' })).toBeVisible();
  await shoot(staff, 'detalhe-pedido', project);
  await staff.getByRole('button', { name: 'Concluir pedido' }).click();
  await staff.getByLabel('Resposta ao titular').fill('Cadastro atualizado com o novo número.');
  await staff.getByTestId('privacy-modal-confirm').click();
  await expect(staff.getByText('Pedido concluído.')).toBeVisible();
  await staff.context().close();

  await page.reload();
  await expect(page.getByText('Cadastro atualizado com o novo número.').first()).toBeVisible();

  await page.getByRole('link', { name: 'Quem acessou meus dados' }).click();
  await expect(page).toHaveURL(/\/app\/perfil\/acessos/);
  await expect(
    page.getByRole('heading', { name: 'Quem acessou meus dados', level: 1 }),
  ).toBeVisible();
  await expect(
    page.locator('li.card').first().or(page.getByText('Nenhum acesso registrado')),
  ).toBeVisible();
  await shoot(page, 'log-de-acessos', project);
});

test('titular abre o pedido de eliminação e a administração anonimiza digitando o nome', async ({
  page,
  browser,
  request,
}, info) => {
  test.setTimeout(300_000);
  const project = info.project.name;
  const secretaryToken = await apiToken(request, 'secretaria@test.com');
  const name = `Titular Eliminação ${Date.now()}`;
  const patientId = await createPatient(
    request,
    secretaryToken,
    name,
    `sem-conta-${Date.now()}@test.com`,
  );

  // The holder's own dialog (the seeded account is not erased: that is irreversible).
  await signIn(page, 'paciente@test.com');
  await page.goto('/app/perfil');
  await page.getByRole('button', { name: 'Pedir eliminação' }).click();
  await expect(page.getByText('Guardado por lei')).toBeVisible();
  await page.getByRole('button', { name: 'Cancelar' }).click();

  // Counter request registered on the record by the secretary.
  const secretary = await staffPage(browser, 'secretaria@test.com', project);
  await secretary.goto(`/app/pacientes/${patientId}`);
  await expect(secretary.getByRole('heading', { name: 'Acesso ao app' })).toBeVisible();
  await expect(secretary.getByRole('button', { name: 'Convidar para o app' })).toBeVisible();
  await shoot(secretary, 'ficha-conta-do-paciente', project);
  await secretary.getByRole('button', { name: 'Eliminação dos dados' }).click();
  await secretary.getByTestId('privacy-modal-confirm').click();
  await expect(secretary.getByText('Pedido registrado.')).toBeVisible();

  // The secretary sees the request but no anonymize button.
  await secretary.goto('/app/pedidos-lgpd');
  await secretary
    .locator('app-privacy-request-card')
    .filter({ hasText: name })
    .getByRole('button')
    .first()
    .click();
  await expect(secretary.getByRole('heading', { name: 'Pedido LGPD' })).toBeVisible();
  await expect(secretary.getByRole('button', { name: 'Recusar pedido' })).toBeVisible();
  await expect(secretary.getByRole('button', { name: 'Anonimizar titular' })).toHaveCount(0);
  await secretary.context().close();

  // Only the admin anonymizes, after typing the name.
  const admin = await staffPage(browser, 'admin@test.com', project);
  await admin.goto('/app/pedidos-lgpd');
  await admin
    .locator('app-privacy-request-card')
    .filter({ hasText: name })
    .getByRole('button')
    .first()
    .click();
  await admin.getByRole('button', { name: 'Anonimizar titular' }).click();
  const confirm = admin.getByTestId('privacy-modal-confirm');
  await expect(confirm).toBeDisabled();
  await admin.getByLabel('Nome do paciente').fill(name.slice(0, 8));
  await expect(confirm).toBeDisabled();
  await admin.getByLabel('Nome do paciente').fill(name);
  await expect(confirm).toBeEnabled();
  await shoot(admin, 'confirmacao-eliminacao', project);
  await confirm.click();
  await expect(admin.getByText('Titular anonimizado.')).toBeVisible();
  await expect(admin.locator('app-status-badge').getByText('Concluído')).toBeVisible();
  await admin.context().close();
});

test('fila no menu Mais e ficha com a conta vinculada', async ({ page, request }, info) => {
  const project = info.project.name;
  await signIn(page, 'secretaria@test.com');
  if (project === 'mobile-360') {
    await page.getByRole('tab', { name: 'Mais' }).click();
    await expect(page.getByRole('link', { name: 'Pedidos LGPD' })).toBeVisible();
    await expect(page.getByRole('tab', { name: 'Pedidos LGPD' })).toHaveCount(0);
  } else {
    await expect(page.getByRole('link', { name: 'Pedidos LGPD' })).toBeVisible();
  }
  // The seeded holder is linked: the record shows the active link and the unlink action.
  const holder = await apiToken(request, 'paciente@test.com');
  const status = await request.get('/api/me/privacy', { headers: auth(holder) });
  expect(status.ok()).toBe(true);
  const { patientId } = (await status.json()) as { patientId: string };
  await page.goto(`/app/pacientes/${patientId}`);
  await expect(page.getByRole('heading', { name: 'Acesso ao app' })).toBeVisible();
  await expect(page.getByText('Conta vinculada')).toBeVisible();
  await expect(page.getByRole('button', { name: 'Desvincular conta' })).toBeVisible();
  await shoot(page, 'ficha-conta-vinculada', project);
});

test('fila vazia mostra o estado vazio', async ({ page }, info) => {
  await signIn(page, 'secretaria@test.com');
  await page.route('**/api/privacy-requests?status=*', (route) =>
    route.fulfill({ json: { items: [], total: 0, page: 1, pageSize: 100 } }),
  );
  await page.goto('/app/pedidos-lgpd');
  await expect(page.getByRole('heading', { name: 'Pedidos LGPD', level: 1 })).toBeVisible();
  await expect(page.locator('app-privacy-request-card')).toHaveCount(0);
  await expect(page.locator('app-empty-state, .empty-state').first()).toBeVisible();
  await shoot(page, 'fila-vazia', info.project.name);
});

test('clínico recebe sem permissão em /app/pedidos-lgpd', async ({ page }) => {
  await signIn(page, 'clinico@test.com');
  await page.goto('/app/pedidos-lgpd');
  await expect(page).toHaveURL(/\/app\/sem-permissao/);
  await expect(page.getByRole('heading', { name: 'Sem acesso' })).toBeVisible();
});

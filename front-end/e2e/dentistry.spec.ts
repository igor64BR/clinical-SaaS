import AxeBuilder from '@axe-core/playwright';
import { expect, type APIRequestContext, type Page, test } from '@playwright/test';

/** Dev seed password (back-end/src/Clinical.DevSeed/README.md). Dev/test only; never logged. */
const PASSWORD = process.env['E2E_PASSWORD'] ?? 'Password@123';
const SHOTS = process.env['E2E_SHOTS_DIR'] ?? 'e2e/.results';
const AXE_TAGS = ['wcag2a', 'wcag2aa', 'wcag21aa', 'wcag22aa'];
const LOGIN_RETRY_MS = 15_000;
const NO_ACCESS = 'Você não tem acesso a este prontuário';

async function token(request: APIRequestContext, email: string): Promise<string> {
  for (let attempt = 0; attempt < 4; attempt++) {
    const response = await request.post('/api/auth/login', { data: { email, password: PASSWORD } });
    if (response.status() === 429) {
      await new Promise((resolve) => setTimeout(resolve, LOGIN_RETRY_MS));
      continue;
    }
    expect(response.ok()).toBe(true);
    return ((await response.json()) as { accessToken: string }).accessToken;
  }
  throw new Error(`login rate limited for ${email}`);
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

/** Screenshot (light) and axe scan of the current screen. */
async function audit(page: Page, name: string, project: string): Promise<void> {
  await page.evaluate(() => {
    document.documentElement.classList.remove('ion-palette-dark', 'dark');
  });
  await page.waitForTimeout(500);
  await page.screenshot({ path: `${SHOTS}/odonto-${name}-${project}.png`, fullPage: true });
  const result = await new AxeBuilder({ page }).withTags(AXE_TAGS).analyze();
  expect(result.violations.map((v) => `${v.id}: ${v.help}`)).toEqual([]);
}

/** The seeded patient with an odontogram: the first one the clinician can read with marks. */
async function seededPatient(request: APIRequestContext): Promise<string> {
  const secretary = await token(request, 'secretaria@test.com');
  const clinician = await token(request, 'clinico@test.com');
  // Walk every page: other specs create patients, so the seeded one may not be on page one.
  let cursor: string | null = null;
  do {
    const query: string = cursor ? `&cursor=${encodeURIComponent(cursor)}` : '';
    const list = await request.get(`/api/patients?pageSize=50${query}`, {
      headers: { Authorization: `Bearer ${secretary}` },
    });
    const page = (await list.json()) as { items: { id: string }[]; nextCursor: string | null };
    for (const { id } of page.items) {
      const response = await request.get(`/api/dentistry/patients/${id}/odontogram`, {
        headers: { Authorization: `Bearer ${clinician}` },
      });
      if (response.ok() && ((await response.json()) as { teeth: unknown[] }).teeth.length)
        return id;
    }
    cursor = page.nextCursor;
  } while (cursor);
  throw new Error('no seeded patient with an odontogram');
}

test.describe('Odontograma ponta a ponta', () => {
  let patientId: string;

  test.beforeAll(async ({ request }) => {
    patientId = await seededPatient(request);
  });

  test('clínico vê o odontograma, marca cárie e salva com evolução', async ({ page }, info) => {
    test.setTimeout(150_000);
    const project = info.project.name;
    await signIn(page, 'clinico@test.com');
    await page.goto(`/app/pacientes/${patientId}`);
    await page.getByRole('link', { name: 'Odonto' }).click();
    await expect(page).toHaveURL(new RegExp(`/pacientes/${patientId}/odonto$`));
    const tooth36 = page.getByRole('button', { name: /^Dente 36: Cárie/ });
    await expect(tooth36).toBeVisible();
    expect((await tooth36.boundingBox())!.width).toBeGreaterThanOrEqual(44);
    await audit(page, 'desenho', project);

    await page.getByRole('button', { name: 'Decídua' }).click();
    await expect(page.getByRole('button', { name: /^Dente 51/ })).toBeVisible();
    await page.getByRole('button', { name: 'Permanente' }).click();

    await page.getByRole('button', { name: 'Lista' }).click();
    await expect(page.getByRole('row', { name: /36.*Cárie/ })).toBeVisible();
    await audit(page, 'lista', project);
    await page.getByRole('button', { name: 'Desenho' }).click();

    await page.getByRole('button', { name: /^Dente 14/ }).click();
    await page.getByLabel('Condição ou procedimento').selectOption({ label: 'Cárie' });
    await page.getByRole('button', { name: 'Oclusal' }).click();
    await audit(page, 'folha', project);
    await page.getByRole('button', { name: 'Adicionar', exact: true }).click();
    await page.keyboard.press('Escape');
    await expect(page.getByText('1 alteração pendente')).toBeVisible();
    await audit(page, 'pendente', project);
    await page.getByRole('button', { name: 'Salvar alterações' }).click();
    await page.getByRole('textbox', { name: /^Evolução/ }).fill('Cárie oclusal no 14.');
    await page.getByRole('button', { name: 'Salvar', exact: true }).click();
    await expect(page.getByText('Alterações salvas.')).toBeVisible();
    await expect(page.getByRole('button', { name: /^Dente 14: Cárie/ })).toBeVisible();
  });

  test('marcações pendentes vão para o rascunho e voltam após recarregar', async ({
    page,
  }, info) => {
    test.setTimeout(150_000);
    const project = info.project.name;
    await signIn(page, 'clinico@test.com');
    await page.goto(`/app/pacientes/${patientId}/odonto`);
    // Starts clean even if an earlier run left a draft.
    await expect(page.getByRole('button', { name: /^Dente 36/ })).toBeVisible();
    await page.waitForTimeout(1_500); // the draft lookup runs alongside the first paint
    const leftover = page.getByRole('button', { name: 'Descartar' }).first();
    if (await leftover.isVisible()) {
      await leftover.click();
      await page
        .locator('ion-modal.confirm-modal')
        .getByRole('button', { name: 'Descartar' })
        .click();
    }
    await page.getByRole('button', { name: /^Dente 27/ }).click();
    await page.getByLabel('Condição ou procedimento').selectOption({ label: 'Cárie' });
    await page.getByRole('button', { name: 'Oclusal' }).click();
    const saved = page.waitForResponse(
      (r) => r.url().includes('/odontogram/draft') && r.request().method() === 'PUT' && r.ok(),
    );
    await page.getByRole('button', { name: 'Adicionar', exact: true }).click();
    await page.keyboard.press('Escape');
    await expect(page.getByText('1 alteração pendente')).toBeVisible();
    await saved;

    await page.reload();
    const banner = page.getByText(/Você tem 1 marcação não salva de/);
    await expect(banner).toBeVisible();
    await audit(page, 'rascunho-banner', project);
    await page.getByRole('button', { name: 'Restaurar' }).click();
    await expect(page.getByText('1 alteração pendente')).toBeVisible();
    await expect(banner).toHaveCount(0);

    await page.getByRole('button', { name: 'Descartar' }).click();
    await page
      .locator('ion-modal.confirm-modal')
      .getByRole('button', { name: 'Descartar' })
      .click();
    await expect(page.getByText('1 alteração pendente')).toHaveCount(0);
    await page.reload();
    await expect(page.getByRole('button', { name: /^Dente 36/ })).toBeVisible();
    await expect(page.getByText(/marcação não salva de/)).toHaveCount(0);
  });

  test('a legenda é alcançável rolando a página', async ({ page }, info) => {
    await signIn(page, 'clinico@test.com');
    await page.goto(`/app/pacientes/${patientId}/odonto`);
    const legend = page.getByRole('region', { name: 'Legenda' });
    await expect(page.getByRole('button', { name: /^Dente 36/ })).toBeVisible();
    await legend.scrollIntoViewIfNeeded();
    await expect(legend).toBeInViewport();
    await page.waitForTimeout(300);
    await page.screenshot({ path: `${SHOTS}/odonto-legenda-${info.project.name}.png` });
  });

  test('clínico monta e ativa o plano e vê o histórico de versões', async ({ page }, info) => {
    test.setTimeout(150_000);
    const project = info.project.name;
    await signIn(page, 'clinico@test.com');
    await page.goto(`/app/pacientes/${patientId}/odonto`);
    await page.getByRole('link', { name: 'Plano de tratamento' }).click();
    await expect(page).toHaveURL(new RegExp(`/pacientes/${patientId}/odonto/plano$`));
    await expect(page.getByRole('heading', { name: 'Versões' })).toBeVisible();
    await audit(page, 'plano', project);

    // Opens a draft of its own: a new version over the current one, or the first draft.
    const newVersion = page.getByRole('button', { name: 'Criar nova versão' });
    const firstDraft = page.getByRole('button', { name: 'Criar rascunho' });
    await expect(
      newVersion.or(firstDraft).or(page.getByRole('button', { name: 'Ativar plano' })),
    ).toBeVisible();
    if (await newVersion.isVisible()) await newVersion.click();
    else if (await firstDraft.isVisible()) await firstDraft.click();
    await expect(page.getByRole('button', { name: 'Ativar plano' })).toBeVisible();

    const addItem = async (procedure: string, stage: string, tooth: string) => {
      await page.getByLabel('Procedimento').selectOption({ label: procedure });
      await page.getByLabel('Etapa', { exact: true }).fill(stage);
      await page.getByLabel('Dente (opcional)').fill(tooth);
      await page.getByRole('button', { name: 'Adicionar item' }).click();
    };
    const options = await page.getByLabel('Procedimento').locator('option').allTextContents();
    const [first, second] = options.filter((o) => o && !o.startsWith('Escolha'));
    await addItem(first, '1', '14');
    await addItem(second ?? first, '2', '36');
    await expect(page.getByRole('heading', { name: 'Etapa 2' })).toBeVisible();
    await audit(page, 'plano-rascunho', project);

    await page.getByRole('button', { name: 'Salvar itens' }).click();
    await expect(page.getByText('Itens salvos.')).toBeVisible();
    await page.getByRole('button', { name: 'Ativar plano' }).click();
    await expect(page.getByText('Plano ativado.')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Ativar plano' })).toHaveCount(0);
    await expect(page.getByText('Total', { exact: true })).toBeVisible();
    await audit(page, 'plano-ativo', project);

    // History: the previous active version is now superseded and read-only.
    const old = page.getByRole('button', { name: /Substituído/ }).first();
    if (await old.count()) {
      await old.click();
      await expect(page.getByRole('button', { name: 'Salvar itens' })).toHaveCount(0);
    }
  });

  test('clínico anula o próprio lançamento com motivo', async ({ page, request }, info) => {
    test.setTimeout(150_000);
    const project = info.project.name;
    const auth = { Authorization: `Bearer ${await token(request, 'clinico@test.com')}` };
    const evolution = await request.post(`/api/medical-records/${patientId}/evolutions`, {
      headers: auth,
      data: {
        text: 'Cárie mesial no 47 (E2E anular).',
        appointmentId: null,
        specialtyPayload: null,
      },
    });
    expect(evolution.ok()).toBe(true);
    const evolutionId = ((await evolution.json()) as { id: string }).id;
    const saved = await request.post(`/api/dentistry/patients/${patientId}/odontogram/entries`, {
      headers: auth,
      data: {
        evolutionId,
        items: [
          {
            tooth: 47,
            faces: ['M'],
            kind: 'condition',
            code: 'caries',
            procedureId: null,
            status: null,
          },
        ],
      },
    });
    expect(saved.ok()).toBe(true);

    await signIn(page, 'clinico@test.com');
    await page.goto(`/app/pacientes/${patientId}`);
    await page.getByRole('link', { name: 'Odonto' }).click();
    await page.getByRole('button', { name: /^Dente 47: Cárie/ }).click();
    const history = page.getByRole('region', { name: 'Histórico do dente' });
    await history.getByRole('button', { name: 'Anular' }).last().click();

    const dialog = page.getByRole('heading', { name: 'Anular lançamento?' });
    await expect(dialog).toBeVisible();
    const confirm = page.getByRole('button', { name: 'Anular', exact: true }).last();
    await page.getByLabel('Motivo da anulação').fill('erro');
    await expect(confirm).toBeDisabled();
    await page.getByLabel('Motivo da anulação').fill('Dente errado, era o 46.');
    await expect(confirm).toBeEnabled();
    await audit(page, 'anular-dialog', project);
    await confirm.click();

    // Toast and history badge share the text; scope to the tooth history to avoid strict-mode ambiguity.
    await expect(history.getByText('Lançamento anulado', { exact: true }).first()).toBeVisible();
    await expect(history.getByText('Motivo: Dente errado, era o 46.').first()).toBeVisible();
    await audit(page, 'anulado-historico', project);
  });

  test('secretário não vê a aba e a URL direta mostra sem acesso', async ({ page }, info) => {
    const clinicalCalls: string[] = [];
    page.on('request', (r) => r.url().includes('/api/dentistry') && clinicalCalls.push(r.url()));
    await signIn(page, 'secretaria@test.com');
    await page.goto(`/app/pacientes/${patientId}`);
    await expect(page.getByRole('link', { name: 'Odonto' })).toHaveCount(0);
    await page.goto(`/app/pacientes/${patientId}/odonto`);
    await expect(page.getByText(NO_ACCESS)).toBeVisible({ timeout: 30_000 });
    await audit(page, 'sem-acesso', info.project.name);
    expect(clinicalCalls).toEqual([]);
  });
});

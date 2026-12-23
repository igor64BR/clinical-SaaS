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
  const list = await request.get('/api/patients', {
    headers: { Authorization: `Bearer ${secretary}` },
  });
  const { items } = (await list.json()) as { items: { id: string }[] };
  for (const { id } of items) {
    const response = await request.get(`/api/dentistry/patients/${id}/odontogram`, {
      headers: { Authorization: `Bearer ${clinician}` },
    });
    if (response.ok() && ((await response.json()) as { teeth: unknown[] }).teeth.length) return id;
  }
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

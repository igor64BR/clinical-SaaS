import { expect as baseExpect, type APIRequestContext, test } from '@playwright/test';
import { apiToken, auth, getJson, signIn } from './support';

/** The dev server compiles on demand and the public API caches for up to 1 minute: wait longer. */
const expect = baseExpect.configure({ timeout: 45_000 });
const CACHE_WAIT_MS = 90_000;

interface PublicPage {
  name: string;
  units: { id: string; name: string }[];
  services: { id: string; name: string }[];
}

interface Seed {
  slug: string;
  orgName: string;
  activeUnits: string[];
  inactiveUnit: string;
  activeServices: string[];
  inactiveService: string;
}

function unitBody(name: string, n: number) {
  return {
    name,
    cep: '29100000',
    street: 'Rua das Flores',
    number: String(100 + n),
    complement: null,
    district: 'Centro',
    city: 'Vila Velha',
    state: 'ES',
    latitude: null,
    longitude: null,
    phone: '+552733334444',
    whatsApp: '+5527999998888',
    timeZone: 'America/Sao_Paulo',
    specialty: 'dentistry',
  };
}

/**
 * Seed through the real API, unique per run: 2 active units and 4 active services, plus one unit
 * and one service created and then deactivated, to prove the public page filters them out.
 */
async function seed(request: APIRequestContext): Promise<Seed> {
  const admin = await apiToken(request, 'admin@test.com');
  const ctx = await getJson<{ organization: { name: string; slug: string } }>(
    request,
    admin,
    '/api/me/context',
  );
  const tag = Math.floor(Math.random() * 1e6);

  const createUnit = async (name: string, n: number) => {
    const response = await request.post('/api/units', {
      headers: auth(admin),
      data: unitBody(name, n),
    });
    expect(response.status(), name).toBe(201);
    return ((await response.json()) as { id: string }).id;
  };
  const createService = async (name: string) => {
    const response = await request.post('/api/catalog/services', {
      headers: auth(admin),
      data: { name, durationMinutes: 45, price: 150 },
    });
    expect(response.status(), name).toBe(201);
    return ((await response.json()) as { id: string }).id;
  };

  const activeUnits = [`Unidade Pública A ${tag}`, `Unidade Pública B ${tag}`];
  for (const [i, name] of activeUnits.entries()) await createUnit(name, i);
  const inactiveUnit = `Unidade Fechada ${tag}`;
  const closedId = await createUnit(inactiveUnit, 9);
  const closed = await request.post(`/api/units/${closedId}/deactivate`, { headers: auth(admin) });
  expect(closed.ok()).toBe(true);

  const activeServices = [1, 2, 3, 4].map((i) => `Serviço Público ${i} ${tag}`);
  for (const name of activeServices) await createService(name);
  const inactiveService = `Serviço Suspenso ${tag}`;
  const suspendedId = await createService(inactiveService);
  const suspended = await request.post(`/api/catalog/services/${suspendedId}/deactivate`, {
    headers: auth(admin),
  });
  expect(suspended.ok()).toBe(true);

  return {
    slug: ctx.organization.slug,
    orgName: ctx.organization.name,
    activeUnits,
    inactiveUnit,
    activeServices,
    inactiveService,
  };
}

test.describe('Public business page', () => {
  let data: Seed;

  test.beforeAll(async ({ request }) => {
    test.setTimeout(180_000);
    data = await seed(request);
    // The public endpoint is cached (up to 1 min): wait until this run's data is served.
    await baseExpect
      .poll(
        async () => {
          const response = await request.get(`/api/public/organizations/${data.slug}`);
          if (!response.ok()) return [];
          const page = (await response.json()) as PublicPage;
          return [...page.units.map((u) => u.name), ...page.services.map((s) => s.name)];
        },
        { timeout: CACHE_WAIT_MS, intervals: [5_000] },
      )
      .toEqual(baseExpect.arrayContaining([...data.activeUnits, ...data.activeServices]));
  });

  test('visitor sees active units and services, never prices, and books after signing in', async ({
    page,
    request,
  }) => {
    test.setTimeout(180_000);
    // Inactive entries never reach the public payload.
    const response = await request.get(`/api/public/organizations/${data.slug}`);
    const payload = await response.text();
    expect(payload).not.toContain(data.inactiveUnit);
    expect(payload).not.toContain(data.inactiveService);
    expect(payload.toLowerCase()).not.toContain('price');

    // Uppercase slug is normalized in place.
    await page.goto(`/c/${data.slug.toUpperCase()}`);
    await expect(page).toHaveURL(new RegExp(`/c/${data.slug}$`));
    await expect(page.getByRole('heading', { name: data.orgName, level: 1 })).toBeVisible();

    for (const name of data.activeUnits) {
      await expect(page.getByRole('heading', { name, level: 3 })).toBeVisible();
    }
    for (const name of data.activeServices) {
      await expect(page.getByText(name, { exact: true })).toBeVisible();
    }
    await expect(page.getByText(data.inactiveUnit)).toHaveCount(0);
    await expect(page.getByText(data.inactiveService)).toHaveCount(0);
    await expect(page.getByText('45 min').first()).toBeVisible();
    await expect(page.getByText(/R\$/)).toHaveCount(0);

    const card = page.locator('article', { hasText: data.activeUnits[0] });
    await expect(card.getByRole('link', { name: 'Ligar' })).toHaveAttribute('href', /^tel:\+?\d+$/);
    await expect(card.getByRole('link', { name: 'WhatsApp' })).toHaveAttribute(
      'href',
      /^https:\/\/wa\.me\/\d+$/,
    );

    // Agendar -> login with an internal returnUrl -> Nova consulta.
    await page.getByRole('button', { name: 'Agendar consulta' }).click();
    await expect(page).toHaveURL(/\/entrar\?returnUrl=%2Fapp%2Fagendar$/);
    await page.getByLabel('E-mail').fill('paciente@test.com');
    await page
      .getByLabel('Senha', { exact: true })
      .fill(process.env['E2E_PASSWORD'] ?? 'Password@123');
    await page.getByRole('button', { name: 'Entrar' }).click();
    await expect(page).toHaveURL(/\/app\/agendar/);
    await expect(page.getByRole('heading', { name: 'Serviço' })).toBeVisible();
  });

  test('unknown slug shows the not-found state', async ({ page }) => {
    await page.goto(`/c/nao-existe-${Date.now()}`);
    await expect(page.getByRole('heading', { name: 'Página não encontrada' })).toBeVisible();
    await page.getByRole('button', { name: 'Ir para o início' }).click();
    await expect(page).not.toHaveURL(/\/c\//);
  });

  test('admin opens the public link screen, sees the QR and downloads PNG and SVG', async ({
    page,
  }) => {
    test.setTimeout(180_000);
    await signIn(page, 'admin@test.com');
    await page.goto('/app/unidades');
    await page.getByTestId('public-link-entry').click();
    await expect(page).toHaveURL(/\/app\/unidades\/pagina-publica$/);
    await expect(page.getByRole('heading', { name: 'Página pública', level: 1 })).toBeVisible();

    await expect(page.getByTestId('public-link')).toHaveValue(new RegExp(`/c/${data.slug}$`));
    await expect(page.getByTestId('qr')).toBeVisible();
    await expect(page.getByTestId('qr')).toHaveAttribute('src', /^(data:|blob:)/);

    const png = page.waitForEvent('download');
    await page.getByTestId('download-png').click();
    expect((await png).suggestedFilename()).toMatch(/\.png$/);

    const svg = page.waitForEvent('download');
    await page.getByTestId('download-svg').click();
    expect((await svg).suggestedFilename()).toMatch(/\.svg$/);
  });
});

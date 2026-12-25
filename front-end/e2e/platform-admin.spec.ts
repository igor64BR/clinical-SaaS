import AxeBuilder from '@axe-core/playwright';
import { expect, test, type APIRequestContext, type Page } from '@playwright/test';
import { apiToken, auth, signIn } from './support';

/** Valid CNPJ from a numeric base (same check-digit rule the form and the API use). */
function cnpjFrom(seed: number): string {
  const base = String(10_000_000 + (seed % 89_999_999)).padStart(8, '0') + '0001';
  const digits = [...base].map(Number);
  const check = (list: number[]) => {
    const weights =
      list.length === 12
        ? [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]
        : [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
    const rest = list.reduce((sum, n, i) => sum + n * weights[i], 0) % 11;
    return rest < 2 ? 0 : 11 - rest;
  };
  const d1 = check(digits);
  const d2 = check([...digits, d1]);
  return [...digits, d1, d2].join('');
}

const masked = (cnpj: string) =>
  cnpj.replace(/^(\d{2})(\d{3})(\d{3})(\d{4})(\d{2})$/, '$1.$2.$3/$4-$5');

const isDesktop = (page: Page) => (page.viewportSize()?.width ?? 0) >= 992;

async function goTo(page: Page, label: string): Promise<void> {
  if (isDesktop(page)) {
    await page
      .getByRole('navigation', { name: 'Navegação principal' })
      .getByRole('link', { name: label })
      .click();
  } else {
    await page.getByRole('tab', { name: label }).click();
  }
}

/** Ionic keeps the previous page in the DOM (hidden): only the visible match counts. */
const visibleAction = (page: Page, name: string) =>
  page
    .getByRole('link', { name })
    .or(page.getByRole('button', { name }))
    .filter({ visible: true })
    .first();

/** Page transitions keep two pages visible for a moment: wait until only one is left. */
async function settled(page: Page): Promise<void> {
  await expect(
    page.locator('app-shell ion-router-outlet > .ion-page:not(.ion-page-hidden)'),
  ).toHaveCount(1);
}

/** Clicks the visible match once the page transition is over. */
async function tap(page: Page, name: string): Promise<void> {
  await settled(page);
  await visibleAction(page, name).click();
}

async function platformCalls(page: Page): Promise<{ url: string; status: number }[]> {
  const calls: { url: string; status: number }[] = [];
  page.on('response', (response) => {
    if (response.url().includes('/api/platform/')) {
      calls.push({ url: response.url(), status: response.status() });
    }
  });
  return calls;
}

test.describe('super admin', () => {
  test('lands on the Painel with three tabs, no org selector and no bell', async ({ page }) => {
    await signIn(page, 'superadmin@test.com');
    await expect(page).toHaveURL(/\/app\/plataforma/);
    await expect(page.getByRole('heading', { name: 'Painel da plataforma' })).toBeVisible();
    await expect(page.getByText('Organizações ativas')).toBeVisible();
    await expect(page.getByText('Consultas no mês')).toBeVisible();

    const nav = isDesktop(page)
      ? page.getByRole('navigation', { name: 'Navegação principal' })
      : page.getByRole('tablist').or(page.locator('ion-tab-bar'));
    for (const label of ['Organizações', 'Painel', 'Auditoria']) {
      await expect(nav.getByText(label, { exact: true })).toBeVisible();
    }
    await expect(page.getByRole('button', { name: /Unidade ativa/ })).toHaveCount(0);
    await expect(page.getByTestId('notification-bell')).toHaveCount(0);
    await expect(page.getByRole('link', { name: 'Agenda' })).toHaveCount(0);
  });

  test('creates, suspends, reactivates, opens support and finds it all in the audit', async ({
    page,
  }, info) => {
    const tag = Date.now() % 1_000_000;
    const name = `Clínica Aurora Dental ${tag}`;
    const slug = `aurora-dental-${tag}`;
    const cnpj = cnpjFrom(tag * 7 + (info.project.name === 'mobile-360' ? 1 : 2));
    const adminEmail = `gestao${tag}@auroradental.test`;

    await signIn(page, 'superadmin@test.com');
    await goTo(page, 'Organizações');
    await expect(page.getByRole('heading', { name: 'Organizações' })).toBeVisible();
    await tap(page, 'Nova organização');

    // Client validation: wrong check digit blocks the submit.
    await page.getByLabel('Razão social').fill(name);
    await page.getByLabel('CNPJ').fill(cnpj.slice(0, 13) + String((Number(cnpj[13]) + 1) % 10));
    await page.getByLabel('E-mail do primeiro administrador').fill(adminEmail);
    await expect(page.getByLabel('Endereço da organização')).toHaveValue(
      `clinica-aurora-dental-${tag}`,
    );
    await page.getByLabel('Endereço da organização').fill(slug);
    await tap(page, 'Criar organização');
    await expect(page.getByText('CNPJ inválido')).toBeVisible();

    await page.getByLabel('CNPJ').fill(cnpj);
    await expect(page.getByLabel('CNPJ')).toHaveValue(masked(cnpj));
    await tap(page, 'Criar organização');
    await expect(page.getByRole('heading', { name: name })).toBeVisible();
    await expect(page.getByText(`Enviamos o convite para ${adminEmail}`)).toBeVisible();
    await expect(page.getByText(/O link vale até \d{2}\/\d{2}\/\d{4} \d{2}:\d{2}/)).toBeVisible();

    // Same slug again: the error lands on the slug field and the form stays filled.
    await tap(page, 'Voltar à lista');
    await tap(page, 'Nova organização');
    await page.getByLabel('Razão social').fill(`${name} Filial`);
    await page.getByLabel('CNPJ').fill(cnpjFrom(tag * 13 + 5));
    await page.getByLabel('Endereço da organização').fill(slug);
    await page.getByLabel('E-mail do primeiro administrador').fill(adminEmail);
    await tap(page, 'Criar organização');
    await expect(page.getByText('Endereço já em uso')).toBeVisible();
    await expect(page.getByLabel('Razão social')).toHaveValue(`${name} Filial`);

    // List: search finds it and opens the detail.
    await page.goto('/app/organizacoes');
    await page.getByLabel('Buscar organização').fill(slug);
    await page.getByRole('button', { name: name }).first().click();
    await expect(page.getByRole('heading', { name })).toBeVisible();
    await expect(
      page.getByRole('region', { name: 'Dados cadastrais' }).getByText(masked(cnpj)),
    ).toBeVisible();

    // Suspend: button stays off with a short reason.
    await tap(page, 'Suspender');
    const dialog = page.locator('app-reason-dialog');
    await expect(dialog.getByText('Ninguém da organização entra até reativar')).toBeVisible();
    await dialog.getByLabel('Motivo').fill('curto');
    await expect(dialog.getByRole('button', { name: 'Suspender' })).toBeDisabled();
    await dialog.getByLabel('Motivo').fill('Inadimplência há 60 dias');
    await dialog.getByRole('button', { name: 'Suspender' }).click();
    await expect(page.getByText(/Organização suspensa desde/)).toBeVisible();
    await expect(visibleAction(page, 'Reativar')).toBeVisible();

    // Support: reason first, then banner, units and team; leaving discards.
    await tap(page, 'Acesso de suporte');
    await expect(page.getByRole('heading', { name: 'Acesso de suporte' })).toBeVisible();
    await page.getByLabel('Motivo do acesso').fill('Chamado 4512: admin sem acesso');
    await tap(page, 'Abrir acesso');
    await expect(page.getByText('Acesso registrado na auditoria')).toBeVisible();
    await expect(page.getByText('Motivo: Chamado 4512: admin sem acesso')).toBeVisible();
    await tap(page, 'Encerrar acesso');
    await expect(page.getByRole('heading', { name })).toBeVisible();
    await tap(page, 'Acesso de suporte');
    await expect(page.getByLabel('Motivo do acesso')).toHaveValue('');
    await expect(page.getByText('Acesso registrado na auditoria')).toHaveCount(0);
    await page.goBack();

    // Reactivate.
    await tap(page, 'Reativar');
    await dialog.getByLabel('Motivo').fill('Pagamento regularizado');
    await dialog.getByRole('button', { name: 'Reativar' }).click();
    await expect(visibleAction(page, 'Suspender')).toBeVisible();
    await expect(page.getByText(/Organização suspensa desde/)).toHaveCount(0);

    // Audit filtered by this organization shows the whole trail, readable.
    await tap(page, 'Ver auditoria');
    await expect(page.getByRole('heading', { name: 'Auditoria da plataforma' })).toBeVisible();
    for (const action of [
      'Criou organização',
      'Suspendeu organização',
      'Abriu acesso de suporte',
      'Reativou organização',
    ]) {
      await expect(page.getByText(action).first()).toBeVisible();
    }
    await expect(page.getByText('Chamado 4512: admin sem acesso').first()).toBeVisible();
    await expect(page.getByText(/você/).first()).toBeVisible();
  });
});

test.describe('accessibility', () => {
  for (const theme of ['light', 'dark'] as const) {
    test(`platform screens have no WCAG 2.2 AA violations (${theme})`, async ({
      page,
      request,
    }) => {
      await page.addInitScript((value) => localStorage.setItem('clinical.theme', value), theme);
      const token = await apiToken(request, 'superadmin@test.com');
      const list = await request.get('/api/platform/organizations?pageSize=1', {
        headers: auth(token),
      });
      const { items } = (await list.json()) as { items: { id: string }[] };
      await signIn(page, 'superadmin@test.com');

      const paths = [
        '/app/plataforma',
        '/app/organizacoes',
        '/app/organizacoes/nova',
        `/app/organizacoes/${items[0].id}`,
        `/app/organizacoes/${items[0].id}/suporte`,
        '/app/auditoria-plataforma',
      ];
      for (const path of paths) {
        await page.goto(path);
        await expect(page.getByRole('heading').first()).toBeVisible();
        await page.waitForTimeout(700);
        const { violations } = await new AxeBuilder({ page })
          .withTags(['wcag2a', 'wcag2aa', 'wcag21aa', 'wcag22aa'])
          .analyze();
        expect(
          violations.map(
            (v) => `${path} ${v.id}: ${v.nodes.map((n) => n.target.join(' ')).join(' | ')}`,
          ),
        ).toEqual([]);
      }
    });
  }
});

/** Keys that would mean identified clinical data reached the platform UI (LGPD). */
const CLINICAL_KEY =
  /patient|paciente|birth|nascimento|diagnos|anamnes|prescri|medicalrecord|prontuario|allerg|odontogram|clinicalnote|evolution|cid10/i;

function clinicalKeys(value: unknown, path = '$'): string[] {
  if (Array.isArray(value)) return value.flatMap((item, i) => clinicalKeys(item, `${path}[${i}]`));
  if (value && typeof value === 'object') {
    return Object.entries(value).flatMap(([key, child]) => [
      ...(CLINICAL_KEY.test(key) ? [`${path}.${key}`] : []),
      ...clinicalKeys(child, `${path}.${key}`),
    ]);
  }
  return [];
}

test.describe('privacy', () => {
  test('no platform response or screen carries identified clinical data', async ({
    page,
    request,
  }) => {
    const bodies: { url: string; body: unknown }[] = [];
    page.on('response', async (response) => {
      if (response.url().includes('/api/platform/') && response.ok()) {
        try {
          bodies.push({ url: response.url(), body: await response.json() });
        } catch {
          /* non-JSON (204) */
        }
      }
    });
    const token = await apiToken(request, 'superadmin@test.com');
    const list = await request.get('/api/platform/organizations?pageSize=1', {
      headers: auth(token),
    });
    const { items } = (await list.json()) as { items: { id: string }[] };
    const secretary = await apiToken(request, 'secretaria@test.com');
    const patients = await request.get('/api/patients', { headers: auth(secretary) });
    const names = ((await patients.json()) as { items: { fullName: string }[] }).items.map(
      (p) => p.fullName,
    );
    expect(names.length).toBeGreaterThan(0);
    await signIn(page, 'superadmin@test.com');

    for (const path of [
      '/app/plataforma',
      '/app/organizacoes',
      `/app/organizacoes/${items[0].id}`,
      `/app/organizacoes/${items[0].id}/suporte`,
      '/app/auditoria-plataforma',
    ]) {
      await page.goto(path);
      await expect(page.getByRole('heading').first()).toBeVisible();
      await page.waitForLoadState('networkidle');
      const text = await page.locator('app-shell').innerText();
      expect(
        names.filter((name) => text.includes(name)),
        path,
      ).toEqual([]);
    }

    expect(bodies.length).toBeGreaterThan(0);
    expect(bodies.flatMap(({ url, body }) => clinicalKeys(body).map((k) => `${url} ${k}`))).toEqual(
      [],
    );
  });
});

test.describe('clinic staff', () => {
  test('gets "sem permissão" at /app/organizacoes and no platform call succeeds', async ({
    page,
    request,
  }) => {
    const calls = await platformCalls(page);
    await signIn(page, 'admin@test.com');
    await page.goto('/app/organizacoes');
    await expect(page.getByRole('heading', { name: 'Sem acesso' })).toBeVisible();
    for (const path of ['/app/plataforma', '/app/auditoria-plataforma']) {
      await page.goto(path);
      await expect(page.getByRole('heading', { name: 'Sem acesso' })).toBeVisible();
    }
    expect(calls.filter((call) => call.status < 400)).toEqual([]);
    await expectApiRefuses(request);
  });
});

/** The screen being hidden is not the control: the API refuses the same call. */
async function expectApiRefuses(request: APIRequestContext): Promise<void> {
  const token = await apiToken(request, 'admin@test.com');
  const response = await request.get('/api/platform/organizations', { headers: auth(token) });
  expect(response.status()).toBe(403);
}

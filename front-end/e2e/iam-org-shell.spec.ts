import { expect, type Page, test } from '@playwright/test';

/** Dev seed password (back-end/src/Clinical.DevSeed/README.md). Dev/test only. */
const PASSWORD = process.env['E2E_PASSWORD'] ?? 'Password@123';

async function signIn(page: Page, email: string): Promise<void> {
  await page.goto('/');
  await expect(page.getByRole('heading', { name: 'Entrar' })).toBeVisible();
  await page.getByLabel('E-mail').fill(email);
  await page.getByLabel('Senha', { exact: true }).fill(PASSWORD);
  await page.getByRole('button', { name: 'Entrar' }).click();
}

async function openUnits(page: Page): Promise<void> {
  const desktop = (page.viewportSize()?.width ?? 0) >= 992;
  if (desktop) {
    await page
      .getByRole('navigation', { name: 'Navegação principal' })
      .getByRole('link', { name: 'Unidades' })
      .click();
  } else {
    // Unidades sits in the bar or, with more built destinations, under "Mais".
    const tab = page.getByRole('tab', { name: 'Unidades' });
    if (await tab.count()) {
      await tab.click();
    } else {
      await page.getByRole('tab', { name: 'Mais' }).click();
      await page.getByRole('link', { name: 'Unidades' }).click();
    }
  }
  await expect(page.getByRole('heading', { name: 'Unidades' })).toBeVisible();
}

test('admin signs in, creates a unit, switches unit and signs out', async ({ page }, info) => {
  const name = `E2E ${info.project.name} ${Date.now()}`;

  await signIn(page, 'admin@test.com');
  await expect(page).toHaveURL(/\/app\//);

  await openUnits(page);
  await page
    .getByRole('link', { name: 'Nova unidade' })
    .or(page.getByRole('button', { name: 'Nova unidade' }))
    .first()
    .click();
  await expect(page.getByRole('heading', { name: 'Nova unidade' })).toBeVisible();

  await page.getByLabel('Nome').fill(name);
  await page.getByRole('tab', { name: 'Endereço' }).click();
  await page.getByLabel('CEP').fill('01001-000');
  await page.getByLabel('Rua').fill('Praça da Sé');
  await page.getByLabel('Número').fill('100');
  await page.getByLabel('Bairro').fill('Sé');
  await page.getByLabel('Cidade').fill('São Paulo');
  await page.getByLabel('UF').selectOption('SP');
  await page.getByRole('button', { name: 'Salvar' }).click();

  await expect(page.getByRole('heading', { name: 'Unidades' })).toBeVisible();
  await expect(page.getByText(name)).toBeVisible();
  await page.screenshot({ path: `e2e/.results/units-${info.project.name}.png`, fullPage: true });

  // The new unit has no membership for the creator, so switch to another seeded unit.
  const switcher = page.getByRole('button', { name: /Unidade ativa: .*Trocar unidade/ });
  const before = await switcher.getAttribute('aria-label');
  await switcher.click();
  // Scope to the open overlay: on 360 px the units table also renders list items behind it.
  await page
    .locator('ion-modal, ion-popover')
    .filter({ visible: true })
    .last()
    .getByRole('listitem')
    .filter({ hasNotText: 'Unidade atual' })
    .getByRole('button')
    .first()
    .click();
  await expect(switcher).not.toHaveAttribute('aria-label', before ?? '');

  await page.getByRole('button', { name: 'Conta' }).click();
  await page.getByRole('button', { name: 'Sair', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Entrar' })).toBeVisible();
  await expect(page.getByLabel('Senha', { exact: true })).toHaveValue('');
});

test('secretary does not see Unidades and gets the forbidden page by URL', async ({ page }) => {
  await signIn(page, 'secretaria@test.com');
  await expect(page).toHaveURL(/\/app\/pacientes/);
  await expect(page.getByRole('link', { name: 'Unidades' })).toHaveCount(0);
  await page.goto('/app/unidades');
  await expect(page.getByRole('heading', { name: 'Sem acesso' })).toBeVisible();
});

// The super admin lands on the Painel (platform-admin-ui): see platform-admin.spec.ts.
test('paciente@test.com lands on Nova consulta, never on a 403', async ({ page }) => {
  await signIn(page, 'paciente@test.com');
  await expect(page).toHaveURL(/\/app\/agendar/);
  await expect(page.getByText('Nova consulta').first()).toBeVisible();
  await expect(page.getByRole('heading', { name: 'Sem acesso' })).toHaveCount(0);
});

for (const email of ['admin@test.com']) {
  test(`${email} lands on Indicadores, never on a 403`, async ({ page }) => {
    await signIn(page, email);
    await expect(page).toHaveURL(/\/app\/indicadores/);
    await expect(page.getByRole('heading', { name: 'Indicadores' })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Sem acesso' })).toHaveCount(0);
  });
}

test('clinician lands on Agenda and sees Minha agenda', async ({ page }) => {
  await signIn(page, 'clinico@test.com');
  await expect(page).toHaveURL(/\/app\/agenda/);
  await expect(page.getByRole('heading', { name: 'Agenda', exact: true })).toBeVisible();
  await expect(
    page
      .getByRole('link', { name: 'Minha agenda' })
      .or(page.getByRole('tab', { name: 'Minha agenda' })),
  ).toBeVisible();
});

test('secretary lands on Pacientes', async ({ page }) => {
  await signIn(page, 'secretaria@test.com');
  await expect(page).toHaveURL(/\/app\/pacientes/);
  await expect(page.getByRole('heading', { name: 'Pacientes', level: 1 })).toBeVisible();
});

test('360 px: org name, tab labels and invitation filters stay readable', async ({
  page,
}, info) => {
  test.skip(info.project.name !== 'mobile-360', 'mobile layout only');
  await signIn(page, 'admin@test.com');
  await expect(page).toHaveURL(/\/app\//);

  const org = page.locator('.context-row .org');
  await expect(org).toBeVisible();
  const orgBox = await org.boundingBox();
  expect(orgBox!.width).toBeGreaterThanOrEqual(90);
  expect(orgBox!.height).toBeLessThan(24);

  const labels = page.locator('ion-tab-button ion-label');
  for (const overflow of await labels.evaluateAll((els) =>
    els.map((el) => el.scrollWidth - el.clientWidth),
  )) {
    expect(overflow).toBeLessThanOrEqual(0);
  }

  await page.goto('/app/convites');
  const revoked = page.getByRole('radio', { name: 'Revogados' });
  await revoked.scrollIntoViewIfNeeded();
  await expect(revoked).toBeInViewport();
  expect(await revoked.evaluate((el) => el.scrollWidth - el.clientWidth)).toBeLessThanOrEqual(0);
});

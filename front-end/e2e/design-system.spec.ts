import AxeBuilder from '@axe-core/playwright';
import { expect, type Page, test } from '@playwright/test';

/** Dev seed password (back-end/src/Clinical.DevSeed/README.md). Dev/test only. */
const PASSWORD = process.env['E2E_PASSWORD'] ?? 'Clinica-Dev-2026';
const THEMES = ['light', 'dark'] as const;
const AXE_TAGS = ['wcag2a', 'wcag2aa', 'wcag21aa', 'wcag22aa'];

/** ion-content scrolls inside its shadow DOM, so grow the viewport to the content height first. */
async function fullScreenshot(page: Page, path: string): Promise<void> {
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
  await page.screenshot({ path });
  if (size) await page.setViewportSize(size);
}

async function audit(page: Page, name: string, project: string, theme: string): Promise<void> {
  // Let the 250 ms floating-label and 300 ms page transitions settle before capture and axe.
  await page.waitForTimeout(600);
  await fullScreenshot(page, `e2e/.results/${name}-${project}-${theme}.png`);
  const { violations } = await new AxeBuilder({ page }).withTags(AXE_TAGS).analyze();
  expect(
    violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.target.join(' ')).join(' | ')}`),
  ).toEqual([]);
}

async function signIn(page: Page, email: string): Promise<void> {
  await page.goto('/entrar');
  await expect(page.getByRole('heading', { name: 'Entrar' })).toBeVisible();
  await page.getByLabel('E-mail').fill(email);
  await page.getByLabel('Senha', { exact: true }).fill(PASSWORD);
  await page.getByRole('button', { name: 'Entrar' }).click();
}

for (const theme of THEMES) {
  test.describe(`design system, tema ${theme}`, () => {
    test.beforeEach(async ({ page }) => {
      await page.emulateMedia({ colorScheme: theme });
    });

    test('showcase', async ({ page }, info) => {
      await page.goto('/design');
      await expect(page.getByRole('heading', { name: 'Vitrine do design system' })).toBeVisible();
      await expect(page.locator('html')).toHaveClass(
        theme === 'dark' ? /ion-palette-dark/ : /^(?!.*ion-palette-dark)/,
      );
      await audit(page, 'showcase', info.project.name, theme);
    });

    test('showcase with the sheet open', async ({ page }, info) => {
      await page.goto('/design');
      await page.getByRole('button', { name: 'Abrir folha' }).click();
      await expect(page.getByRole('heading', { name: 'Trocar unidade' })).toBeVisible();
      await audit(page, 'showcase-sheet', info.project.name, theme);
    });

    test('login, with errors', async ({ page }, info) => {
      await page.goto('/entrar');
      await expect(page.getByRole('heading', { name: 'Entrar' })).toBeVisible();
      await audit(page, 'login', info.project.name, theme);
      await page.getByRole('button', { name: 'Entrar' }).click();
      await expect(page.getByText('Informe um e-mail válido.')).toBeVisible();
      await audit(page, 'login-error', info.project.name, theme);
    });

    test('organization picker', async ({ page }, info) => {
      await signIn(page, 'multiorg@clinical.test');
      await expect(page.getByRole('heading', { name: 'Escolha a organização' })).toBeVisible();
      await audit(page, 'organization', info.project.name, theme);
    });

    test('units list, form and 403', async ({ page }, info) => {
      await signIn(page, 'admin@clinical.test');
      await expect(page).toHaveURL(/\/app\//);
      await page.goto('/app/unidades');
      await expect(page.getByRole('heading', { name: 'Unidades', level: 1 })).toBeVisible();
      await expect(page.locator('.row-target, .stack__item').first()).toBeVisible();
      await audit(page, 'units', info.project.name, theme);

      await page.goto('/app/unidades/nova');
      await expect(page.getByRole('heading', { name: 'Nova unidade' })).toBeVisible();
      await audit(page, 'unit-form', info.project.name, theme);
      await page.getByRole('button', { name: 'Salvar' }).click();
      await expect(page.getByText('Campo obrigatório.').first()).toBeVisible();
      await audit(page, 'unit-form-error', info.project.name, theme);
    });

    test('forbidden page', async ({ page }, info) => {
      await signIn(page, 'secretaria@clinical.test');
      await expect(page).toHaveURL(/\/app\//);
      await page.goto('/app/unidades');
      await expect(page.getByRole('heading', { name: 'Sem acesso' })).toBeVisible();
      await audit(page, 'forbidden', info.project.name, theme);
    });
  });
}

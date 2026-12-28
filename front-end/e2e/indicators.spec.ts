import { expect, test } from '@playwright/test';
import { signIn } from './support';

test.describe('Indicadores', () => {
  test('admin ve receita e ticket medio', async ({ page }) => {
    await signIn(page, 'admin@test.com');
    await page.goto('/app/indicadores');
    await expect(page.getByRole('heading', { name: 'Indicadores', level: 1 })).toBeVisible();
    await expect(page.locator('.cards')).toContainText('Receita');
    await expect(page.locator('.cards')).toContainText('Ticket médio');
    await expect(page.locator('.chart')).toHaveAttribute('aria-hidden', 'true');
  });

  test('secretario nao ve receita nem ticket medio', async ({ page }) => {
    await signIn(page, 'secretaria@test.com');
    await page.goto('/app/indicadores');
    await expect(page.locator('.cards')).toContainText('Agendadas');
    await expect(page.locator('.cards')).not.toContainText('Receita');
    await expect(page.locator('.cards')).not.toContainText('Ticket médio');
  });
});

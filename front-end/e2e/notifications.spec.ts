import AxeBuilder from '@axe-core/playwright';
import { execFileSync } from 'node:child_process';
import { expect, type APIRequestContext, test } from '@playwright/test';
import { apiToken, auth, cancel, getJson, setUp, signIn, slots, type Fixture } from './support';

const AXE_TAGS = ['wcag2a', 'wcag2aa', 'wcag21aa', 'wcag22aa'];

/** Dev database through the compose container (superuser): the API has no account-link endpoint yet. */
function sql(statement: string): void {
  const container =
    process.env['E2E_PG_CONTAINER'] ??
    execFileSync('docker', ['ps', '-q', '--filter', 'ancestor=postgres:18-alpine'])
      .toString()
      .trim()
      .split('\n')[0];
  execFileSync('docker', [
    'exec',
    container,
    'psql',
    '-U',
    'clinical',
    '-d',
    'clinical',
    '-v',
    'ON_ERROR_STOP=1',
    '-c',
    statement,
  ]);
}

/** Unread count from the bell label ("Notificações, 3 não lidas"); 0 when there is none. */
function countOf(label: string | null): number {
  return Number(/(\d+) não lidas?/.exec(label ?? '')?.[1] ?? 0);
}

async function book(request: APIRequestContext, f: Fixture): Promise<string> {
  const token = await apiToken(request, 'secretaria@test.com');
  const [first] = await slots(request, f, f.day);
  const response = await request.post('/api/scheduling/appointments', {
    headers: auth(token),
    data: {
      unitId: f.unitId,
      clinicianId: f.clinicianId,
      patientId: f.patientId,
      serviceId: f.serviceId,
      startsAt: first,
      confirmed: false,
    },
  });
  expect(response.status(), await response.text()).toBe(201);
  return ((await response.json()) as { id: string }).id;
}

test.describe('Notificações e agenda em tempo real', () => {
  let f: Fixture;

  test.beforeAll(async ({ request }) => {
    f = await setUp(request);
  });

  test('agenda aberta atualiza sozinha quando outra sessão cria consulta', async ({
    page,
    request,
  }) => {
    await signIn(page, 'secretaria@test.com');
    await page.goto(`/app/agenda?d=${f.day}&v=dia`);
    await expect(page.getByText('Nenhuma consulta neste dia')).toBeVisible();

    const id = await book(request, f);

    await expect(page.getByText(f.patientName)).toBeVisible({ timeout: 10_000 });
    await cancel(request, await apiToken(request, 'secretaria@test.com'), id);
  });

  test('agenda de outro dia não recarrega com evento de hoje', async ({ page, request }) => {
    const other = new Date(`${f.day}T12:00:00Z`);
    other.setDate(other.getDate() + 1);
    await signIn(page, 'secretaria@test.com');
    await page.goto(`/app/agenda?d=${other.toISOString().slice(0, 10)}&v=dia`);
    await expect(page.getByText('Nenhuma consulta neste dia')).toBeVisible();
    let reloads = 0;
    page.on('request', (r) => {
      if (r.url().includes('/api/scheduling/appointments')) reloads++;
    });

    const id = await book(request, f);
    await page.waitForTimeout(2_000);

    expect(reloads).toBe(0);
    await cancel(request, await apiToken(request, 'secretaria@test.com'), id);
  });

  test('sino conta, central lista e marcar lida baixa o contador', async ({ page, request }) => {
    const token = await apiToken(request, 'secretaria@test.com');
    const me = await getJson<{ user: { id: string } }>(request, token, '/api/me/context');
    const before = await getJson<{ count: number }>(
      request,
      token,
      '/api/notifications/unread-count',
    );
    sql(`UPDATE patients.patients SET user_id = '${me.user.id}' WHERE id = '${f.patientId}'`);

    try {
      await signIn(page, 'secretaria@test.com');
      // Ionic moves aria-label from the host to the inner link.
      const bell = page.getByTestId('notification-bell').locator('a, button').first();
      await expect(bell).toBeVisible();

      const id = await book(request, f);
      // Earlier tests leave outbox rows that deliver once the account is linked: only assert growth.
      await expect(bell).toHaveAttribute('aria-label', /Notificações, \d+ não lidas/, {
        timeout: 30_000,
      });
      await expect
        .poll(async () => countOf(await bell.getAttribute('aria-label')), { timeout: 30_000 })
        .toBeGreaterThan(Number(before.count));
      await expect(page.getByText('Consulta agendada').first()).toBeVisible();

      await bell.click();
      await expect(page).toHaveURL(/\/app\/notificacoes/);
      await expect(page.getByRole('heading', { name: 'Notificações' })).toBeVisible();
      const unreadRow = page.locator('.item--unread').first();
      await expect(unreadRow).toBeVisible();
      expect((await new AxeBuilder({ page }).withTags(AXE_TAGS).analyze()).violations).toEqual([]);

      // Late deliveries from earlier tests may still arrive: follow this very row, not the total.
      const row = (await unreadRow.elementHandle())!;
      await row.click();
      await expect
        .poll(() => row.evaluate((el) => el.classList.contains('item--unread')))
        .toBe(false);

      await page.getByRole('button', { name: 'Marcar todas como lidas' }).click();
      await expect(bell).toHaveAttribute('aria-label', 'Notificações');
      await cancel(request, token, id);
    } finally {
      sql(`UPDATE patients.patients SET user_id = NULL WHERE id = '${f.patientId}'`);
    }
  });
});

import { chromium } from '../front-end/node_modules/@playwright/test/index.mjs';
const BASE = 'http://localhost:4211';
const b = await chromium.launch();
const c = await b.newContext({
  baseURL: BASE,
  viewport: { width: 360, height: 780 },
  locale: 'pt-BR',
});
const p = await c.newPage();
p.on('console', (m) => console.log('console:', m.text().slice(0, 200)));
await p.goto('/entrar');
await p.getByLabel('E-mail').fill('secretaria@test.com');
await p.getByLabel('Senha', { exact: true }).fill('Password@123');
await p.getByRole('button', { name: 'Entrar' }).click();
await p.waitForURL(/\/app\//);
await p.goto('/app/agenda/nova?d=2027-02-02');
const pick = async (label, opt) => {
  await p.locator('app-field').filter({ hasText: label }).locator('ion-select').click();
  await p.locator('ion-popover').last().getByRole('radio', { name: opt }).click();
  await p.waitForTimeout(800);
};
await pick('Serviço', /odontológica/);
await pick('Profissional', /Clinico/);
const hour = p.getByRole('listbox', { name: 'Hora' });
await hour.waitFor();
await p.waitForTimeout(1500);
const st = async () =>
  console.log(
    await p.evaluate(() =>
      [...document.querySelectorAll('[role=listbox]')].map((l) => [
        l.getAttribute('aria-label'),
        l.scrollTop,
        [...l.querySelectorAll('[aria-selected=true]')].map((o) => o.textContent.trim()),
      ]),
    ),
  );
await st();
await hour.focus();
await p.keyboard.press('ArrowDown');
await p.waitForTimeout(600);
await st();
await p.waitForTimeout(1000);
await st();
await b.close();

import { chromium } from '../front-end/node_modules/@playwright/test/index.mjs';
const BASE = 'http://localhost:4211';
const b = await chromium.launch();
const c = await b.newContext({
  baseURL: BASE,
  viewport: { width: 360, height: 780 },
  locale: 'pt-BR',
});
const p = await c.newPage();
await p.goto('/entrar');
await p.getByLabel('E-mail').fill('secretaria@test.com');
await p.getByLabel('Senha', { exact: true }).fill('Password@123');
await p.getByRole('button', { name: 'Entrar' }).click();
await p.waitForURL(/\/app\//);
await p.goto('/app/agenda/nova');
await p.waitForTimeout(4000);
await p.screenshot({ path: '.shots/progress/probe-nova.png', fullPage: true });
console.log(
  await p
    .locator('ion-select')
    .evaluateAll((e) =>
      e.map((x) => [
        x.getAttribute('aria-label'),
        x.shadowRoot?.querySelector('button')?.outerHTML.slice(0, 250),
      ]),
    ),
);
await b.close();

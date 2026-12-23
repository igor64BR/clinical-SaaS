// Local screenshot helper (not committed). Usage: node .shots/capture.mjs <outDir> [tag]
import { chromium } from '../front-end/node_modules/@playwright/test/index.mjs';

const BASE = process.env.BASE ?? 'http://localhost:4211';
const OUT = process.argv[2] ?? '.shots/progress';
const TAG = process.argv[3] ?? '';
const PASSWORD = 'Password@123';
const TODAY = '2026-12-23';

async function api(path, { token, method = 'GET', body } = {}) {
  const r = await fetch(BASE + path, {
    method,
    headers: {
      'content-type': 'application/json',
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
    },
    body: body ? JSON.stringify(body) : undefined,
  });
  return { status: r.status, json: await r.json().catch(() => null) };
}
const login = async (email) =>
  (await api('/api/auth/login', { method: 'POST', body: { email, password: PASSWORD } })).json
    .accessToken;

async function seedAppointments() {
  const sec = await login('secretaria@test.com');
  const clin = await login('clinico@test.com');
  const ctx = (await api('/api/me/context', { token: sec })).json;
  const me = (await api('/api/me/context', { token: clin })).json;
  const unitId = ctx.activeUnit.id;
  const services = (await api('/api/catalog/services', { token: sec })).json;
  const svc = (name) => services.find((s) => s.name === name);
  const found = (await api('/api/patients?search=a', { token: sec })).json.items;
  const pick = (n) => found.find((p) => p.fullName.startsWith(n));
  const plan = [
    ['Caio Moreira', 'Avaliação odontológica', '12:00', true],
    ['Sarah Moreira', 'Limpeza e profilaxia', '12:30', false],
    ['Felipe Pereira', 'Avaliação odontológica', '13:30', true],
    ['Bernardo Braga', 'Clareamento', '17:00', false],
  ];
  for (const [patient, service, hhmm, confirmed] of plan) {
    const p = pick(patient);
    const s = svc(service);
    if (!p || !s) {
      console.log('missing', patient, service);
      continue;
    }
    const r = await api('/api/scheduling/appointments', {
      token: sec,
      method: 'POST',
      body: {
        unitId,
        clinicianId: me.user.id,
        patientId: p.id,
        serviceId: s.id,
        startsAt: `${TODAY}T${hhmm}:00Z`,
        confirmed,
      },
    });
    console.log(patient, r.status, r.json?.id ?? '');
  }
  return { unitId, clinicianId: me.user.id };
}

async function signIn(page, email) {
  await page.goto('/entrar');
  await page.getByLabel('E-mail').fill(email);
  await page.getByLabel('Senha', { exact: true }).fill(PASSWORD);
  await page.getByRole('button', { name: 'Entrar' }).click();
  await page.waitForURL(/\/app\//, { timeout: 30000 });
}

async function theme(page, dark) {
  await page.evaluate((d) => {
    document.documentElement.classList.toggle('ion-palette-dark', d);
    document.documentElement.classList.toggle('dark', d);
  }, dark);
  await page.waitForTimeout(400);
}

const browser = await chromium.launch();
await seedAppointments();
const sizes = { 360: { width: 360, height: 780 }, 1280: { width: 1280, height: 800 } };
const only = process.env.ONLY?.split(',');
for (const [name, viewport] of Object.entries(sizes)) {
  if (only && !only.includes(name)) continue;
  for (const dark of [false, true]) {
    const mode = dark ? 'dark' : 'light';
    // Clinician: Minha agenda (clock fixed at 09:10 local so the 09:00 visit reads "Agora") and a visit.
    const ctx = await browser.newContext({
      baseURL: BASE,
      viewport,
      locale: 'pt-BR',
      timezoneId: 'America/Sao_Paulo',
    });
    const page = await ctx.newPage();
    await page.clock.install({ time: new Date('2026-12-23T12:10:00Z') });
    await signIn(page, 'clinico@test.com');
    await page.goto('/app/minha-agenda');
    await page.locator('li.item').first().waitFor();
    await theme(page, dark);
    await page.screenshot({ path: `${OUT}/${TAG}minha-agenda-${name}-${mode}.png` });
    await page.locator('.item__link').first().click();
    await page.getByRole('group', { name: 'Ações da consulta' }).waitFor();
    await theme(page, dark);
    await page.screenshot({ path: `${OUT}/${TAG}consulta-clinico-${name}-${mode}.png` });
    await ctx.close();

    // Front desk: new appointment with the wheel, and visit detail.
    const ctx2 = await browser.newContext({
      baseURL: BASE,
      viewport,
      locale: 'pt-BR',
      timezoneId: 'America/Sao_Paulo',
    });
    const p2 = await ctx2.newPage();
    await signIn(p2, 'secretaria@test.com');
    await p2.goto('/app/agenda/nova');
    await p2.locator('app-field').filter({ hasText: 'Serviço' }).locator('ion-select').click();
    await p2.getByRole('radio', { name: /Avaliação odontológica/ }).click();
    await p2.locator('app-field').filter({ hasText: 'Profissional' }).locator('ion-select').click();
    await p2.getByRole('radio').first().click();
    await p2.waitForTimeout(500);
    await p2.getByRole('listbox', { name: 'Hora' }).waitFor();
    await p2.waitForTimeout(800);
    await theme(p2, dark);
    await p2.getByRole('listbox', { name: 'Minuto' }).scrollIntoViewIfNeeded();
    await p2.waitForTimeout(300);
    await p2.screenshot({ path: `${OUT}/${TAG}nova-consulta-${name}-${mode}.png` });
    await p2.goto('/app/agenda');
    await p2.locator('.item__link').first().waitFor();
    await p2.locator('.item__link').first().click();
    await p2.getByRole('group', { name: 'Ações da consulta' }).waitFor();
    await theme(p2, dark);
    await p2.screenshot({ path: `${OUT}/${TAG}consulta-secretaria-${name}-${mode}.png` });
    await ctx2.close();
  }
}
await browser.close();

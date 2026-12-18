import { defineConfig, devices } from '@playwright/test';

/** E2E against the running compose stack (front :4200 proxying /api to the back) with the dev seed. */
export default defineConfig({
  testDir: './e2e',
  outputDir: './e2e/.results',
  fullyParallel: false,
  workers: 1,
  // Dev server compiles on demand: the first paint of a cold page takes a few seconds.
  timeout: 60_000,
  expect: { timeout: 15_000 },
  retries: 0, // TEMP stability probe: revert before merge
  repeatEach: process.env['CI'] ? 10 : 1, // TEMP stability probe: revert before merge
  reporter: process.env['CI']
    ? [['list'], ['html', { open: 'never', outputFolder: 'e2e/.report' }]]
    : 'list',
  use: {
    baseURL: process.env['E2E_BASE_URL'] ?? 'http://localhost:4200',
    locale: 'pt-BR',
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
  },
  projects: [
    {
      name: 'mobile-360',
      use: { ...devices['Desktop Chrome'], viewport: { width: 360, height: 780 } },
    },
    {
      name: 'desktop-1280',
      use: { ...devices['Desktop Chrome'], viewport: { width: 1280, height: 800 } },
    },
  ],
});

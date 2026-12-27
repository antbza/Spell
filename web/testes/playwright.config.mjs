// Validação visual (spec 005, R11): compara cada tela com a referência guardada no repositório.
// As referências do CI são geradas no Ubuntu pelo workflow manual "Referências visuais".
import { defineConfig, devices } from '@playwright/test';
import { chrome } from './comum.mjs';

export default defineConfig({
  testDir: '.',
  testMatch: 'visual.spec.mjs',
  snapshotPathTemplate: '{testDir}/referencias/{platform}/{arg}{ext}',
  timeout: 120000,
  workers: 1,
  reporter: [['list']],
  expect: { toHaveScreenshot: { maxDiffPixelRatio: 0.02, threshold: 0.2 } },
  use: { ...devices['Pixel 7'], serviceWorkers: 'block', launchOptions: { executablePath: chrome() } },
});

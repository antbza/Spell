// Validação visual (spec 005, R11): compara cada tela com a referência guardada no repositório.
// As referências do CI são geradas no Ubuntu pelo workflow manual "Referências visuais".
import { defineConfig, devices } from '@playwright/test';
import { chrome, argumentos } from './comum.mjs';

// MOTOR=unity compara o build WebGL com as referências dele, em outra pasta.
const pasta = process.env.MOTOR === 'unity' ? 'referencias-unity' : 'referencias';

export default defineConfig({
  testDir: '.',
  testMatch: 'visual.spec.mjs',
  snapshotPathTemplate: '{testDir}/' + pasta + '/{platform}/{arg}{ext}',
  timeout: 300000,
  workers: 1,
  reporter: [['list']],
  // No runner o WebGL desenha com swiftshader (CPU): cada foto é lenta e a transição de entrada
  // demora mais; 30 s dão folga para o Playwright conseguir duas fotos iguais seguidas.
  expect: { timeout: 30000, toHaveScreenshot: { maxDiffPixelRatio: 0.02, threshold: 0.2 } },
  use: { ...devices['Pixel 7'], serviceWorkers: 'block', launchOptions: { executablePath: chrome(), args: argumentos } },
});

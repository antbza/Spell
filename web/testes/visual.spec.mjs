// Cada tela fixa do jogo contra a referência (spec 005, R11). Uso: SITE=<pasta-do-site> npx playwright test
// O combate fica de fora: os monstros andam o tempo todo. Ele é coberto pelo e2e.mjs e pelas capturas.
import { test, expect } from '@playwright/test';
import { servir } from './comum.mjs';

let site;
test.beforeAll(() => { site = servir(process.env.SITE || '../../site'); });
test.afterAll(() => site.fechar());

const telas = ['titulo', 'treino', 'sala1', 'conquista', 'sala2', 'diario', 'fim'];

for (const [n, tela] of telas.entries()) {
  test(`tela ${tela}`, async ({ page }) => {
    const erros = [];
    page.on('pageerror', e => erros.push(e.message));
    await page.goto(site.url);
    await page.waitForFunction(() => window.spell, null, { timeout: 60000 });
    await page.evaluate(() => document.fonts.ready);
    if (tela !== 'titulo') await page.evaluate(t => window.spell.irPara(t), tela);
    await page.waitForTimeout(800);
    await expect(page).toHaveScreenshot(`${n + 1}-${tela}.png`);
    expect(erros).toEqual([]);
  });
}

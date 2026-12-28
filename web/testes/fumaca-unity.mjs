// Fumaça da versão web em Unity WebGL (spec 003): abre o build num celular emulado, espera o Unity carregar,
// confere a ponte window.spell, toca na tela e procura erros no console.
// Uso: node fumaca-unity.mjs <pasta-do-site> [pasta-das-fotos]
import { chromium, devices } from 'playwright-core';
import fs from 'node:fs';
import path from 'node:path';
import { servir, chrome, relatorio } from './comum.mjs';

const site = servir(process.argv[2] || '../../site');
const fotos = process.argv[3] ? path.resolve(process.argv[3]) : null;
const { conferir } = relatorio();
let falhou = false;
const ok = (c, m) => { if (!conferir(c, m)) falhou = true; };

// WebGL 2 sem placa de vídeo: o Chrome usa o SwiftShader.
const navegador = await chromium.launch({ executablePath: chrome(), args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const contexto = await navegador.newContext({ ...devices['Pixel 7'], serviceWorkers: 'block' });
const pagina = await contexto.newPage();
const erros = [];
pagina.on('pageerror', e => erros.push(e.message));
pagina.on('console', m => { if (m.type() === 'error') erros.push(m.text()); });

try {
  const t0 = Date.now();
  await pagina.goto(site.url);
  await pagina.waitForFunction(() => window.spell && window.spell.pronto && window.spell.unity, null, { timeout: 180000 });
  ok(true, `o Unity carregou em ${((Date.now() - t0) / 1000).toFixed(1)} s (sem placa de vídeo)`);
  const v = await pagina.evaluate(() => ({ versao: window.spell.versao, motor: window.spell.motor, publicada: window.spell._dados.versao }));
  ok(v.motor === 'unity-webgl', 'motor: ' + v.motor);
  ok(!!v.versao && v.versao === v.publicada, `versão da página ${v.versao} igual à do jogo ${v.publicada}`);
  await pagina.waitForTimeout(2000);
  const cam = await pagina.evaluate(() => window.spell._dados.camera);
  ok(!!cam && cam.escala > 0, 'a ponte publica a câmera: ' + JSON.stringify(cam));
  if (fotos) { fs.mkdirSync(fotos, { recursive: true }); await pagina.screenshot({ path: path.join(fotos, 'unity-1-titulo.png') }); }

  // A imagem não está vazia: o canvas tem cores diferentes.
  const cores = await pagina.evaluate(() => new Promise(ok => requestAnimationFrame(() => {
    const c = document.getElementById('unity-canvas'), t = document.createElement('canvas');
    t.width = 40; t.height = 80; const g = t.getContext('2d'); g.drawImage(c, 0, 0, 40, 80);
    const d = g.getImageData(0, 0, 40, 80).data, vistas = new Set();
    for (let i = 0; i < d.length; i += 4) vistas.add((d[i] >> 4) + ',' + (d[i + 1] >> 4) + ',' + (d[i + 2] >> 4));
    ok(vistas.size);
  })));
  ok(cores > 8, `a tela tem ${cores} tons diferentes (não está em branco)`);

  // Um traço de dedo na metade de baixo não pode quebrar nada.
  const box = await pagina.locator('#unity-canvas').boundingBox();
  await pagina.mouse.move(box.width * 0.3, box.height * 0.75);
  await pagina.mouse.down();
  for (let i = 1; i <= 20; i++) await pagina.mouse.move(box.width * (0.3 + 0.02 * i), box.height * (0.75 - 0.005 * i));
  await pagina.mouse.up();
  await pagina.waitForTimeout(1500);
  if (fotos) await pagina.screenshot({ path: path.join(fotos, 'unity-2-depois-do-traco.png') });

  ok(erros.length === 0, 'sem erros no console' + (erros.length ? ': ' + erros.slice(0, 5).join(' | ') : ''));
} catch (e) {
  ok(false, String(e));
} finally {
  await navegador.close();
  site.fechar();
}
process.exit(falhou ? 1 : 0);

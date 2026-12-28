// E2E de estabilidade: a tela não pode mudar sozinha nem recarregar.
// Celular emulado (Pixel 7, toque de verdade). Vale para a web leve e para o Unity WebGL. Uso: node estabilidade.mjs <pasta-do-site | url>
import { chromium, devices } from 'playwright-core';
import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import { argumentos, esperarJogo } from './comum.mjs';

const alvo = process.argv[2] || 'site';
let url = alvo, servidor = null;
if (!/^https?:/.test(alvo)) {
  const raiz = path.resolve(alvo);
  const tipos = { '.html': 'text/html', '.js': 'text/javascript', '.wasm': 'application/wasm', '.json': 'application/json',
    '.svg': 'image/svg+xml', '.png': 'image/png', '.webmanifest': 'application/manifest+json', '.ttf': 'font/ttf' };
  servidor = http.createServer((req, res) => {
    let p = path.join(raiz, decodeURIComponent(new URL(req.url, 'http://x').pathname));
    if (!p.startsWith(raiz)) { res.writeHead(403).end(); return; }
    if (fs.existsSync(p) && fs.statSync(p).isDirectory()) p = path.join(p, 'index.html');
    if (!fs.existsSync(p)) { res.writeHead(404).end(); return; }
    res.writeHead(200, { 'Content-Type': tipos[path.extname(p)] || 'application/octet-stream' });
    fs.createReadStream(p).pipe(res);
  }).listen(0);
  url = `http://127.0.0.1:${servidor.address().port}/`;
}

const chrome = [process.env.CHROME, '/usr/bin/google-chrome', '/usr/bin/google-chrome-stable', '/usr/bin/chromium',
  'C:/Program Files/Google/Chrome/Application/chrome.exe'].filter(Boolean).find(fs.existsSync);
const navegador = await chromium.launch({ executablePath: chrome, args: argumentos });
const contexto = await navegador.newContext({ ...devices['Pixel 7'] });
const pagina = await contexto.newPage();
const erros = [];
pagina.on('pageerror', e => erros.push(e.message));
pagina.on('console', m => { if (m.type() === 'error') erros.push(m.text()); });
let navegacoes = 0;
pagina.on('framenavigated', f => { if (f === pagina.mainFrame()) navegacoes++; });

let falhou = false;
const conferir = (ok, msg) => { console.log((ok ? 'ok    ' : 'FALHOU') + ' ' + msg); if (!ok) falhou = true; };
const tela = () => pagina.evaluate(() => window.spell.estado().tela);
// Registra cada troca de tela, com o momento, para achar pulos curtos entre duas leituras.
const historico = () => pagina.evaluate(() => window.spell.historico());
const paraPixel = async p => pagina.evaluate(q => window.spell.paraTela(q), p);

try {
  await pagina.goto(url);
  await esperarJogo(pagina);
  const n0 = navegacoes;
  await pagina.waitForTimeout(5000);
  conferir(await tela() === 'titulo', 'parado 5 s, continua no título');
  conferir((await historico()).length === 1, 'nenhuma troca de tela sem toque: ' + JSON.stringify(await historico()));
  conferir(navegacoes === n0, 'nenhuma navegação nem recarga');

  // Toque de verdade em "Treinar símbolos" (como um dedo: touchstart/pointerdown/click).
  const b = await paraPixel(await pagina.evaluate(() => window.spell.layout.treinar));
  await pagina.touchscreen.tap(b.x, b.y);
  // O Unity lê o toque no quadro seguinte; a web leve, na hora. Espera a troca por até 5 s.
  await pagina.waitForFunction(() => window.spell.estado().tela !== 'titulo', null, { timeout: 5000 }).catch(() => {});
  await pagina.waitForTimeout(300);
  const depoisDoToque = await tela();
  conferir(depoisDoToque === 'teste', 'o toque em Treinar símbolos abre o treino de símbolos (' + depoisDoToque + ')');
  await pagina.waitForTimeout(5000);
  conferir(await tela() === depoisDoToque, 'parado 5 s, continua na mesma tela');

  // A barra de endereço do celular muda a altura da janela.
  const v = pagina.viewportSize();
  for (const h of [v.height - 56, v.height, v.height - 120, v.height]) {
    await pagina.setViewportSize({ width: v.width, height: h });
    await pagina.waitForTimeout(250);
  }
  conferir(await tela() === depoisDoToque, 'mudar a altura da janela não troca a tela');
  conferir(navegacoes === n0, 'nenhuma navegação nem recarga depois dos toques');

  // A tecla Voltar do Android sai da tela cheia; não pode mandar para o título.
  await pagina.evaluate(() => document.dispatchEvent(new Event('fullscreenchange')));
  await pagina.keyboard.press('Escape');
  conferir(await tela() === depoisDoToque, 'sair da tela cheia não volta ao título');

  await pagina.waitForTimeout(1200);
  await pagina.keyboard.press('Escape');
  conferir(await tela() === depoisDoToque, 'um Esc sozinho não volta ao título');

  const h = await historico();
  conferir(h.length === 2, 'só uma troca de tela no teste todo: ' + JSON.stringify(h));
  conferir(erros.length === 0, 'sem erros no console' + (erros.length ? ': ' + erros.join(' | ') : ''));
} catch (e) {
  conferir(false, String(e));
} finally {
  await navegador.close();
  if (servidor) servidor.close();
}
process.exit(falhou ? 1 : 0);

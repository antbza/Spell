// Apoio dos testes da web: servidor do site, navegador com celular emulado e traço com toque de verdade.
import { chromium, devices } from 'playwright-core';
import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';

const tipos = { '.html': 'text/html', '.js': 'text/javascript', '.mjs': 'text/javascript', '.wasm': 'application/wasm',
  '.json': 'application/json', '.svg': 'image/svg+xml', '.png': 'image/png', '.webmanifest': 'application/manifest+json',
  '.dat': 'application/octet-stream', '.ttf': 'font/ttf' };

export function servir(pasta) {
  const raiz = path.resolve(pasta);
  const servidor = http.createServer((req, res) => {
    let p = path.join(raiz, decodeURIComponent(new URL(req.url, 'http://x').pathname));
    if (!p.startsWith(raiz)) { res.writeHead(403).end(); return; }
    if (fs.existsSync(p) && fs.statSync(p).isDirectory()) p = path.join(p, 'index.html');
    if (!fs.existsSync(p)) { res.writeHead(404).end(); return; }
    res.writeHead(200, { 'Content-Type': tipos[path.extname(p)] || 'application/octet-stream' });
    fs.createReadStream(p).pipe(res);
  }).listen(0);
  return { url: `http://127.0.0.1:${servidor.address().port}/`, fechar: () => servidor.close() };
}

export const chrome = () => [process.env.CHROME, '/usr/bin/google-chrome', '/usr/bin/google-chrome-stable', '/usr/bin/chromium',
  'C:/Program Files/Google/Chrome/Application/chrome.exe'].filter(Boolean).find(fs.existsSync);

/** Abre o jogo num Pixel 7 emulado (412×915, toque). */
export async function abrir(url, opcoes = {}) {
  const navegador = await chromium.launch({ executablePath: chrome() });
  const contexto = await navegador.newContext({ ...devices['Pixel 7'], serviceWorkers: 'block', ...opcoes });
  const pagina = await contexto.newPage();
  const erros = [];
  pagina.on('pageerror', e => erros.push(e.message));
  pagina.on('console', m => { if (m.type() === 'error') erros.push(m.text()); });
  await pagina.goto(url);
  await pagina.waitForFunction(() => window.spell, null, { timeout: 60000 });
  await pagina.evaluate(() => document.fonts.ready);
  const cdp = await contexto.newCDPSession(pagina);
  return { navegador, pagina, erros, cdp };
}

/** Pontos do modelo de uma magia, em unidades do mundo, centrados em (x, y) com o lado t. */
export function pontosDoModelo(f, x, y, t, passos = 5) {
  const l = f.linhas[0], p = [];
  for (let i = 0; i < l.length; i += 2) p.push({ x: x + l[i] * t, y: y + l[i + 1] * t });
  const r = [p[0]];
  for (let i = 1; i < p.length; i++) for (let k = 1; k <= passos; k++) r.push({ x: p[i - 1].x + (p[i].x - p[i - 1].x) * k / passos, y: p[i - 1].y + (p[i].y - p[i - 1].y) * k / passos });
  return r;
}

/** Desenha um traço com eventos de toque de verdade (Input.dispatchTouchEvent), como um dedo no celular. */
export async function tracar(pagina, cdp, pontos) {
  const tela = await pagina.evaluate(ps => ps.map(p => window.spell.paraTela(p)), pontos);
  const toque = p => [{ x: p.x, y: p.y, id: 1, radiusX: 4, radiusY: 4, force: 1 }];
  await cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: toque(tela[0]) });
  for (let i = 1; i < tela.length; i++) await cdp.send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: toque(tela[i]) });
  await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
}

/** Desenha um traço pelo mesmo caminho do dedo, mas num só passo (para o robô jogar rápido). */
export async function tracarRapido(pagina, pontos) {
  await pagina.evaluate(ps => { const s = window.spell; s.tocar(ps[0]); for (let i = 1; i < ps.length; i++) s.continuar({ ...ps[i] }); s.soltar(); }, pontos);
}

export function relatorio() {
  let falhou = false;
  const conferir = (ok, msg) => { console.log((ok ? 'ok    ' : 'FALHOU') + ' ' + msg); if (!ok) falhou = true; return ok; };
  return { conferir, get falhou() { return falhou; } };
}

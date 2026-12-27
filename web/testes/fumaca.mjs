// Teste de fumaça da versão web: abre o site publicado num Chrome sem tela, com tamanho de celular,
// e joga o começo do treino desenhando o Corte. Uso: node fumaca.mjs <pasta-do-site> [pasta-das-fotos]
import { chromium } from 'playwright-core';
import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';

const raiz = path.resolve(process.argv[2] || 'site');
const fotos = process.argv[3] ? path.resolve(process.argv[3]) : null;
const tipos = { '.html': 'text/html', '.js': 'text/javascript', '.mjs': 'text/javascript', '.wasm': 'application/wasm',
  '.json': 'application/json', '.svg': 'image/svg+xml', '.png': 'image/png', '.webmanifest': 'application/manifest+json', '.dat': 'application/octet-stream', '.ttf': 'font/ttf' };
const servidor = http.createServer((req, res) => {
  let p = path.join(raiz, decodeURIComponent(new URL(req.url, 'http://x').pathname));
  if (!p.startsWith(raiz)) { res.writeHead(403).end(); return; }
  if (fs.existsSync(p) && fs.statSync(p).isDirectory()) p = path.join(p, 'index.html');
  if (!fs.existsSync(p)) { res.writeHead(404).end(); return; }
  res.writeHead(200, { 'Content-Type': tipos[path.extname(p)] || 'application/octet-stream' });
  fs.createReadStream(p).pipe(res);
}).listen(0);
const url = `http://127.0.0.1:${servidor.address().port}/`;

const chrome = [process.env.CHROME, '/usr/bin/google-chrome', '/usr/bin/google-chrome-stable', '/usr/bin/chromium',
  'C:/Program Files/Google/Chrome/Application/chrome.exe'].filter(Boolean).find(fs.existsSync);
const navegador = await chromium.launch({ executablePath: chrome });
const pagina = await navegador.newPage({ viewport: { width: 390, height: 844 }, deviceScaleFactor: 2, hasTouch: true, isMobile: true });
const erros = [];
pagina.on('pageerror', e => erros.push(e.message));
pagina.on('console', m => { if (m.type() === 'error') erros.push(m.text()); });

let falhou = false;
const conferir = (ok, msg) => { console.log((ok ? 'ok    ' : 'FALHOU') + ' ' + msg); if (!ok) falhou = true; };

try {
  await pagina.goto(url);
  await pagina.waitForFunction(() => window.spell, null, { timeout: 30000 });
  const versao = await pagina.evaluate(() => window.spell.versao);
  conferir(true, 'o jogo abriu, versão ' + versao);
  if (fotos) { fs.mkdirSync(fotos, { recursive: true }); await pagina.screenshot({ path: path.join(fotos, '1-titulo.png') }); }

  // As posições dos botões e da guia vêm do próprio jogo (window.spell.layout).
  await pagina.evaluate(() => window.spell.tocar(window.spell.layout.jogar));
  conferir((await pagina.evaluate(() => window.spell.estado().tela)) === 'treino', 'o botão Começar a travessia abre o treino');

  // Desenha o Corte (primeira magia do treino) sobre o pontilhado, linha por linha, como um dedo faria.
  await pagina.evaluate(() => {
    const s = window.spell, f = s.dados.feiticos[0], cy = s.layout.centroGuia.y, t = s.layout.tamanhoGuia;
    for (const l of f.linhas) {
      const pts = [];
      for (let i = 0; i < l.length; i += 2) pts.push({ x: l[i] * t, y: cy + l[i + 1] * t });
      s.tocar(pts[0]);
      for (let i = 1; i < pts.length; i++)
        for (let k = 1; k <= 6; k++) s.continuar({ x: pts[i - 1].x + (pts[i].x - pts[i - 1].x) * k / 6, y: pts[i - 1].y + (pts[i].y - pts[i - 1].y) * k / 6 });
      s.soltar();
    }
  });
  if (fotos) await pagina.screenshot({ path: path.join(fotos, '2-desenho.png') });
  await pagina.evaluate(() => window.spell.tocar(window.spell.layout.lancar));
  const recado = await pagina.evaluate(() => window.spell.estado().recado);
  conferir(/aprendeu Corte/.test(recado), 'o Corte desenhado valeu: "' + recado + '"');
  conferir((await pagina.evaluate(() => window.spell.estado().tela)) === 'resultado', 'a tela de resultado abriu');
  if (fotos) await pagina.screenshot({ path: path.join(fotos, '3-acertou.png') });
  conferir(erros.length === 0, 'sem erros no console' + (erros.length ? ': ' + erros.join(' | ') : ''));
} catch (e) {
  conferir(false, String(e));
} finally {
  await navegador.close();
  servidor.close();
}
process.exit(falhou ? 1 : 0);

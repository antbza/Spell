// Grava uma captura 9:16 de cada tela da versão web, para conferir o visual (spec 004).
// Uso: node capturas.mjs <pasta-do-site> <pasta-das-fotos>
import { chromium } from 'playwright-core';
import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';

const raiz = path.resolve(process.argv[2] || 'site');
const fotos = path.resolve(process.argv[3] || 'capturas');
const tipos = { '.html': 'text/html', '.js': 'text/javascript', '.wasm': 'application/wasm', '.json': 'application/json',
  '.svg': 'image/svg+xml', '.png': 'image/png', '.webmanifest': 'application/manifest+json', '.ttf': 'font/ttf' };
const servidor = http.createServer((req, res) => {
  let p = path.join(raiz, decodeURIComponent(new URL(req.url, 'http://x').pathname));
  if (!p.startsWith(raiz)) { res.writeHead(403).end(); return; }
  if (fs.existsSync(p) && fs.statSync(p).isDirectory()) p = path.join(p, 'index.html');
  if (!fs.existsSync(p)) { res.writeHead(404).end(); return; }
  res.writeHead(200, { 'Content-Type': tipos[path.extname(p)] || 'application/octet-stream' });
  fs.createReadStream(p).pipe(res);
}).listen(0);

const chrome = [process.env.CHROME, '/usr/bin/google-chrome', '/usr/bin/chromium', 'C:/Program Files/Google/Chrome/Application/chrome.exe']
  .filter(Boolean).find(fs.existsSync);
const navegador = await chromium.launch({ executablePath: chrome });
const pagina = await navegador.newPage({ viewport: { width: 412, height: 732 }, deviceScaleFactor: 2, hasTouch: true, isMobile: true });
fs.mkdirSync(fotos, { recursive: true });
try {
  await pagina.goto(`http://127.0.0.1:${servidor.address().port}/`);
  await pagina.waitForFunction(() => window.spell, null, { timeout: 30000 });
  const foto = async nome => { await pagina.waitForTimeout(400); await pagina.screenshot({ path: path.join(fotos, nome + '.png') }); };
  await foto('1-titulo');
  await pagina.evaluate(() => window.spell.irPara('treino'));
  await foto('2-treino');
  await pagina.evaluate(() => {
    const s = window.spell, f = s.dados.feiticos[0], cy = s.layout.centroGuia.y, t = s.layout.tamanhoGuia;
    for (const l of f.linhas) {
      s.tocar({ x: l[0] * t, y: cy + l[1] * t });
      for (let i = 2; i < l.length; i += 2) s.continuar({ x: l[i] * t, y: cy + l[i + 1] * t });
      s.soltar();
    }
    s.tocar(s.layout.lancar);
  });
  await foto('3-resultado');
  for (const [n, nome] of [['4-teste', 'teste'], ['5-puzzle', 'puzzle'], ['6-combate', 'combate'], ['7-fim', 'fim']]) {
    await pagina.evaluate(x => window.spell.irPara(x), nome);
    await foto(n);
  }
  console.log('capturas em ' + fotos);
} finally {
  await navegador.close();
  servidor.close();
}

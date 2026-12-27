// Capturas das telas da web (Pixel 7) para conferir o visual (specs 004 e 005).
// Uso: node capturas.mjs <pasta-do-site> <pasta-das-fotos>
import { servir, abrir, pontosDoModelo, tracarRapido } from './comum.mjs';
import fs from 'node:fs';
import path from 'node:path';

const site = servir(process.argv[2] || '../../site');
const pasta = path.resolve(process.argv[3] || 'capturas');
fs.mkdirSync(pasta, { recursive: true });
const { navegador, pagina } = await abrir(site.url, { deviceScaleFactor: 2 });
const foto = nome => pagina.screenshot({ path: path.join(pasta, nome + '.png') });
const ir = nome => pagina.evaluate(n => window.spell.irPara(n), nome);
try {
  await foto('1-titulo');
  await ir('treino'); await foto('2-treino');
  await ir('sala1');
  const f = await pagina.evaluate(() => window.spell.dados.feiticos.find(x => x.nome === 'Faísca'));
  const s = (await pagina.evaluate(() => window.spell.estado())).sala;
  const a = s.alvos.find(x => x.indice === s.ordem[0]);
  await tracarRapido(pagina, pontosDoModelo(f, a.x, a.y, 2.2));
  await pagina.waitForTimeout(200);
  await foto('3-sala1');
  await ir('corredor');
  await pagina.evaluate(() => window.spell.acelerar(4));
  await pagina.waitForTimeout(2500);
  await pagina.evaluate(() => window.spell.acelerar(1));
  await foto('4-corredor');
  // Uma onda mais cheia: o robô joga direto até a onda 7.
  await pagina.evaluate(() => window.spell.acelerar(6));
  for (let k = 0; k < 600; k++) {
    const c = (await pagina.evaluate(() => window.spell.estado())).corredor;
    if (c.onda >= 6 || c.venceu || c.perdeu) break;
    if (c.inimigos.length) {
      const alvo = c.inimigos.reduce((x, y) => (y.y < x.y ? y : x));
      await pagina.evaluate(id => window.spell.lancarMagia(id, 85), alvo.fila[0]);
    }
    await pagina.waitForTimeout(120);
  }
  await pagina.evaluate(() => window.spell.acelerar(1));
  await pagina.waitForTimeout(6000);
  await foto('5-corredor-cheio');
  await ir('conquista'); await foto('6-conquista');
  await ir('sala2'); await foto('7-sala2');
  await ir('diario'); await foto('8-diario');
  await ir('fim'); await foto('9-fim');
  console.log('capturas em ' + pasta);
} finally {
  await navegador.close();
  site.fechar();
}

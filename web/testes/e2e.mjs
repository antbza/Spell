// Testes ponta a ponta da spec 005, num Pixel 7 emulado (toque):
// 1. cada magia desenhada com toque a partir do modelo vale >= 90%; um rabisco falha;
// 2. um robô joga a travessia inteira (Sala 1, combate no corredor, Sala 2) e vence;
// 3. sem desenhar, os monstros passam e a jogadora perde antes da onda 3;
// 4. nenhum erro no console.
// Uso: node e2e.mjs <pasta-do-site>
import { servir, abrir, pontosDoModelo, tracar, tracarRapido, relatorio } from './comum.mjs';

const site = servir(process.argv[2] || '../../site');
const { conferir, falhou } = relatorio();
const r = relatorio();
const { navegador, pagina, erros, cdp } = await abrir(site.url);
const estado = () => pagina.evaluate(() => window.spell.estado());
const esperarTela = async (nome, ms = 20000) => {
  await pagina.waitForFunction(n => window.spell.estado().tela === n, nome, { timeout: ms }).catch(() => {});
  return (await estado()).tela === nome;
};

try {
  const dados = await pagina.evaluate(() => window.spell.dados);
  const F = {}; for (const f of dados.feiticos) F[f.id] = f;
  const porNome = n => dados.feiticos.find(f => f.nome === n);

  // ---------- 1. Magias desenhadas com toque ----------
  await pagina.evaluate(() => window.spell.irPara('diario'));
  r.conferir(dados.feiticos.length >= 15, dados.feiticos.length + ' magias');
  for (const f of dados.feiticos) {
    await tracar(pagina, cdp, pontosDoModelo(f, 0, -4.2, 4.2));
    const n = (await estado()).livre.nota;
    r.conferir(n && n.feitico === f.id && n.porcentagem >= 90, `${f.nome} (nível ${f.nivel}) desenhada com toque: ${n ? F[n.feitico].nome + ' ' + n.porcentagem + '%' : 'nada'}`);
  }
  const rabisco = []; let semente = 7;
  const sorte = () => (semente = (semente * 16807) % 2147483647) / 2147483647;
  for (let i = 0; i < 40; i++) rabisco.push({ x: -3 + 6 * sorte(), y: -7 + 6 * sorte() });
  await tracar(pagina, cdp, rabisco);
  const nr = (await estado()).livre.nota;
  r.conferir(!nr || nr.porcentagem < dados.minimo, 'um rabisco não vale nenhuma magia: ' + (nr ? nr.porcentagem + '%' : 'nada'));

  // ---------- 2. Robô joga a travessia ----------
  await pagina.evaluate(() => window.spell.irPara('titulo'));
  await pagina.evaluate(() => window.spell.travessia());
  r.conferir(await esperarTela('sala'), 'a travessia começa na Sala 1');
  let s = (await estado()).sala;
  r.conferir(s.numero === 1 && s.alvos.length === 3, 'Sala 1 com três lanternas');
  // Acende na ordem do mural, desenhando a Faísca sobre cada lanterna.
  for (const k of s.ordem) {
    const a = s.alvos.find(x => x.indice === k);
    await tracar(pagina, cdp, pontosDoModelo(porNome('Faísca'), a.x, a.y, 2.2));
  }
  s = (await estado()).sala;
  r.conferir(s.resolvida, 'as lanternas acesas na ordem do mural abrem a porta');
  r.conferir(await esperarTela('conquista'), 'a Sala 1 ensina uma magia: ' + F[(await estado()).conquista]?.nome);

  // Conquista: treino curto da magia nova, depois a travessia segue.
  async function treinarConquista() {
    const id = (await estado()).conquista;
    await pagina.evaluate(() => window.spell.tocar({ x: 0, y: -6.9 }));
    await esperarTela('treino');
    await pagina.evaluate(fid => {
      const s = window.spell, f = s.dados.feiticos.find(x => x.id === fid), cy = s.layout.centroGuia.y, t = s.layout.tamanhoGuia, l = f.linhas[0];
      s.tocar({ x: l[0] * t, y: cy + l[1] * t });
      for (let i = 2; i < l.length; i += 2) for (let k = 1; k <= 5; k++)
        s.continuar({ x: (l[i - 2] + (l[i] - l[i - 2]) * k / 5) * t, y: cy + (l[i - 1] + (l[i + 1] - l[i - 1]) * k / 5) * t });
      s.soltar(); s.tocar(s.layout.lancar);
    }, id);
    const ok = await esperarTela('resultado');
    r.conferir(ok, 'treino da magia conquistada: ' + F[id].nome);
    await pagina.evaluate(() => window.spell.tocar(window.spell.layout.continuar));
  }
  await treinarConquista();

  r.conferir(await esperarTela('corredor'), 'depois da Sala 1 vem o combate no corredor');
  await pagina.evaluate(() => window.spell.acelerar(3));
  const inicio = Date.now();
  let maxNaTela = 0, viuApresentacao = false, viuCuca = false;
  // No runner o WebGL roda com swiftshader (CPU) e poucos quadros por segundo; como o jogo limita
  // cada quadro a 0,1 s, o tempo de jogo anda mais devagar que o relógio. Por isso o robô só para
  // se ficar 2 min sem fazer pontos (ou depois de 15 min), e não num prazo fixo curto.
  let ultimosPontos = -1, desdeProgresso = Date.now();
  while (Date.now() - inicio < 900000 && Date.now() - desdeProgresso < 120000) {
    const e = await estado();
    if (e.tela !== 'corredor' || e.corredor.venceu || e.corredor.perdeu) break;
    const c = e.corredor;
    if (c.pontos !== ultimosPontos) { ultimosPontos = c.pontos; desdeProgresso = Date.now(); }
    maxNaTela = Math.max(maxNaTela, c.inimigos.length);
    viuApresentacao ||= c.apresentando > 0;
    viuCuca ||= c.inimigos.some(i => i.tipo === 'Cuca');
    if (c.inimigos.length) {
      const alvo = c.inimigos.reduce((a, b) => (b.y < a.y ? b : a));
      await tracarRapido(pagina, pontosDoModelo(F[alvo.fila[0]], 0, -2.5, 3.6));
    }
    await pagina.waitForTimeout(260);
  }
  const fimDoCombate = (await estado()).corredor;
  const segundos = Math.round((Date.now() - inicio) / 1000);
  r.conferir(fimDoCombate.venceu, `o robô vence as ${fimDoCombate.ondas} ondas em ${segundos} s (lanternas ${fimDoCombate.lanternas}, pontos ${fimDoCombate.pontos}, até ${maxNaTela} monstros na tela)`);
  r.conferir(viuApresentacao, 'monstros novos são apresentados com nome e lenda');
  r.conferir(viuCuca, 'a Cuca aparece no fim');
  await pagina.evaluate(() => window.spell.acelerar(1));
  r.conferir(await esperarTela('conquista'), 'vencer a Cuca ensina uma magia: ' + F[(await estado()).conquista]?.nome);
  await treinarConquista();

  r.conferir(await esperarTela('sala'), 'depois do combate vem a Sala 2');
  s = (await estado()).sala;
  r.conferir(s.numero === 2, 'Sala 2 com o vão');
  // Longe do vão, a Raiz não faz nada; sobre o vão, vira ponte.
  await tracar(pagina, cdp, pontosDoModelo(porNome('Raiz'), 0, 6.5, 2.2));
  r.conferir(!(await estado()).sala.resolvida, 'a Raiz longe do vão não faz nada');
  await tracar(pagina, cdp, pontosDoModelo(porNome('Raiz'), s.alvos[0].x, s.alvos[0].y, 2.4));
  r.conferir((await estado()).sala.resolvida, 'a Raiz desenhada sobre o vão vira ponte');
  r.conferir(await esperarTela('conquista'), 'a Sala 2 ensina a Raiz');
  await treinarConquista();
  r.conferir(await esperarTela('fim'), 'a travessia termina na tela final');

  // ---------- 3. Sem desenhar, perde ----------
  await pagina.evaluate(() => { window.spell.irPara('corredor'); window.spell.acelerar(8); });
  await pagina.waitForFunction(() => { const c = window.spell.estado().corredor; return c.perdeu || c.venceu; }, null, { timeout: 120000 }).catch(() => {});
  const parado = (await estado()).corredor;
  r.conferir(parado.perdeu && parado.onda < 2, `sem desenhar, perde na onda ${parado.onda + 1}`);

  r.conferir(erros.length === 0, 'sem erros no console' + (erros.length ? ': ' + erros.join(' | ') : ''));
} catch (e) {
  r.conferir(false, String(e && e.stack || e));
} finally {
  await navegador.close();
  site.fechar();
}
void conferir; void falhou;
process.exit(r.falhou ? 1 : 0);

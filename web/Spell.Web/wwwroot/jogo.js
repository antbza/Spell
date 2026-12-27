// Spell, versão web leve.
// As regras e a nota do desenho vêm do núcleo C# (o mesmo do APK), rodando em WebAssembly.
// Este arquivo só desenha a tela, lê o dedo e usa as APIs do navegador.
// O mundo segue as medidas do Unity: 20 unidades de altura, pelo menos 9 de largura, y para cima.

import { Som, vibrar, manterTelaAcesa, telaCheia, Registro } from './web-apis.js';

const COR = {
  fundo: '#101B2D', pedra: '#243852', pedraClara: '#4A6585', agua: '#2B8C9E', coral: '#F07A6A',
  ambar: '#FFC25C', claro: '#EEF3F7', suave: '#9FB4C8', verde: '#7FD8A4',
};
const alfa = (hex, a) => hex + Math.round(a * 255).toString(16).padStart(2, '0');

// Área de desenho, igual à do Unity (AreaDesenho.cs).
const AREA = { x: 4.2, topo: -1.3, base: -7.2 };
AREA.centroY = (AREA.topo + AREA.base) / 2;
const CAMERA_LENTA = 0.25;
const DESENHOS_POR_FEITICO_NO_TESTE = 5;

export function iniciar(ponte, canvas) {
  const dados = JSON.parse(ponte.Dados());
  const F = dados.feiticos; // [{id, nome, tempo, custo, linhas}]
  const FAISCA = 0, CASCO = 1, REDEMOINHO = 2;
  const CASCUDO = 0, CUSPE_SAL = 1;
  const versao = ponte.Versao();

  const ctx = canvas.getContext('2d', { desynchronized: true, alpha: false });
  const som = new Som();
  const registro = new Registro();
  let escala = 1, cx = 0, cy = 0, dpr = 1;

  function ajustar() {
    dpr = Math.min(window.devicePixelRatio || 1, 3);
    canvas.width = Math.round(innerWidth * dpr);
    canvas.height = Math.round(innerHeight * dpr);
    canvas.style.width = innerWidth + 'px';
    canvas.style.height = innerHeight + 'px';
    escala = Math.min(canvas.height / 20, canvas.width / 9);
    cx = canvas.width / 2; cy = canvas.height / 2;
  }
  addEventListener('resize', ajustar);
  ajustar();

  const X = x => cx + x * escala, Y = y => cy - y * escala;
  const paraMundo = (px, py) => ({ x: (px * dpr - cx) / escala, y: (cy - py * dpr) / escala });

  // ---------- Desenho básico ----------

  function caixa(x, y, w, h, cor) { ctx.fillStyle = cor; ctx.fillRect(X(x - w / 2), Y(y + h / 2), w * escala, h * escala); }
  function bola(x, y, d, cor) { ctx.fillStyle = cor; ctx.beginPath(); ctx.arc(X(x), Y(y), d / 2 * escala, 0, 7); ctx.fill(); }
  function texto(s, x, y, altura, cor) {
    ctx.fillStyle = cor; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
    ctx.font = `600 ${altura * escala}px system-ui, sans-serif`;
    const linhas = String(s).split('\n');
    linhas.forEach((l, i) => ctx.fillText(l, X(x), Y(y - (i - (linhas.length - 1) / 2) * altura * 1.25)));
  }
  function linha(pontos, cor, largura, pontilhado) {
    if (pontos.length < 2) return;
    ctx.strokeStyle = cor; ctx.lineWidth = largura * escala; ctx.lineCap = 'round'; ctx.lineJoin = 'round';
    ctx.setLineDash(pontilhado ? [largura * escala * 1.2, largura * escala * 1.8] : []);
    ctx.beginPath();
    ctx.moveTo(X(pontos[0].x), Y(pontos[0].y));
    for (let i = 1; i < pontos.length; i++) ctx.lineTo(X(pontos[i].x), Y(pontos[i].y));
    ctx.stroke();
    ctx.setLineDash([]);
  }
  function simbolo(id, x, y, tamanho, cor, pontilhado = false) {
    for (const l of F[id].linhas) {
      const p = [];
      for (let i = 0; i < l.length; i += 2) p.push({ x: x + l[i] * tamanho, y: y + l[i + 1] * tamanho });
      linha(p, cor, Math.max(0.06, tamanho * 0.035), pontilhado);
    }
  }
  function barra(x, y, w, h, p, cor) {
    caixa(x, y, w, h, COR.pedra);
    p = Math.max(0, Math.min(1, p));
    caixa(x - w * (1 - p) / 2, y, w * p, h, cor);
  }

  // ---------- Estado ----------

  let tela = 'titulo', botoes = [], recado = { s: '', cor: COR.claro, t: 0 };
  let depois = null, espera = 0, relogio = 0, tremor = 0, multiplicadorTempo = 1;
  let passo = 0, lanterna = 0, aguaVisivel = 3.6, combate = null, puzzle = null;
  let mostrarModelos = false, resumoFinal = { titulo: '', cor: COR.ambar }, criaturaPerdida = CASCUDO;
  let area = null; // área de desenho da tela atual
  let estatisticas = novasEstatisticas();

  function novasEstatisticas() { return F.map(() => ({ total: 0, bons: 0, trocados: 0, soma: 0, tempo: 0 })); }

  function trocar(t) {
    tela = t; botoes = []; depois = null; espera = 0; tremor = 0; relogio = 0; area = null; mostrarModelos = false;
    recado = { s: '', cor: COR.claro, t: 0 };
  }
  function botao(s, y, fundo, letra, acao, x = 0, w = 7.4, h = 1.3) { botoes.push({ s, x, y, w, h, fundo, letra, acao }); }
  function dizer(s, cor, t = 2.5) { recado = { s, cor, t }; }
  function esperar(seg, acao) { espera = seg; depois = acao; if (area) area.ativa = false; }

  // ---------- Área de desenho ----------

  function novaArea(limite = () => 0) {
    area = { linhas: [], tempo: 0, limite: 0, conta: 0, nota: null, guia: null, faltou: null, faltouT: 0, ativa: true, riscando: false, limiteDe: limite };
  }
  const dentro = p => Math.abs(p.x) <= AREA.x && p.y <= AREA.topo && p.y >= AREA.base;

  function avaliar(linhas) {
    const xy = [], tam = [];
    for (const l of linhas) { if (!l.length) continue; tam.push(l.length); for (const p of l) xy.push(p.x, p.y); }
    return JSON.parse(ponte.Avaliar(xy, tam));
  }

  function conferir() {
    const a = avaliar(area.linhas);
    const reconheceu = a.porcentagem >= 35;
    const maior = Math.max(...F.map(f => area.limiteDe(f.id)));
    area.limite = reconheceu ? area.limiteDe(a.feitico) : maior;
    area.nota = reconheceu ? a : null;
  }

  function concluir(acabou) {
    const a = avaliar(area.linhas);
    const l = { avaliacao: a, tempo: area.tempo, tempoAcabou: acabou, valeu: a.porcentagem >= dados.minimo, forte: a.porcentagem >= dados.forte };
    area.linhas = []; area.tempo = 0; area.limite = 0; area.nota = null; area.riscando = false;
    if (!l.valeu && a.faltou.length) { area.faltou = a.faltou; area.faltouT = 1.5; }
    lancou(l);
  }

  // ---------- Entrada (Pointer Events) ----------

  let ponteiro = null;
  canvas.addEventListener('pointerdown', e => {
    e.preventDefault();
    telaCheia(); manterTelaAcesa(); som.destravar();
    if (ponteiro !== null) return;
    ponteiro = e.pointerId;
    canvas.setPointerCapture(e.pointerId);
    tocar(paraMundo(e.clientX, e.clientY));
  });
  canvas.addEventListener('pointermove', e => {
    if (e.pointerId !== ponteiro || !area || !area.riscando) return;
    // Os eventos agrupados dão todos os pontos entre dois quadros: traço mais fiel ao dedo.
    const lista = e.getCoalescedEvents ? e.getCoalescedEvents() : [e];
    for (const ev of (lista.length ? lista : [e])) continuar(paraMundo(ev.clientX, ev.clientY));
  });
  const soltar = e => { if (e.pointerId === ponteiro) { ponteiro = null; if (area) area.riscando = false; } };
  canvas.addEventListener('pointerup', soltar);
  canvas.addEventListener('pointercancel', soltar);
  addEventListener('keydown', e => { if (e.key === 'Escape' && tela !== 'titulo') titulo(); });

  function tocar(p) {
    for (const b of botoes) if (Math.abs(p.x - b.x) <= b.w / 2 && Math.abs(p.y - b.y) <= b.h / 2) { b.acao(); return; }
    if (area && area.ativa) {
      if (dentroBotao(p, 2.2)) { if (area.linhas.length) concluir(false); return; }
      if (dentroBotao(p, -2.2)) { if (area.linhas.length) { area.linhas = [[]]; area.riscando = false; } return; }
      if (dentro(p)) { area.faltou = null; area.riscando = true; area.linhas.push([p]); return; }
    }
    if (tela === 'puzzle' && !depois) escolherLanterna(p);
  }
  const dentroBotao = (p, x) => Math.abs(p.x - x) <= 1.9 && Math.abs(p.y + 8.1) <= 0.6;

  function continuar(p) {
    p.x = Math.max(-AREA.x, Math.min(AREA.x, p.x));
    p.y = Math.max(AREA.base, Math.min(AREA.topo, p.y));
    const l = area.linhas[area.linhas.length - 1];
    const u = l[l.length - 1];
    if (u && (u.x - p.x) ** 2 + (u.y - p.y) ** 2 < 0.0036) return;
    l.push(p);
  }

  // ---------- Telas ----------

  function falhou(l) {
    som.tocar('falha'); vibrar([40, 40, 40]);
    dizer((l.tempoAcabou ? 'O tempo acabou: ' : 'O feitiço falhou: ') + l.avaliacao.porcentagem + '%', COR.coral);
  }
  function acertou(l) { som.tocar(l.forte ? 'forte' : 'lancar'); vibrar(l.forte ? [20, 30, 60] : 25); }

  function anotar(etapa, pedido, l) {
    const i = pedido ?? l.avaliacao.feitico, e = estatisticas[i];
    const certo = pedido == null || pedido === l.avaliacao.feitico;
    e.total++; e.soma += l.avaliacao.porcentagem; e.tempo += l.tempo;
    if (l.valeu && certo) e.bons++;
    if (l.valeu && !certo) e.trocados++;
    registro.anotar({ data: new Date().toISOString(), versao, etapa, pedido: pedido == null ? '' : F[pedido].nome,
      identificado: F[l.avaliacao.feitico].nome, acerto: l.avaliacao.porcentagem, segundos: +l.tempo.toFixed(2), tempoAcabou: l.tempoAcabou });
  }

  function titulo() {
    trocar('titulo');
    estatisticas = novasEstatisticas();
    botao('Jogar', -1.6, COR.ambar, COR.fundo, () => treino(0));
    botao('Pular o treino', -3.3, COR.pedra, COR.claro, iniciarPuzzle);
    botao('Testar os desenhos', -5, COR.pedra, COR.claro, () => teste(0));
    botao(multiplicadorTempo > 1.4 ? 'Tempo: mais longo' : 'Tempo: normal', -6.7, COR.pedra, COR.claro, () => {
      multiplicadorTempo = multiplicadorTempo > 1.4 ? 1 : 1.5; titulo();
    });
    botao('Baixar o APK', -8.4, alfa(COR.pedra, 0.6), COR.suave, () => location.href = 'apk/', 0, 4.2, 0.9);
  }

  const USOS = ['ataca e acende lanternas', 'bloqueia um ataque', 'puxa, gira e baixa a água'];
  function treino(i) {
    trocar('treino'); passo = i; novaArea(); area.guia = i;
  }

  function teste(i) {
    passo = i;
    const total = 3 * DESENHOS_POR_FEITICO_NO_TESTE;
    if (i >= total) { fim('Resultado do teste', COR.ambar); return; }
    trocar('teste');
    const f = i % 3;
    novaArea(() => F[f].tempo * multiplicadorTempo);
  }

  function iniciarPuzzle() {
    trocar('puzzle');
    ponte.NovoPuzzle(); puzzle = JSON.parse(ponte.EstadoDoPuzzle()); lanterna = 0; aguaVisivel = 3.6;
    novaArea(f => F[f].tempo * 2 * multiplicadorTempo);
    dizer('A água está alta demais para acender.', COR.suave, 5);
  }
  const lanternaX = i => -2.8 + 2.8 * i, LANTERNA_Y = 2.6;
  function escolherLanterna(p) {
    for (let i = 0; i < 3; i++) if (Math.abs(p.x - lanternaX(i)) < 1.35 && Math.abs(p.y - LANTERNA_Y) < 1.6) lanterna = i;
  }

  function lutar(criatura, coracoes) {
    trocar('combate');
    ponte.NovoCombate(criatura, coracoes); combate = JSON.parse(ponte.EstadoDoCombate());
    botao('?', 7.6, COR.pedra, COR.claro, () => mostrarModelos = !mostrarModelos, 3.8, 0.9, 0.9);
    novaArea(f => F[f].tempo * multiplicadorTempo);
    dizer(criatura === CASCUDO ? 'Redemoinho vira a concha. Depois, Faísca!' : 'Erga o Casco antes do ataque.', COR.suave, 6);
  }

  function fim(t, cor) {
    const perdeu = tela === 'combate' && combate.perdeu;
    criaturaPerdida = perdeu ? combate.criatura : CASCUDO;
    trocar('fim');
    resumoFinal = { titulo: t, cor };
    if (perdeu) botao('Tentar de novo', -3.3, COR.ambar, COR.fundo, () => lutar(criaturaPerdida, dados.coracoesMax));
    botao('Voltar ao início', -5, perdeu ? COR.pedra : COR.ambar, perdeu ? COR.claro : COR.fundo, titulo);
    botao('Baixar meus desenhos (CSV)', -6.6, alfa(COR.pedra, 0.6), COR.suave, () => registro.baixarCsv(), 0, 7.4, 1);
  }

  function resumo() {
    let s = '';
    estatisticas.forEach((e, i) => {
      if (!e.total) return;
      s += `${F[i].nome}: ${e.bons} de ${e.total} valeram\nmédia ${Math.round(e.soma / e.total)}% em ${(e.tempo / e.total).toFixed(1)} s` +
        (e.trocados ? `, ${e.trocados} trocados` : '') + '\n\n';
    });
    return s.trim();
  }

  // ---------- Lançamentos ----------

  function lancou(l) {
    const a = l.avaliacao, p = a.porcentagem + '%  ';
    if (tela === 'treino') {
      anotar('treino', passo, l);
      if (!l.valeu || a.feitico !== passo) { falhou(l); return; }
      acertou(l);
      dizer(a.porcentagem + '%! Você aprendeu ' + F[passo].nome + '.', COR.verde);
      area.guia = null;
      esperar(1.5, () => passo + 1 < 3 ? treino(passo + 1) : iniciarPuzzle());
    } else if (tela === 'teste') {
      const f = passo % 3;
      anotar('teste', f, l);
      if (l.valeu && a.feitico === f) { acertou(l); dizer(a.porcentagem + '%', COR.verde); }
      else if (l.valeu) { som.tocar('falha'); dizer('Parecido com ' + F[a.feitico].nome, COR.coral); }
      else falhou(l);
      esperar(1.2, () => teste(passo + 1));
    } else if (tela === 'puzzle') {
      anotar('puzzle', null, l);
      if (!l.valeu) { falhou(l); return; }
      acertou(l);
      const e = ponte.LancarNoPuzzle(a.feitico, lanterna);
      puzzle = JSON.parse(ponte.EstadoDoPuzzle());
      switch (e) {
        case 'AguaDesceu': dizer(p + (puzzle.agua > 0 ? 'A água baixou um pouco.' : 'Toque em uma lanterna e lance Faísca.'), COR.verde, 4); break;
        case 'LanternaMolhada': dizer('A lanterna está molhada. Baixe a água.', COR.coral); break;
        case 'LanternaAcesa': dizer(p + 'Acendeu! Escolha a próxima.', COR.verde); break;
        case 'OrdemErrada': som.tocar('falha'); vibrar([60, 40, 60]); dizer('Ordem errada. Veja o mural.', COR.coral); break;
        case 'PuzzleResolvido':
          som.tocar('vitoria'); vibrar([30, 50, 30, 50, 120]); dizer('A porta se abriu!', COR.ambar);
          esperar(1.8, () => lutar(CASCUDO, dados.coracoesMax));
          break;
        default: dizer('Nada aconteceu.', COR.suave);
      }
    } else if (tela === 'combate') {
      anotar('combate', null, l);
      if (!l.valeu) { falhou(l); return; }
      if (!ponte.TemFolego(a.feitico)) { som.tocar('falha'); dizer('Sem fôlego. Espere um pouco.', COR.coral); return; }
      acertou(l);
      reagir(ponte.LancarNoCombate(a.feitico, l.forte), p);
    }
  }

  function reagir(e, p) {
    combate = JSON.parse(ponte.EstadoDoCombate());
    switch (e) {
      case 'Nada': break;
      case 'ConchaVirou': tremor = 0.4; dizer(p + 'A concha virou! Ataque!', COR.verde); break;
      case 'ConchaFechou': dizer('O Cascudo se desvirou.', COR.suave); break;
      case 'BateuNaConcha': dizer('A concha protege. Use Redemoinho.', COR.coral); break;
      case 'AcertouCriatura': tremor = 0.4; dizer(p + 'Acertou!', COR.verde); break;
      case 'EscudoErguido': dizer(p + 'Casco erguido.', COR.verde); break;
      case 'AtaqueBloqueado': tremor = 0.3; vibrar(30); dizer('Bloqueou!', COR.verde); break;
      case 'CristalDevolvido': tremor = 0.5; vibrar(40); dizer('O cristal voltou nele!', COR.verde); break;
      case 'HeroiFerido': som.tocar('ferido'); vibrar(200); dizer('Você foi atingido.', COR.coral); break;
      case 'HeroiVencido':
        som.tocar('ferido'); vibrar([200, 80, 300]); dizer('Você ficou sem forças.', COR.coral);
        esperar(1.5, () => fim('A maré venceu desta vez', COR.coral));
        break;
      case 'CriaturaVencida':
        som.tocar('vitoria'); vibrar([30, 50, 30, 50, 120]); dizer(p + 'Venceu!', COR.ambar);
        if (combate.criatura === CASCUDO) { const c = combate.coracoes; esperar(1.8, () => lutar(CUSPE_SAL, c)); }
        else esperar(1.8, () => fim('Você atravessou a sala!', COR.ambar));
        break;
      default: dizer('Não teve efeito.', COR.suave);
    }
  }

  // ---------- Quadro ----------

  function passar(dt) {
    relogio += dt;
    if (recado.t > 0 && (recado.t -= dt) <= 0) recado.s = '';
    tremor = Math.max(0, tremor - dt);
    if (area) {
      if (area.faltou && (area.faltouT -= dt) <= 0) area.faltou = null;
      if (!area.ativa && area.linhas.length) { area.linhas = []; area.nota = null; }
      if (area.ativa && area.linhas.length) {
        area.tempo += dt;
        if ((area.conta -= dt) <= 0) { conferir(); area.conta = 0.15; }
        if (area.limite > 0 && area.tempo >= area.limite) concluir(true);
      }
    }
    if (depois) { if ((espera -= dt) <= 0) { const a = depois; depois = null; a(); } return; }
    if (tela === 'combate') {
      const desenhando = area && area.linhas.length > 0;
      reagir(ponte.PassarCombate(desenhando ? dt * CAMERA_LENTA : dt), '');
    }
  }

  function desenhar() {
    ctx.fillStyle = COR.fundo;
    ctx.fillRect(0, 0, canvas.width, canvas.height);
    ({ titulo: desenharTitulo, treino: desenharTreino, teste: desenharTeste, puzzle: desenharPuzzle, combate: desenharCombate, fim: desenharFim })[tela]();
    if (area) desenharArea();
    for (const b of botoes) { caixa(b.x, b.y, b.w, b.h, b.fundo); texto(b.s, b.x, b.y, Math.min(0.5, b.h * 0.4), b.letra); }
    if (recado.s) texto(recado.s, 0, -0.55, 0.45, recado.cor);
  }

  function desenharTitulo() {
    texto('Spell', 0, 7.2, 1.1, COR.ambar);
    texto('Versão web ' + versao, 0, 6, 0.4, COR.suave);
    [-2.8, 0, 2.8].forEach((x, i) => simbolo(i, x, 3.4, 1.9, COR.claro));
    texto(`Desenhe o símbolo para lançar o feitiço.\nPrecisa de ${dados.minimo}% de acerto antes do tempo acabar.`, 0, 0.9, 0.36, COR.claro);
  }

  function desenharTreino() {
    const f = F[passo];
    texto(`Treino ${passo + 1} de 3`, 0, 8.6, 0.4, COR.suave);
    texto(f.nome, 0, 7.6, 0.9, COR.ambar);
    texto(USOS[passo], 0, 6.7, 0.42, COR.claro);
    simbolo(passo, 0, 3.8, 3.6, COR.claro);
    texto('Cubra o pontilhado, sem pressa.\nPode levantar o dedo entre as linhas.', 0, 0.8, 0.38, COR.suave);
  }

  function desenharTeste() {
    const f = passo % 3;
    texto(`Desenho ${passo + 1} de ${3 * DESENHOS_POR_FEITICO_NO_TESTE}`, 0, 8.6, 0.4, COR.suave);
    texto(F[f].nome, 0, 7.6, 0.9, COR.ambar);
    simbolo(f, 0, 4.4, 3.6, COR.claro);
    texto('O relógio começa no primeiro toque.', 0, 1.2, 0.38, COR.suave);
  }

  function marca(i, x, y, t, cor) { for (let k = 0; k <= i; k++) bola(x + (k - i / 2) * t * 0.42, y, t * 0.32, cor); }
  function miniModelos(y) { [-2.8, 0, 2.8].forEach((x, i) => simbolo(i, x, y, 0.95, alfa(COR.claro, 0.8))); }

  function desenharPuzzle() {
    texto('Acenda as lanternas na ordem do mural', 0, 8.8, 0.42, COR.claro);
    caixa(0, 7.4, 6.4, 1.6, COR.pedra);
    for (let i = 0; i < 3; i++) { marca(puzzle.ordem[i], -2 + 2 * i, 7.4, 0.9, COR.ambar); if (i < 2) texto('>', -1 + 2 * i, 7.4, 0.45, COR.suave); }
    miniModelos(5.4);
    caixa(0, 3.3, 8.4, 5.8, alfa(COR.pedra, 0.6));
    for (let i = 0; i < 3; i++) {
      const x = lanternaX(i);
      caixa(x, LANTERNA_Y - 1.15, 0.3, 1, COR.pedraClara);
      bola(x, LANTERNA_Y, 1.5, puzzle.acesa[i] ? COR.ambar : COR.pedraClara);
      marca(i, x, LANTERNA_Y, 0.7, COR.fundo);
    }
    texto('v', lanternaX(lanterna), LANTERNA_Y + 1.2 + 0.12 * Math.sin(relogio * 5), 0.6, COR.claro);
    aguaVisivel += (puzzle.agua * 1.6 + 0.4 - aguaVisivel) * Math.min(1, 1 / 15);
    caixa(0, 0.4 + aguaVisivel / 2, 8.4, aguaVisivel, alfa(COR.agua, 0.6));
  }

  function desenharCombate() {
    const c = combate;
    for (let i = 0; i < dados.coracoesMax; i++) bola(-3.8 + 0.7 * i, 8.7, 0.5, i < c.coracoes ? COR.coral : COR.pedra);
    texto('Fôlego', 0.55, 8.7, 0.34, COR.suave);
    barra(2.8, 8.7, 2.8, 0.3, c.folego / dados.folegoMax, COR.agua);
    texto(c.criatura === CASCUDO ? 'Cascudo' : 'Cuspe-sal', 0, 7.6, 0.6, COR.claro);
    barra(0, 7, 4, 0.25, c.vida / c.vidaMax, COR.verde);
    if (mostrarModelos) miniModelos(6);

    const s = c.venceu ? 0.5 : 1 + 0.25 * c.aviso * c.aviso;
    const dx = Math.sin(relogio * 60) * tremor * 0.4, y0 = 3.3 + 0.1 * Math.sin(relogio * 2);
    ctx.save();
    ctx.translate(X(dx), Y(y0)); ctx.scale(s, c.virado > 0 ? -s : s); ctx.translate(-cx, -cy);
    if (c.criatura === CASCUDO) {
      for (let i = 0; i < 4; i++) bola(-1.2 + 0.8 * i, -1.1, 0.6, COR.coral);
      bola(0, 0, 3, COR.pedraClara); bola(0, 0.1, 2.2, COR.pedra); bola(0, 0.2, 1.3, COR.pedraClara);
      bola(-0.55, -1, 0.45, COR.claro); bola(0.55, -1, 0.45, COR.claro);
      bola(-0.55, -1.05, 0.2, COR.fundo); bola(0.55, -1.05, 0.2, COR.fundo);
    } else {
      bola(0, 0, 2.6, COR.agua);
      for (let i = 0; i < 5; i++) { const a = Math.PI * (0.1 + 0.2 * i); bola(Math.cos(a) * 1.35, Math.sin(a) * 1.35, 0.6, COR.claro); }
      bola(-0.5, 0.4, 0.5, COR.claro); bola(0.5, 0.4, 0.5, COR.claro);
      bola(-0.5, 0.35, 0.22, COR.fundo); bola(0.5, 0.35, 0.22, COR.fundo);
      bola(0, -0.5, 0.7, COR.fundo);
    }
    ctx.restore();

    if (c.escudo > 0) {
      const p = [];
      for (let i = 0; i <= 24; i++) { const a = Math.PI * i / 24; p.push({ x: Math.cos(a) * 3.4, y: 0.6 + Math.sin(a) * 3.4 * 0.35 }); }
      linha(p, COR.ambar, 0.2);
    }
    texto('Ataque', -3.3, 0.35, 0.34, COR.suave);
    barra(0.9, 0.35, 6.4, 0.3, c.aviso, COR.coral);
  }

  function desenharFim() {
    texto(resumoFinal.titulo, 0, 7.4, 0.62, resumoFinal.cor);
    texto('Seus desenhos', 0, 5.9, 0.45, COR.suave);
    texto(resumo(), 0, 2.4, 0.42, COR.claro);
  }

  function desenharArea() {
    caixa(0, AREA.centroY, AREA.x * 2, AREA.topo - AREA.base, alfa(COR.pedra, 0.55));
    const p = area.limite > 0 ? Math.max(0, Math.min(1, 1 - area.tempo / area.limite)) : 1;
    caixa(0, AREA.topo + 0.12, AREA.x * 2, 0.16, COR.pedra);
    caixa(-AREA.x * (1 - p), AREA.topo + 0.12, AREA.x * 2 * p, 0.16, p < 0.3 ? COR.coral : COR.ambar);
    if (area.guia != null) simbolo(area.guia, 0, AREA.centroY - 0.25, 4.8, alfa(COR.suave, 0.6), true);
    if (!area.linhas.length && area.guia == null && !area.faltou) texto('Desenhe aqui', 0, AREA.centroY, 0.5, alfa(COR.suave, 0.7));
    if (area.linhas.length) {
      const n = area.nota;
      const cor = !n ? COR.suave : n.porcentagem >= dados.forte ? COR.ambar : n.porcentagem >= dados.minimo ? COR.verde : COR.suave;
      texto(n ? `${F[n.feitico].nome}  ${n.porcentagem}%` : '...', 0, AREA.topo - 0.4, 0.5, cor);
    }
    for (const l of area.linhas) {
      if (l.length === 1) bola(l[0].x, l[0].y, 0.16, COR.ambar); else linha(l, COR.ambar, 0.16);
    }
    if (area.faltou) for (let i = 0; i < area.faltou.length; i += 2) {
      const q = { x: area.faltou[i], y: area.faltou[i + 1] };
      if (dentro(q)) bola(q.x, q.y, 0.14, COR.coral);
    }
    caixa(-2.2, -8.1, 3.8, 1.2, COR.pedra); texto('Limpar', -2.2, -8.1, 0.5, COR.claro);
    caixa(2.2, -8.1, 3.8, 1.2, COR.ambar); texto('Lançar', 2.2, -8.1, 0.5, COR.fundo);
  }

  let antes = performance.now();
  function quadro(agora) {
    const dt = Math.min((agora - antes) / 1000, 0.1);
    antes = agora;
    passar(dt);
    desenhar();
    requestAnimationFrame(quadro);
  }

  titulo();
  requestAnimationFrame(quadro);

  // Para testes automáticos e depuração no console.
  return { dados, versao, estado: () => ({ tela, recado: recado.s, puzzle, combate }), tocar, continuar, soltar: () => { if (area) area.riscando = false; }, paraMundo };
}

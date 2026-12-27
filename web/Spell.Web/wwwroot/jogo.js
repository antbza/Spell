// Spell, versão web leve, no visual do Spell (spec 004).
// As regras e a nota do desenho vêm do núcleo C# (o mesmo do APK), rodando em WebAssembly.
// Este arquivo só desenha a tela, lê o dedo e usa as APIs do navegador.
// O mundo segue as medidas do Unity: 20 unidades de altura, pelo menos 9 de largura, y para cima.

import { Som, vibrar, manterTelaAcesa, telaCheia, Registro } from './web-apis.js';

// Cores: as variáveis CSS de index.html, com os mesmos nomes de Tema.cs.
const NOMES = ['Fundo', 'Painel', 'PainelClaro', 'Borda', 'BordaForte', 'Area', 'AreaBorda', 'Magia', 'Lanterna', 'Coral',
  'Folego', 'Texto', 'Texto2', 'Rotulo', 'TextoEscuro', 'Onda1', 'Onda2', 'Onda3', 'Casco', 'CascoEscuro', 'CascoSulco', 'AguaFunda'];
const PADRAO = {
  Fundo: '#0B1620', Painel: '#11273A', PainelClaro: '#163248', Borda: '#2B5266', BordaForte: '#3C6A7E', Area: '#0F2130',
  AreaBorda: '#1E4258', Magia: '#6FE3D6', Lanterna: '#F2B35B', Coral: '#E5735C', Folego: '#9DB8FF', Texto: '#EAF2F0',
  Texto2: '#B9CFCC', Rotulo: '#8FB3B0', TextoEscuro: '#1A1206', Onda1: '#11273A', Onda2: '#163248', Onda3: '#1B3D56',
  Casco: '#3F7A68', CascoEscuro: '#2F5E52', CascoSulco: '#24493F', AguaFunda: '#2F6F86',
};
const T = {};
{
  const css = getComputedStyle(document.documentElement);
  for (const n of NOMES) T[n] = (css.getPropertyValue('--' + n).trim() || PADRAO[n]).toUpperCase();
}
const alfa = (hex, a) => hex.slice(0, 7) + Math.round(a * 255).toString(16).padStart(2, '0');

// Fontes e medidas (as mesmas de Tema.cs, em unidades do mundo).
const FONTE = {
  f800: '800 SZ "Fraunces", Georgia, serif', f600: '600 SZ "Fraunces", Georgia, serif',
  n400: '400 SZ "Nunito Sans", system-ui, sans-serif', n600: '600 SZ "Nunito Sans", system-ui, sans-serif',
  n800: '800 SZ "Nunito Sans", system-ui, sans-serif',
};
const M = { raioBotao: 0.38, raioCartao: 0.43, raioArea: 0.57, alturaBotao: 1.33, ladoIcone: 1.04, contorno: 0.036,
  letraBotao: 0.43, letraTexto: 0.38, letraRotulo: 0.31, largura: 8.3 };

// Área de desenho, igual à do Unity (AreaDesenho.cs).
const AREA = { x: 4.2, topo: -1.3, base: -7.2, tamanhoGuia: 4.8, botoesY: -8.1, limparX: -2.2, lancarX: 2.2 };
AREA.centroY = (AREA.topo + AREA.base) / 2;
AREA.guiaY = AREA.centroY - 0.25;
const CAMERA_LENTA = 0.25;
const DESENHOS_POR_FEITICO_NO_TESTE = 5;
const USOS = ['Ataca e acende lanternas.', 'Bloqueia um ataque.', 'Puxa, gira e baixa a água.'];

export function iniciar(ponte, canvas) {
  const dados = JSON.parse(ponte.Dados());
  const F = dados.feiticos; // [{id, nome, tempo, custo, linhas}]
  const CASCUDO = 0, CUSPE_SAL = 1;
  const versao = ponte.Versao();
  const faixa = p => p >= dados.forte ? T.Lanterna : p >= dados.minimo ? T.Magia : T.Coral;
  const nomeDaFaixa = p => p >= dados.forte ? 'Feitiço forte' : p >= dados.minimo ? 'Feitiço válido' : 'Falhou';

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
  // Redesenha logo depois de mudar o tamanho: trocar canvas.width apaga a tela e piscava até o próximo quadro.
  addEventListener('resize', () => { ajustar(); if (pronto) desenhar(); });
  let pronto = false;
  ajustar();

  const X = x => cx + x * escala, Y = y => cy - y * escala;
  const paraMundo = (px, py) => ({ x: (px * dpr - cx) / escala, y: (cy - py * dpr) / escala });

  // ---------- Componentes ----------

  function caminhoArredondado(x, y, w, h, r) {
    r = Math.max(0, Math.min(r, w / 2, h / 2)) * escala;
    ctx.beginPath();
    ctx.roundRect(X(x - w / 2), Y(y + h / 2), w * escala, h * escala, r);
  }
  function cartao(x, y, w, h, r, cor, borda) {
    caminhoArredondado(x, y, w, h, r);
    ctx.fillStyle = cor; ctx.fill();
    if (borda) {
      caminhoArredondado(x, y, w - M.contorno, h - M.contorno, r - M.contorno / 2);
      ctx.strokeStyle = borda; ctx.lineWidth = M.contorno * escala; ctx.stroke();
    }
  }
  function bola(x, y, d, cor) { ctx.fillStyle = cor; ctx.beginPath(); ctx.arc(X(x), Y(y), d / 2 * escala, 0, 7); ctx.fill(); }
  function anel(x, y, r, cor, largura) {
    ctx.strokeStyle = cor; ctx.lineWidth = largura * escala; ctx.beginPath(); ctx.arc(X(x), Y(y), r * escala, 0, 7); ctx.stroke();
  }
  function texto(s, x, y, altura, cor, peso = 'n600', alinhar = 'center', brilho = false, espaco = 0) {
    ctx.fillStyle = cor; ctx.textAlign = alinhar; ctx.textBaseline = 'middle';
    ctx.font = FONTE[peso].replace('SZ', (altura * escala).toFixed(1) + 'px');
    ctx.letterSpacing = espaco ? (espaco * altura * escala).toFixed(1) + 'px' : '0px';
    if (brilho) { ctx.shadowColor = alfa(cor, 0.45); ctx.shadowBlur = altura * escala * 0.35; }
    const linhas = String(s).split('\n');
    linhas.forEach((l, i) => ctx.fillText(l, X(x), Y(y - (i - (linhas.length - 1) / 2) * altura * 1.25)));
    ctx.shadowBlur = 0; ctx.letterSpacing = '0px';
  }
  const rotulo = (s, x, y, cor = T.Rotulo, alinhar = 'center', altura = M.letraRotulo) =>
    texto(String(s).toUpperCase(), x, y, altura, cor, 'n800', alinhar, false, 0.14);
  function linha(pontos, cor, largura) {
    if (pontos.length < 2) return;
    ctx.strokeStyle = cor; ctx.lineWidth = largura * escala; ctx.lineCap = 'round'; ctx.lineJoin = 'round';
    ctx.beginPath();
    ctx.moveTo(X(pontos[0].x), Y(pontos[0].y));
    for (let i = 1; i < pontos.length; i++) ctx.lineTo(X(pontos[i].x), Y(pontos[i].y));
    ctx.stroke();
  }
  // Traço com brilho: uma linha larga e transparente por baixo.
  function tinta(pontos, cor, largura) {
    if (pontos.length === 1) { bola(pontos[0].x, pontos[0].y, largura, cor); return; }
    linha(pontos, alfa(cor, 0.25), largura * 2.3);
    linha(pontos, cor, largura);
  }
  function pontosDe(id, x, y, t) {
    return F[id].linhas.map(l => { const p = []; for (let i = 0; i < l.length; i += 2) p.push({ x: x + l[i] * t, y: y + l[i + 1] * t }); return p; });
  }
  function simbolo(id, x, y, tamanho, cor, brilho = true, comeco = true) {
    const largura = Math.max(0.05, tamanho * 0.045);
    pontosDe(id, x, y, tamanho).forEach((p, i) => {
      if (brilho) linha(p, alfa(cor, 0.25), largura * 2.4);
      linha(p, cor, largura);
      if (comeco && i === 0 && p.length) bola(p[0].x, p[0].y, largura * 2.6, T.Lanterna);
    });
  }
  function pontilhado(id, x, y, tamanho, cor) {
    pontosDe(id, x, y, tamanho).forEach((p, n) => {
      if (n === 0 && p.length) bola(p[0].x, p[0].y, 0.3, alfa(T.Lanterna, 0.85));
      let falta = 0;
      for (let i = 1; i < p.length; i++) {
        const a = p[i - 1], b = p[i], comp = Math.hypot(b.x - a.x, b.y - a.y);
        if (!comp) continue;
        let d = falta;
        for (; d <= comp; d += 0.22) bola(a.x + (b.x - a.x) * d / comp, a.y + (b.y - a.y) * d / comp, 0.12, cor);
        falta = d - comp;
      }
    });
  }
  function barra(x, y, w, h, p, cor) {
    cartao(x, y, w, h, h / 2, T.Painel);
    p = Math.max(0, Math.min(1, p));
    if (p > 0.001) { const l = Math.max(h, w * p); cartao(x - w / 2 + l / 2, y, l, h, h / 2, cor); }
  }
  function coracao(x, y, t, cheio) {
    // Curva do coração em coordenadas paramétricas.
    const pts = [];
    for (let i = 0; i <= 48; i++) {
      const a = Math.PI * 2 * i / 48;
      pts.push({ x: x + t * 0.5 * Math.pow(Math.sin(a), 3), y: y + t * (0.40 * Math.cos(a) - 0.16 * Math.cos(2 * a) - 0.06 * Math.cos(3 * a) - 0.02 * Math.cos(4 * a)) + t * 0.05 });
    }
    ctx.beginPath(); pts.forEach((p, i) => i ? ctx.lineTo(X(p.x), Y(p.y)) : ctx.moveTo(X(p.x), Y(p.y))); ctx.closePath();
    if (cheio) { ctx.fillStyle = T.Lanterna; ctx.fill(); }
    else { ctx.strokeStyle = T.Lanterna; ctx.lineWidth = t * 0.1 * escala; ctx.stroke(); }
  }
  function onda(y, amp, fase, cor) {
    ctx.fillStyle = cor; ctx.beginPath(); ctx.moveTo(X(-8), Y(-11));
    for (let i = 0; i <= 48; i++) { const x = -8 + 16 * i / 48; ctx.lineTo(X(x), Y(y + amp * Math.sin(x * 0.75 + fase))); }
    ctx.lineTo(X(8), Y(-11)); ctx.closePath(); ctx.fill();
  }
  function desenharBotao(b) {
    if (b.estilo === 'principal') cartao(b.x, b.y, b.w, b.h, M.raioBotao, T.Lanterna);
    else if (b.estilo === 'secundario') cartao(b.x, b.y, b.w, b.h, M.raioBotao, alfa(T.Fundo, 0.85), T.BordaForte);
    else if (b.estilo === 'icone') cartao(b.x, b.y, b.w, b.h, 0.29, T.Painel, T.Borda);
    const letra = b.estilo === 'principal' ? T.TextoEscuro : b.estilo === 'fantasma' ? T.Texto2 : T.Texto;
    const altura = b.estilo === 'principal' ? M.letraBotao : b.estilo === 'fantasma' ? 0.36 : b.estilo === 'icone' ? 0.62 : 0.4;
    texto(b.s, b.x, b.y, altura, letra, b.estilo === 'principal' || b.estilo === 'icone' ? 'n800' : 'n600');
  }

  // ---------- Estado ----------

  let tela = 'titulo', botoes = [], recado = { s: '', cor: T.Texto, t: 0, y: -0.55 };
  let depois = null, espera = 0, relogio = 0, tremor = 0, multiplicadorTempo = 1;
  let passo = 0, lanterna = 0, aguaVisivel = 3.6, combate = null, puzzle = null, resultado = null;
  let mostrarModelos = false, resumoFinal = { titulo: '', cor: T.Lanterna }, criaturaPerdida = CASCUDO;
  let area = null; // área de desenho da tela atual
  let estatisticas = novasEstatisticas();
  const layout = { jogar: { x: 0, y: -3.0 }, lancar: { x: AREA.lancarX, y: AREA.botoesY }, limpar: { x: AREA.limparX, y: AREA.botoesY },
    centroGuia: { x: 0, y: AREA.guiaY }, tamanhoGuia: AREA.tamanhoGuia, continuar: { x: 0, y: -6.9 }, treinar: { x: 0, y: -4.55 } };
  const historico = []; // cada troca de tela, para os testes acharem pulos sozinhos

  function novasEstatisticas() { return F.map(() => ({ total: 0, bons: 0, trocados: 0, soma: 0, tempo: 0 })); }

  function trocar(t, recadoY = -0.55) {
    historico.push({ tela: t, ms: Math.round(performance.now()) });
    tela = t; botoes = []; depois = null; espera = 0; tremor = 0; relogio = 0; area = null; mostrarModelos = false;
    recado = { s: '', cor: T.Texto, t: 0, y: recadoY };
  }
  function botao(s, y, estilo, acao, x = 0, w = M.largura, h = M.alturaBotao) { botoes.push({ s, x, y, w, h, estilo, acao }); }
  const voltar = () => botao('‹', 9, 'icone', titulo, -3.63, M.ladoIcone, M.ladoIcone);
  function dizer(s, cor, t = 2.5) { recado.s = s; recado.cor = cor; recado.t = t; }
  function esperar(seg, acao) { espera = seg; depois = acao; if (area) area.ativa = false; }

  // ---------- Área de desenho ----------

  function novaArea(dica, limite = () => 0) {
    area = { linhas: [], tempo: 0, limite: 0, conta: 0, nota: null, guia: null, faltou: null, faltouT: 0, ativa: true, riscando: false, limiteDe: limite, dica };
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
    const l = { avaliacao: a, tempo: area.tempo, tempoAcabou: acabou, valeu: a.porcentagem >= dados.minimo, forte: a.porcentagem >= dados.forte,
      linhas: area.linhas.filter(x => x.length).map(x => x.slice()) };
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
  // Esc (e o Voltar do Android) não leva direto ao título: ao sair da tela cheia o navegador também manda Esc,
  // e um gesto de voltar na borda do celular jogava o jogador para o início sem querer. Agora é preciso
  // apertar duas vezes, e o Esc que vem junto com a saída da tela cheia é ignorado.
  let ultimaTelaCheia = -1e9, ultimoEsc = -1e9;
  document.addEventListener('fullscreenchange', () => { ultimaTelaCheia = performance.now(); });
  addEventListener('keydown', e => {
    if (e.key !== 'Escape' || tela === 'titulo' || e.repeat) return;
    const agora = performance.now();
    if (agora - ultimaTelaCheia < 1000 || document.fullscreenElement) return;
    if (agora - ultimoEsc < 1500) { titulo(); return; }
    ultimoEsc = agora;
    dizer('Aperte Voltar de novo para ir ao início.', T.Texto2, 1.5);
  });

  function tocar(p) {
    for (const b of botoes) if (Math.abs(p.x - b.x) <= b.w / 2 && Math.abs(p.y - b.y) <= b.h / 2) { b.acao(); return; }
    if (area && area.ativa) {
      if (dentroBotao(p, AREA.lancarX)) { if (area.linhas.length) concluir(false); return; }
      if (dentroBotao(p, AREA.limparX)) { if (area.linhas.length) { area.linhas = [[]]; area.riscando = false; } return; }
      if (dentro(p)) { area.faltou = null; area.riscando = true; area.linhas.push([p]); return; }
    }
    if (tela === 'puzzle' && !depois) escolherLanterna(p);
  }
  const dentroBotao = (p, x) => Math.abs(p.x - x) <= 1.9 && Math.abs(p.y - AREA.botoesY) <= M.alturaBotao / 2;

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
    dizer((l.tempoAcabou ? 'O tempo acabou: ' : 'O feitiço falhou: ') + l.avaliacao.porcentagem + '%', T.Coral);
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
    trocar('titulo', -1.6);
    estatisticas = novasEstatisticas();
    botao('Começar a travessia', -3.0, 'principal', () => treino(0));
    botao('Treinar símbolos', -4.55, 'secundario', () => teste(0), 0, M.largura, 1.23);
    botao('Pular o treino', -6.0, 'secundario', iniciarPuzzle, -2.1, 4.1, 1.1);
    botao(multiplicadorTempo > 1.4 ? 'Tempo: longo' : 'Tempo: normal', -6.0, 'secundario', () => {
      multiplicadorTempo = multiplicadorTempo > 1.4 ? 1 : 1.5; titulo();
    }, 2.1, 4.1, 1.1);
    botao('Baixar o APK', -7.45, 'fantasma', () => location.href = 'apk/', 0, 4.2, 0.9);
  }

  function treino(i) {
    trocar('treino'); passo = i; novaArea('Cubra o pontilhado, sem pressa.'); area.guia = i;
    voltar();
  }

  function mostrarResultado(f, l) {
    const i = passo;
    trocar('resultado', 4.45);
    resultado = { f, l };
    dizer('Você aprendeu ' + F[f].nome + '.', T.Texto2, 1e9);
    botao('Continuar', -6.9, 'principal', () => i + 1 < 3 ? treino(i + 1) : iniciarPuzzle());
    botao('Voltar ao início', -8.4, 'fantasma', titulo, 0, M.largura, 1.1);
  }

  function teste(i) {
    passo = i;
    const total = 3 * DESENHOS_POR_FEITICO_NO_TESTE;
    if (i >= total) { fim('Resultado do teste', T.Lanterna); return; }
    trocar('teste');
    const f = i % 3;
    novaArea('O relógio começa no primeiro toque.', () => F[f].tempo * multiplicadorTempo);
    voltar();
  }

  function iniciarPuzzle() {
    trocar('puzzle');
    ponte.NovoPuzzle(); puzzle = JSON.parse(ponte.EstadoDoPuzzle()); lanterna = 0; aguaVisivel = 3.6;
    novaArea('Toque numa lanterna para escolher o alvo.', f => F[f].tempo * 2 * multiplicadorTempo);
    voltar();
    dizer('A água está alta demais para acender.', T.Texto2, 5);
  }
  const lanternaX = i => -2.8 + 2.8 * i, LANTERNA_Y = 2.6;
  function escolherLanterna(p) {
    for (let i = 0; i < 3; i++) if (Math.abs(p.x - lanternaX(i)) < 1.35 && Math.abs(p.y - LANTERNA_Y) < 1.6) lanterna = i;
  }

  function lutar(criatura, coracoes) {
    trocar('combate');
    ponte.NovoCombate(criatura, coracoes); combate = JSON.parse(ponte.EstadoDoCombate());
    botao('?', 7.6, 'icone', () => mostrarModelos = !mostrarModelos, 3.8, 1, 1);
    novaArea('Desenhe um símbolo. Mínimo 70%.', f => F[f].tempo * multiplicadorTempo);
    dizer(criatura === CASCUDO ? 'Redemoinho vira a concha. Depois, Faísca!' : 'Erga o Casco antes do ataque.', T.Texto2, 6);
  }

  function fim(t, cor) {
    const perdeu = tela === 'combate' && combate.perdeu;
    criaturaPerdida = perdeu ? combate.criatura : CASCUDO;
    trocar('fim');
    resumoFinal = { titulo: t, cor };
    if (perdeu) botao('Tentar de novo', -3.3, 'principal', () => lutar(criaturaPerdida, dados.coracoesMax));
    botao('Voltar ao início', -4.9, perdeu ? 'secundario' : 'principal', titulo);
    botao('Baixar meus desenhos (CSV)', -6.4, 'fantasma', () => registro.baixarCsv(), 0, M.largura, 1);
  }

  function resumo() {
    let s = '';
    estatisticas.forEach((e, i) => {
      if (!e.total) return;
      s += `${F[i].nome}: ${e.bons} de ${e.total} valeram\nmédia ${Math.round(e.soma / e.total)}% em ${(e.tempo / e.total).toFixed(1).replace('.', ',')} s` +
        (e.trocados ? `, ${e.trocados} trocados` : '') + '\n\n';
    });
    return s.trim() || 'Nenhum desenho ainda.';
  }

  // ---------- Lançamentos ----------

  function lancou(l) {
    const a = l.avaliacao, p = a.porcentagem + '%  ';
    if (tela === 'treino') {
      anotar('treino', passo, l);
      if (!l.valeu || a.feitico !== passo) { falhou(l); return; }
      acertou(l);
      mostrarResultado(passo, l);
    } else if (tela === 'teste') {
      const f = passo % 3;
      anotar('teste', f, l);
      if (l.valeu && a.feitico === f) { acertou(l); dizer(a.porcentagem + '% · ' + nomeDaFaixa(a.porcentagem), faixa(a.porcentagem)); }
      else if (l.valeu) { som.tocar('falha'); dizer('Parecido com ' + F[a.feitico].nome, T.Coral); }
      else falhou(l);
      esperar(1.2, () => teste(passo + 1));
    } else if (tela === 'puzzle') {
      anotar('puzzle', null, l);
      if (!l.valeu) { falhou(l); return; }
      acertou(l);
      const e = ponte.LancarNoPuzzle(a.feitico, lanterna);
      puzzle = JSON.parse(ponte.EstadoDoPuzzle());
      switch (e) {
        case 'AguaDesceu': dizer(p + (puzzle.agua > 0 ? 'A água baixou um pouco.' : 'Toque em uma lanterna e lance Faísca.'), T.Magia, 4); break;
        case 'LanternaMolhada': dizer('A lanterna está molhada. Baixe a água.', T.Coral); break;
        case 'LanternaAcesa': dizer(p + 'Acendeu! Escolha a próxima.', T.Magia); break;
        case 'OrdemErrada': som.tocar('falha'); vibrar([60, 40, 60]); dizer('Ordem errada. Veja o mural.', T.Coral); break;
        case 'PuzzleResolvido':
          som.tocar('vitoria'); vibrar([30, 50, 30, 50, 120]); dizer('A porta se abriu!', T.Lanterna);
          esperar(1.8, () => lutar(CASCUDO, dados.coracoesMax));
          break;
        default: dizer('Nada aconteceu.', T.Texto2);
      }
    } else if (tela === 'combate') {
      anotar('combate', null, l);
      if (!l.valeu) { falhou(l); return; }
      if (!ponte.TemFolego(a.feitico)) { som.tocar('falha'); dizer('Sem fôlego. Espere um pouco.', T.Coral); return; }
      acertou(l);
      reagir(ponte.LancarNoCombate(a.feitico, l.forte), p);
    }
  }

  function reagir(e, p) {
    combate = JSON.parse(ponte.EstadoDoCombate());
    switch (e) {
      case 'Nada': break;
      case 'ConchaVirou': tremor = 0.4; dizer(p + 'A concha virou! Ataque!', T.Magia); break;
      case 'ConchaFechou': dizer('O Cascudo se desvirou.', T.Texto2); break;
      case 'BateuNaConcha': dizer('A concha protege. Use Redemoinho.', T.Coral); break;
      case 'AcertouCriatura': tremor = 0.4; dizer(p + 'Acertou!', T.Magia); break;
      case 'EscudoErguido': dizer(p + 'Casco erguido.', T.Magia); break;
      case 'AtaqueBloqueado': tremor = 0.3; vibrar(30); dizer('Bloqueou!', T.Magia); break;
      case 'CristalDevolvido': tremor = 0.5; vibrar(40); dizer('O cristal voltou nele!', T.Magia); break;
      case 'HeroiFerido': som.tocar('ferido'); vibrar(200); dizer('Você foi atingido.', T.Coral); break;
      case 'HeroiVencido':
        som.tocar('ferido'); vibrar([200, 80, 300]); dizer('Você ficou sem forças.', T.Coral);
        esperar(1.5, () => fim('A maré venceu desta vez', T.Coral));
        break;
      case 'CriaturaVencida':
        som.tocar('vitoria'); vibrar([30, 50, 30, 50, 120]); dizer(p + 'Venceu!', T.Lanterna);
        if (combate.criatura === CASCUDO) { const c = combate.coracoes; esperar(1.8, () => lutar(CUSPE_SAL, c)); }
        else esperar(1.8, () => fim('Você atravessou a sala!', T.Lanterna));
        break;
      default: dizer('Não teve efeito.', T.Texto2);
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
    ctx.fillStyle = T.Fundo;
    ctx.fillRect(0, 0, canvas.width, canvas.height);
    ({ titulo: desenharTitulo, treino: desenharTreino, resultado: desenharResultado, teste: desenharTeste, puzzle: desenharPuzzle,
      combate: desenharCombate, fim: desenharFim })[tela]();
    if (area) desenharArea();
    for (const b of botoes) desenharBotao(b);
    if (recado.s) texto(recado.s, 0, recado.y, 0.4, recado.cor, 'n800');
  }

  function desenharTitulo() {
    onda(-4.4, 0.3, 0, T.Onda1); onda(-5.7, 0.3, 1.3, T.Onda2); onda(-7.0, 0.25, 2.4, T.Onda3);
    bola(3.3, 8.0, 1.05, alfa(T.Lanterna, 0.18)); bola(3.3, 8.0, 0.48, T.Lanterna);
    rotulo('Porto Salgueiro', 0, 8.1);
    texto('Spell', 0, 6.6, 1.8, T.Magia, 'f800', 'center', true);
    texto('Desenhe o feitiço certo\nantes que a maré suba.', 0, 4.9, M.letraTexto, T.Texto2, 'n400');
    bola(0, 1.6, 4.4, alfa(T.Area, 0.6)); anel(0, 1.6, 2.2, T.AreaBorda, 0.05);
    simbolo(0, 0, 1.6, 2.6, T.Magia);
    texto('Capítulo 1: A Sala das Lanternas', 0, -8.9, M.letraRotulo, T.Rotulo, 'n600');
    texto('Versão web ' + versao, 0, -9.55, 0.26, alfa(T.Rotulo, 0.7), 'n400');
  }

  function cabecalho(r, f, uso) {
    rotulo(r, 0, 9);
    texto(F[f].nome, 0, 7.85, 1.0, T.Texto, 'f800');
    if (uso) texto(uso, 0, 6.85, M.letraTexto, T.Texto2, 'n400');
  }

  function desenharTreino() {
    cabecalho(`Treino ${passo + 1} de 3`, passo, USOS[passo]);
    cartao(0, 3.45, M.largura, 4.6, M.raioCartao, T.Painel);
    simbolo(passo, 0, 3.45, 3.0, T.Magia);
  }

  function desenharResultado() {
    const { f, l } = resultado, p = l.avaliacao.porcentagem;
    rotulo(nomeDaFaixa(p), 0, 8.5);
    texto(p + '%', 0, 6.95, 2.3, faixa(p), 'f800', 'center', true);
    texto(F[f].nome, 0, 5.3, 0.72, T.Texto, 'f600');
    texto(USOS[f], 0, 3.85, M.letraTexto, T.Texto2, 'n400');
    const y = 0.55, k = 0.78;
    bola(0, y, 5.3, T.Area); anel(0, y, 2.65, T.AreaBorda, 0.04);
    simbolo(f, 0, y, AREA.tamanhoGuia * k, T.Borda, true, false);
    for (const linhaJ of l.linhas) tinta(linhaJ.map(q => ({ x: q.x * k, y: (q.y - AREA.guiaY) * k + y })), T.Magia, 0.09);
    const nomes = ['Acerto', 'Tempo', 'Mínimo'];
    const valores = [p + '%', l.tempo.toFixed(1).replace('.', ',') + ' s', dados.minimo + '%'];
    for (let c = 0; c < 3; c++) {
      const x = -2.83 + 2.83 * c;
      cartao(x, -3.45, 2.64, 1.6, 0.33, T.Painel);
      texto(nomes[c], x, -3.08, 0.29, T.Rotulo, 'n600');
      texto(valores[c], x, -3.7, 0.5, T.Texto, 'n800');
    }
  }

  function desenharTeste() {
    const f = passo % 3;
    cabecalho(`Desenho ${passo + 1} de ${3 * DESENHOS_POR_FEITICO_NO_TESTE}`, f, null);
    cartao(0, 3.75, M.largura, 5.0, M.raioCartao, T.Painel);
    simbolo(f, 0, 3.75, 3.3, T.Magia);
  }

  function marca(i, x, y, t, cor) { for (let k = 0; k <= i; k++) bola(x + (k - i / 2) * t * 0.42, y, t * 0.32, cor); }
  function miniModelos(y) { [-2.8, 0, 2.8].forEach((x, i) => simbolo(i, x, y, 0.95, alfa(T.Magia, 0.85), false, false)); }

  function desenharPuzzle() {
    rotulo('Sala das Lanternas', 0, 9);
    texto('Acenda as lanternas na ordem do mural', 0, 8.05, 0.36, T.Texto, 'n600');
    cartao(0, 6.95, 6.4, 1.3, M.raioCartao, T.Painel, T.Borda);
    for (let i = 0; i < 3; i++) {
      marca(puzzle.ordem[i], -2 + 2 * i, 6.95, 0.9, T.Lanterna);
      if (i < 2) texto('›', -1 + 2 * i, 6.98, 0.5, T.Rotulo, 'n800');
    }
    miniModelos(5.4);
    cartao(0, 2.65, M.largura, 4.5, M.raioCartao, T.Painel);
    for (let i = 0; i < 3; i++) {
      const x = lanternaX(i);
      cartao(x, LANTERNA_Y - 1.1, 0.26, 1, 0.13, T.BordaForte);
      if (puzzle.acesa[i]) bola(x, LANTERNA_Y, 2.2, alfa(T.Lanterna, 0.18));
      bola(x, LANTERNA_Y, 1.4, puzzle.acesa[i] ? T.Lanterna : T.PainelClaro);
      marca(i, x, LANTERNA_Y, 0.7, T.Fundo);
    }
    bola(lanternaX(lanterna), LANTERNA_Y + 1.15 + 0.12 * Math.sin(relogio * 5), 0.3, T.Magia);
    aguaVisivel += (puzzle.agua * 1.6 + 0.4 - aguaVisivel) * Math.min(1, 1 / 15);
    cartao(0, 0.4 + aguaVisivel / 2, M.largura, aguaVisivel, M.raioCartao, alfa(T.AguaFunda, 0.75));
  }

  function desenharCombate() {
    const c = combate;
    for (let i = 0; i < dados.coracoesMax; i++) coracao(-3.8 + 0.7 * i, 8.7, 0.56, i < c.coracoes);
    texto('Fôlego', 0.55, 8.7, 0.34, T.Rotulo, 'n600');
    barra(2.8, 8.7, 2.8, 0.22, c.folego / dados.folegoMax, T.Folego);
    texto(c.criatura === CASCUDO ? 'Cascudo' : 'Cuspe-sal', 0, 7.6, 0.6, T.Texto, 'f800');
    barra(0, 7, 4, 0.22, c.vida / c.vidaMax, T.Coral);
    if (mostrarModelos) miniModelos(6);

    const s = c.venceu ? 0.5 : 1 + 0.25 * c.aviso * c.aviso;
    const dx = Math.sin(relogio * 60) * tremor * 0.4, y0 = 3.3 + 0.1 * Math.sin(relogio * 2);
    ctx.save();
    ctx.translate(X(dx), Y(y0)); ctx.scale(s, c.virado > 0 ? -s : s); ctx.translate(-cx, -cy);
    if (c.criatura === CASCUDO) {
      for (let i = 0; i < 4; i++) bola(-1.2 + 0.8 * i, -1.1, 0.6, T.CascoSulco);
      bola(0, 0, 3, T.Casco); bola(0, 0.1, 2.2, T.CascoEscuro); bola(0, 0.2, 1.3, T.Casco);
      bola(-0.55, -1, 0.45, T.Lanterna); bola(0.55, -1, 0.45, T.Lanterna);
      bola(-0.55, -1.05, 0.2, T.Fundo); bola(0.55, -1.05, 0.2, T.Fundo);
    } else {
      bola(0, 0, 2.6, T.AguaFunda);
      for (let i = 0; i < 5; i++) { const a = Math.PI * (0.1 + 0.2 * i); bola(Math.cos(a) * 1.35, Math.sin(a) * 1.35, 0.6, T.Texto2); }
      bola(-0.5, 0.4, 0.5, T.Texto); bola(0.5, 0.4, 0.5, T.Texto);
      bola(-0.5, 0.35, 0.22, T.Fundo); bola(0.5, 0.35, 0.22, T.Fundo);
      bola(0, -0.5, 0.7, T.Fundo);
    }
    ctx.restore();

    if (c.escudo > 0) {
      const p = [];
      for (let i = 0; i <= 24; i++) { const a = Math.PI * i / 24; p.push({ x: Math.cos(a) * 3.4, y: 0.6 + Math.sin(a) * 3.4 * 0.35 }); }
      linha(p, alfa(T.Magia, 0.25), 0.45); linha(p, T.Magia, 0.18);
    }
    texto('Ataque', -3.3, 0.35, 0.34, T.Rotulo, 'n600');
    barra(0.9, 0.35, 6.4, 0.22, c.aviso, T.Coral);
  }

  function desenharFim() {
    texto(resumoFinal.titulo, 0, 7.6, 0.62, resumoFinal.cor, 'f800', 'center', true);
    rotulo('Seus desenhos', 0, 6.4);
    cartao(0, 2.5, M.largura, 6.6, M.raioCartao, T.Painel);
    texto(resumo(), 0, 2.5, 0.36, T.Texto, 'n600');
  }

  function desenharArea() {
    cartao(0, AREA.centroY, AREA.x * 2, AREA.topo - AREA.base, M.raioArea, T.Area, T.AreaBorda);
    const p = area.limite > 0 ? Math.max(0, Math.min(1, 1 - area.tempo / area.limite)) : 1;
    barra(0, AREA.topo + 0.3, AREA.x * 2, 0.19, p, p < 0.3 ? T.Coral : T.Lanterna);
    if (area.guia != null) pontilhado(area.guia, 0, AREA.guiaY, AREA.tamanhoGuia, T.BordaForte);
    if (!area.faltou) texto(area.dica, 0, AREA.base + 0.42, 0.33, T.Texto2, 'n600');
    if (area.linhas.length) {
      const n = area.nota;
      rotulo(n ? F[n.feitico].nome : '', -AREA.x + 0.42, AREA.topo - 0.42, T.Rotulo, 'left');
      texto(n ? n.porcentagem + '%' : '…', AREA.x - 0.42, AREA.topo - 0.5, 0.95, n ? faixa(n.porcentagem) : T.Rotulo, 'f800', 'right');
    }
    for (const l of area.linhas) if (l.length) tinta(l, T.Magia, 0.16);
    if (area.faltou) for (let i = 0; i < area.faltou.length; i += 2) {
      const q = { x: area.faltou[i], y: area.faltou[i + 1] };
      if (dentro(q)) bola(q.x, q.y, 0.16, T.Coral);
    }
    desenharBotao({ s: 'Limpar', x: AREA.limparX, y: AREA.botoesY, w: 3.8, h: M.alturaBotao, estilo: 'secundario' });
    desenharBotao({ s: 'Lançar', x: AREA.lancarX, y: AREA.botoesY, w: 3.8, h: M.alturaBotao, estilo: 'principal' });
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
  pronto = true;
  requestAnimationFrame(quadro);

  // Para testes automáticos e depuração no console.
  const irPara = { titulo, treino: () => treino(0), teste: () => teste(1), puzzle: iniciarPuzzle,
    combate: () => lutar(CASCUDO, dados.coracoesMax - 1), fim: () => fim('Você atravessou a sala!', T.Lanterna) };
  return { dados, versao, layout, tema: T, irPara: nome => irPara[nome](), historico: () => historico.slice(),
    paraTela: p => ({ x: X(p.x) / dpr, y: Y(p.y) / dpr }), estado: () => ({ tela, recado: recado.s, puzzle, combate }), tocar, continuar,
    soltar: () => { if (area) area.riscando = false; }, paraMundo };
}

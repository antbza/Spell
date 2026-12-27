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

export function iniciar(ponte, canvas) {
  const dados = JSON.parse(ponte.Dados());
  // As magias vêm na ordem da progressão; F é indexado pelo id (o número do enum Feitico do núcleo).
  const F = []; for (const f of dados.feiticos) F[f.id] = f;
  const ID = {}; for (const f of dados.feiticos) ID[f.nome.normalize('NFD').replace(/[\u0300-\u036f]/g, '')] = f.id;
  const TREINO = dados.treino;
  const MONSTROS = {}; for (const m of dados.monstros) MONSTROS[m.id] = m;
  const USOS = { Corte: 'Um traço reto, deitado.', Lanca: 'Um traço reto, em pé.', Asa: 'Desce e sobe, como um V.', Arco: 'Meia-lua, por cima.',
    Faisca: 'Acende lanternas.', Raio: 'Zigue-zague de quatro pernas.', Raiz: 'Cresce raízes e prende os monstros.', Onda: 'Um S em pé.',
    Gancho: 'Sobe, desce na diagonal e sobe.', Laco: 'Um laço no meio do traço.', Clarao: 'Revela o caminho no escuro.',
    Casco: 'Protege uma lanterna.', Eco: 'Atordoa todos por um instante.', Estrela: 'Tira uma magia de todos.',
    Redemoinho: 'Empurra todos para trás.', No: 'Desfaz a sequência de um chefe.' };
  const uso = id => { const n = F[id].nome.normalize('NFD').replace(/[\u0300-\u036f]/g, ''); return 'Nível ' + F[id].nivel + ' · ' + (USOS[n] || ''); };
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
  let mostrarModelos = false, resumoFinal = { titulo: '', cor: T.Lanterna, deNovo: null }, criaturaPerdida = CASCUDO;
  let area = null; // área de desenho da tela atual (treino e teste)
  let livre = null; // desenho na tela inteira, num traço só (spec 005)
  let sala = null, corredor = null, etapa = null, aceleracao = 1, efeitos = [], rastros = [], sumindo = [];
  let listaTreino = TREINO, aoFimDoTreino = null, conquista = null, emTravessia = false;
  let estatisticas = novasEstatisticas();
  const layout = { jogar: { x: 0, y: -3.0 }, lancar: { x: AREA.lancarX, y: AREA.botoesY }, limpar: { x: AREA.limparX, y: AREA.botoesY },
    centroGuia: { x: 0, y: AREA.guiaY }, tamanhoGuia: AREA.tamanhoGuia, continuar: { x: 0, y: -6.9 }, treinar: { x: 0, y: -4.55 },
    diario: { x: 0, y: -7.45 } };
  const historico = []; // cada troca de tela, para os testes acharem pulos sozinhos

  function novasEstatisticas() { return F.map(() => ({ total: 0, bons: 0, trocados: 0, soma: 0, tempo: 0 })); }

  function trocar(t, recadoY = -0.55) {
    historico.push({ tela: t, ms: Math.round(performance.now()) });
    tela = t; botoes = []; livre = null; depois = null; espera = 0; tremor = 0; relogio = 0; area = null; mostrarModelos = false;
    rastros = []; sumindo = []; efeitos = [];
    recado = { s: '', cor: T.Texto, t: 0, y: recadoY };
  }
  function botao(s, y, estilo, acao, x = 0, w = M.largura, h = M.alturaBotao) { botoes.push({ s, x, y, w, h, estilo, acao }); }
  const voltar = () => botao('‹', 9, 'icone', titulo, -3.63, M.ladoIcone, M.ladoIcone);
  function dizer(s, cor, t = 2.5) { recado.s = s; recado.cor = cor; recado.t = t; }
  function esperar(seg, acao) { espera = seg; depois = acao; if (area) area.ativa = false; if (livre) { livre.ativa = false; livre.riscando = false; } }

  // ---------- Área de desenho (treino e teste) ----------

  function novaArea(dica, limite = () => 0) {
    area = { linhas: [], tempo: 0, limite: 0, conta: 0, nota: null, guia: null, faltou: null, faltouT: 0, ativa: true, riscando: false, limiteDe: limite, dica };
  }
  const dentro = p => Math.abs(p.x) <= AREA.x && p.y <= AREA.topo && p.y >= AREA.base;

  function xyDe(linhas) {
    const xy = [], tam = [];
    for (const l of linhas) { if (!l.length) continue; tam.push(l.length); for (const p of l) xy.push(p.x, p.y); }
    return [xy, tam];
  }
  // No treino valem as quatro do início e a magia que está sendo treinada (uma conquista nova, por exemplo).
  function avaliar(linhas) {
    const [xy, tam] = xyDe(linhas);
    if (!tam.length) return { feitico: TREINO[0], porcentagem: 0, faltou: [] };
    return JSON.parse(ponte.AvaliarEntre(xy, tam, [...new Set([...TREINO, ...listaTreino])]));
  }

  function conferir() {
    const a = avaliar(area.linhas);
    const reconheceu = a.porcentagem >= 35;
    const maior = Math.max(...TREINO.map(id => area.limiteDe(id)));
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

  // ---------- Desenho na tela inteira, num traço contínuo (spec 005, R1) ----------

  // permitidas(): ids que valem agora; aoSoltar(linha, nota): o que o traço faz ao levantar o dedo.
  function novoLivre(permitidas, aoSoltar) { livre = { linha: [], riscando: false, ativa: true, nota: null, conta: 0, tempo: 0, permitidas, aoSoltar }; }
  function comecarLivre(p) { livre.linha = [p]; livre.riscando = true; livre.nota = null; livre.conta = 0; livre.tempo = 0; }
  function continuarLivre(p) {
    p.x = Math.max(-4.5, Math.min(4.5, p.x)); p.y = Math.max(-10, Math.min(10, p.y));
    const u = livre.linha[livre.linha.length - 1];
    if (u && (u.x - p.x) ** 2 + (u.y - p.y) ** 2 < 0.0036) return;
    livre.linha.push(p);
  }
  function notaLivre(linha) {
    const ids = livre.permitidas();
    if (!ids.length || linha.length < 2) return null;
    const [xy, tam] = xyDe([linha]);
    return JSON.parse(ponte.AvaliarEntre(xy, tam, ids));
  }
  function soltarLivre() {
    livre.riscando = false;
    const linha = livre.linha; livre.linha = [];
    if (linha.length < 3) return;
    const n = notaLivre(linha);
    livre.nota = n;
    const valeu = n && n.porcentagem >= dados.minimo;
    rastros.push({ linha, t: 0.6, cor: valeu ? (n.porcentagem >= dados.forte ? T.Lanterna : T.Magia) : T.Coral });
    livre.aoSoltar(linha, n, livre.tempo);
  }
  function passarLivre(dt) {
    rastros = rastros.filter(r => (r.t -= dt) > 0);
    if (!livre || !livre.riscando) return;
    livre.tempo += dt;
    if ((livre.conta -= dt) <= 0 && livre.linha.length > 3) { livre.nota = notaLivre(livre.linha); livre.conta = 0.15; }
  }
  function desenharLivre() {
    for (const r of rastros) tinta(r.linha, alfa(r.cor, Math.min(1, r.t * 2)), 0.16);
    if (!livre || !livre.linha.length) return;
    tinta(livre.linha, T.Magia, 0.16);
    const n = livre.nota, u = livre.linha[livre.linha.length - 1];
    if (n && n.porcentagem >= 35) {
      const y = Math.min(9.2, u.y + 1.1), x = Math.max(-3.2, Math.min(3.2, u.x));
      cartao(x, y, 2.6, 0.95, 0.3, alfa(T.Fundo, 0.85), T.Borda);
      texto(F[n.feitico].nome + ' ' + n.porcentagem + '%', x, y, 0.38, faixa(n.porcentagem), 'n800');
    }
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
    if (e.pointerId !== ponteiro) return;
    const riscandoLivre = livre && livre.riscando;
    if (!riscandoLivre && !(area && area.riscando)) return;
    // Os eventos agrupados dão todos os pontos entre dois quadros: traço mais fiel ao dedo.
    const lista = e.getCoalescedEvents ? e.getCoalescedEvents() : [e];
    for (const ev of (lista.length ? lista : [e])) (riscandoLivre ? continuarLivre : continuar)(paraMundo(ev.clientX, ev.clientY));
  });
  const soltar = e => { if (e.pointerId === ponteiro) { ponteiro = null; soltarDedo(); } };
  function soltarDedo() { if (area) area.riscando = false; if (livre && livre.riscando) soltarLivre(); }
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
    if (livre && livre.ativa && !depois) { comecarLivre(p); return; }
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
    emTravessia = false;
    estatisticas = novasEstatisticas();
    botao('Começar a travessia', -3.0, 'principal', () => treinar(TREINO, iniciarTravessia));
    botao('Treinar símbolos', -4.55, 'secundario', () => teste(0), 0, M.largura, 1.23);
    botao('Pular o treino', -6.0, 'secundario', iniciarTravessia, -2.1, 4.1, 1.1);
    botao(multiplicadorTempo > 1.4 ? 'Tempo: longo' : 'Tempo: normal', -6.0, 'secundario', () => {
      multiplicadorTempo = multiplicadorTempo > 1.4 ? 1 : 1.5; titulo();
    }, 2.1, 4.1, 1.1);
    botao('Diário de magias', -7.45, 'fantasma', diario, -2.1, 4.1, 0.9);
    botao('Baixar o APK', -7.45, 'fantasma', () => location.href = 'apk/', 2.1, 4.1, 0.9);
  }

  // Treina uma lista de magias, uma por vez, e depois chama "fim".
  function treinar(lista, fim) { listaTreino = lista; aoFimDoTreino = fim; treino(0); }
  function treino(i) {
    trocar('treino'); passo = i; novaArea('Cubra o pontilhado, sem pressa.'); area.guia = listaTreino[i];
    voltar();
  }

  function mostrarResultado(f, l) {
    const i = passo;
    trocar('resultado', 4.45);
    resultado = { f, l };
    dizer('Você aprendeu ' + F[f].nome + '.', T.Texto2, 1e9);
    botao('Continuar', -6.9, 'principal', () => i + 1 < listaTreino.length ? treino(i + 1) : (aoFimDoTreino || titulo)());
    botao('Voltar ao início', -8.4, 'fantasma', titulo, 0, M.largura, 1.1);
  }

  function teste(i) {
    passo = i;
    const total = TREINO.length * DESENHOS_POR_FEITICO_NO_TESTE;
    if (i >= total) { fim('Resultado do teste', T.Lanterna); return; }
    trocar('teste');
    const f = TREINO[i % TREINO.length];
    novaArea('O relógio começa no primeiro toque.', () => F[f].tempo * multiplicadorTempo);
    voltar();
  }

  function iniciarPuzzle() {
    trocar('puzzle');
    ponte.NovoPuzzle(); puzzle = JSON.parse(ponte.EstadoDoPuzzle()); lanterna = 0; aguaVisivel = 3.6;
    novaArea('Toque numa lanterna para escolher o alvo.', f => F[f].tempo * 2 * multiplicadorTempo);
    voltar();
  }
  const lanternaX = i => -2.8 + 2.8 * i, LANTERNA_Y = 2.6;
  function escolherLanterna(p) {
    for (let i = 0; i < 3; i++) if (Math.abs(p.x - lanternaX(i)) < 1.35 && Math.abs(p.y - LANTERNA_Y) < 1.6) lanterna = i;
  }

  function lutar(criatura, coracoes) {
    trocar('combate');
    ponte.NovoCombate(criatura, coracoes); combate = JSON.parse(ponte.EstadoDoCombate());
    novaArea('Desenhe um símbolo. Mínimo 70%.', f => F[f].tempo * multiplicadorTempo);
  }

  function fim(t, cor, deNovo = null) {
    trocar('fim');
    resumoFinal = { titulo: t, cor };
    if (deNovo) botao('Tentar de novo', -3.3, 'principal', deNovo);
    botao('Voltar ao início', -4.9, deNovo ? 'secundario' : 'principal', titulo);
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

  // ---------- Travessia: Sala 1, combate no corredor, Sala 2 (spec 005) ----------

  function iniciarTravessia() {
    ponte.NovaTravessia(); emTravessia = true;
    seguirTravessia();
  }
  function seguirTravessia() {
    etapa = ponte.EtapaAtual();
    if (etapa === 'Sala') iniciarSala(ponte.NumeroDaSala());
    else if (etapa === 'Combate') iniciarCorredor();
    else fim('Você atravessou a primeira região!', T.Lanterna);
  }
  // Ao vencer um passo: a magia nova é conquistada, com um treino curto, e a travessia segue.
  function vencerPasso() {
    const f = emTravessia ? ponte.Ensina() : -1;
    if (emTravessia) ponte.Avancar();
    const seguir = emTravessia ? seguirTravessia : titulo;
    if (f >= 0) { conquista = f; trocar('conquista', 5.4); dizer('Magia conquistada', T.Rotulo, 1e9);
      botao('Treinar ' + F[f].nome, -6.9, 'principal', () => treinar([f], seguir)); }
    else seguir();
  }

  function iniciarSala(n) {
    trocar('sala', -8.9);
    ponte.NovaSala(n); sala = JSON.parse(ponte.EstadoDaSala());
    voltar();
    const conhecidas = JSON.parse(ponte.Conhecidas());
    const daSala = sala.alvos.map(a => a.feitico);
    novoLivre(() => [...new Set([...conhecidas, ...daSala])], (linha, n0) => {
      const [xy, tam] = xyDe([linha]);
      const r = JSON.parse(ponte.LancarNaSala(xy, tam));
      sala = JSON.parse(ponte.EstadoDaSala());
      if (r.porcentagem < dados.minimo) { som.tocar('falha'); vibrar([40, 40, 40]); return; }
      som.tocar(r.porcentagem >= dados.forte ? 'forte' : 'lancar'); vibrar(25);
      efeitos.push({ x: r.x, y: r.y, r: 1.4, t: 0.8, cor: T.Magia });
      switch (r.evento) {
        case 'LanternaAcesa': case 'PonteCresceu': case 'AlvoFeito': break;
        case 'OrdemErrada': som.tocar('falha'); vibrar([60, 40, 60]); tremor = 0.4; break;
        case 'PuzzleResolvido':
          som.tocar('vitoria'); vibrar([30, 50, 30, 50, 120]);
          esperar(1.6, vencerPasso);
          break;
        default: efeitos.push({ x: r.x, y: r.y, r: 0.8, t: 0.5, cor: T.Texto2 });
      }
    });
  }

  function iniciarCorredor() {
    trocar('corredor', 2.4);
    ponte.NovoCombateNoCorredor(); corredor = JSON.parse(ponte.EstadoDoCorredor());
    voltar();
    novoLivre(() => corredor.pedidas, linha => {
      const [xy, tam] = xyDe([linha]);
      const antes = corredor.inimigos;
      const r = JSON.parse(ponte.LancarNoCorredor(xy, tam));
      corredor = JSON.parse(ponte.EstadoDoCorredor());
      if (r.evento === 'Acertou' || r.evento === 'AcertouForte') {
        som.tocar(r.evento === 'AcertouForte' ? 'forte' : 'lancar'); vibrar(r.acertados > 1 ? [20, 30, 60] : 25);
        for (const i of antes) if (r.ids.includes(i.id)) {
          efeitos.push({ x: i.x, y: i.y + 0.6, r: 1.2, t: 0.6, cor: r.evento === 'AcertouForte' ? T.Lanterna : T.Magia });
          if (!corredor.inimigos.some(o => o.id === i.id)) sumindo.push({ ...i, t: 0.5 });
        }
        if (r.acertados > 1) dizer(r.acertados + ' de uma vez · +' + r.pontos, T.Lanterna, 1.2);
      } else if (r.evento === 'Falhou' || r.evento === 'SemAlvo') { som.tocar('falha'); vibrar([40, 40, 40]); }
    });
  }

  function passarCorredor(dt) {
    const ev = JSON.parse(ponte.PassarCorredor(dt, !!(livre && livre.riscando)));
    corredor = JSON.parse(ponte.EstadoDoCorredor());
    for (const e of ev) {
      if (e === 'LanternaApagada') { som.tocar('ferido'); vibrar(200); tremor = 0.5; }
      if (e === 'OndaComecou') dizer('Onda ' + (corredor.onda + 1) + ' de ' + corredor.ondas, T.Texto2, 1.6);
      if (e === 'Derrota') { esperar(1.4, () => fim('Os monstros passaram desta vez', T.Coral, iniciarCorredor)); }
      if (e === 'Vitoria') { som.tocar('vitoria'); vibrar([30, 50, 30, 50, 120]); dizer('Você venceu a Cuca!', T.Lanterna, 3); esperar(2, vencerPasso); }
    }
  }

  function diario() {
    trocar('diario', -8.6);
    voltar();
    const todas = dados.feiticos.map(f => f.id);
    novoLivre(() => todas, (linha, n) => {
      if (n && n.porcentagem >= dados.minimo) { som.tocar(n.porcentagem >= dados.forte ? 'forte' : 'lancar'); dizer(F[n.feitico].nome + ' · ' + n.porcentagem + '% · ' + nomeDaFaixa(n.porcentagem), faixa(n.porcentagem), 3); }
      else { som.tocar('falha'); dizer('Não reconheci: ' + (n ? n.porcentagem : 0) + '%', T.Coral, 2); }
    });
  }

  // ---------- Lançamentos (treino e teste) ----------

  function lancou(l) {
    const a = l.avaliacao;
    if (tela === 'treino') {
      const f = listaTreino[passo];
      anotar('treino', f, l);
      if (!l.valeu || a.feitico !== f) { falhou(l); return; }
      acertou(l);
      mostrarResultado(f, l);
    } else if (tela === 'teste') {
      const f = TREINO[passo % TREINO.length];
      anotar('teste', f, l);
      if (l.valeu && a.feitico === f) { acertou(l); dizer(a.porcentagem + '% · ' + nomeDaFaixa(a.porcentagem), faixa(a.porcentagem)); }
      else if (l.valeu) { som.tocar('falha'); dizer('Parecido com ' + F[a.feitico].nome, T.Coral); }
      else falhou(l);
      esperar(1.2, () => teste(passo + 1));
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
    passarLivre(dt);
    efeitos = efeitos.filter(e => (e.t -= dt) > 0);
    sumindo = sumindo.filter(e => (e.t -= dt) > 0);
    if (tela === 'corredor' && !(corredor.venceu || corredor.perdeu)) passarCorredor(dt);
    if (depois) { if ((espera -= dt) <= 0) { const a = depois; depois = null; a(); } }
  }

  function desenhar() {
    ctx.fillStyle = T.Fundo;
    ctx.fillRect(0, 0, canvas.width, canvas.height);
    const dx = tremor > 0 ? Math.sin(relogio * 70) * tremor * 0.25 : 0;
    ctx.save(); ctx.translate(dx * escala, 0);
    ({ titulo: desenharTitulo, treino: desenharTreino, resultado: desenharResultado, teste: desenharTeste, puzzle: desenharPuzzle,
      combate: desenharCombate, fim: desenharFim, sala: desenharSala, corredor: desenharCorredor, conquista: desenharConquista,
      diario: desenharDiario })[tela]();
    ctx.restore();
    if (area) desenharArea();
    for (const e of efeitos) anel(e.x, e.y, e.r * (1.6 - e.t), alfa(e.cor, Math.min(1, e.t * 2)), 0.08);
    desenharLivre();
    for (const b of botoes) desenharBotao(b);
    if (recado.s) texto(recado.s, 0, recado.y, 0.4, recado.cor, 'n800');
  }

  function desenharTitulo() {
    onda(-4.4, 0.3, 0, T.Onda1); onda(-5.7, 0.3, 1.3, T.Onda2); onda(-7.0, 0.25, 2.4, T.Onda3);
    bola(3.3, 8.0, 1.05, alfa(T.Lanterna, 0.18)); bola(3.3, 8.0, 0.48, T.Lanterna);
    rotulo('Porto Salgueiro', 0, 8.1);
    texto('Spell', 0, 6.6, 1.8, T.Magia, 'f800', 'center', true);
    texto('Desenhe a magia certa e atravesse\no labirinto sob o porto.', 0, 4.9, M.letraTexto, T.Texto2, 'n400');
    bola(0, 1.6, 4.4, alfa(T.Area, 0.6)); anel(0, 1.6, 2.2, T.AreaBorda, 0.05);
    simbolo(ID.Faisca, 0, 1.6, 2.6, T.Magia);
    texto('Capítulo 1: O Labirinto do Porto', 0, -8.9, M.letraRotulo, T.Rotulo, 'n600');
    texto('Versão web ' + versao, 0, -9.55, 0.26, alfa(T.Rotulo, 0.7), 'n400');
  }

  function cabecalho(r, f, uso) {
    rotulo(r, 0, 9);
    texto(F[f].nome, 0, 7.85, 1.0, T.Texto, 'f800');
    if (uso) texto(uso, 0, 6.85, M.letraTexto, T.Texto2, 'n400');
  }

  function desenharTreino() {
    const f = listaTreino[passo];
    cabecalho(listaTreino.length > 1 ? `Treino ${passo + 1} de ${listaTreino.length}` : 'Magia nova · nível ' + F[f].nivel, f, uso(f));
    cartao(0, 3.45, M.largura, 4.6, M.raioCartao, T.Painel);
    simbolo(f, 0, 3.45, 3.0, T.Magia);
  }

  function desenharResultado() {
    const { f, l } = resultado, p = l.avaliacao.porcentagem;
    rotulo(nomeDaFaixa(p), 0, 8.5);
    texto(p + '%', 0, 6.95, 2.3, faixa(p), 'f800', 'center', true);
    texto(F[f].nome, 0, 5.3, 0.72, T.Texto, 'f600');
    texto(uso(f), 0, 3.85, M.letraTexto, T.Texto2, 'n400');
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
    const f = TREINO[passo % TREINO.length];
    cabecalho(`Desenho ${passo + 1} de ${TREINO.length * DESENHOS_POR_FEITICO_NO_TESTE}`, f, null);
    cartao(0, 3.75, M.largura, 5.0, M.raioCartao, T.Painel);
    simbolo(f, 0, 3.75, 3.3, T.Magia);
  }

  function marca(i, x, y, t, cor) { for (let k = 0; k <= i; k++) bola(x + (k - i / 2) * t * 0.42, y, t * 0.32, cor); }

  function desenharPuzzle() {
    rotulo('Sala das Lanternas', 0, 9);
    cartao(0, 2.65, M.largura, 4.5, M.raioCartao, T.Painel);
    for (let i = 0; i < 3; i++) bola(lanternaX(i), LANTERNA_Y, 1.4, puzzle.acesa[i] ? T.Lanterna : T.PainelClaro);
  }

  function desenharCombate() {
    texto('Combate antigo', 0, 7.6, 0.6, T.Texto, 'f800');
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

  // ---------- Cena isométrica (spec 005, R7) ----------

  const ISO = dados.isometria, MEIO = ISO.lado / 2, QUARTO = ISO.lado / 4;
  const PEDRA = { topo: '#1A3A50', topo2: '#173447', junta: T.Borda, esq: '#10283A', dir: '#0D2131', muro: '#21465E', muroEsq: '#14324A', muroDir: '#0F2638' };
  function poligono(pts, cor, borda) {
    ctx.beginPath(); pts.forEach((p, i) => i ? ctx.lineTo(X(p.x), Y(p.y)) : ctx.moveTo(X(p.x), Y(p.y))); ctx.closePath();
    ctx.fillStyle = cor; ctx.fill();
    if (borda) { ctx.strokeStyle = borda; ctx.lineWidth = 0.025 * escala; ctx.stroke(); }
  }
  // Bloco (s = i + j, d = i - j) com altura h, centrado no meio da tela em y = yc.
  function bloco(s, d, yc, h, cores) {
    const x = d * MEIO, y = yc - s * QUARTO;
    const topo = { x, y: y + QUARTO + h }, dir = { x: x + MEIO, y: y + h }, baixo = { x, y: y - QUARTO + h }, esq = { x: x - MEIO, y: y + h };
    if (h > 0) {
      poligono([esq, baixo, { x: baixo.x, y: baixo.y - h }, { x: esq.x, y: esq.y - h }], cores.esq);
      poligono([baixo, dir, { x: dir.x, y: dir.y - h }, { x: baixo.x, y: baixo.y - h }], cores.dir);
    }
    poligono([topo, dir, baixo, esq], cores.topo, cores.junta);
  }
  // Chão e muros: piso onde |d| <= largura; muro alto fora dele. Desenhado de trás para a frente.
  function cena(largura, yc, vazio) {
    const bordas = [];
    for (let s = -24; s <= 24; s++)
      for (let d = -7; d <= 7; d++) {
        if ((s + d) % 2) continue;
        const y = yc - s * QUARTO;
        if (y < -11.5 || y > 11.5) continue;
        const muro = Math.abs(d) > largura, v = vazio ? vazio(s, d) : 0;
        if (v === 1) { bloco(s, d, yc, 0, { topo: '#050B10' }); continue; }
        if (muro) bloco(s, d, yc, 1.1, { topo: PEDRA.muro, esq: PEDRA.muroEsq, dir: PEDRA.muroDir, junta: alfa(T.Borda, 0.6) });
        else bloco(s, d, yc, 0, { topo: (s + d) % 4 ? PEDRA.topo : PEDRA.topo2, junta: alfa(T.Borda, 0.55) });
        // Borda do buraco: a parede de pedra que desce, vista pela câmera.
        if (v === 2) bordas.push({ x: d * MEIO, y });
      }
    for (const { x, y } of bordas) {
      poligono([{ x: x - MEIO, y }, { x, y: y - QUARTO }, { x, y: y - QUARTO - 0.9 }, { x: x - MEIO, y: y - 0.9 }], PEDRA.esq);
      poligono([{ x, y: y - QUARTO }, { x: x + MEIO, y }, { x: x + MEIO, y: y - 0.9 }, { x, y: y - QUARTO - 0.9 }], PEDRA.dir);
    }
  }
  function sombra(x, y, w) { ctx.fillStyle = 'rgba(0,0,0,0.35)'; ctx.beginPath(); ctx.ellipse(X(x), Y(y), w / 2 * escala, w / 5 * escala, 0, 0, 7); ctx.fill(); }
  function elipse(x, y, rx, ry, cor, borda = true) {
    ctx.beginPath(); ctx.ellipse(X(x), Y(y), rx * escala, ry * escala, 0, 0, 7); ctx.fillStyle = cor; ctx.fill();
    if (borda) { ctx.strokeStyle = T.Fundo; ctx.lineWidth = 0.05 * escala; ctx.stroke(); }
  }
  function postLanterna(x, y, acesa, t = 1) {
    sombra(x, y, 0.9 * t);
    cartao(x, y + 0.55 * t, 0.2 * t, 1.1 * t, 0.08, T.BordaForte);
    if (acesa) { bola(x, y + 1.3 * t, 2.2 * t, alfa(T.Lanterna, 0.16)); bola(x, y + 1.3 * t, 1.2 * t, alfa(T.Lanterna, 0.25)); }
    elipse(x, y + 1.3 * t, 0.36 * t, 0.42 * t, acesa ? T.Lanterna : T.PainelClaro);
  }
  // A jogadora: capa da cor da magia, de costas para a câmera, olhando o corredor.
  function jogadora(x, y) {
    sombra(x, y, 1.1);
    elipse(x, y + 0.55, 0.5, 0.6, '#1F5E66');
    elipse(x, y + 0.75, 0.38, 0.45, '#2C7F86', false);
    elipse(x, y + 1.35, 0.3, 0.3, '#2C7F86');
    bola(x + 0.32, y + 1.0, 0.18, T.Magia);
  }

  function desenharSala() {
    const s1 = sala.numero === 1, yc = 0.6;
    if (s1) cena(5, yc);
    else {
      // O vão: uma faixa de blocos vazios de lado a lado; com a Raiz, uma ponte de raízes cresce no meio.
      const a = sala.alvos[0], s0 = Math.round((yc - a.y) / QUARTO);
      cena(5, yc, (s, d) => (Math.abs(s - s0) <= 2 && !(a.feito && Math.abs(d) <= 1 && Math.abs(s - s0) <= 2)) ? 1 : (s === s0 - 3 && !(a.feito && Math.abs(d) <= 1) ? 2 : 0));
    }
    // Porta no fundo, no alto da tela.
    cartao(0, 7.4, 2.2, 2.6, 0.4, sala.resolvida ? alfa(T.Lanterna, 0.35) : T.Fundo, T.BordaForte);
    rotulo('Sala ' + sala.numero, 0, 9.3);
    if (s1) {
      // Mural com a ordem das lanternas e o traço da Faísca gravado na pedra (a pista).
      cartao(0, 4.6, 6.8, 2.2, M.raioCartao, alfa(T.Painel, 0.92), T.Borda);
      for (let i = 0; i < 3; i++) {
        marca(sala.ordem[i], -2.4 + 1.6 * i, 4.6, 0.8, sala.acesas > i ? T.Lanterna : T.Texto2);
        if (i < 2) texto('›', -1.6 + 1.6 * i, 4.62, 0.45, T.Rotulo, 'n800');
      }
      pontilhado(ID.Faisca, 2.55, 4.6, 1.6, alfa(T.Magia, 0.8));
      for (const a of sala.alvos) { postLanterna(a.x, a.y - 1.3, a.feito); marca(a.indice, a.x, a.y - 2.0, 0.55, T.Texto2); }
    } else {
      // O vão: um buraco escuro de lado a lado, com raízes na borda (a pista é o desenho da Raiz).
      const a = sala.alvos[0];
      if (!a.feito) {
        pontilhado(ID.Raiz, -2.9, a.y + 2.5, 1.3, alfa(T.Casco, 0.95));
        pontilhado(ID.Raiz, 2.9, a.y + 2.5, 1.3, alfa(T.Casco, 0.95));
      } else {
        for (let k = 0; k < 8; k++) linha([{ x: -1.25, y: a.y - 1.4 + k * 0.4 }, { x: 1.25, y: a.y - 1.4 + k * 0.4 }], T.CascoSulco, 0.07);
        for (const sx of [-1, 1]) linha([{ x: sx * 1.35, y: a.y - 1.6 }, { x: sx * 1.15, y: a.y }, { x: sx * 1.35, y: a.y + 1.6 }], T.Casco, 0.16);
      }
    }
    jogadora(0, -6.6);
  }

  function desenharConquista() {
    const f = conquista;
    texto(F[f].nome, 0, 7.2, 1.2, T.Magia, 'f800', 'center', true);
    rotulo('Nível ' + F[f].nivel, 0, 6.0);
    bola(0, 1.6, 5.2, T.Area); anel(0, 1.6, 2.6, T.AreaBorda, 0.05);
    simbolo(f, 0, 1.6, 3.4, T.Magia);
    texto(uso(f), 0, -2.6, M.letraTexto, T.Texto2, 'n400');
  }

  function desenharDiario() {
    rotulo('Diário de magias', 0, 9.3);
    const conhecidas = new Set(JSON.parse(ponte.Conhecidas()));
    dados.feiticos.forEach((f, k) => {
      const x = -3.3 + 2.2 * (k % 4), y = 7.6 - 2.15 * Math.floor(k / 4);
      const tem = conhecidas.has(f.id);
      cartao(x, y, 2.0, 1.95, 0.3, T.Painel, tem ? T.BordaForte : T.Borda);
      simbolo(f.id, x, y + 0.2, 1.05, tem ? T.Magia : alfa(T.Texto2, 0.45), tem, false);
      texto(f.nome, x, y - 0.68, 0.27, tem ? T.Texto : T.Rotulo, 'n600');
    });
    texto('Desenhe em qualquer lugar para praticar.', 0, -1.4, 0.34, T.Texto2, 'n600');
  }

  // ---------- Combate no corredor ----------

  const C = dados.corredor;
  function desenharCorredor() {
    const c = corredor;
    cena(3, 1.2 - (relogio * 0) % 1);
    // As três lanternas da jogadora, na base.
    for (let k = 0; k < C.lanternas; k++) postLanterna(-2.4 + 2.4 * k, -7.9, k < c.lanternas, 0.8);
    jogadora(0, -6.4);
    // Monstros de trás para a frente (mais alto na tela = mais longe).
    const lista = [...c.inimigos].sort((a, b) => b.y - a.y);
    for (const s of sumindo) { ctx.globalAlpha = Math.max(0, s.t * 2); monstro(s, 1 + (0.5 - s.t)); ctx.globalAlpha = 1; }
    for (const i of lista) monstro(i, 1);
    // Placas que se cobririam sobem um pouco (as da frente ficam no lugar), sem sair da tela.
    const postas = [];
    for (const i of [...lista].reverse()) {
      let [px, py, pl, pa] = i.placa;
      for (let volta = 0; volta < 4; volta++) {
        const o = postas.find(q => Math.abs(q[0] - px) < (q[2] + pl) / 2 && Math.abs(q[1] - py) < (q[3] + pa) / 2);
        if (!o) break;
        const ny = o[1] + (o[3] + pa) / 2 + 0.08;
        if (ny + pa / 2 > 8.3) break;
        py = ny;
      }
      postas.push([px, py, pl, pa]);
      i.placaVista = [px, py, pl, pa];
    }
    for (const i of lista) placa(i);
    // HUD embaixo, fora do caminho das placas.
    texto('Onda ' + Math.max(1, c.onda + 1) + ' de ' + c.ondas, -4.1, -9.35, 0.34, T.Texto2, 'n800', 'left');
    texto(String(c.pontos), 4.1, -9.35, 0.42, T.Lanterna, 'n800', 'right');
    if (c.tremendo) texto('A Pisadeira faz o traço tremer', 0, -4.6, 0.3, T.Coral, 'n600');
    const ap = c.inimigos.find(i => i.id === c.apresentando);
    if (ap) {
      const m = MONSTROS[ap.tipo];
      cartao(0, 9.25, 8.8, 1.3, 0.35, alfa(T.Fundo, 0.9), T.BordaForte);
      texto(m.nome, 0, 9.5, 0.42, T.Lanterna, 'f800');
      texto(m.lenda, 0, 9.0, 0.27, T.Texto2, 'n400');
    }
  }

  // Placa da fila de magias: a próxima em destaque e tamanho cheio, as seguintes menores, numa linha.
  function placa(i) {
    const [px, py, pl, pa] = i.placaVista || i.placa, v = C.vao;
    cartao(px, py, pl, pa, 0.3, alfa(T.Painel, 0.96), T.BordaForte);
    let x = px - pl / 2 + v;
    i.fila.forEach((f, k) => {
      const l = k === 0 ? C.lado : C.menor;
      if (k === 0) cartao(x + l / 2, py, l, l, 0.22, alfa(T.Magia, 0.14));
      simbolo(f, x + l / 2, py, l * 0.72, k === 0 ? T.Magia : T.Texto2, k === 0, false);
      x += l + v;
    });
  }

  // Figuras 2.5D próprias do Spell para os monstros do folclore: volume em 2 ou 3 tons, contorno e sombra.
  function monstro(i, k) {
    const x = i.x, y = i.y, t = i.idade, passo = Math.sin(t * 8) * 0.06, h = 1 + 0.03 * Math.sin(t * 3);
    ctx.save();
    if (k !== 1) { ctx.translate(X(x), Y(y)); ctx.scale(k, k); ctx.translate(-X(x), -Y(y)); }
    if (i.preso) bola(x, y + 0.6, 1.8, alfa(T.Casco, 0.35));
    switch (i.tipo) {
      case 'Saci':
        if (i.sumido) { for (let r = 0; r < 3; r++) anel(x, y + 0.5 + r * 0.25, 0.5 - r * 0.12 + 0.05 * Math.sin(t * 20 + r), alfa(T.Texto2, 0.7), 0.06); break; }
        sombra(x, y, 0.8);
        cartao(x, y + 0.3, 0.16, 0.6, 0.08, '#4A3328');
        elipse(x, y + 0.85, 0.32, 0.38 * h, '#5C3F31');
        elipse(x, y + 1.35 + passo, 0.24, 0.24, '#6B4A39');
        poligono([{ x: x - 0.24, y: y + 1.45 + passo }, { x: x + 0.24, y: y + 1.45 + passo }, { x: x + 0.05, y: y + 1.95 + passo }], T.Coral, T.Fundo);
        bola(x - 0.08, y + 1.36 + passo, 0.08, T.Texto); bola(x + 0.08, y + 1.36 + passo, 0.08, T.Texto);
        break;
      case 'Curupira':
        sombra(x, y, 0.9);
        elipse(x - 0.15, y + 0.12, 0.16, 0.08, '#2F5E52'); elipse(x + 0.15, y + 0.12, 0.16, 0.08, '#2F5E52');
        elipse(x - 0.15, y + 0.04, 0.06, 0.05, '#1D3D35', false); elipse(x + 0.15, y + 0.04, 0.06, 0.05, '#1D3D35', false); // calcanhar na frente
        elipse(x, y + 0.75, 0.34, 0.45 * h, T.Casco);
        elipse(x, y + 1.35, 0.27, 0.27, '#4E8B75');
        for (let q = 0; q < 5; q++) { const a = Math.PI * (0.15 + 0.175 * q); elipse(x + Math.cos(a) * 0.3, y + 1.45 + Math.sin(a) * 0.3, 0.12, 0.2, q % 2 ? T.Coral : T.Lanterna, false); }
        bola(x - 0.09, y + 1.36, 0.08, T.Lanterna); bola(x + 0.09, y + 1.36, 0.08, T.Lanterna);
        break;
      case 'MulaSemCabeca':
        sombra(x, y, 1.6);
        for (const dx of [-0.45, -0.2, 0.2, 0.45]) cartao(x + dx, y + 0.3 + (dx > 0 ? passo : -passo), 0.14, 0.55, 0.06, '#3A2A22');
        elipse(x, y + 0.8, 0.75, 0.38, '#5A3E2E');
        elipse(x - 0.1, y + 0.9, 0.5, 0.22, '#6E4C38', false);
        for (let q = 0; q < 3; q++) elipse(x + 0.6, y + 1.2 + q * 0.18 + Math.abs(Math.sin(t * 9 + q)) * 0.12, 0.2 - q * 0.05, 0.22 - q * 0.04, q ? T.Lanterna : T.Coral, false);
        break;
      case 'Pisadeira':
        sombra(x, y, 0.9);
        poligono([{ x: x - 0.45, y: y + 0.1 }, { x: x + 0.45, y: y + 0.1 }, { x: x + 0.22, y: y + 1.4 }, { x: x - 0.22, y: y + 1.4 }], '#59666B', T.Fundo);
        poligono([{ x: x - 0.25, y: y + 0.2 }, { x: x + 0.05, y: y + 0.2 }, { x: x - 0.02, y: y + 1.3 }], '#6F7D82');
        elipse(x, y + 1.6, 0.25, 0.27, '#8B8B80');
        for (const s of [-1, 1]) for (let q = 0; q < 3; q++) linha([{ x: x + s * 0.42, y: y + 0.8 }, { x: x + s * (0.62 + q * 0.04), y: y + 0.55 - q * 0.1 }], T.Texto2, 0.04);
        bola(x - 0.08, y + 1.6, 0.07, T.Coral); bola(x + 0.08, y + 1.6, 0.07, T.Coral);
        break;
      case 'Boitata': {
        const n = 5;
        for (let q = n - 1; q >= 0; q--) {
          const sx = x + Math.sin(t * 1.4 + q * 0.7) * 0.5, sy = y + 0.3 + q * 0.42;
          sombra(sx, sy - 0.25, 0.9);
          elipse(sx, sy, 0.42 - q * 0.04, 0.3 - q * 0.02, q % 2 ? '#C8562F' : T.Coral);
          elipse(sx, sy + 0.08, 0.24 - q * 0.03, 0.12, T.Lanterna, false);
        }
        bola(x - 0.13, y + 0.36, 0.12, T.Texto); bola(x + 0.13, y + 0.36, 0.12, T.Texto);
        bola(x - 0.13, y + 0.36, 0.06, T.Fundo); bola(x + 0.13, y + 0.36, 0.06, T.Fundo);
        break;
      }
      case 'Cuca':
        sombra(x, y, 2.2);
        poligono([{ x: x - 0.9, y: y + 0.1 }, { x: x + 0.9, y: y + 0.1 }, { x: x + 0.5, y: y + 1.9 }, { x: x - 0.5, y: y + 1.9 }], '#2E3A4A', T.Fundo);
        poligono([{ x: x - 0.6, y: y + 0.2 }, { x: x - 0.1, y: y + 0.2 }, { x: x - 0.3, y: y + 1.7 }], '#3A4A5C');
        elipse(x, y + 2.25, 0.55, 0.45, '#4F7A4E');
        elipse(x, y + 1.95, 0.45, 0.2, '#3F6A40');
        for (let q = 0; q < 6; q++) linha([{ x: x - 0.5 + q * 0.2, y: y + 2.6 }, { x: x - 0.6 + q * 0.24, y: y + 3.0 + 0.1 * Math.sin(t * 3 + q) }], T.Lanterna, 0.07);
        bola(x - 0.18, y + 2.35, 0.16, T.Lanterna); bola(x + 0.18, y + 2.35, 0.16, T.Lanterna);
        bola(x - 0.18, y + 2.35, 0.06, T.Fundo); bola(x + 0.18, y + 2.35, 0.06, T.Fundo);
        for (let q = 0; q < 4; q++) poligono([{ x: x - 0.3 + q * 0.2, y: y + 1.88 }, { x: x - 0.22 + q * 0.2, y: y + 1.75 }, { x: x - 0.14 + q * 0.2, y: y + 1.88 }], T.Texto);
        break;
      default:
        sombra(x, y, 1); elipse(x, y + 0.8, 0.45, 0.6, T.Painel); elipse(x, y + 1.5, 0.3, 0.3, T.PainelClaro);
    }
    ctx.restore();
  }

  let antes = performance.now();
  function quadro(agora) {
    const dt = Math.min((agora - antes) / 1000, 0.1) * aceleracao;
    antes = agora;
    passar(dt);
    desenhar();
    requestAnimationFrame(quadro);
  }

  titulo();
  pronto = true;
  requestAnimationFrame(quadro);

  // Para testes automáticos e depuração no console.
  const irPara = { titulo, treino: () => treinar(TREINO, iniciarTravessia), teste: () => teste(1), puzzle: iniciarPuzzle,
    sala1: () => { emTravessia = false; iniciarSala(1); }, sala2: () => { emTravessia = false; iniciarSala(2); },
    corredor: () => { emTravessia = false; iniciarCorredor(); }, diario,
    conquista: () => { conquista = ID.Faisca; trocar('conquista', 5.4); dizer('Magia conquistada', T.Rotulo, 1e9); },
    combate: () => lutar(CASCUDO, dados.coracoesMax - 1), fim: () => fim('Você atravessou a primeira região!', T.Lanterna) };
  return { dados, versao, layout, tema: T, irPara: nome => irPara[nome](), historico: () => historico.slice(),
    paraTela: p => ({ x: X(p.x) / dpr, y: Y(p.y) / dpr }),
    estado: () => ({ tela, recado: recado.s, sala, corredor, etapa, conquista,
      livre: livre ? { pontos: livre.linha.length, riscando: livre.riscando, nota: livre.nota } : null }),
    tocar, continuar: p => (livre && livre.riscando ? continuarLivre : continuar)(p), soltar: soltarDedo, paraMundo,
    acelerar: k => { aceleracao = Math.max(1, Math.min(8, k)); }, travessia: iniciarTravessia,
    // Lança direto (sem desenhar) para o roteiro que testa o equilíbrio na página.
    lancarMagia: (id, p) => { const r = JSON.parse(ponte.LancarMagiaNoCorredor(id, p)); corredor = JSON.parse(ponte.EstadoDoCorredor()); return r; } };
}

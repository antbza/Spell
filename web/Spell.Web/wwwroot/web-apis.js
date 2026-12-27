// APIs do navegador usadas pela versão web. Cada uma falha em silêncio quando o aparelho não tem suporte.

/** Sons curtos gerados na hora com Web Audio: sem arquivos para baixar e sem atraso. */
export class Som {
  constructor() { this.ctx = null; }
  destravar() {
    if (!this.ctx) { const C = window.AudioContext || window.webkitAudioContext; if (C) this.ctx = new C(); }
    if (this.ctx && this.ctx.state === 'suspended') this.ctx.resume();
  }
  tocar(nome) {
    const c = this.ctx; if (!c) return;
    const notas = { lancar: [[660, 0.08], [990, 0.12]], forte: [[660, 0.06], [990, 0.06], [1320, 0.16]],
      falha: [[220, 0.18]], ferido: [[140, 0.25]], vitoria: [[523, 0.1], [659, 0.1], [784, 0.1], [1047, 0.3]] }[nome] || [];
    let t = c.currentTime;
    for (const [f, d] of notas) {
      const o = c.createOscillator(), g = c.createGain();
      o.type = nome === 'falha' || nome === 'ferido' ? 'sawtooth' : 'triangle';
      o.frequency.value = f;
      g.gain.setValueAtTime(0.18, t); g.gain.exponentialRampToValueAtTime(0.001, t + d);
      o.connect(g).connect(c.destination); o.start(t); o.stop(t + d); t += d * 0.9;
    }
  }
}

/** Vibration API (Android). */
export function vibrar(padrao) { try { navigator.vibrate && navigator.vibrate(padrao); } catch { } }

/** Screen Wake Lock: a tela não apaga no meio de um combate. */
let trava = null;
export async function manterTelaAcesa() {
  if (trava || !('wakeLock' in navigator)) return;
  try { trava = await navigator.wakeLock.request('screen'); trava.addEventListener('release', () => trava = null); } catch { }
}
document.addEventListener('visibilitychange', () => { if (document.visibilityState === 'visible' && trava === null) manterTelaAcesa(); });

/** Fullscreen e Screen Orientation: tela cheia em retrato, no primeiro toque. */
let pediuTelaCheia = false;
export async function telaCheia() {
  if (pediuTelaCheia || matchMedia('(display-mode: standalone)').matches) return;
  pediuTelaCheia = true;
  try {
    if (document.documentElement.requestFullscreen) await document.documentElement.requestFullscreen({ navigationUI: 'hide' });
    if (screen.orientation && screen.orientation.lock) await screen.orientation.lock('portrait');
  } catch { }
}

/** IndexedDB: guarda o acerto e o tempo de cada desenho no aparelho, como o desenhos.csv do APK. */
export class Registro {
  constructor() {
    this.banco = new Promise(ok => {
      try {
        const r = indexedDB.open('spell', 1);
        r.onupgradeneeded = () => r.result.createObjectStore('desenhos', { autoIncrement: true });
        r.onsuccess = () => ok(r.result);
        r.onerror = () => ok(null);
      } catch { ok(null); }
    });
  }
  async anotar(linha) {
    const b = await this.banco; if (!b) return;
    b.transaction('desenhos', 'readwrite').objectStore('desenhos').add(linha);
  }
  async todos() {
    const b = await this.banco; if (!b) return [];
    return new Promise(ok => { const r = b.transaction('desenhos').objectStore('desenhos').getAll(); r.onsuccess = () => ok(r.result); r.onerror = () => ok([]); });
  }
  async baixarCsv() {
    const linhas = await this.todos();
    const cab = 'data;versao;etapa;pedido;identificado;acerto;segundos;tempo_acabou';
    const csv = [cab, ...linhas.map(l => [l.data, l.versao, l.etapa, l.pedido, l.identificado, l.acerto, l.segundos, l.tempoAcabou ? 1 : 0].join(';'))].join('\n');
    const a = document.createElement('a');
    a.href = URL.createObjectURL(new Blob([csv], { type: 'text/csv' }));
    a.download = 'desenhos-spell.csv';
    a.click();
  }
}

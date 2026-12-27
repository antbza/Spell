// Carrega o núcleo C# (WebAssembly) e começa o jogo.
import { dotnet } from './_framework/dotnet.js';
import { iniciar } from './jogo.js';

const aviso = document.getElementById('aviso');
try {
  const { getAssemblyExports, getConfig } = await dotnet.withApplicationArguments().create();
  const ponte = (await getAssemblyExports(getConfig().mainAssemblyName)).Ponte;
  // Espera as fontes do visual (sem travar se alguma faltar).
  await Promise.allSettled(['800 20px Fraunces', '600 20px Fraunces', '400 20px "Nunito Sans"', '600 20px "Nunito Sans"', '800 20px "Nunito Sans"'].map(f => document.fonts.load(f)));
  aviso.remove();
  window.spell = iniciar(ponte, document.getElementById('tela'));
} catch (e) {
  aviso.textContent = 'Não consegui abrir o jogo neste navegador. ' + (e && e.message ? e.message : e);
  console.error(e);
}

// PWA: funciona sem internet depois da primeira visita.
if ('serviceWorker' in navigator && location.protocol === 'https:') navigator.serviceWorker.register('sw.js');

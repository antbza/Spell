# Plano 003: Versão web (motor Unity WebGL)

## Tecnologia
- Unity 6000.3.31f1, alvo WebGL, IL2CPP para WebAssembly. Imagem do CI: `unityci/editor:ubuntu-6000.3.31f1-webgl-4`.
- Build pelo método `Spell.Ferramentas.Preparar.GerarWebNoCI` (o mesmo `Configurar()` do APK, mais os ajustes web):
  compressão Gzip com `decompressionFallback`, `nameFilesAsHashes`, `dataCaching`, modelo `PROJECT:Spell`, versão do CI.
- Modelo de página `unity/Assets/WebGLTemplates/Spell/`: `index.html`, `manifest.webmanifest`, `sw.js`, ícones.
  O `index.html` cria o jogo com `createUnityInstance`, limita a densidade a 2x e mostra a barra de carregamento.
- Plugin `unity/Assets/Plugins/WebGL/SpellWeb.jslib` + `unity/Assets/Scripts/Web/PonteWeb.cs`:
  - Navegador: `Vibrar`, `ManterTelaAcesa`, `TelaCheia` (chamados no primeiro toque e pelos jogos).
  - Testes: `PonteWeb.Publicar(chave, json)` guarda dados em `window.spell`; comandos de `window.spell` chegam ao C#
    por `SendMessage("SpellPonte", "Comando", json)` e viram o evento `PonteWeb.AoComando`.
  - No editor e no Android, tudo vira chamada vazia.
- CI (`publicar.yml`): com a licença do Unity (`UNITY_EMAIL` e `UNITY_PASSWORD`, ou `UNITY_LICENSE`), o job `web-unity` gera o WebGL com o game-ci/cli por `scripts/gerar-unity.sh` (versão e SHA-256 fixos), roda a fumaça e o e2e
  em Chrome com celular emulado e envia a pasta para o Pages. Cache próprio da `Library` para WebGL.
  Sem o segredo, o job `web` (web leve) é quem envia ao Pages. Só um dos dois publica em cada execução.
- Testes: `web/testes/` continua com Playwright; `comum.mjs` passa a esperar o Unity carregar e usa a ponte.
- Remoção: `web/Spell.Web/` (a web leve) sai do repositório depois que o WebGL estiver no ar.

## Riscos
- Tempo de build: o WebGL leva de 10 a 20 min no CI. O cache da `Library` reduz.
- Navegador sem WebGL 2: o jogo mostra um aviso em vez de travar.
- O e2e depende do Jogo.cs publicar o estado na ponte; até lá, roda só a fumaça.

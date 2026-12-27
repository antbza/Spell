# Plano 004: Visual do Spell

## Tokens
- Unity: `unity/Assets/Scripts/Jogo/Tema.cs`, uma classe estática com as cores de R1 e os tamanhos dos componentes
  em unidades do mundo (a tela tem 20 unidades de altura; 1 unidade ≈ 42 px num celular de 844 px).
- Web: variáveis CSS em `web/Spell.Web/wwwroot/index.html` com os mesmos nomes (`--Fundo`, `--Magia`…);
  `jogo.js` lê as variáveis para desenhar no Canvas.

## Fontes
- Fraunces e Nunito Sans baixadas do repositório oficial do Google Fonts (`github.com/google/fonts`, pasta `ofl/`),
  com o arquivo `OFL.txt`. As fontes variáveis viram instâncias estáticas com `fonttools varLib.instancer`
  (Fraunces 800 e 600; Nunito Sans 400, 600 e 800), porque o `TextMesh` do Unity não escolhe peso.
- Unity: `unity/Assets/Resources/Fontes/` (carregadas com `Resources.Load`, sem depender da cena).
- Web: `web/Spell.Web/wwwroot/fontes/` com `@font-face`.

## Unity
- `Arte.cs`: cartões e botões com cantos arredondados (sprite 9-slice gerado por código, um por raio), contorno,
  corações, ondas (malha), linha com brilho, texto com fonte e peso, rótulo com espaçamento (espaço fino entre letras
  quando a fonte tem o caractere).
- `Jogo.cs`: Título, Treino, Resultado, Teste, Puzzle e Fim refeitos; Combate só troca cores, fontes e componentes,
  nas mesmas posições.
- `AreaDesenho.cs`: mesma geometria (para não mexer no combate nem no teste de fumaça), novo visual.
- `Lancamento` guarda as linhas desenhadas para o Resultado mostrar o desenho sobre o modelo.

## Web
- `jogo.js`: os mesmos desenhos e posições do Unity, com `roundRect`, sombra para o brilho do título e `letterSpacing`
  nos rótulos. Fontes carregadas com `document.fonts.load`; enquanto carregam, o Canvas usa a fonte do sistema.
- `fumaca.mjs`: lê as posições dos botões e da guia em `window.spell.layout`, em vez de números fixos.

## Fora do escopo
- Novo layout e nova jogabilidade do combate (próxima spec).

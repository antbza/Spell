# Spec 004: Visual do Spell

Status: em implementação · Criada em 2026-12-27
Referência visual: https://claude.ai/artifact/2FLALd8zABbfbNJEmJ5Dpq

## Resumo
Uma identidade visual única para o APK (Unity) e a versão web, legível no celular em pé (9:16): noite no porto,
água em camadas de azul, magia em ciano e a lanterna em âmbar como cor de ação.

## Histórias de usuário

### H1. Ler tudo no celular (P1)
Como jogador, quero textos nítidos e com contraste, botões grandes e a mesma aparência no APK e no navegador.
- Dado qualquer tela em 9:16, então nenhum texto fica borrado, cortado ou sobreposto.
- Dado o mesmo momento do jogo, então o APK e a web mostram as mesmas cores, fontes e textos.

### H2. Entender a nota do desenho sem depender da cor (P1)
Como jogador, quero ver a porcentagem ao vivo, grande, e saber se o feitiço é forte, válido ou falhou.
- A cor segue a faixa (âmbar 90% ou mais, ciano de 70% a 89%, coral abaixo de 70%), sempre com o número e um texto.

### H3. Sentir a magia (P2)
Como jogador, quero que o traço e os símbolos brilhem e que o título tenha cara de mundo próprio.

### H4. Ver o resultado do que aprendi (P2)
Como jogador, depois de acertar um símbolo no treino, quero uma tela de resultado com a porcentagem, o meu desenho
sobre o modelo e o tempo, e um botão para continuar.

## Requisitos
- R1. Paleta (tokens com o mesmo nome no Unity e na web):
  Fundo #0B1620; Painel #11273A; PainelClaro #163248; Borda #2B5266; BordaForte #3C6A7E; Area #0F2130; AreaBorda #1E4258;
  Magia #6FE3D6 (símbolos e traço do jogador, com um traço largo a 25% de opacidade por baixo);
  Lanterna #F2B35B (botão principal, acerto forte, corações, ponto inicial do símbolo);
  Coral #E5735C (dano, erro, faltou, abaixo de 70%); Folego #9DB8FF; Texto #EAF2F0; Texto2 #B9CFCC; Rotulo #8FB3B0;
  TextoEscuro #1A1206 (texto sobre âmbar); ondas Onda1 #11273A, Onda2 #163248, Onda3 #1B3D56.
- R2. Tipografia: títulos e números grandes em Fraunces (800 e 600); textos e botões em Nunito Sans (400, 600 e 800).
  As duas são Google Fonts com licença OFL; os arquivos e a licença vão junto com o jogo. Rótulos curtos em caixa alta,
  com espaçamento entre letras onde a plataforma permitir.
- R3. Componentes: botão principal âmbar (56 px num celular de 844 px de altura, cantos de 16 px); botão secundário com
  contorno BordaForte; botões de ícone de 44 × 44 px; cartões Painel com cantos de 18 px; barras finas e arredondadas
  (vida do inimigo coral, tempo âmbar, fôlego azul).
- R4. Título: "Porto Salgueiro" em rótulo, "Spell" grande em ciano com brilho, a frase "Desenhe o feitiço certo antes que
  a maré suba.", um símbolo brilhando num círculo, lua âmbar, ondas em três camadas no rodapé, botões
  "Começar a travessia" (treino, puzzle e combate) e "Treinar símbolos" (teste dos desenhos), além de
  "Pular o treino" e a escolha do tempo.
- R5. Área de desenho (todas as telas que desenham): cartão Area com borda, nome do feitiço reconhecido em rótulo e a
  porcentagem ao vivo grande em Fraunces, na cor da faixa; guia pontilhada; dica curta; barra de tempo; botões
  Limpar (contorno) e Lançar (âmbar).
- R6. Resultado (depois de cada acerto no treino): faixa em rótulo, porcentagem gigante, nome do feitiço, frase do
  efeito, o desenho do jogador sobre o modelo, três cartões (Acerto, Tempo e Mínimo) e Continuar.
  O núcleo só dá a porcentagem total, então não inventamos notas separadas de forma e precisão.
- R7. Treino, Teste, Puzzle e Fim usam os mesmos componentes.
- R8. Combate: nesta spec só recebe as cores, as fontes e os componentes (corações, barras e botões).
  O layout e a jogabilidade do combate ficam para uma spec própria.
- R9. Acessibilidade: texto com contraste de pelo menos 4,5:1; as faixas de acerto nunca dependem só da cor.
- R10. Sem gradientes chamativos e sem emoji. Universo original (constituição, princípio II).

## Critérios de sucesso
- C1. Unity e web mostram as mesmas cores, fontes e telas (comparação das capturas em 9:16).
- C2. Nenhum texto borrado no editor em escala 1x nem na web em tela de alta densidade.
- C3. Os testes do núcleo e o teste de fumaça da web continuam passando; `scripts/conferir-specs.sh` passa.
- C4. Regras, símbolos e avaliador não mudam (nenhum arquivo de `unity/Assets/Scripts/Core` alterado).

## Câmera e arte 2.5D (acrescentado com a spec 005)

- Visão isométrica com o celular em pé (9:16). Bloco de chão em losango 2:1; profundidade = i + j, quem está mais à
  frente é desenhado por cima.
- Chão das salas e corredores em pedra: topo `PainelClaro`, faces laterais `Painel` e `Fundo`, junta `Borda`.
  Água em `AguaFunda` com reflexos `Onda1`. Luz das lanternas em `Lanterna` com halo suave.
- Personagens 2.5D com volume: 2 a 3 tons por figura, contorno `Fundo` fino e sombra elíptica no chão (preto a 35%).
  Animação básica por código (respirar parado, balanço ao andar, piscar em branco no acerto, encolher e sumir na derrota).
- Placas de magia: cartão `Painel` com borda `BordaForte`, símbolo em `Magia` (contraste 9,8:1), lado mínimo 56 px a
  732 px de altura; a próxima magia da fila fica em destaque e as seguintes em `Texto2`.
- O traço do jogador fica por cima de tudo, em `Magia`, com brilho.

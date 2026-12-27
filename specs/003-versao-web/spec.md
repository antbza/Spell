# Spec 003: Versão web leve

Status: implementado · Criada em 2026-12-27

## Resumo
Uma versão do jogo que abre no navegador do celular, leve e com cara de app, para testar a cada mudança
enquanto o jogo completo evolui no Unity.

## Histórias de usuário

### H1. Testar sem instalar (P1)
Como quem testa, quero abrir um link e jogar a mesma sala do protótipo, com as mesmas regras e notas do APK.

### H2. Parecer um app (P2)
Como quem testa, quero instalar na tela inicial, jogar em tela cheia e em retrato, sem a tela apagar, e jogar sem internet depois da primeira vez.

### H3. Sentir o feitiço (P2)
Como jogador, quero vibração e som ao acertar, errar e levar dano.

### H4. Levar os dados do teste (P3)
Como quem testa, quero baixar um CSV com o acerto e o tempo de cada desenho.

## Requisitos
- R1. As regras e a nota vêm do núcleo C# compilado para WebAssembly (constituição, princípio III).
- R2. Mesmas telas e textos do protótipo 001; arte vetorial simples no Canvas 2D.
- R3. APIs do navegador: Pointer Events com eventos agrupados, Canvas 2D de baixa latência, PWA (manifesto e Service Worker), Fullscreen, Screen Orientation, Vibration, Screen Wake Lock, Web Audio e IndexedDB. Cada uma é opcional: sem suporte, o jogo segue.
- R4. Botão no título para baixar o APK mais novo.
- R5. Mostrar a versão no título.

## Critérios de sucesso
- C1. Abre em menos de 5 s num celular Android médio em 4G na primeira visita, e menos de 1 s nas seguintes.
- C2. A mesma sequência de pontos dá a mesma porcentagem na web e no APK (garantido por usar o mesmo código).
- C3. O teste de fumaça (abrir, entrar no treino, desenhar a Faísca e acertar) passa no CI.

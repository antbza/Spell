# Spec 003: Versão web (motor Unity WebGL)

Status: em implementação · Criada em 2026-12-27 · Revisada em 2026-12-28 (troca de motor)

## Resumo
A versão web passa a ser o próprio jogo do Unity, gerado para a web (WebGL/WebAssembly). Assim a web fica
igual ao APK em telas, arte, regras e jogabilidade, e deixa de existir uma segunda implementação em JavaScript.
A pessoa pediu a troca em 2026-12-28 ("troque o motor da versão web").

## Histórias de usuário

### H1. Jogar no navegador o mesmo jogo do APK (P1)
Como quem testa, quero abrir um link no celular e jogar exatamente a mesma versão que o APK, com o mesmo número.
- Dado um envio para a main, quando o CI termina, então o link da web mostra o jogo do Unity com a versão nova.

### H2. Parecer um app (P2)
Como quem testa, quero instalar na tela inicial, jogar em tela cheia e em retrato, sem a tela apagar, e reabrir sem baixar tudo de novo.

### H3. Sentir o feitiço (P2)
Como jogadora, quero vibração ao acertar, errar e levar dano também na web.

### H4. Testes automáticos continuam valendo (P1)
Como quem desenvolve, quero que os testes de ponta a ponta e a validação visual rodem sobre o build WebGL antes de publicar.

## Requisitos
- R1. Motor: Unity 6000.3, plataforma Web (WebGL 2 + WebAssembly), o mesmo projeto `unity/` do APK. Nenhuma regra, tela ou arte é reimplementada em JavaScript (constituição, princípio III).
- R2. Página própria (modelo `unity/Assets/WebGLTemplates/Spell`): tela cheia, retrato, barra de carregamento com as cores do Spell, sem o aviso de "celular não suportado" do modelo padrão.
- R3. Compressão Gzip com descompressão no navegador (o GitHub Pages não envia o cabeçalho de compressão), arquivos com nome por hash e cache do navegador ligado.
- R4. PWA: manifesto e Service Worker; depois da primeira visita, o jogo reabre com os arquivos guardados.
- R5. APIs do navegador por um plugin `.jslib`: Vibration, Screen Wake Lock, Fullscreen e Screen Orientation. Cada uma é opcional.
- R6. Ponte de testes: a página expõe `window.spell` (estado do jogo, comandos e conversão de coordenadas), alimentada pelo C#, para os testes e2e.
- R7. Resolução: a imagem usa a densidade da tela até 2x, para ficar nítida sem pesar em celulares médios.
- R8. Botão ou link para baixar o APK continua na página.
- R9. O build WebGL precisa da licença do Unity no CI (segredos `UNITY_EMAIL` e `UNITY_PASSWORD`, ou `UNITY_LICENSE`). Enquanto ela não existir, o CI publica a web leve antiga como reserva, com aviso; quando o segredo aparecer, passa a publicar o WebGL sozinho.

## Critérios de sucesso
- C1. Primeira abertura em menos de 15 s num Android médio em 4G; reabertura em menos de 4 s.
- C2. Download comprimido abaixo de 15 MB.
- C3. A mesma tela e o mesmo número de versão na web e no APK do mesmo envio.
- C4. Teste de fumaça (o jogo carrega, a ponte responde, sem erros no console) e e2e passam no CI antes do deploy.
- C5. Média de 50 quadros por segundo ou mais no navegador de um Android médio.

## Fora do escopo
Evoluir a web leve antiga. Ela fica só como reserva e é removida quando o WebGL estiver no ar.

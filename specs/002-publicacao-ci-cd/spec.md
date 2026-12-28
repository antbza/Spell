# Spec 002: Publicação automática (CI/CD)

Status: implementado, aguardando o primeiro envio · Criada em 2026-12-27
Plano para leitura: https://claude.ai/artifact/5y1qNWb4AuEo7XXsMVKcGP

## Resumo
Cada código enviado ao GitHub gera e publica todas as versões do jogo, sem passos manuais.

## Histórias de usuário

### H1. Jogar a versão nova no celular (P1)
Como quem testa, quero abrir um link fixo no navegador do celular e jogar a versão mais nova minutos depois do envio.

### H2. Instalar o APK mais novo (P1)
Como quem testa, quero um link fixo que sempre baixa o APK mais novo, que instala por cima do anterior.

### H3. Nada quebrado no ar (P1)
Como quem desenvolve, quero que um erro nos testes impeça a publicação e mantenha a versão anterior.

### H4. Saber qual versão estou jogando (P2)
Como quem testa, quero ver o mesmo número de versão na web e no APK.

## Requisitos
- R1. Gatilho: envio para `main`, pull request (sem publicar) e execução manual.
- R2. Ordem: conferir specs → testes do núcleo → web e APK em paralelo → publicar.
- R3. Web no GitHub Pages; APK em Releases, com link `releases/latest/download/Spell.apk`.
- R4. Versão `0.1.<número da execução>`, igual nas duas; `versionCode` do Android = número da execução.
- R5. APK assinado com chave fixa guardada em segredos; sem a chave, sai com chave de depuração e um aviso.
- R6. Sem a licença do Unity, o APK é pulado e a web publicada é a web leve de reserva, com aviso; com a licença, a web publicada é o WebGL do Unity (revisado em 2026-12-28, spec 003).
- R7. Segredos: `UNITY_EMAIL` e `UNITY_PASSWORD` (bastam para a Personal), `UNITY_LICENSE` opcional, `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS`.

## Critérios de sucesso
- C1. Do envio à web no ar: menos de 25 minutos (menos de 15 com cache), com a web em Unity WebGL.
- C2. Do envio ao APK publicado: menos de 30 minutos (menos de 15 com cache).
- C3. Um teste quebrado impede qualquer publicação.
- C4. Custo zero (repositório público, Unity Personal).

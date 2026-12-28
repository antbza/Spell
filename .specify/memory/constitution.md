# Constituição do Spell

Versão 1.0.1 · ratificada em 2026-12-27 · revisada em 2026-12-28

O Spell é um jogo original para celular em que cada feitiço é lançado desenhando um símbolo completo na tela,
avaliado por porcentagem de acerto e com tempo limite. Este documento vale acima de qualquer spec, plano ou tarefa.

## Princípios

### I. Spec antes do código (SDD)
Toda mudança de comportamento nasce em `specs/NNN-nome/`: primeiro `spec.md` (o quê e por quê, sem tecnologia),
depois `plan.md` (como), depois `tasks.md` (passos verificáveis). Só então o código. Correção pequena de bug
pode ir direto ao código, mas a spec afetada é atualizada no mesmo envio. O CI recusa specs incompletas.

### II. Universo original
Nome, mundo (Porto Salgueiro), personagens, criaturas, feitiços, visual e enredo são próprios. Nada de
elementos de obras existentes, mesmo renomeados.

### III. Um núcleo, todas as versões
Regras, símbolos e avaliação do desenho ficam só em `unity/Assets/Scripts/Core`, em C# sem dependência do Unity.
O APK e a versão web são o mesmo projeto Unity (Android e WebGL) e usam esses mesmos arquivos. É proibido reimplementar regra em outra
linguagem ou duplicar números de balanceamento.

### IV. Testado antes de publicar
Toda regra do núcleo tem teste em `core/Spell.Core.Tests`. A versão web tem teste de fumaça em navegador.
Se um teste falha, nada é publicado e a versão anterior continua no ar.

### V. Todo envio publica tudo
Cada envio para `main` gera e publica, pelo GitHub Actions, a versão web (GitHub Pages) e o APK (Releases),
com o mesmo número de versão. Nada é publicado à mão.

### VI. Justo para o dedo
O jogo mede a si mesmo: cada desenho registra acerto e tempo no aparelho. Valores de acerto mínimo, tempo e
tolerância só mudam com dados de teste, e ficam marcados "a calibrar" até lá.

### VII. Simples para quem testa
Quem testa não precisa saber programar: instruções em português do Brasil, um link para jogar no navegador e
um link fixo para o APK mais novo.

## Fluxo de trabalho
1. Abrir ou atualizar a spec (`/speckit-specify` ou à mão, seguindo o formato das specs existentes).
2. Escrever o plano e as tarefas.
3. Implementar marcando as tarefas em `tasks.md`.
4. Enviar para `main` (ou abrir PR); o CI confere specs, testa e publica.

## Governança
Mudanças nesta constituição pedem um envio próprio, com o motivo na mensagem, e sobem a versão
(maior para princípio removido ou trocado, menor para princípio novo, correção para texto).

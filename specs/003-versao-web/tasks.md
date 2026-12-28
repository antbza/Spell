# Tarefas 003: Versão web (motor Unity WebGL)

Primeira versão (web leve em JavaScript, 2026-12-27), concluída e substituída:
- [x] Ponte C# → JavaScript, telas no Canvas, APIs do navegador, fumaça e estabilidade

Troca de motor para o Unity WebGL (2026-12-28):
- [x] T1 Revisar a spec e o plano
- [x] T2 Método de build `GerarWebNoCI` no `Preparar.cs`
- [x] T3 Modelo de página `Spell` com PWA e carregamento
- [x] T4 Plugin `SpellWeb.jslib` e `PonteWeb.cs` (navegador e ponte de testes)
- [x] T5 CI: job web-unity, fumaça e deploy (game-ci/cli com versão e SHA-256 fixos em `scripts/gerar-unity.sh`)
- [x] T6 Ligar o `Jogo.cs` à ponte (estado, comandos, coordenadas) e portar `e2e.mjs`, `estabilidade.mjs` e a validação visual
- [x] T7a Workflow "Referências visuais" com o motor `unity` (gera do build WebGL)
- [ ] T7b Rodar esse workflow e guardar as imagens em `web/testes/referencias-unity/linux`
- [ ] T8 Remover `web/Spell.Web` depois que o WebGL estiver no ar
- [ ] T9 Medir C1, C2 e C5 num celular real

Estado em 2026-12-28: a web 0.1.11 publicada no Pages já é o Unity WebGL, e o APK 0.1.11 saiu do mesmo envio.
A licença Personal ativa no CI só com `UNITY_EMAIL` e `UNITY_PASSWORD`. Fumaça, estabilidade e e2e rodam contra o WebGL.

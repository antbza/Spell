# Tarefas 003: Versão web (motor Unity WebGL)

Primeira versão (web leve em JavaScript, 2026-12-27), concluída e substituída:
- [x] Ponte C# → JavaScript, telas no Canvas, APIs do navegador, fumaça e estabilidade

Troca de motor para o Unity WebGL (2026-12-28):
- [x] T1 Revisar a spec e o plano
- [x] T2 Método de build `GerarWebNoCI` no `Preparar.cs`
- [x] T3 Modelo de página `Spell` com PWA e carregamento
- [x] T4 Plugin `SpellWeb.jslib` e `PonteWeb.cs` (navegador e ponte de testes)
- [x] T5 CI: job web com o unity-builder, fumaça e deploy
- [ ] T6 Ligar o `Jogo.cs` à ponte (estado, comandos, coordenadas) e portar `e2e.mjs`, `estabilidade.mjs` e a validação visual
- [ ] T7 Gerar as novas referências visuais no Ubuntu
- [ ] T8 Remover `web/Spell.Web` depois que o WebGL estiver no ar
- [ ] T9 Medir C1, C2 e C5 num celular real

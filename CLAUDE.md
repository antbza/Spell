# Spell: instruções para agentes

- Idioma: português do Brasil em código, comentários, specs e mensagens.
- Siga a constituição em `.specify/memory/constitution.md`. SDD: toda mudança de comportamento começa em `specs/NNN-nome/` (spec → plano → tarefas → código). Atualize `tasks.md` ao concluir.
- Universo original: nada de elementos de obras existentes.
- Regras, símbolos e números de balanceamento só em `unity/Assets/Scripts/Core` (C# sem `UnityEngine`). A web usa esses arquivos via `core/Spell.Core`. Nunca duplique uma regra em JavaScript.
- Antes de enviar: `bash scripts/conferir-specs.sh` e `dotnet test core/Spell.Core.Tests`. Se mexer na web, rode também o teste de fumaça (`web/testes`).
- O projeto Unity está em `unity/` (Unity 6000.3.31f1). O CI gera o APK com `Spell.Ferramentas.Preparar.GerarNoCI`.
- Quem testa não programa: explique em passos simples e mande a primeira mensagem de erro, não o log inteiro.

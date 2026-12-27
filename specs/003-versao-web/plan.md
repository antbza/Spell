# Plano 003: Versão web leve

## Tecnologia
- .NET 10, `Microsoft.NET.Sdk.WebAssembly`, sem Blazor; corte de código (trimming) ligado. Cerca de 1,5 MB comprimido.
- `web/Spell.Web/Program.cs`: classe `Ponte` com `[JSExport]` (dados dos símbolos, avaliar, puzzle e combate). Troca dados em JSON simples.
- `web/Spell.Web/wwwroot/jogo.js`: telas e desenho, no mesmo sistema de coordenadas do Unity (20 unidades de altura, y para cima).
- `web/Spell.Web/wwwroot/web-apis.js`: som, vibração, tela acesa, tela cheia e registro.
- `sw.js`: rede primeiro, cópia guardada sem rede; o CI troca `__VERSAO__` para renovar o cache.
- Teste: `web/testes/fumaca.mjs` com `playwright-core` e o Chrome do runner.

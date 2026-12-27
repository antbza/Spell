# Plano 005: Aventura no labirinto e combate no corredor

## Arquitetura

As regras ficam no núcleo em C# (`unity/Assets/Scripts/Core`), sem Unity, compiladas também para .NET 10
(testes) e WebAssembly (web). Unity e web só desenham e leem o toque.

| Peça | Arquivo | O que faz |
| --- | --- | --- |
| Magias | `Simbolos.cs` | 16 modelos de traço único, `Nivel`, `Progressao`, `Complexidade`, `TempoMaximo` |
| Bestiário | `Bestiario.cs` | 27 espécies do folclore: classe, região, magias fixas ou sorteadas, ritmo |
| Combate | `Corredor.cs` | `CombateNoCorredor`, `Inimigo` (fila de magias e placa), `Ondas.Regiao1` |
| Aventura | `Salas.cs` | `Sala` 1 e 2 com alvo por posição, `Aventura.Passos`, `Travessia` |
| Isometria | `Isometria.cs` | conversão grade ↔ tela e profundidade de desenho |
| Avaliação | `Avaliador.cs` | nota de 0 a 100 entre as magias permitidas (mínimo 70, forte 90) |

## Fluxo da travessia (primeiro jogável)

Título → treino das 4 magias de nível 1 → Sala 1 (lanternas na ordem do mural, ensina Faísca) →
combate no corredor, 8 ondas com Saci, Curupira, Mula sem cabeça, Pisadeira, Boitatá e Cuca (ensina Raio) →
Sala 2 (Raiz sobre o vão vira ponte, ensina Raiz) → fim. Cada conquista abre um treino curto da magia nova.

## Unity

- `Jogo.cs` (parcial) mantém título, treino, resultado, teste e fim; `JogoLabirinto.cs` traz a cena isométrica,
  as salas, o corredor, a conquista, o diário e `TracoLivre` (desenho na tela inteira).
- O chão é uma malha só (`Malha` em `Arte.cs`); cada monstro é um `SortingGroup` ordenado pela altura na tela.

## Web

- `Program.cs` exporta o núcleo para o JavaScript; `jogo.js` desenha as mesmas telas no Canvas.
- `window.spell` expõe estado e ações para os testes.

## Testes

- Núcleo: `dotnet test core/Spell.Core.Tests` (regras e game design G1–G11 com robô).
- Web: `fumaca.mjs`, `estabilidade.mjs`, `e2e.mjs` (toque real via CDP) e `visual.spec.mjs`
  (`toHaveScreenshot`, referências geradas no Ubuntu pelo workflow manual `referencias-visuais.yml`).
- Unity: capturas pelo menu Spell ou pelo arquivo de pedido (precisa do editor com licença).

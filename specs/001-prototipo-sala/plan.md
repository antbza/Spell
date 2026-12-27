# Plano 001: Protótipo de uma sala

## Tecnologia
- Unity 6000.3 LTS, Android (IL2CPP, ARM64), retrato. Tudo criado por código (cena vazia), sem assets importados.
- Entrada pelo Input clássico (toque como mouse).

## Estrutura
| Arquivo | Papel |
| --- | --- |
| `unity/Assets/Scripts/Core/Simbolos.cs` | Modelos dos símbolos e tempos (núcleo) |
| `unity/Assets/Scripts/Core/Avaliador.cs` | Nota do desenho (núcleo) |
| `unity/Assets/Scripts/Core/Regras.cs` | Puzzle e combate (núcleo) |
| `unity/Assets/Scripts/Jogo/*.cs` | Telas, área de desenho, arte, sons e registro (só Unity) |
| `unity/Assets/Editor/Preparar.cs` | Cria a cena, ajusta o projeto e gera o APK (menu e CI) |

## Decisões
- O núcleo não usa `UnityEngine`, para ser testado em .NET e reaproveitado na web (ver spec 003).
- Avaliação por nuvens de pontos reamostradas, com ajuste iterativo de escala e posição (8 passos).

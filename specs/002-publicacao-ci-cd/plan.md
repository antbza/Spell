# Plano 002: Publicação automática

- Um fluxo: `.github/workflows/publicar.yml`.
- Specs: `scripts/conferir-specs.sh` confere constituição, arquivos e seções.
- Núcleo: `dotnet test core/Spell.Core.Tests` (.NET 10).
- Web: `dotnet publish web/Spell.Web` → pasta `site` → teste de fumaça (`web/testes/fumaca.mjs`, Chrome sem tela) → `actions/upload-pages-artifact` → `actions/deploy-pages`.
- APK: `game-ci/unity-builder@v4` (imagem `unityci/editor` 6000.3.31f1 Android) com `buildMethod: Spell.Ferramentas.Preparar.GerarNoCI`, cache de `unity/Library`, liberação de disco antes; publicação com `softprops/action-gh-release@v2`.
- Licença Unity Personal: arquivo `.ulf` gerado pelo Unity Hub, guardado em `UNITY_LICENSE`.
- GitHub Pages configurado com origem "GitHub Actions".

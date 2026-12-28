# Plano 002: Publicação automática

- Um fluxo: `.github/workflows/publicar.yml`.
- Specs: `scripts/conferir-specs.sh` confere constituição, arquivos e seções.
- Núcleo: `dotnet test core/Spell.Core.Tests` (.NET 10).
- Web: `dotnet publish web/Spell.Web` → pasta `site` → teste de fumaça (`web/testes/fumaca.mjs`, Chrome sem tela) → `actions/upload-pages-artifact` → `actions/deploy-pages`.
- APK: `game-ci/unity-builder@v4` (imagem `unityci/editor` 6000.3.31f1 Android) com `buildMethod: Spell.Ferramentas.Preparar.GerarNoCI`, cache de `unity/Library`, liberação de disco antes (comandos `rm` no próprio job); o APK passa por artefato para o job `publicar-apk`, o único com `contents: write`, que publica com `gh release create`.
- Segurança: o job com segredos do Unity e da chave tem só `contents: read`, não usa actions de terceiros além do `game-ci/unity-builder`, fixado por SHA completo (v4.8.2).
- Licença Unity Personal: ativada no CI pela conta (`UNITY_EMAIL` e `UNITY_PASSWORD`, método personal do game-ci/cli, via `unity-builder` v6 fixado por SHA e `cliVersion` fixa). A conta não pode ter verificação em duas etapas. `UNITY_LICENSE` (.ulf) é opcional.
- GitHub Pages configurado com origem "GitHub Actions".

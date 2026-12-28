# Plano 002: Publicação automática

- Um fluxo: `.github/workflows/publicar.yml`.
- Specs: `scripts/conferir-specs.sh` confere constituição, arquivos e seções.
- Núcleo: `dotnet test core/Spell.Core.Tests` (.NET 10).
- Web: `dotnet publish web/Spell.Web` → pasta `site` → teste de fumaça (`web/testes/fumaca.mjs`, Chrome sem tela) → `actions/upload-pages-artifact` → `actions/deploy-pages`.
- APK: game-ci/cli v0.1.86 rodado por `scripts/gerar-unity.sh Android` (imagem `unityci/editor` 6000.3.31f1 Android, escolhida pelo cli) com `buildMethod: Spell.Ferramentas.Preparar.GerarNoCI`, cache de `unity/Library`, liberação de disco antes (comandos `rm` no próprio job); o APK passa por artefato para o job `publicar-apk`, o único com `contents: write`, que publica com `gh release create`.
- Segurança: o job com segredos do Unity e da chave tem só `contents: read`, não usa actions de terceiros. O game-ci/cli é baixado do release com versão e SHA-256 fixos no repositório; se o arquivo mudar, o build para antes de usar os segredos. (A action `unity-builder` v6 conferia só contra o checksums.txt do próprio release, e só avisava quando não conseguia conferir.)
- Chave do Android fora da linha de comando (CWE-214): `scripts/gerar-unity.sh` nunca passa `--androidKeystore*` ao cli, porque o game-ci/cli v0.1.86 monta o `docker run` com `--env NOME="valor"` em argumento de processo. Com `umask 077`, grava a chave (`base64 -d` lendo da entrada padrão) e as senhas e o apelido (builtin `printf`) em `unity/.assinatura-android/` (ignorada pelo git), pasta montada no contêiner; `Preparar.GerarNoCI` lê esses arquivos e um `trap` apaga a pasta no fim, mesmo se o build falhar. O cli tem opção nativa para a chave (`setup-android.ts`), mas só a recebe por argumento.
- Limite conhecido, que não depende de nós: o mesmo cli repassa `UNITY_EMAIL` e `UNITY_PASSWORD` ao docker como `--env NOME="valor"`. Ficam visíveis só a processos do mesmo runner, que é efêmero e exclusivo deste job, e o GitHub mascara os valores no log. Resolver de vez exige mudar o cli (por exemplo, `--env NOME` sem valor ou `--env-file`).
- Licença Unity Personal: ativada no CI pela conta (`UNITY_EMAIL` e `UNITY_PASSWORD`, método personal do game-ci/cli, via `scripts/gerar-unity.sh`). A conta não pode ter verificação em duas etapas. `UNITY_LICENSE` (.ulf) é opcional.
- GitHub Pages configurado com origem "GitHub Actions".

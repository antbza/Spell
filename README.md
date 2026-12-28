# Spell

Jogo original para celular: cada feitiço é um símbolo completo desenhado na tela, avaliado por porcentagem de
acerto e com tempo limite.

- **Jogar no navegador do celular:** https://antbza.github.io/Spell/
- **APK mais novo (Android):** https://github.com/antbza/Spell/releases/latest/download/Spell.apk

Cada envio para a branch `main` testa o jogo e publica as duas versões, com o mesmo número de versão
(veja a aba **Actions**). As duas saem do mesmo projeto Unity: o APK para Android e a web em Unity WebGL.

## Como o projeto está organizado

| Pasta | O que tem |
| --- | --- |
| `.specify/memory/constitution.md` | Regras do projeto (SDD: spec antes do código) |
| `specs/` | Specs de cada parte do jogo: `spec.md`, `plan.md`, `tasks.md` |
| `unity/` | Projeto Unity 6000.3 LTS (o jogo completo, APK) |
| `unity/Assets/Scripts/Core/` | Núcleo: símbolos, nota do desenho e regras |
| `unity/Assets/WebGLTemplates/Spell/` | Página da versão web (Unity WebGL), com PWA |
| `unity/Assets/Scripts/Web/` e `unity/Assets/Plugins/WebGL/` | Ponte com o navegador (`window.spell`, vibração) |
| `core/` | Projeto .NET do núcleo e seus testes |
| `web/testes/` | Testes da web (fumaça, e2e e validação visual) |
| `web/Spell.Web/` | Web leve antiga, só como reserva: o CI publica ela se a licença do Unity sumir dos segredos |
| `scripts/gerar-unity.sh` | Gera o APK ou o WebGL no CI pelo game-ci/cli, com versão e SHA-256 fixos |
| `.github/workflows/publicar.yml` | CI/CD: specs, testes, web no Pages, APK no Releases |

## Abrir no Unity

1. No Unity Hub, instale a versão **6000.3 LTS** com **Android Build Support**.
2. Clone o repositório (por exemplo em `C:\Jogos\Spell`).
3. No Hub, em **Projects > Add > Add project from disk**, escolha a pasta **`unity`** dentro do repositório.
4. Aperte **Play** e desenhe com o mouse. O menu **Spell** gera o APK ou instala no celular conectado.

## Licença do Unity (para o APK e a web do Unity saírem pela nuvem)

A licença Personal (grátis) ativa no CI só com a conta Unity. Não precisa de arquivo `.ulf`:
a Unity não gera mais esse arquivo para contas Personal.

1. Na conta Unity (id.unity.com), deixe a **verificação em duas etapas desligada**: o CI não tem como digitar o código.
2. No GitHub: **Settings > Secrets and variables > Actions > New repository secret**, crie:
   - `UNITY_EMAIL`: o e-mail da sua conta Unity
   - `UNITY_PASSWORD`: a senha dessa conta
3. Em **Actions**, rode **Publicar** de novo (botão **Run workflow**).

Opcional: quem tiver um `.ulf` (licença Pro, Enterprise ou antiga) pode pôr o conteúdo em `UNITY_LICENSE`; o CI tenta ele primeiro.

Sem esses segredos, o APK é pulado e a web publicada é a web leve de reserva. Com eles, a web passa a ser o próprio jogo do Unity (WebGL), igual ao APK.

## Chave de assinatura do Android

Os segredos `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME` e `ANDROID_KEYALIAS_PASS`
guardam a chave fixa do jogo. Com ela, cada APK novo instala por cima do anterior. Guarde uma cópia da chave
fora do GitHub: sem ela, não dá para atualizar o jogo publicado.

## Rodar a web no computador

No Unity, menu **Spell > Gerar versão web**. O site sai em `unity/Builds/Web`:

```bash
npx http-server unity/Builds/Web   # ou qualquer servidor de arquivos
```

## Referências da validação visual

Rode o workflow **Referências visuais** em **Actions** (motor `unity` para a web publicada), confira as imagens do
artefato e guarde-as em `web/testes/referencias-unity/linux`. Sem essa pasta, a validação visual do WebGL só dá aviso.

## Testes

```bash
bash scripts/conferir-specs.sh        # estrutura do SDD
dotnet test core/Spell.Core.Tests     # regras e nota do desenho
cd web/testes && npm install && node fumaca-unity.mjs ../../unity/Builds/Web
```

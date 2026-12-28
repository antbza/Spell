#!/usr/bin/env bash
# Gera o jogo no Unity pelo game-ci/cli (licença Personal só com UNITY_EMAIL e UNITY_PASSWORD).
# Uso: scripts/gerar-unity.sh WebGL|Android
#
# Por que não a action game-ci/unity-builder: ela baixa o cli e confere o arquivo contra o checksums.txt do
# mesmo release (e só avisa quando não consegue conferir). Aqui a versão e o SHA-256 ficam fixos no
# repositório: se o arquivo do release mudar, o build para antes de rodar qualquer coisa com os segredos.
set -euo pipefail

VERSAO_CLI=v0.1.86
SHA256_CLI=2f8deb5eca9c6fc372e6453a1939c73cdd62e2b7d14aacf16c3e4f8dcdd717dc  # game-ci-linux-x64.tar.gz

plataforma="${1:?Informe WebGL ou Android}"
pasta="${RUNNER_TEMP:-/tmp}/game-ci-$VERSAO_CLI"

if [ ! -x "$pasta/game-ci" ]; then
  mkdir -p "$pasta"
  curl -fsSL --retry 4 --retry-delay 3 -o "$pasta/cli.tar.gz" \
    "https://github.com/game-ci/cli/releases/download/$VERSAO_CLI/game-ci-linux-x64.tar.gz"
  echo "$SHA256_CLI  $pasta/cli.tar.gz" | sha256sum -c - || { echo "::error::O game-ci/cli $VERSAO_CLI baixado não confere com o SHA-256 fixado."; exit 1; }
  tar xzf "$pasta/cli.tar.gz" -C "$pasta"
  rm "$pasta/cli.tar.gz"
fi

args=(build unity "--targetPlatform=$plataforma" --buildName=Spell --manualExit
      --versioningStrategy=Custom "--version=${VERSAO:?}")
case "$plataforma" in
  WebGL) args+=(--buildMethod=Spell.Ferramentas.Preparar.GerarWebNoCI) ;;
  Android)
    args+=(--buildMethod=Spell.Ferramentas.Preparar.GerarNoCI "--androidVersionCode=${GITHUB_RUN_NUMBER:-1}"
           --androidExportType=androidPackage)
    # Chave de assinatura (spec 002): nunca vai ao cli. O cli monta o `docker run` com `--env NOME="valor"`
    # na linha de comando, e qualquer opção --androidKeystore* viraria argumento de processo. Em vez disso
    # a chave e as senhas vão em arquivos 0600 dentro do projeto (a pasta é montada no contêiner), escritos
    # só com o builtin printf e com base64 lendo da entrada padrão; o Preparar.GerarNoCI lê esses arquivos.
    if [ -n "${ANDROID_KEYSTORE_BASE64:-}" ]; then
      projeto="$(cd "$(dirname "$0")/.." && pwd)/unity"
      assinatura="$projeto/.assinatura-android"
      # Com a chave, o Unity escreve as senhas no projeto Gradle em Library/Bee/Android, e a Library vai
      # para o actions/cache (que PRs podem restaurar): o trap apaga essa pasta também. Ela é do root,
      # criada no contêiner, por isso o sudo quando houver.
      trap 'rm -rf "$assinatura"; { sudo -n rm -rf "$projeto/Library/Bee/Android" 2>/dev/null || rm -rf "$projeto/Library/Bee/Android"; }' EXIT
      (
        umask 077
        rm -rf "$assinatura" && mkdir "$assinatura"
        printf '%s' "$ANDROID_KEYSTORE_BASE64" | base64 -d > "$assinatura/spell.keystore"
        printf '%s' "${ANDROID_KEYSTORE_PASS:?}" > "$assinatura/senha-da-chave"
        printf '%s' "${ANDROID_KEYALIAS_NAME:?}" > "$assinatura/apelido"
        printf '%s' "${ANDROID_KEYALIAS_PASS:?}" > "$assinatura/senha-do-apelido"
      )
    fi
    # O cli e o docker não precisam dos segredos: saem do ambiente que eles herdam.
    unset ANDROID_KEYSTORE_BASE64 ANDROID_KEYSTORE_PASS ANDROID_KEYALIAS_NAME ANDROID_KEYALIAS_PASS
    ;;
  *) echo "Plataforma desconhecida: $plataforma"; exit 1 ;;
esac

# UNITY_EMAIL, UNITY_PASSWORD e UNITY_LICENSE vão pelo ambiente deste script, nunca pela linha de comando dele.
# Limite conhecido do game-ci/cli v0.1.86: ao chamar o docker ele repassa essas variáveis como
# `--env NOME="valor"` em argumento de processo, visível a quem roda no mesmo runner (efêmero e só nosso).
# Sem segredos ANDROID_* ali, porque a chave não passa pelo cli (veja acima).
# Sem exec: o trap precisa rodar ao fim para apagar a chave.
"$pasta/game-ci" "${args[@]}"

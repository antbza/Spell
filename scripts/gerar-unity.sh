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
           --androidExportType=androidPackage --androidKeystoreName=spell.keystore)
    [ -n "${ANDROID_KEYSTORE_BASE64:-}" ] && args+=("--androidKeystoreBase64=$ANDROID_KEYSTORE_BASE64"
      "--androidKeystorePassword=$ANDROID_KEYSTORE_PASS" "--androidKeyAlias=$ANDROID_KEYALIAS_NAME"
      "--androidKeyAliasPassword=$ANDROID_KEYALIAS_PASS")
    ;;
  *) echo "Plataforma desconhecida: $plataforma"; exit 1 ;;
esac

# UNITY_EMAIL, UNITY_PASSWORD e UNITY_LICENSE vão pelo ambiente, nunca pela linha de comando.
"$pasta/game-ci" "${args[@]}"

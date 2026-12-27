#!/usr/bin/env bash
# Confere a estrutura do SDD (Spec-Driven Development, formato do GitHub Spec Kit):
# - existe a constituição do projeto;
# - cada pasta em specs/ tem spec.md, plan.md e tasks.md;
# - cada spec tem as seções obrigatórias.
set -euo pipefail
erro=0
falha() { echo "::error file=$1::$2"; erro=1; }

[ -s .specify/memory/constitution.md ] || falha .specify/memory/constitution.md "Falta a constituição do projeto."

shopt -s nullglob
pastas=(specs/[0-9][0-9][0-9]-*/)
[ ${#pastas[@]} -gt 0 ] || falha specs "Nenhuma spec encontrada em specs/NNN-nome/."

for d in "${pastas[@]}"; do
  for f in spec.md plan.md tasks.md; do
    [ -s "$d$f" ] || falha "$d$f" "Falta $f em $d."
  done
  if [ -s "${d}spec.md" ]; then
    for secao in "Histórias de usuário" "Requisitos" "Critérios de sucesso"; do
      grep -q "^## .*$secao" "${d}spec.md" || falha "${d}spec.md" "Falta a seção '## $secao'."
    done
  fi
  if [ -s "${d}tasks.md" ]; then
    grep -qE '^- \[[ xX]\] ' "${d}tasks.md" || falha "${d}tasks.md" "tasks.md sem tarefas no formato '- [ ] ...'."
  fi
  echo "ok  $d"
done
exit $erro

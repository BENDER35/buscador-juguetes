#!/usr/bin/env bash
# Comprueba que GitHub y GitLab apuntan al mismo commit en la rama indicada.
# Uso: BRANCH=main bash verify_mirror.sh
set -euo pipefail

BRANCH="${BRANCH:-main}"
GH_REMOTE="${GH_REMOTE:-https://github.com/BENDER35/buscador-juguetes.git}"
GL_REMOTE="${GL_REMOTE:-https://gitlab.com/BENDER_5000/buscador-juguetes.git}"

sha() {
  git ls-remote "$1" "refs/heads/$BRANCH" | awk 'NR==1 {print $1}'
}

gh_sha="$(sha "$GH_REMOTE")"
gl_sha="$(sha "$GL_REMOTE")"

printf 'GitHub : %s\n' "${gh_sha:-(sin rama)}"
printf 'GitLab : %s\n' "${gl_sha:-(sin rama)}"

if [[ -z "$gh_sha" || -z "$gl_sha" ]]; then
  echo "ERROR: falta la rama '$BRANCH' en algún proveedor." >&2
  exit 1
fi

if [[ "$gh_sha" == "$gl_sha" ]]; then
  echo "OK: el espejo está sincronizado en '$BRANCH'."
  exit 0
fi

echo "ERROR: los SHA no coinciden; revisa los logs de GitHub Actions y GitLab CI." >&2
exit 1

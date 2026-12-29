#!/usr/bin/env bash
set -euo pipefail

: "${VERCEL_TOKEN:?}" "${VERCEL_ORG_ID:?}" "${BACKEND_ID:?}" "${FRONTEND_ID:?}"
: "${FRONTEND_BYPASS:?}" "${BACKEND_BYPASS:?}"
options=(--yes --token "$VERCEL_TOKEN" --meta githubDeployment=1 --meta "githubCommitRef=$GITHUB_REF_NAME" --meta "githubCommitSha=$GITHUB_SHA")
case "$GITHUB_REF_NAME" in
  main) options+=(--prod --skip-domain) ;;
  dev|homo) options+=(--target=preview) ;;
  *) exit 1 ;;
esac
for alias in "$BACKEND_ALIAS" "$FRONTEND_ALIAS"; do
  [[ "$alias" =~ ^[a-z0-9-]+\.vercel\.app$ ]] || exit 1
done

check() {
  local url=$1 bypass=$2 expected=$3 status
  [[ "$url" =~ ^https://[a-z0-9-]+\.vercel\.app/ ]] || exit 1
  status=$(curl -sS --max-time 30 --retry 3 -o /dev/null -w '%{http_code}' \
    -H "x-vercel-protection-bypass: $bypass" "$url")
  [[ "$status" = "$expected" ]] || { echo "HTTP $status en $url"; exit 1; }
}

export VERCEL_PROJECT_ID="$BACKEND_ID"
backend=$(vercel deploy "${options[@]}")
check "$backend/health/live" "$BACKEND_BYPASS" 200
check "$backend/health/ready" "$BACKEND_BYPASS" 200
export VERCEL_PROJECT_ID="$FRONTEND_ID"
frontend=$(vercel deploy "${options[@]}" --env "CMMC_BACKEND=$backend")
check "$frontend/ingresar" "$FRONTEND_BYPASS" 200
check "$frontend/usuarios" "$FRONTEND_BYPASS" 200
check "$frontend/api/auth/me" "$FRONTEND_BYPASS" 401

publish() {
  export VERCEL_PROJECT_ID=$1
  if [[ "$GITHUB_REF_NAME" == main ]]; then
    vercel promote "$2" --token "$VERCEL_TOKEN" --yes
  else
    vercel alias set "$2" "$3" --token "$VERCEL_TOKEN"
  fi
}
publish "$BACKEND_ID" "$backend" "$BACKEND_ALIAS"
publish "$FRONTEND_ID" "$frontend" "$FRONTEND_ALIAS"
check "https://$BACKEND_ALIAS/health/ready" "$BACKEND_BYPASS" 200
check "https://$FRONTEND_ALIAS/ingresar" "$FRONTEND_BYPASS" 200
check "https://$FRONTEND_ALIAS/api/auth/me" "$FRONTEND_BYPASS" 401

#!/usr/bin/env bash
# Day ban dung (dist) sang repo cong khai chi chua site, thanh MOT commit duy nhat (khong tich lich su 100MB moi lan).
# Dung: deploy.sh <dist> <remote_url> [branch]   (can quyen push; trong CI dung deploy key)
# Thu muc mod/ (kho mod) do kho-mod/day_len.sh day rieng: o day lay lai ban dang co tren site de khong xoa mat.
set -euo pipefail
DIST=$(realpath "$1"); REMOTE="$2"; BR="${3:-main}"
HERE=$(cd "$(dirname "$0")" && pwd)
for lan in 1 2 3; do
  T=$(mktemp -d); cp -a "$DIST/." "$T/"; cp "$HERE/../../site/PUBLIC_README.md" "$T/README.md"
  # Ten mien rieng cho GitHub Pages: phai nam trong moi lan day, neu khong force-push se xoa CNAME va mat domain
  if [ -n "${SITE_DOMAIN:-}" ]; then echo "$SITE_DOMAIN" > "$T/CNAME"; fi
  cd "$T"; git init -q -b moi; git remote add origin "$REMOTE"
  CU=$(git ls-remote origin "refs/heads/$BR" | cut -f1)
  if [ -n "$CU" ]; then
    git fetch -q --depth 1 origin "$CU"
    if git cat-file -e "$CU:mod" 2>/dev/null; then git checkout -q "$CU" -- mod; fi
  fi
  git add -A
  git -c user.name="AowVN site bot" -c user.email="site-bot@users.noreply.github.com" commit -q -m "Dung site $(date -u +%F' '%H:%M) UTC"
  if git push -q --force-with-lease="$BR:$CU" origin "moi:$BR"; then exit 0; fi
  echo "Lan $lan: site vua doi (kho mod day xen giua), lam lai."; cd /; rm -rf "$T"
done
exit 1

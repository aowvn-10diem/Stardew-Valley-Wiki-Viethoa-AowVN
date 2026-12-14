#!/usr/bin/env bash
# Day ban dung (dist) sang repo cong khai chi chua site, thanh MOT commit duy nhat (khong tich lich su 100MB moi lan).
# Dung: deploy.sh <dist> <remote_url> [branch]   (can quyen push; trong CI dung deploy key)
set -euo pipefail
DIST=$(realpath "$1"); REMOTE="$2"; BR="${3:-main}"
HERE=$(cd "$(dirname "$0")" && pwd)
T=$(mktemp -d); cp -a "$DIST/." "$T/"; cp "$HERE/../../site/PUBLIC_README.md" "$T/README.md"
# Ten mien rieng cho GitHub Pages: phai nam trong moi lan day, neu khong force-push se xoa CNAME va mat domain
if [ -n "${SITE_DOMAIN:-}" ]; then echo "$SITE_DOMAIN" > "$T/CNAME"; fi
cd "$T"; git init -q -b "$BR"; git add -A
git -c user.name="AowVN site bot" -c user.email="site-bot@users.noreply.github.com" commit -q -m "Dung site $(date -u +%F' '%H:%M) UTC"
git remote add origin "$REMOTE"; git push -q --force origin "$BR"

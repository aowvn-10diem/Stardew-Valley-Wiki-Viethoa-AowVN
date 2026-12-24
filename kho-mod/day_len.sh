#!/usr/bin/env bash
# Thay thư mục mod/ trong repo site công khai bằng bản kho vừa dựng, giữ nguyên phần wiki.
# Dùng: day_len.sh <thu_muc_kho> <remote_url> [nhanh]
# Site luôn chỉ có MỘT commit. Nếu wiki vừa đẩy bản mới xen giữa thì --force-with-lease từ chối và làm lại từ đầu.
set -euo pipefail
KHO=$(realpath "$1"); REMOTE="$2"; BR="${3:-main}"
test -s "$KHO/api/v1/muc-luc.json"
for lan in 1 2 3; do
  T=$(mktemp -d)
  git clone -q --depth 1 --branch "$BR" "$REMOTE" "$T/site"
  cd "$T/site"
  test -s index.html   # đúng là site wiki, không phải nhánh lạ
  CU=$(git rev-parse HEAD)
  rm -rf mod; cp -a "$KHO" mod; git add -A
  if git diff --cached --quiet; then echo "Kho không đổi, không đẩy."; exit 0; fi
  git checkout -q --orphan moi
  git -c user.name="AowVN site bot" -c user.email="site-bot@users.noreply.github.com" commit -q -m "Cap nhat kho mod $(date -u +%F' '%H:%M) UTC"
  if git push -q --force-with-lease="$BR:$CU" origin "moi:$BR"; then echo "Đã đẩy kho mod."; exit 0; fi
  echo "Lần $lan: site vừa đổi, làm lại."; cd /; rm -rf "$T"
done
echo "Đẩy không được sau 3 lần." >&2; exit 1

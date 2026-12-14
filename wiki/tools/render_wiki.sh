#!/usr/bin/env bash
# Dung MediaWiki 1.43.12 (sqlite) rieng, nhap ban xuat XML, render moi trang bai.
# Dung: render_wiki.sh <ban_xuat.xml> <thu_muc_lam_viec> <thu_muc_html_ra>
# Can: php 8.1+ (intl mbstring xml sqlite3 curl), git, curl, tar, python3.
set -euo pipefail
XML=$(realpath "$1"); WORK=$(realpath -m "$2"); OUT=$(realpath -m "$3")
HERE=$(cd "$(dirname "$0")" && pwd)
MWV=1.43.12
mkdir -p "$WORK" "$OUT"
cd "$WORK"
if [ ! -d "mediawiki-$MWV" ]; then
  curl -fsSL -O "https://releases.wikimedia.org/mediawiki/1.43/mediawiki-$MWV.tar.gz"
  tar xzf "mediawiki-$MWV.tar.gz"
fi
cd "mediawiki-$MWV/extensions"
for e in TemplateStyles Arrays LabeledSectionTransclusion; do
  [ -d "$e" ] || git clone -q --depth 1 --branch REL1_43 "https://github.com/wikimedia/mediawiki-extensions-$e" "$e"
done
cd ..
rm -rf "$WORK/data" LocalSettings.php; mkdir -p "$WORK/data"
PASS=$(head -c 18 /dev/urandom | base64 | tr -dc 'A-Za-z0-9' | head -c 20)Aa1!
php maintenance/run.php install --dbtype sqlite --dbpath "$WORK/data" --dbname wiki \
  --server http://127.0.0.1:8080 --scriptpath "" --pass "$PASS" --skins Vector "Stardew Wiki VI" Admin >/dev/null
cat "$HERE/LocalSettings.append.php" >> LocalSettings.php
php maintenance/run.php importDump --quiet "$XML"
PHP_CLI_SERVER_WORKERS=4 php -S 127.0.0.1:8080 -t . >"$WORK/server.log" 2>&1 &
SRV=$!
trap 'kill $SRV 2>/dev/null || true' EXIT
for i in $(seq 1 30); do curl -fs -o /dev/null "http://127.0.0.1:8080/api.php?action=query&meta=siteinfo&format=json" && break; sleep 1; done
python3 -I - "$XML" > "$WORK/titles.txt" <<'PY'
import sys, xml.etree.ElementTree as ET
N = "{http://www.mediawiki.org/xml/export-0.11/}"
for ev, el in ET.iterparse(sys.argv[1]):
    if el.tag == N + "page":
        if el.find(N + "ns").text == "0":
            print(el.find(N + "title").text)
        el.clear()
PY
python3 -I "$HERE/render_sweep.py" "$WORK/titles.txt" "$OUT"

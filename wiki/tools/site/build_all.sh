#!/usr/bin/env bash
# Dung toan bo site tu ban xuat XML + kho dich (i18n). 0 token.
# Dung: build_all.sh <raw.xml> <thu_muc_lam_viec> <thu_muc_dist>
# Can: php 8.1+ (intl mbstring xml sqlite3 curl), git, curl, node (npx pagefind), python3 + lxml + mwparserfromhell
set -euo pipefail
RAW=$(realpath "$1"); WORK=$(realpath -m "$2"); DIST=$(realpath -m "$3")
HERE=$(cd "$(dirname "$0")" && pwd); WIKI=$(realpath "$HERE/../..")
mkdir -p "$WORK"
python3 -I "$HERE/make_vi_xml.py" "$RAW" "$WIKI/i18n" "$WIKI/tools/translatable_params.json" "$WORK/vi.xml"
bash "$WIKI/tools/render_wiki.sh" "$WORK/vi.xml" "$WORK/mw" "$WORK/html"
# ban EN (da cat lich su) chi de ghep id neo muc: render rieng
python3 -I - "$RAW" "$WIKI" "$WORK/en.xml" <<'PY'
import sys, os
sys.path.insert(0, os.path.join(sys.argv[2], "tools"))
import xml.etree.ElementTree as ET, prune
NS = "http://www.mediawiki.org/xml/export-0.11/"
ET.register_namespace("", NS)
t = ET.parse(sys.argv[1])
for p in t.getroot().iter("{%s}page" % NS):
    if p.find("{%s}ns" % NS).text == "0":
        te = p.find("{%s}revision/{%s}text" % (NS, NS))
        te.text = prune.prune(p.find("{%s}title" % NS).text, te.text or "")
t.write(sys.argv[3], encoding="utf-8", xml_declaration=True)
PY
bash "$WIKI/tools/render_wiki.sh" "$WORK/en.xml" "$WORK/mw" "$WORK/html_en"
python3 -I "$HERE/build_site.py" "$WORK/vi.xml" "$WORK/html" "$WIKI/i18n" "$WIKI/site" "$DIST" "$WORK/html_en"
npx -y pagefind@1.3.0 --site "$DIST" --force-language vi
du -sh "$DIST"

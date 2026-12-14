#!/usr/bin/env python3
"""Kiem thu dau-cuoi: goi CSV -> dien ban dich gia (in hoa) -> nhap vao TM tam -> ghep lai moi trang -> so khop markup.
Dung: python3 -I test_pack_e2e.py <thu_muc_goi_csv> <raw.xml> <i18n_dir> <params.json>"""
import sys, os, csv, glob, json, shutil, tempfile, subprocess, collections
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import wikiseg as w
import prune
from roundtrip_test import fake, norm


def main(pack, xml, i18n, params):
    tmp = tempfile.mkdtemp(prefix="e2e_")
    shutil.copytree(i18n, os.path.join(tmp, "i18n"))
    filled = os.path.join(tmp, "filled")
    os.makedirs(filled)
    broken = {"ma": None, "en": None}
    n = 0
    for f in sorted(glob.glob(os.path.join(pack, "csv", "N[1-6]_*.csv"))):
        rows = list(csv.DictReader(open(f, encoding="utf-8-sig")))
        cols = list(rows[0].keys())
        for r in rows:
            r["vi_moi"], r["trang_thai_moi"] = fake(r["en"]), "DA_DICH"
            n += 1
        # hai dong co y hong
        k = next(i for i, r in enumerate(rows) if i > 0 and "⟦" in r["en"])
        if broken["ma"] is None:
            rows[k]["vi_moi"] = w.PH_RE.sub("", rows[k]["vi_moi"]); broken["ma"] = rows[k]["id"]
        if broken["en"] is None:
            rows[0]["en"] = rows[0]["en"] + " X"; broken["en"] = rows[0]["id"]
        with open(os.path.join(filled, os.path.basename(f)), "w", encoding="utf-8-sig", newline="") as g:
            wr = csv.DictWriter(g, fieldnames=cols); wr.writeheader(); wr.writerows(rows)
    here = os.path.dirname(os.path.abspath(__file__))
    total = collections.Counter()
    for f in sorted(glob.glob(os.path.join(filled, "*.csv"))):
        out = subprocess.run([sys.executable, "-I", os.path.join(here, "import_wiki_dich.py"), f, os.path.join(tmp, "i18n"), "--ghi"],
                             capture_output=True, text=True).stdout
        line = out.splitlines()[0]
        for k, v in eval(line).items():
            total[k] += v
    print("nhap:", dict(total), "(2 dong hong co y: mong doi lech_ma=1..., en_lech>=1)")
    tm = {}
    for fn in os.listdir(os.path.join(tmp, "i18n", "tm")):
        for sid, e in json.load(open(os.path.join(tmp, "i18n", "tm", fn), encoding="utf-8")).items():
            if e.get("vi"):
                tm[sid] = e["vi"]
    cfg = w.load_cfg(params)
    pages = bad = 0
    changed = 0
    for title, text in w.iter_pages(xml):
        text = prune.prune(title, text)
        rep = {}
        new = w.apply(text, tm, cfg, rep)
        pages += 1
        if norm(new) != norm(text):
            bad += 1
        if new != text:
            changed += 1
    print("trang:", pages, "doi:", changed, "lech markup:", bad)
    shutil.rmtree(tmp)
    return 0 if bad == 0 else 1


if __name__ == "__main__":
    sys.exit(main(*sys.argv[1:5]))

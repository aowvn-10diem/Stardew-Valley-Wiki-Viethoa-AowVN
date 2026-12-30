#!/usr/bin/env python3
"""Kiem thu ghep lai: voi MOI trang, dich gia (in hoa phan chu, giu ky hieu giu cho) roi ghep.
Dat khi: (1) khong vuot qua dieu kien placeholder, (2) chuan hoa (chu cai -> 'a') nguyen ban == ban sau ghep,
(3) tong so segment trich lai tu ban sau ghep khong doi, (4) ban dich rong/bang nguon = giu nguyen byte.
Dung: python3 -I roundtrip_test.py raw.xml [translatable_params.json]"""
import os, re, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import wikiseg as w

LINK_UNPIPED = re.compile(r"\[\[([^\[\]|\n]+)\]\]")


def norm(s):
    s = LINK_UNPIPED.sub(r"[[\1|\1]]", s)
    return re.sub(r"[^\W\d_]", "a", s)


def fake(src):
    parts = re.split(r"(⟦/?\d+/?⟧)", src)
    return "".join(p if w.PH_RE.fullmatch(p) else p.upper() for p in parts)


def main(xml, cfgp=None):
    cfg = w.load_cfg(cfgp)
    t0 = time.time()
    n = nseg = bad = 0
    fails = []
    for title, text in w.iter_pages(xml):
        n += 1
        segs = w.extract(text, cfg)
        nseg += len(segs)
        # (4) khong co ban dich -> y het
        assert w.apply(text, {}, cfg) == text, title
        assert w.apply(text, {g.id: g.src for g in segs}, cfg) == text, title
        tm = {g.id: fake(g.src) for g in segs}
        rep = {}
        out = w.apply(text, tm, cfg, rep)
        if rep.get("bad_placeholder"):
            bad += len(rep["bad_placeholder"])
        if norm(out) != norm(text):
            fails.append((title, "markup doi"))
            continue
        if len(w.extract(out, cfg)) != len(segs):
            fails.append((title, "so segment doi %d->%d" % (len(segs), len(w.extract(out, cfg)))))
    print("pages", n, "segments", nseg, "bad_placeholder", bad, "fails", len(fails), "sec", round(time.time() - t0, 1))
    for f in fails[:25]:
        print(" FAIL", f)
    return 1 if fails or bad else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else None))

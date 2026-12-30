#!/usr/bin/env python3
"""Buoc 1: doc XML wiki, trich doan theo thu tu trong trang, ghi them ngu canh (muc, doan truoc/sau).
Dung: python3 -I collect.py <raw.xml> <translatable_params.json> <ra.json>"""
import sys, os, json, bisect, collections, re
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import wikiseg as w
import prune

def words(s):
    return len(re.findall(r"[^\W\d_][\w'’\-]*", w.PH_RE.sub(" ", s)))

def main(xml, cfgp, out):
    cfg = w.load_cfg(cfgp)
    segs = {}            # id -> record (lan xuat hien dau)
    pages = {}           # title -> {words, ids}
    for order, (title, text) in enumerate(w.iter_pages(xml)):
        text = prune.prune(title, text)
        gs = sorted(w.extract(text, cfg), key=lambda g: (g.start, -g.end))
        ends = [g.end for g in gs]
        starts = [g.start for g in gs]
        heading = ""
        seen = set()
        for i, g in enumerate(gs):
            # doan truoc: doan cuoi ket thuc truoc khi g bat dau; doan sau: doan dau bat dau sau khi g ket thuc
            prev = nxt = ""
            for j in range(i - 1, max(-1, i - 40), -1):
                if gs[j].end <= g.start and gs[j].kind != "heading":
                    prev = gs[j].src; break
            k = bisect.bisect_left(starts, g.end)
            for j in range(k, min(len(gs), k + 40)):
                if gs[j].kind != "heading":
                    nxt = gs[j].src; break
            if g.kind == "heading":
                heading = g.src
            rec = segs.get(g.id)
            if rec is None:
                meaning = {}
                for num, (a, b) in g.opaque.items():
                    meaning["%d/" % num] = text[a:b][:60]
                for num, spec in g.open.items():
                    meaning[str(num)] = spec[1] if spec[0] == "lit" else text[spec[1]:spec[2]][:60]
                for num, spec in g.close.items():
                    meaning["/%d" % num] = spec[1] if spec[0] == "lit" else text[spec[1]:spec[2]][:60]
                rec = segs[g.id] = {"pos": i, "ph": meaning, "id": g.id, "src": g.src, "kind": g.kind, "trang": title, "muc": heading if g.kind != "heading" else "",
                                    "prev": prev[:240], "next": nxt[:240], "n": 0, "pages": [], "ord": order}
            rec["n"] += 1
            if title not in rec["pages"]:
                rec["pages"].append(title)
            if g.id not in seen:
                seen.add(g.id)
                p = pages.setdefault(title, {"words": 0, "ids": 0, "ord": order})
                p["ids"] += 1
    wp = collections.Counter()
    for r in segs.values():
        wc = words(r["src"])
        r["words"] = wc
        for t in r["pages"]:
            wp[t] += wc
    for t, p in pages.items():
        p["words"] = wp[t]
    json.dump({"segs": list(segs.values()), "pages": pages}, open(out, "w", encoding="utf-8"), ensure_ascii=False)
    print(len(segs), "doan", len(pages), "trang", sum(wp.values()), "tu (cong don theo trang)")

if __name__ == "__main__":
    main(*sys.argv[1:4])

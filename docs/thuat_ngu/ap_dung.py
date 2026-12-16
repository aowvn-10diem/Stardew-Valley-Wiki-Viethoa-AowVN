#!/usr/bin/env python3
"""Áp quyet_dinh.py vào text game (source/) hoặc wiki (wiki/i18n). Dùng: ap_dung.py game|wiki <thu_muc> [bao_cao.csv]"""
import json, os, re, sys, glob, csv, collections
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "tools", "dong_bo"))
import kiem_lech as K
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from quyet_dinh import R

def guard(en, text):
    return re.search(r"(?<![^\W_])%s(?:s|es)?(?![^\W_])" % re.escape(en), text, re.I) is not None

def find_all(old, text):
    out = []
    for m in re.finditer(r"(?<![^\W_])%s(?![^\W_])" % re.escape(old), text):
        a, b = m.start(), m.end()
        nxt = text[b:b + 2]
        if len(nxt) == 2 and nxt[0] == " " and nxt[1].isupper():
            continue
        if " " not in old and K._part_of_longer(text, a, b):
            continue
        out.append((a, b))
    return out

def norm(s):
    return s.strip().strip("'\"=- ").strip()

def build_rules(anchors):
    """anchors: list (en, vi) của mọi chuỗi; trả luật đã sắp: chi_ten trước, auto, còn lại."""
    out = []
    by = collections.defaultdict(set)
    for e, v in anchors:
        if e != v:
            by[norm(e)].add(norm(v))
    for x in R:
        x = dict(x)
        if x["auto"]:
            olds = {v for v in by.get(x["en"], ()) if v and v != x["moi"] and v != x["en"]}
            x["doi"] = {o: x["moi"] for o in olds}
            x["_k"] = 1
        else:
            x["_k"] = 0 if x["chi_ten"] else 2
        out.append(x)
    return sorted(out, key=lambda x: x["_k"])

def apply(rules, en, vi, log, where, allow_same=False):
    if not isinstance(vi, str) or not isinstance(en, str) or (vi == en and not allow_same) or not vi:
        return vi
    enp = K.PH.sub(" ", en)
    nv = vi
    for x in rules:
        if not x["doi"]:
            continue
        if x["chi_ten"] or x["auto"]:
            ok = norm(en) == x["en"] if x["chi_ten"] else guard(x["en"], enp)
        else:
            ok = guard(x["en"], enp)
        if not ok:
            continue
        for old in sorted(x["doi"], key=len, reverse=True):
            new = x["doi"][old]
            if old not in nv:
                continue
            if x["chi_ten"]:
                nv2 = nv.replace(old, new)
            else:
                hits = find_all(old, nv)
                if not hits:
                    continue
                parts, last = [], 0
                for a, b in hits:
                    parts += [nv[last:a], new]; last = b
                parts.append(nv[last:]); nv2 = "".join(parts)
            if nv2 != nv:
                log.append((where, x["en"], old, new, nv, nv2)); nv = nv2
    return nv

def walk(en, vi, fn, path=""):
    if isinstance(vi, dict) and isinstance(en, dict):
        return {k: (walk(en[k], v, fn, path + "/" + k) if k in en else v) for k, v in vi.items()}
    if isinstance(vi, list) and isinstance(en, list):
        return [walk(en[i], v, fn, path + "/%d" % i) if i < len(en) else v for i, v in enumerate(vi)]
    if isinstance(vi, str) and isinstance(en, str):
        return fn(en, vi, path)
    return vi

SLASH = {"Data/Boots.json", "Data/hats.json", "Data/Monsters.json"}

def last_field(rel, rules, log):
    def fn(e, v, p):
        if not (isinstance(e, str) and isinstance(v, str)) or "/" not in e:
            return v
        e1, v1 = e.rsplit("/", 1)[1], v.rsplit("/", 1)
        same = v1[1] == e1
        nl = apply(rules, e1, v1[1], log, rel + ":" + p, allow_same=same)
        return v1[0] + "/" + nl
    return fn

def leaves(en, vi):
    out = []
    walk(en, vi, lambda e, v, p: out.append((e, v)) or v)
    return out

def game(src, rep):
    files = []
    for en_p in sorted(glob.glob(src + "/**/*.es-ES.json", recursive=True)):
        vi_p = en_p.replace(".es-ES.json", ".json")
        if os.path.exists(vi_p):
            raw = open(vi_p, encoding="utf-8-sig").read()
            files.append((vi_p, raw, json.loads(open(en_p, encoding="utf-8-sig").read()), json.loads(raw)))
    anchors = [p for _, _, e, v in files for p in leaves(e, v)]
    for vi_p, _, e, v in files:
        if os.path.relpath(vi_p, src) in SLASH:
            for a, b in leaves(e, v):
                if "/" in a and "/" in b:
                    anchors.append((a.rsplit("/", 1)[1], b.rsplit("/", 1)[1]))
    rules = build_rules(anchors)
    log = []
    for vi_p, raw, e, v in files:
        rel = os.path.relpath(vi_p, src)
        if rel in SLASH:
            nv = walk(e, v, last_field(rel, rules, log))
        else:
            nv = walk(e, v, lambda a, b, p: apply(rules, a, b, log, rel + ":" + p))
        if nv != v:
            bom = "﻿" if raw.startswith("﻿") else ""
            body = json.dumps(nv, ensure_ascii=False, indent=2)
            # giữ định dạng gốc: kiểm bản gốc dump lại trùng
            assert json.dumps(v, ensure_ascii=False, indent=2).strip() == raw.lstrip("﻿").strip(), rel
            open(vi_p, "w", encoding="utf-8").write(bom + body + ("\n" if raw.endswith("\n") else ""))
    return rules, log

def wiki(i18n, rep):
    w = K.Wiki(i18n)
    units = list(w.units())
    # tên cũ của luật auto lấy từ bảng tên game đã có trong wiki/dong_bo (ảnh chụp mới nhất)
    snap = K.jload(os.path.join(os.path.dirname(i18n), "dong_bo", "ten_game.json"), {})
    anchors = [(r["en"], r["vi"]) for r in snap.values()]
    extra = K.jload(os.environ.get("TEN_CU", "/nonexistent"), {})
    anchors += [(r["en"], r["vi"]) for r in extra.values()]
    rules = build_rules(anchors)
    log = []
    for where, key, src, vi, pages in units:
        nv = apply(rules, src, vi, log, where + ":" + key)
        if nv != vi:
            w.set_vi(where, key, nv)
    w.save()
    return rules, log

if __name__ == "__main__":
    mode, d = sys.argv[1], sys.argv[2]
    rep = sys.argv[3] if len(sys.argv) > 3 else None
    rules, log = (game if mode == "game" else wiki)(d, rep)
    c = collections.Counter(r[1] for r in log)
    print("%d chỗ sửa" % len(log))
    for k, n in c.most_common():
        print("  %4d  %s" % (n, k))
    unused = [x["en"] for x in rules if x["en"] not in c]
    print("Luật không sửa chỗ nào:", unused)
    if rep:
        with open(rep, "w", newline="", encoding="utf-8") as f:
            wr = csv.writer(f); wr.writerow(["noi", "luat_en", "cu", "moi", "truoc", "sau"]); wr.writerows(log)

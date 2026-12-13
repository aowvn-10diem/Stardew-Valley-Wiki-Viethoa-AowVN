#!/usr/bin/env python3
"""Thay ten tieng Anh con sot trong ban dich TM (cot vi) bang ten Viet da chot (goi G7, id N).
Dung: python3 -I thay_ten_hang_loat.py <G7.csv> <thu_muc_i18n> [--ghi] [--log ra.csv]
Chi lay dong co vi_moi va trang_thai_moi DA_DICH / DA_LAY_TU_GAME (bo KHONG_PHAI_LOI, GIU_NGUYEN).
An toan:
 - chi thay khi cot src (EN) cua muc TM cung chua ten do (phan biet hoa thuong, ranh gioi tu);
 - khong thay khi ten dinh lien mot tu tieng Anh viet hoa khac (vd 'Purple' trong 'Purple Mushroom');
 - khong thay khi ngay sau la so phien ban (vd 'Stardew Valley 1.6');
 - bo qua muc trang thai GIU_NGUYEN va ghi chu lich su (param:history.2);
 - khong dung vao ma giu cho ⟦..⟧.
Ten vua la ten game vua la dia danh ("Stardew Valley") KHONG thay tu dong: can nguoi doc tung cau.
Mac dinh chay thu."""
import sys, os, csv, json, re, collections

ADJ = r"[A-Z][A-Za-z'’]*"
KHONG_TU_DONG = {"Stardew Valley"}  # ten tro choi / dia danh: de nguoi sua tay


def load(path):
    out = {}
    for r in csv.DictReader(open(path, encoding="utf-8-sig")):
        en, vi, st = (r.get("en") or "").strip(), (r.get("vi_moi") or "").strip(), (r.get("trang_thai_moi") or "").strip().upper()
        if en in KHONG_TU_DONG:
            continue
        if en and vi and st in ("DA_DICH", "DA_LAY_TU_GAME") and en != vi and "⟦" not in en:
            out[en] = vi
    return out


def make_re(names):
    alt = "|".join(re.escape(n) for n in sorted(names, key=len, reverse=True))
    return re.compile(r"(?<![\w'’])(?<!%s )(%s)(?![\w'’])(?! %s)(?!\s*\d)" % ("[A-Z][a-z]", alt, ADJ))


def main(csvp, i18n, write=False, logp=None):
    names = load(csvp)
    rx = make_re(names)
    tmdir = os.path.join(i18n, "tm")
    rep = collections.Counter(); log = []
    for fn in sorted(os.listdir(tmdir)):
        if not fn.endswith(".json"):
            continue
        p = os.path.join(tmdir, fn)
        d = json.load(open(p, encoding="utf-8")); changed = False
        for k, e in d.items():
            vi = e.get("vi") or ""
            if not vi or e.get("status") == "GIU_NGUYEN" or e.get("kind") == "param:history.2":
                continue
            src = e.get("src") or ""
            def sub(m):
                n = m.group(1)
                # lookbehind co dinh do dai khong du: kiem tu dung truoc la tu Anh viet hoa
                pre = vi[:m.start()]
                if re.search(r"(?:^|[\s(\[\"'“])[A-Z][a-z]+ $", pre) and re.search(r"[A-Z][a-z]+ $", pre) and not re.search(r"[À-ỹĐđ]", pre[-25:]):
                    rep["bo_qua_dinh_tu_anh"] += 1; return n
                if not re.search(r"(?<![\w'’])" + re.escape(n) + r"(?![\w'’])", src):
                    rep["bo_qua_src_khong_co"] += 1; return n
                rep["thay"] += 1
                return names[n]
            nv = rx.sub(sub, vi)
            if nv != vi:
                log.append({"id": k, "src": src[:200], "vi_cu": vi[:300], "vi_moi": nv[:300]})
                e["vi"] = nv; changed = True; rep["muc_doi"] += 1
        if changed and write:
            json.dump(d, open(p, "w", encoding="utf-8"), ensure_ascii=False, indent=0)
    print(dict(rep), "ten:", len(names))
    if logp:
        with open(logp, "w", encoding="utf-8-sig", newline="") as fh:
            w = csv.DictWriter(fh, fieldnames=["id", "src", "vi_cu", "vi_moi"]); w.writeheader(); w.writerows(log)
    print("da ghi" if write else "chay thu, chua ghi (them --ghi)")


if __name__ == "__main__":
    a = sys.argv[1:]
    logp = a[a.index("--log") + 1] if "--log" in a else None
    pos = [x for i, x in enumerate(a) if not x.startswith("--") and (i == 0 or a[i - 1] != "--log")]
    main(pos[0], pos[1], "--ghi" in a, logp)

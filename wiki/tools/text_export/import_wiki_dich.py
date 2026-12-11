#!/usr/bin/env python3
"""Nhap ban dich tra ve tu doi dich vao TM (wiki/i18n/tm).
Dung: python3 -I import_wiki_dich.py <file.xlsx|file.csv> <thu_muc_i18n> [--ghi]
Mac dinh chay thu (khong ghi). Kiem: id co trong TM, cot en == nguon trong TM, ma giu cho (⟦..⟧) khop, khong co ky tu dieu khien.
Dong khong dat bi bo qua va liet ke ly do."""
import sys, os, json, csv, collections, re
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import wikiseg as w

OK_STATUS = {"DA_DICH", "DA_LAY_TU_GAME", "GIU_NGUYEN", "CAN_HOI", ""}


def rows_of(path):
    if path.lower().endswith(".csv"):
        yield from csv.DictReader(open(path, encoding="utf-8-sig"))
        return
    from openpyxl import load_workbook
    wb = load_workbook(path, read_only=True)
    for ws in wb.worksheets:
        if not ws.title.startswith("N"):
            continue
        it = ws.iter_rows(values_only=True)
        head = next(it, None)
        if not head or "id" not in head or "vi_moi" not in head:
            continue
        for r in it:
            yield {h: ("" if v is None else str(v)) for h, v in zip(head, r)}


def main(path, i18n, write=False):
    tm = {}
    for fn in os.listdir(os.path.join(i18n, "tm")):
        if fn.endswith(".json"):
            tm[fn[:2]] = json.load(open(os.path.join(i18n, "tm", fn), encoding="utf-8"))
    rep = collections.Counter()
    bad = []
    labels_path = os.path.join(i18n, "labels.json")  # nhan giao dien (N7): {en: vi}
    labels = json.load(open(labels_path, encoding="utf-8")) if os.path.exists(labels_path) else {}
    for r in rows_of(path):
        sid = (r.get("id") or "").strip()
        if not sid:
            continue
        vi = (r.get("vi_moi") or "").strip()
        st = (r.get("trang_thai_moi") or "").strip().upper()
        if not vi and st not in ("GIU_NGUYEN", "CAN_HOI"):
            rep["trong"] += 1
            continue
        if sid.startswith("L") and len(sid) == 10 and sid not in tm.get(sid[:2], {}):
            if vi and w.ph_signature(vi) == w.ph_signature(r.get("en") or ""):
                labels[(r.get("en") or "").strip()] = vi; rep["nhan_giao_dien"] += 1
            continue
        ent = tm.get(sid[:2], {}).get(sid)
        if ent is None:
            rep["id_la"] += 1; bad.append((sid, "id khong co trong TM")); continue
        if (r.get("en") or "") != ent["src"]:
            rep["en_lech"] += 1; bad.append((sid, "cot en bi sua so voi TM")); continue
        if st not in OK_STATUS:
            rep["trang_thai_la"] += 1; bad.append((sid, "trang_thai_moi khong hop le: " + st)); continue
        if st == "CAN_HOI":
            ent["status"] = "CAN_HOI"; rep["can_hoi"] += 1; continue
        if st == "GIU_NGUYEN" and not vi:
            ent["vi"], ent["status"] = "", "GIU_NGUYEN"; rep["giu_nguyen"] += 1; continue
        if w.ph_signature(vi) != w.ph_signature(ent["src"]):
            rep["lech_ma"] += 1; bad.append((sid, "ma giu cho lech: can %s" % w.ph_signature(ent["src"]))); continue
        if re.search(r"[\x00-\x08\x0b\x0c\x0e-\x1f]", vi):
            rep["ky_tu_dieu_khien"] += 1; bad.append((sid, "ky tu dieu khien")); continue
        ent["vi"], ent["status"] = vi.replace("\r\n", "\n"), st or "DA_DICH"
        rep["nhap"] += 1
    print(dict(rep))
    for b in bad[:30]:
        print("  BO QUA", *b)
    if len(bad) > 30:
        print("  ... va %d dong nua" % (len(bad) - 30))
    if write:
        for k, d in tm.items():
            json.dump(dict(sorted(d.items())), open(os.path.join(i18n, "tm", k + ".json"), "w", encoding="utf-8"), ensure_ascii=False, indent=0)
        json.dump(dict(sorted(labels.items())), open(labels_path, "w", encoding="utf-8"), ensure_ascii=False, indent=0)
        print("da ghi TM va labels.json")
    else:
        print("chay thu, chua ghi (them --ghi de ghi)")


if __name__ == "__main__":
    a = [x for x in sys.argv[1:] if not x.startswith("--")]
    main(a[0], a[1], "--ghi" in sys.argv)

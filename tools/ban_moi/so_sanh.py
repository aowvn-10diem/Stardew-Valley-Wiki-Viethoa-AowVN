#!/usr/bin/env python3
"""So text tiếng Anh của bản game mới (một hoặc nhiều nền tảng) với bản đang dịch trong source/.

Dùng:
  python3 -I tools/ban_moi/so_sanh.py --source source --phien-ban 1.6.16 --ra <thu_muc_bao_cao> \
      pc=<ra_trich_pc> android=<ra_trich_android> ios=<ra_trich_ios> switch=<ra_trich_switch>
  (mỗi <ra_trich_*> là thư mục ra của trich_text.py; có nền tảng nào thì đưa nền tảng đó)

EN cũ = source/<tệp>.es-ES.json (tiếng Anh 1.6.15 đội đang dịch theo), VI = source/<tệp>.json.
Phân loại theo từng khóa:
  MOI       khóa mới, chưa có trong source/  -> cần dịch
  DOI       câu tiếng Anh đổi                -> cần xem/dịch lại (kèm VI hiện tại)
  XOA       khóa không còn trong bản mới       -> có thể bỏ khỏi source/ (không tự xóa)
  TEP_MOI   cả tệp mới                          -> cần dịch cả tệp
Kiểu Data/* riêng (giá trị là object): so từng chuỗi lá theo đường dẫn khóa.
So giữa các nền tảng: khóa chỉ có ở một số nền tảng, hoặc cùng khóa mà EN khác nhau.

Ra:
  BAO_CAO.md         chỉ số liệu, không chứa văn bản game -> được commit vào docs/ban-moi/<phiên bản>.md
  viec_can_dich.csv  từng khóa cần làm: tệp, khóa, loại, nền tảng, EN cũ, EN mới, VI hiện tại (KHÔNG commit)
  khac_nen_tang.csv  khóa lệch giữa các nền tảng (KHÔNG commit)
  ket_qua.json       số liệu cho máy đọc
"""
import argparse, collections, csv, json, os, re, sys

LOCALE = re.compile(r"\.[a-z]{2}-[A-Z]{2}\.json$")


def load(p):
    with open(p, encoding="utf-8-sig") as f:
        return json.load(f)


def rel_of(asset):
    return "Dialogue/" + asset[len("Characters/Dialogue/"):] if asset.startswith("Characters/Dialogue/") else asset


def flat(obj, pre=""):
    """{đường dẫn: chuỗi} cho mọi chuỗi lá."""
    out = {}
    if isinstance(obj, dict):
        for k, v in obj.items():
            p = "%s.%s" % (pre, k) if pre else str(k)
            if isinstance(v, str):
                out[p] = v
            elif isinstance(v, (dict, list)):
                out.update(flat(v, p))
    elif isinstance(obj, list):
        for i, v in enumerate(obj):
            p = "%s[%d]" % (pre, i)
            if isinstance(v, str):
                out[p] = v
            elif isinstance(v, (dict, list)):
                out.update(flat(v, p))
    return out


def dump_assets(d):
    en = os.path.join(d, "en")
    out = {}
    for dp, _, fs in os.walk(en):
        for f in fs:
            if f.endswith(".json"):
                a = os.path.relpath(os.path.join(dp, f), en)[:-5].replace(os.sep, "/")
                out[rel_of(a)] = os.path.join(dp, f)
    return out


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--source", required=True)
    ap.add_argument("--ra", required=True)
    ap.add_argument("--phien-ban", default="")
    ap.add_argument("ban", nargs="+", help="nen_tang=thu_muc_trich")
    a = ap.parse_args()
    bans = {}
    for x in a.ban:
        k, _, v = x.partition("=")
        if not v or not os.path.isdir(os.path.join(v, "en")):
            sys.exit("Sai tham số '%s' (cần nen_tang=thu_muc_ra_cua_trich_text)" % x)
        bans[k] = v
    os.makedirs(a.ra, exist_ok=True)

    src_files = set()
    for dp, _, fs in os.walk(a.source):
        if "KIT_TESTER" in dp:
            continue
        for f in fs:
            if f.endswith(".json") and not LOCALE.search(f):
                src_files.add(os.path.relpath(os.path.join(dp, f), a.source)[:-5].replace(os.sep, "/"))

    rows, per_file = [], collections.defaultdict(collections.Counter)
    tot = collections.Counter()
    plat_val = collections.defaultdict(dict)          # (tệp, khóa) -> {nền tảng: EN}
    man = {}
    for plat, d in bans.items():
        mp = os.path.join(d, "manifest.json")
        man[plat] = load(mp) if os.path.exists(mp) else {}
        assets = dump_assets(d)
        for rel in sorted(assets):
            new = flat(load(assets[rel]))
            for k, v in new.items():
                plat_val[(rel, k)][plat] = v
            if rel not in src_files:
                per_file[rel]["TEP_MOI"] += len(new)
                tot["TEP_MOI_" + plat] += 1
                for k, v in new.items():
                    rows.append((rel, k, "TEP_MOI", plat, "", v, ""))
                continue
            enp = os.path.join(a.source, rel + ".es-ES.json")
            old = flat(load(enp)) if os.path.exists(enp) else {}
            vi = flat(load(os.path.join(a.source, rel + ".json")))
            for k, v in new.items():
                if k not in old:
                    t = "MOI"
                elif old[k] != v:
                    t = "DOI"
                else:
                    continue
                per_file[rel][t] += 1
                rows.append((rel, k, t, plat, old.get(k, ""), v, vi.get(k, "")))
            for k in old:
                if k not in new:
                    per_file[rel]["XOA"] += 1
                    rows.append((rel, k, "XOA", plat, old[k], "", vi.get(k, "")))
        for rel in sorted(src_files - set(assets)):
            tot["THIEU_TEP_" + plat] += 1

    # gộp dòng giống nhau giữa các nền tảng
    merged = collections.OrderedDict()
    for rel, k, t, plat, eo, en, vi in rows:
        key = (rel, k, t, eo, en)
        if key in merged:
            merged[key][3].append(plat)
        else:
            merged[key] = [rel, k, t, [plat], eo, en, vi]
    out_rows = [(r[0], r[1], r[2], ",".join(r[3]), r[4], r[5], r[6]) for r in merged.values()]
    cnt = collections.Counter(r[2] for r in out_rows)
    per_file = collections.defaultdict(collections.Counter)
    for r in out_rows:
        per_file[r[0]][r[2]] += 1

    khac = []
    if len(bans) > 1:
        for (rel, k), vals in sorted(plat_val.items()):
            if len(vals) != len(bans) or len(set(vals.values())) > 1:
                khac.append((rel, k, ",".join(sorted(vals)), " || ".join("%s: %s" % (p, vals[p]) for p in sorted(vals))))

    with open(os.path.join(a.ra, "viec_can_dich.csv"), "w", encoding="utf-8-sig", newline="") as f:
        w = csv.writer(f)
        w.writerow(["tep", "khoa", "loai", "nen_tang", "en_cu", "en_moi", "vi_hien_tai", "vi_moi"])
        for r in out_rows:
            w.writerow(list(r) + [""])
    with open(os.path.join(a.ra, "khac_nen_tang.csv"), "w", encoding="utf-8-sig", newline="") as f:
        w = csv.writer(f)
        w.writerow(["tep", "khoa", "co_o_nen_tang", "en_theo_nen_tang"])
        w.writerows(khac)

    kq = {"phien_ban": a.phien_ban, "nen_tang": {p: man[p] for p in bans}, "dem": dict(cnt),
          "tep_co_viec": len(per_file), "khac_nen_tang": len(khac), "phu": dict(tot)}
    with open(os.path.join(a.ra, "ket_qua.json"), "w", encoding="utf-8") as f:
        json.dump(kq, f, ensure_ascii=False, indent=1)

    md = ["# Bản game mới %s: chuỗi thay đổi so với source/" % a.phien_ban, "",
          "Sinh bằng `tools/ban_moi/so_sanh.py`. Chỉ có số liệu; danh sách từng chuỗi ở `viec_can_dich.csv` (nội bộ, không commit).", "",
          "| Nền tảng | Đầu vào | SHA256 | Tài sản đọc được | Chưa đọc |", "|---|---|---|---|---|"]
    for p in bans:
        m = man[p]
        md.append("| %s | %s | `%s` | %s | %s |" % (p, m.get("dau_vao", ""), (m.get("sha256_dau_vao") or "")[:16],
                                                    m.get("doc_duoc", "?"), m.get("chua_doc", "?")))
    md += ["", "| Loại | Số chuỗi |", "|---|---|"]
    for t, mo in (("MOI", "khóa mới, cần dịch"), ("DOI", "tiếng Anh đổi, cần xem/dịch lại"),
                  ("XOA", "không còn trong bản mới"), ("TEP_MOI", "nằm trong tệp mới hoàn toàn")):
        md.append("| %s (%s) | %d |" % (t, mo, cnt.get(t, 0)))
    md.append("| Khóa lệch giữa các nền tảng | %d |" % len(khac))
    for p in bans:
        if tot.get("THIEU_TEP_" + p):
            md.append("| Tệp có trong source/ nhưng %s không có | %d |" % (p, tot["THIEU_TEP_" + p]))
    md += ["", "## Theo tệp", "", "| Tệp | MOI | DOI | XOA | TEP_MOI |", "|---|---|---|---|---|"]
    for rel in sorted(per_file, key=lambda r: -sum(per_file[r].values())):
        c = per_file[rel]
        md.append("| %s | %d | %d | %d | %d |" % (rel, c["MOI"], c["DOI"], c["XOA"], c["TEP_MOI"]))
    with open(os.path.join(a.ra, "BAO_CAO.md"), "w", encoding="utf-8") as f:
        f.write("\n".join(md) + "\n")
    print(json.dumps(kq["dem"], ensure_ascii=False), "tep:", len(per_file), "khac_nen_tang:", len(khac))
    return 0


if __name__ == "__main__":
    sys.exit(main())

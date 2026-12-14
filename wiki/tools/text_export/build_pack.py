#!/usr/bin/env python3
"""Buoc 2: dung bo text giao doi dich cho wiki (XLSX + CSV + README + zip).
Dung: python3 -I build_pack.py <wikisegs.json> <ThuatNgu.csv> <thu_muc_csv_game> <html_render_dir|-> <ra_dir>
wikisegs.json sinh boi collect.py. csv game = bo-text-doi-dich-1.6.15/csv (C1..C9). html_render_dir (tuy chon) = HTML da render de
gom nhan giao dien trong template (the <th>)."""
import sys, os, json, re, csv, glob, collections, hashlib, html, zipfile

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import wikiseg as w
from openpyxl import Workbook
from openpyxl.styles import Font, PatternFill, Alignment
from openpyxl.utils import get_column_letter

PH = w.PH_RE

KIND_VI = {
    "body": "Đoạn văn / mục danh sách trong bài",
    "cell": "Ô trong bảng",
    "heading": "Tiêu đề mục",
    "param:squote.1": "Lời thoại nhân vật (khung trích dẫn squote)",
    "param:quote.1": "Câu trích dẫn (khung quote)",
    "param:choice.1": "Lựa chọn trả lời trong hội thoại",
    "param:heart event.details": "Diễn biến sự kiện tim (kịch bản cảnh)",
    "param:heart event.trigger": "Điều kiện kích hoạt sự kiện tim",
    "param:history.2": "Ghi chú thay đổi theo phiên bản",
    "param:collapse.content": "Nội dung phần thu gọn",
    "param:version history hotfixes.content": "Ghi chú bản vá nóng",
    "param:for.1": "Dòng 'dành cho' đầu trang",
    "param:for.R": "Dòng 'dành cho' đầu trang",
    "param:stub.1": "Ghi chú trang sơ khai",
    "param:upcoming.2": "Ghi chú tính năng sắp ra mắt",
}

GROUPS = [  # (ten sheet, ham loc loai, mo ta)
    ("N1_NoiDung", lambda k: k == "body" or k.startswith(("param:collapse", "param:for.", "param:stub", "param:upcoming")),
     "Đoạn văn, mục danh sách, nội dung phần thu gọn: phần lớn công việc"),
    ("N2_Bang", lambda k: k == "cell", "Ô trong bảng (thường ngắn: nhãn, mô tả vật phẩm, ghi chú)"),
    ("N3_ThoaiSuKien", lambda k: k.startswith(("param:squote", "param:quote", "param:choice", "param:heart event")),
     "Lời thoại nhân vật, lựa chọn trả lời, sự kiện tim. Nhiều dòng trùng thoại trong game (cột goi_y_tu_game)"),
    ("N4_TieuDe", lambda k: k == "heading", "Tiêu đề mục. Ngắn nhưng xuất hiện nhiều trang: dịch cẩn thận, giữ nhất quán"),
    ("N5_TheThongTin", lambda k: k.startswith("param:infobox"), "Trường chữ trong hộp thông tin bên phải (nguồn, địa điểm, giờ…)"),
]
WORK_COLS = ["id", "uu_tien", "trang", "muc", "loai", "mo_ta_loai", "so_trang", "so_lan", "cau_truoc_EN", "en", "cau_sau_EN",
             "ma_giu_cho_nghia", "thuat_ngu_gap", "goi_y_tu_game", "nguon_game", "vi_hien_tai",
             "vi_moi", "trang_thai_moi", "nguoi_dich", "ghi_chu_doi_dich", "so_tu_en", "so_ky_tu_en"]
INPUT_COLS = {"vi_moi", "trang_thai_moi", "nguoi_dich", "ghi_chu_doi_dich"}
YELLOW = PatternFill("solid", fgColor="FFF2A8")
HEAD = PatternFill("solid", fgColor="5A3B32")


def norm(s):
    s = PH.sub("", s)
    s = re.sub(r"\$[a-zA-Z0-9]+", "", s).replace("#", "")
    s = s.replace("’", "'").replace("“", '"').replace("”", '"')
    return re.sub(r"\s+", " ", s).strip().casefold()


def clean_game_vi(v):
    v = re.sub(r"\$\{([^^}]*)\^([^}]*)\}\$", r"\1/\2", v)
    v = re.sub(r"\$[a-zA-Z0-9]+", "", v)
    v = v.replace("#", " ")
    return re.sub(r"\s+", " ", v).strip()


def load_game(csvdir):
    G = collections.defaultdict(list)
    for f in sorted(glob.glob(os.path.join(csvdir, "C*.csv"))):
        for r in csv.DictReader(open(f, encoding="utf-8-sig")):
            en, vi = r["en"], r["vi_hien_tai"]
            if not vi:
                continue
            pe, pv = en.split("#"), vi.split("#")
            if len(pe) == len(pv):
                for a, b in zip(pe, pv):
                    n = norm(a)
                    if n and clean_game_vi(b):
                        G[n].append((clean_game_vi(b), r["id"]))
            n = norm(en)
            if n:
                G[n].append((clean_game_vi(vi), r["id"]))
    return G


def load_terms(path):
    """Tra ve (ham tim, bang en->vi). Cum nhieu tu: khong phan biet hoa/thuong. Tu don: PHAI dung hoa/thuong nhu bang
    (tranh bat nham tu thong thuong nhu well, cloth, orange)."""
    multi, single, mp = [], [], {}
    for r in csv.DictReader(open(path, encoding="utf-8-sig")):
        en, vi = r["en"].strip(), r["vi_trong_game"].strip()
        if len(en) < 4 or not vi or en.casefold() == vi.casefold() or r.get("loai", "").startswith("Gói") or en in mp:
            continue
        mp[en] = vi
        (multi if " " in en else single).append(en)
    def comp(lst, flags):
        lst.sort(key=lambda t: -len(t))
        return re.compile(r"(?<![\w])(" + "|".join(re.escape(e) for e in lst) + r")(?![\w])", flags)
    pm, ps = comp(multi, re.I), comp(single, 0)
    low = {k.casefold(): v for k, v in mp.items()}
    def find(text):
        hits = []
        for pat, ci in ((pm, True), (ps, False)):
            for m in pat.finditer(text):
                hits.append((m.start(), m.group(1), low[m.group(1).casefold()] if ci else mp[m.group(1)]))
        hits.sort()
        return hits
    return find

def tier_of(rank, forced_low=False):
    if forced_low:
        return "P4"
    return "P1" if rank < 100 else ("P2" if rank < 400 else "P3")


def th_labels(htmldir):
    c, pg = collections.Counter(), {}
    for f in glob.glob(os.path.join(htmldir, "*.html")):
        s = open(f, encoding="utf-8", errors="ignore").read()
        m = re.search(r'<div id="mw-content-text".*', s, re.S)
        for t in re.findall(r"<th[^>]*>(.*?)</th>", m.group(0) if m else s, re.S):
            t = re.sub(r"\s+", " ", html.unescape(re.sub(r"<[^>]+>", "", t))).strip()
            if 1 < len(t) < 60 and re.search(r"[A-Za-z]", t):
                c[t] += 1
                pg.setdefault(t, os.path.basename(f)[:-5].replace("_", " "))
    return c, pg


def main(segf, termf, gamedir, htmldir, out):
    os.makedirs(os.path.join(out, "csv"), exist_ok=True)
    D = json.load(open(segf, encoding="utf-8"))
    S, P = D["segs"], D["pages"]
    rank = {t: i for i, (t, _) in enumerate(sorted(P.items(), key=lambda x: -x[1]["words"]))}
    G = load_game(gamedir)
    find_terms = load_terms(termf)

    by_sheet = collections.OrderedDict((g[0], []) for g in GROUPS)
    other = []
    for s in S:
        k = s["kind"]
        low = False
        t = min(tier_of(rank[p], low) for p in s["pages"])
        s["uu_tien"] = t
        for name, fn, _ in GROUPS:
            if fn(k):
                by_sheet[name].append(s)
                break
        else:
            other.append(s)
    if other:  # loai la chua co nhom
        by_sheet["N1_NoiDung"].extend(other)

    def row(s):
        pl = PH.findall(s["src"])
        ph_txt = "; ".join("⟦%s⟧=%s" % (k, v.replace("\n", "\\n")) for k, v in sorted(s["ph"].items(), key=lambda kv: (int(re.sub(r"\D", "", kv[0]) or 0), kv[0])))
        terms = []
        seen = set()
        for _, en_, vi_ in find_terms(PH.sub(" ", s["src"])):
            if en_.casefold() not in seen:
                seen.add(en_.casefold())
                terms.append("%s → %s" % (en_, vi_))
            if len(terms) >= 6:
                break
        gy, gid = "", ""
        if s["kind"].startswith(("param:squote", "param:quote")):
            hits = G.get(norm(s["src"]))
            if hits:
                gy, gid = hits[0][0], hits[0][1]
                if len({h[0] for h in hits}) > 1:
                    gy += "  (còn %d bản khác trong game)" % (len({h[0] for h in hits}) - 1)
        wc = s["words"]
        return {"id": s["id"], "uu_tien": s["uu_tien"], "trang": s["trang"], "muc": s["muc"], "loai": s["kind"],
                "mo_ta_loai": KIND_VI.get(s["kind"], "Trường chữ trong hộp thông tin" if s["kind"].startswith("param:infobox") else s["kind"]),
                "so_trang": len(s["pages"]), "so_lan": s["n"], "cau_truoc_EN": s["prev"], "en": s["src"], "cau_sau_EN": s["next"],
                "ma_giu_cho_nghia": ph_txt, "thuat_ngu_gap": " | ".join(terms), "goi_y_tu_game": gy, "nguon_game": gid,
                "vi_hien_tai": "", "vi_moi": "", "trang_thai_moi": "", "nguoi_dich": "", "ghi_chu_doi_dich": "",
                "so_tu_en": wc, "so_ky_tu_en": len(PH.sub("", s["src"]))}

    order_key = lambda s: (s["uu_tien"], rank[s["trang"]], s["pos"])
    sheets, stats = {}, {}
    for name, items in by_sheet.items():
        items.sort(key=order_key)
        sheets[name] = [row(s) for s in items]
        byt = collections.Counter()
        wt = collections.Counter()
        for s in items:
            byt[s["uu_tien"]] += 1
            wt[s["uu_tien"]] += s["words"]
        stats[name] = (len(items), sum(wt.values()), dict(byt), dict(wt))

    # nhan giao dien (th) tu ban render
    labels = []
    if htmldir != "-":
        c, pg = th_labels(htmldir)
        for t, n in c.most_common():
            labels.append({"id": "L" + hashlib.sha1(t.encode()).hexdigest()[:9], "en": t, "so_trang_hien": n, "vi_hien_tai": "", "vi_moi": "",
                           "trang_thai_moi": "", "nguoi_dich": "", "ghi_chu_doi_dich": "", "trang_mau": pg[t]})

    # tong quan trang
    pages = []
    cnt = collections.Counter()
    for s in S:
        for p in s["pages"]:
            cnt[p] += 1
    for t, i in sorted(rank.items(), key=lambda x: x[1]):
        pages.append({"hang": i + 1, "trang": t, "uu_tien": tier_of(i), "so_doan": cnt[t], "so_tu_EN": P[t]["words"]})
    terms_rows, _seen = [], set()
    for r in csv.DictReader(open(termf, encoding="utf-8-sig")):
        k = (r["en"], r["vi_trong_game"], r["loai"])
        if k not in _seen:
            _seen.add(k)
            terms_rows.append(r)

    # ghi CSV + XLSX
    tpl = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "README_TEMPLATE.md"), encoding="utf-8").read()
    fill = {"TONG_DOAN": len(S), "TONG_TU": sum(v[1] for v in stats.values())}
    for t in ("P1", "P2", "P3"):
        fill[t + "_TU"] = sum(v[3].get(t, 0) for v in stats.values())
        fill[t + "_DOAN"] = sum(v[2].get(t, 0) for v in stats.values())
    for name, v in stats.items():
        fill[name + "_DOAN"], fill[name + "_TU"] = v[0], v[1]
    fill["N7_DOAN"] = len(labels)
    fill["TRANG"] = len(pages)
    fill["GOI_Y_GAME"] = sum(1 for r in sheets["N3_ThoaiSuKien"] if r["goi_y_tu_game"])
    fill["THUAT_NGU"] = len(terms_rows)
    for k, v in fill.items():
        tpl = tpl.replace("{{%s}}" % k, "{:,}".format(v).replace(",", "."))
    open(os.path.join(out, "README.md"), "w", encoding="utf-8").write(tpl)
    wb = Workbook()
    ws = wb.active
    ws.title = "00_HuongDan"
    guide = tpl.split("\n")
    for i, ln in enumerate(guide[:200], 1):
        ws.cell(row=i, column=1, value=ln)
    ws.column_dimensions["A"].width = 150

    def add_sheet(title, cols, rows_, widths=None, input_cols=INPUT_COLS):
        sh = wb.create_sheet(title)
        sh.append(cols)
        for r in rows_:
            sh.append([r.get(c, "") for c in cols])
        for j, c in enumerate(cols, 1):
            cell = sh.cell(row=1, column=j)
            cell.font = Font(bold=True, color="FFFFFF")
            cell.fill = YELLOW if c in input_cols else HEAD
            if c in input_cols:
                cell.font = Font(bold=True, color="000000")
            sh.column_dimensions[get_column_letter(j)].width = (widths or {}).get(c, 14)
        sh.freeze_panes = "B2"
        sh.auto_filter.ref = sh.dimensions
        return sh
    W = {"id": 12, "uu_tien": 8, "trang": 22, "muc": 20, "loai": 18, "mo_ta_loai": 22, "cau_truoc_EN": 36, "en": 60, "cau_sau_EN": 36,
         "ma_giu_cho_nghia": 36, "thuat_ngu_gap": 34, "goi_y_tu_game": 44, "vi_hien_tai": 12, "vi_moi": 60, "trang_thai_moi": 14, "ghi_chu_doi_dich": 28}
    for name, rows_ in sheets.items():
        add_sheet(name, WORK_COLS, rows_, W)
        write_csv(os.path.join(out, "csv", name + ".csv"), WORK_COLS, rows_)
    if labels:
        lc = ["id", "en", "so_trang_hien", "trang_mau", "vi_hien_tai", "vi_moi", "trang_thai_moi", "nguoi_dich", "ghi_chu_doi_dich"]
        add_sheet("N7_NhanGiaoDien", lc, labels, {"id": 12, "en": 40, "trang_mau": 24, "vi_moi": 40})
        write_csv(os.path.join(out, "csv", "N7_NhanGiaoDien.csv"), lc, labels)
    pc = ["hang", "trang", "uu_tien", "so_doan", "so_tu_EN"]
    add_sheet("01_TongQuan_Trang", pc, pages, {"trang": 34}, set())
    write_csv(os.path.join(out, "csv", "TongQuan_Trang.csv"), pc, pages)
    tc = list(terms_rows[0].keys())
    add_sheet("ThuatNgu_GameWiki", tc, terms_rows, {"en": 30, "vi_trong_game": 30, "vi_notion": 30, "ghi_chu": 50}, set())
    write_csv(os.path.join(out, "csv", "ThuatNgu_GameWiki.csv"), tc, terms_rows)
    ph_rows = placeholder_examples(S)
    add_sheet("MaGiuCho", ["ma", "nghia", "cach_xu_ly", "vi_du_en", "vi_du_nghia"], ph_rows, {"ma": 14, "nghia": 42, "cach_xu_ly": 60, "vi_du_en": 60, "vi_du_nghia": 50}, set())
    wb.save(os.path.join(out, "BoText_StardewWiki_VI.xlsx"))
    json.dump({k: list(v) for k, v in stats.items()}, open(os.path.join(out, "_thong_ke.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    for k, v in stats.items():
        print(k, v)
    print("nhan giao dien:", len(labels), "trang:", len(pages))


def write_csv(path, cols, rows_):
    with open(path, "w", encoding="utf-8-sig", newline="") as f:
        wr = csv.DictWriter(f, fieldnames=cols, extrasaction="ignore")
        wr.writeheader()
        wr.writerows(rows_)


def placeholder_examples(S):
    ex = [
        ("⟦n⟧ … ⟦/n⟧", "Cặp mở/đóng bao quanh một đoạn chữ: in đậm ''', in nghiêng '', liên kết [[Trang|chữ hiển thị]], liên kết ngoài, thẻ HTML nhỏ",
         "GIỮ đúng cặp, dịch chữ nằm giữa. Với liên kết, phần giữa là chữ hiển thị: dịch nó, tên trang đích được hệ thống giữ nguyên tiếng Anh. Có thể đổi chỗ cặp cho hợp trật tự câu tiếng Việt nhưng không bỏ, không thêm, không lồng sai."),
        ("⟦n/⟧", "Khối đơn không dịch được: mẫu {{Price|100}}, {{Name|...}}, ảnh [[File:...]], thẻ <br>, chú thích, ký tự đặc biệt &nbsp;",
         "GIỮ nguyên dấu hiệu này ở vị trí hợp lý trong câu (có thể dịch chuyển cho đúng ngữ pháp). Không sao chép nội dung bên trong, không tự gõ lại {{...}}. Cột ma_giu_cho_nghia cho biết mỗi mã đại diện cho gì."),
    ]
    out = []
    for a, b, c in ex:
        out.append({"ma": a, "nghia": b, "cach_xu_ly": c, "vi_du_en": "", "vi_du_nghia": ""})
    seen = 0
    for s in S:
        if len(s["ph"]) >= 4 and 60 < len(s["src"]) < 200 and seen < 3:
            seen += 1
            out.append({"ma": "ví dụ", "nghia": "", "cach_xu_ly": "", "vi_du_en": s["src"],
                        "vi_du_nghia": "; ".join("⟦%s⟧=%s" % (k, v) for k, v in s["ph"].items())})
    return out


if __name__ == "__main__":
    main(*sys.argv[1:6])

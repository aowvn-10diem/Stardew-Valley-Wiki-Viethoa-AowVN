#!/usr/bin/env python3
"""Kiểm đồng bộ tên giữa text game và wiki việt hóa (game là chuẩn).

Dùng:
  python3 -I tools/dong_bo/kiem_lech.py --source <source_game> --i18n wiki/i18n \
      --snapshot wiki/dong_bo/ten_game.json --ngoai-le wiki/dong_bo/ngoai_le.json --ra <thu_muc_bao_cao> [--ghi]
  Thêm --tao-ngoai-le để ghi lại toàn bộ chỗ lệch hiện có làm mốc (chỉ dùng khi khởi tạo hoặc khi đội đã duyệt hết).

Việc làm:
 1. Dựng bảng tên game hiện tại (ten_game.py) và so với ảnh chụp lần trước (--snapshot):
    tên đổi chữ Việt, tên mới, tên bị xóa, tên đổi chữ Anh.
 2. Tên đổi chữ Việt: tìm chữ cũ trong wiki (bộ nhớ dịch tm/, titles, labels, sua_cau, sua_manh) và thay bằng chữ mới.
    Chỉ thay khi phần tiếng Anh của mục đó có chứa tên tiếng Anh tương ứng, đúng ranh giới từ, và chữ cũ không nằm
    trong một tên dài hơn (đứng sát một chữ viết hoa khác). Ca không chắc ghi vào bao cao để người xem.
    Chỉ ghi file khi có --ghi (CI dùng --ghi rồi mở PR nháp cho người duyệt).
 3. Quét lệch: mục wiki có tên tiếng Anh của game trong câu gốc nhưng bản dịch không có tên Việt của game.
    So với danh sách ngoại lệ (--ngoai-le: chỗ lệch đã ghi mốc, gồm chỗ có chủ đích và chỗ chưa xử lý) để chỉ báo chỗ lệch MỚI.
Ra: bao_cao.md, doi_ten.csv, sua_wiki.csv, lech_moi.csv, lech_tat_ca.csv, ket_qua.json. 0 token, không cần mạng.
"""
import argparse, collections, csv, hashlib, json, os, re, sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import ten_game  # noqa: E402

OK_STATUS = {"DA_DICH", "DA_LAY_TU_GAME"}
SKIP_KIND = {"param:history.2"}          # mục Lịch sử giữ tiếng Anh (TN26)
PH = re.compile(r"⟦/?\d+/?⟧")
# Tên game một chữ nhưng cũng là từ tiếng Anh thông dụng: không dùng để quét lệch (vd "Well," đầu câu thoại)
TU_THONG_DUNG = {"Well", "Forest", "Dried", "Reaching", "Legend", "Honey", "Jelly", "Juice", "Wine", "Pickles",
                 "Shorts", "Smoked", "Aged", "Secret", "Fisher", "Basic", "Prismatic"}
WORD = r"[\w'’]"


def jload(p, default=None):
    if not os.path.exists(p):
        return default
    with open(p, encoding="utf-8") as f:
        return json.load(f)


def jsave(p, obj, indent=1):
    os.makedirs(os.path.dirname(os.path.abspath(p)), exist_ok=True)
    with open(p, "w", encoding="utf-8") as f:
        f.write(json.dumps(obj, ensure_ascii=False, indent=indent) + "\n")


# ---------- tìm tên trong chuỗi ----------
def _part_of_longer(text, a, b):
    """Đúng nếu đoạn text[a:b] dính một chữ viết hoa ngay trước hoặc sau (là phần của tên dài hơn)."""
    after = text[b:b + 2]
    if len(after) == 2 and after[0] == " " and after[1].isupper():
        return True
    before = text[max(0, a - 2):a]
    if len(before) == 2 and before[1] == " " and before[0] not in " ([\"'“‘":
        m = re.search(r"(\S+) $", text[:a])
        w = PH.sub("", m.group(1)) if m else ""
        if w[:1].isupper() and not w.endswith((".", ":", "!", "?", ",", ";")):
            return True
    return False


def find_all(name, text, case=True):
    """Vị trí xuất hiện độc lập của name trong text (ranh giới từ, không thuộc tên dài hơn)."""
    if not name or not text:
        return []
    rx = re.compile(r"(?<!%s)%s(?!%s)" % (WORD, re.escape(name), WORD), 0 if case else re.I)
    return [(m.start(), m.end()) for m in rx.finditer(text) if not _part_of_longer(text, m.start(), m.end())]


def has_name(name, text):
    return bool(find_all(name, PH.sub(" ", text), case=False))


# ---------- dữ liệu wiki ----------
class Wiki:
    def __init__(self, i18n):
        self.i18n = i18n
        self.tm = {}
        tdir = os.path.join(i18n, "tm")
        for fn in sorted(os.listdir(tdir)):
            if fn.endswith(".json"):
                self.tm[fn] = jload(os.path.join(tdir, fn), {})
        self.titles = jload(os.path.join(i18n, "titles.json"), {})
        self.labels = jload(os.path.join(i18n, "labels.json"), {})
        self.sua_cau = jload(os.path.join(i18n, "sua_cau.json"), {})
        self.sua_manh = jload(os.path.join(i18n, "sua_manh.json"), {})
        self.dirty = set()

    def units(self):
        """Mọi cặp (nơi, khóa, en, vi) có thể chứa tên. Không gồm mục chưa dịch/giữ nguyên."""
        for fn, d in self.tm.items():
            for sid, r in d.items():
                if r.get("status") in OK_STATUS and r.get("kind") not in SKIP_KIND and r.get("vi"):
                    yield ("tm/" + fn, sid, r["src"], r["vi"], r.get("pages") or [])
        for nm in ("titles", "labels", "sua_cau"):
            for en, vi in getattr(self, nm).items():
                if isinstance(vi, str) and vi:
                    yield (nm + ".json", en, en, vi, [])
        for k, frags in self.sua_manh.items():
            if isinstance(frags, dict):
                for en, vi in frags.items():
                    if isinstance(vi, str) and vi:
                        yield ("sua_manh.json", k + "\u241f" + en, en, vi, [])

    def set_vi(self, where, key, new):
        if where.startswith("tm/"):
            self.tm[where[3:]][key]["vi"] = new
        elif where == "sua_manh.json":
            k, en = key.split("\u241f", 1)
            self.sua_manh[k][en] = new
        else:
            getattr(self, where[:-5])[key] = new
        self.dirty.add(where)

    def save(self):
        # Giữ đúng định dạng các công cụ wiki khác ghi ra (indent=0, không xuống dòng cuối) để diff chỉ còn dòng đổi
        for where in sorted(self.dirty):
            obj = self.tm[where[3:]] if where.startswith("tm/") else getattr(self, where[:-5])
            p = os.path.join(self.i18n, "tm", where[3:]) if where.startswith("tm/") else os.path.join(self.i18n, where)
            with open(p, "w", encoding="utf-8") as f:
                json.dump(obj, f, ensure_ascii=False, indent=0)


# ---------- 1. so ảnh chụp ----------
def diff_names(old, now):
    doi_vi, doi_en, moi, xoa = [], [], [], []
    for k, v in now.items():
        o = old.get(k)
        if o is None:
            moi.append((k, v["en"], "", v["vi"]))
        else:
            if o["en"] != v["en"]:
                doi_en.append((k, o["en"], v["en"], v["vi"]))
            if o["vi"] != v["vi"]:
                doi_vi.append((k, v["en"], o["vi"], v["vi"]))
    for k, o in old.items():
        if k not in now:
            xoa.append((k, o["en"], o["vi"], ""))
    return doi_vi, doi_en, moi, xoa


# ---------- 2. lan truyền đổi tên ----------
def propagate(wiki, doi_vi, now=None):
    sua, can_xem = [], []
    # Tên cũ vẫn là tên game của một mục khác cùng chữ EN (vd Iridium Golem mượn chuỗi
    # "Wilderness Golem"): không lan, vì câu wiki có thể đang nói về mục kia.
    con_dung = collections.defaultdict(set)
    for k2, v2 in (now or {}).items():
        con_dung[(v2["en"], v2["vi"])].add(k2)
    # tên cũ dài trước để "Cá Ma Quái" không bị bắt bởi "Cá Ma"
    for k, en, old, new in sorted(doi_vi, key=lambda r: -len(r[2])):
        if len(old) < 3 or old == new:
            continue
        khac = con_dung.get((en, old), set()) - {k}
        if khac:
            can_xem.append(("(game)", k, en, old, new, "",
                            "tên cũ vẫn là tên game của %s, không tự lan" % ", ".join(sorted(khac))))
            continue
        for where, key, src, vi, pages in list(wiki.units()):
            if old not in vi:
                continue
            hits = find_all(old, vi)
            if not hits:
                continue
            if not has_name(en, src):
                can_xem.append((where, key, en, old, new, vi, "câu tiếng Anh không có tên '%s'" % en))
                continue
            out, last = [], 0
            for a, b in hits:
                out.append(vi[last:a]); out.append(new); last = b
            out.append(vi[last:])
            nv = "".join(out)
            wiki.set_vi(where, key, nv)
            sua.append((where, key, en, old, new, vi, nv, ";".join(pages[:5])))
    return sua, can_xem


# ---------- 3. quét lệch ----------
def lint_names(now):
    by_en = collections.defaultdict(set)
    for v in now.values():
        by_en[v["en"]].add(v["vi"])
    names = {}
    for en, vis in by_en.items():
        if len(vis) != 1 or len(en) < 4 or not re.search(r"[A-Za-z]", en) or en in TU_THONG_DUNG:
            continue
        vi = next(iter(vis))
        if vi.casefold() == en.casefold():
            continue
        names[en] = vi
    return names, {en: sorted(v) for en, v in by_en.items() if len(v) > 1}


def fingerprint(*parts):
    return hashlib.sha1("\u241f".join(parts).encode("utf-8")).hexdigest()[:12]


def scan(wiki, names):
    if not names:
        return []
    rx = re.compile(r"(?<!%s)(%s)(?!%s)" % (WORD, "|".join(re.escape(n) for n in sorted(names, key=len, reverse=True)), WORD))
    out = []
    for where, key, src, vi, pages in wiki.units():
        plain = PH.sub(" ", src)
        seen = set()
        for m in rx.finditer(plain):
            en = m.group(1)
            if en in seen or _part_of_longer(plain, m.start(), m.end()):
                continue
            seen.add(en)
            gv = names[en]
            if gv.casefold() in vi.casefold():
                continue
            out.append({"ma": fingerprint(where, key, en), "noi": where, "khoa": key, "en": en, "vi_game": gv,
                        "dang_hien": vi[:300], "trang": ";".join(pages[:5])})
    return out


# ---------- ghi báo cáo ----------
def wcsv(path, head, rows):
    with open(path, "w", encoding="utf-8-sig", newline="") as f:
        w = csv.writer(f)
        w.writerow(head)
        w.writerows(rows)


def md_table(head, rows, limit):
    if not rows:
        return "_Không có._\n"
    esc = lambda s: str(s).replace("|", "\\|").replace("\n", " ")[:160]
    s = "| " + " | ".join(head) + " |\n|" + "---|" * len(head) + "\n"
    for r in rows[:limit]:
        s += "| " + " | ".join(esc(x) for x in r) + " |\n"
    if len(rows) > limit:
        s += "\n_…và %d dòng nữa (xem CSV trong artifact)._\n" % (len(rows) - limit)
    return s


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--source", required=True)
    ap.add_argument("--i18n", required=True)
    ap.add_argument("--snapshot", required=True)
    ap.add_argument("--ngoai-le", required=True)
    ap.add_argument("--ra", required=True)
    ap.add_argument("--game-ref", default="")
    ap.add_argument("--ghi", action="store_true")
    ap.add_argument("--tao-ngoai-le", action="store_true")
    a = ap.parse_args()
    os.makedirs(a.ra, exist_ok=True)

    now = ten_game.build(a.source)
    old = jload(a.snapshot)
    first = old is None
    old = old or now
    doi_vi, doi_en, moi, xoa = diff_names(old, now)

    wiki = Wiki(a.i18n)
    sua, can_xem = propagate(wiki, doi_vi, now)
    names, mo_ho = lint_names(now)
    lech = scan(wiki, names)
    base = jload(a.ngoai_le, {}) or {}
    known = set(base.get("ma", []))
    lech_moi = [r for r in lech if r["ma"] not in known]
    con = {r["ma"] for r in lech}
    da_het = sorted(known - con)

    if a.tao_ngoai_le:
        base = {"ghi_chu": "Chỗ lệch tên game/wiki đã ghi mốc: chỗ có chủ đích (link theo ngữ cảnh, bài khái niệm...) và chỗ chưa xử lý từ lần quét đầu. "
                           "Dấu vân tay = sha1(nơi|khóa|tên EN)[:12]. Sinh bằng kiem_lech.py --tao-ngoai-le.",
                "ma": sorted(con)}
        jsave(a.ngoai_le, base, indent=0)
        lech_moi, da_het = [], []
    if a.ghi:
        wiki.save()
        jsave(a.snapshot, now)
        if da_het and not a.tao_ngoai_le:      # chỗ lệch cũ đã được sửa: bỏ khỏi danh sách ngoại lệ
            base["ma"] = sorted(known & con)
            jsave(a.ngoai_le, base, indent=0)

    wcsv(os.path.join(a.ra, "doi_ten.csv"), ["loai", "khoa_game", "en_hoac_en_cu", "vi_cu_hoac_en_moi", "vi_moi"],
         [("DOI_VI",) + r for r in doi_vi] + [("DOI_EN",) + r for r in doi_en] +
         [("MOI",) + r for r in moi] + [("XOA",) + r for r in xoa])
    wcsv(os.path.join(a.ra, "sua_wiki.csv"), ["noi", "khoa", "en", "vi_cu_ten", "vi_moi_ten", "cau_cu", "cau_moi", "trang"], sua)
    wcsv(os.path.join(a.ra, "can_xem.csv"), ["noi", "khoa", "en", "vi_cu_ten", "vi_moi_ten", "cau", "ly_do"], can_xem)
    lh = ["ma", "noi", "khoa", "en", "vi_game", "dang_hien", "trang"]
    wcsv(os.path.join(a.ra, "lech_moi.csv"), lh, [[r[h] for h in lh] for r in lech_moi])
    wcsv(os.path.join(a.ra, "lech_tat_ca.csv"), lh, [[r[h] for h in lh] for r in lech])

    kq = {"game_ref": a.game_ref, "so_ten_game": len(now), "lan_dau": first,
          "doi_vi": len(doi_vi), "doi_en": len(doi_en), "ten_moi": len(moi), "ten_xoa": len(xoa),
          "sua_wiki": len(sua), "can_xem": len(can_xem), "lech_tat_ca": len(lech), "lech_moi": len(lech_moi),
          "ngoai_le_da_het": len(da_het), "ten_mo_ho": len(mo_ho), "file_wiki_doi": sorted(wiki.dirty) if a.ghi else []}
    jsave(os.path.join(a.ra, "ket_qua.json"), kq)

    md = ["# Báo cáo đồng bộ tên game và wiki", ""]
    if a.game_ref:
        md.append("Bản text game: `%s`" % a.game_ref)
        md.append("")
    md += ["| Mục | Số |", "|---|---|",
           "| Tên trong game | %d |" % len(now),
           "| Tên đổi chữ Việt từ lần trước | %d |" % len(doi_vi),
           "| Tên đổi chữ Anh (game ra bản mới) | %d |" % len(doi_en),
           "| Tên mới / bị xóa | %d / %d |" % (len(moi), len(xoa)),
           "| Chỗ wiki đã thay theo tên mới | %d |" % len(sua),
           "| Chỗ chưa chắc, cần người xem | %d |" % len(can_xem),
           "| Lệch tên MỚI (chưa có trong ngoại lệ) | %d |" % len(lech_moi),
           "| Lệch đã ghi mốc (có chủ đích hoặc chưa xử lý) | %d |" % (len(lech) - len(lech_moi)),
           "| Ngoại lệ cũ nay hết lệch | %d |" % len(da_het),
           "| Một tên tiếng Anh có nhiều tên Việt trong game | %d |" % len(mo_ho), ""]
    md += ["## Tên đổi chữ Việt trong game", "", md_table(["khóa game", "EN", "cũ", "mới"], doi_vi, 100)]
    md += ["## Wiki đã thay theo", "", md_table(["nơi", "EN", "tên cũ", "tên mới", "câu mới"],
                                                  [(r[0], r[2], r[3], r[4], r[6]) for r in sua], 60)]
    md += ["## Cần người xem", "", md_table(["nơi", "EN", "tên cũ", "tên mới", "lý do"],
                                             [(r[0], r[2], r[3], r[4], r[6]) for r in can_xem], 60)]
    md += ["## Lệch tên mới", "",
           "Câu tiếng Anh có tên của game nhưng bản dịch không dùng tên Việt của game. Sửa wiki, hoặc nếu có chủ đích "
           "(chữ theo ngữ cảnh) thì thêm mã vào `wiki/dong_bo/ngoai_le.json`.", "",
           md_table(["mã", "trang", "EN", "tên game", "đang hiện"],
                    [(r["ma"], r["trang"] or r["noi"], r["en"], r["vi_game"], r["dang_hien"]) for r in lech_moi], 80)]
    md += ["## Tên đổi chữ Anh (cần dịch lại hoặc đổi wiki gốc)", "", md_table(["khóa game", "EN cũ", "EN mới", "VI hiện tại"], doi_en, 60)]
    md += ["## Một tên tiếng Anh, nhiều tên Việt trong game", "",
           md_table(["EN", "các tên Việt"], [(e, " / ".join(v)) for e, v in sorted(mo_ho.items())], 40)]
    with open(os.path.join(a.ra, "bao_cao.md"), "w", encoding="utf-8") as f:
        f.write("\n".join(md))
    print(json.dumps(kq, ensure_ascii=False))
    return 0


if __name__ == "__main__":
    sys.exit(main())

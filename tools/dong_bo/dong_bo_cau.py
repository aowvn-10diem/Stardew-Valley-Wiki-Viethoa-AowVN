#!/usr/bin/env python3
"""Đồng bộ CÂU giữa text game và wiki việt hóa (game là chuẩn).

kiem_lech.py lo tên riêng; công cụ này lo cả câu: thoại, mô tả vật phẩm, lời lễ hội, thư, chuỗi giao diện...
Mục bộ nhớ dịch wiki (wiki/i18n/tm) nào có câu gốc tiếng Anh TRÙNG KHÍT một câu trong game thì bản dịch wiki
được đặt đúng bằng câu Việt của game.

Dùng:
  python3 -I tools/dong_bo/dong_bo_cau.py --source <source_game> --i18n wiki/i18n \
      --ngoai-le wiki/dong_bo/ngoai_le_cau.json --ra <thu_muc_bao_cao> [--ghi]

Cách ghép:
 1. Mỗi tệp game X.json có tệp tiếng Anh X.es-ES.json đi kèm (xem ten_game.py). Ghép từng chuỗi theo đường khóa.
 2. Tách câu theo dấu ngắt hộp thoại của game (#$b#, #$e#, #), bỏ mã chân dung ($h, $s, $1...).
    Chỉ lấy đoạn đã dịch (có dấu tiếng Việt và khác tiếng Anh). Mục wiki phải từ 3 chữ trở lên
    (tên riêng một hai chữ do kiem_lech.py lo). Mục wiki ghép nhiều hộp thoại liền nhau cũng được ghép lại.
 3. Đổi mã giới tính ${anh^chị}$ thành "anh/chị", @ thành [Tên người chơi] (cách wiki đang viết).
 4. Một câu tiếng Anh có nhiều bản Việt khác nhau trong game (vd thoại vợ chồng chung và thoại riêng):
    chọn bản của tệp mang tên nhân vật trùng trang wiki; vẫn không chọn được thì ghi vào xung đột, không sửa.
 5. Bỏ qua mục GIU_NGUYEN, mục Lịch sử, và mã trong --ngoai-le (chỗ đội muốn wiki khác game có chủ đích).
Chỉ ghi file khi có --ghi. Ra: bao_cao.md, sua_cau.csv, xung_dot_cau.csv, ket_qua.json. 0 token, không cần mạng.
"""
import argparse, collections, csv, glob, json, os, re

SKIP_KIND = {"param:history.2"}
SKIP_STATUS = {"GIU_NGUYEN"}
SPLIT = re.compile(r"#\$b#|#\$e#|#")
PORTRAIT = re.compile(r"\$(?:[hsulak]|\d+)\b")
VN = re.compile("[àáảãạăằắẳẵặâầấẩẫậđèéẻẽẹêềếểễệìíỉĩịòóỏõọôồốổỗộơờớởỡợùúủũụưừứửữựỳýỷỹỵ]", re.I)
# Thoại đổi xưng hô theo tim (tools/xung_ho/theo_tim.py): wiki lấy vế dưới 6 tim, trùng số đoạn với tiếng Anh
THEO_TIM = re.compile(r"^\$query PLAYER_HEARTS Current \w+ \d+#[^|]*\|", re.S)
GENDER = re.compile(r"\$\{([^}^]*)\^([^}]*)\}\$")


def load(p, default=None):
    if not os.path.exists(p):
        return default
    with open(p, encoding="utf-8-sig") as f:
        return json.load(f)


def game_pairs(source):
    """[(đường khóa, en, vi)] cho mọi chuỗi có bản tiếng Anh đi kèm."""
    out = []

    def walk(e, v, path):
        if isinstance(e, str) and isinstance(v, str):
            out.append((path, e, v))
        elif isinstance(e, dict) and isinstance(v, dict):
            for k in e:
                if k in v:
                    walk(e[k], v[k], path + "/" + str(k))
        elif isinstance(e, list) and isinstance(v, list) and len(e) == len(v):
            for i, (a, b) in enumerate(zip(e, v)):
                walk(a, b, path + "/" + str(i))

    for enp in sorted(glob.glob(os.path.join(source, "**", "*.es-ES.json"), recursive=True)):
        vip = enp[:-len(".es-ES.json")] + ".json"
        if not os.path.exists(vip):
            continue
        try:
            walk(load(enp), load(vip), os.path.relpath(vip, source).replace(os.sep, "/"))
        except (ValueError, UnicodeDecodeError):
            continue
    return out


def clean(s, en=False):
    s = PORTRAIT.sub("", s)
    s = re.sub(r"\[[0-9 ]+\]", "", s)      # mã tặng vật phẩm [123 456]
    if en:
        s = s.replace("@", "[Player]")     # wiki viết tên người chơi là [Player] / [Tên người chơi]
    return s.strip()


def conv(s):
    def g(m):
        a, b = m.group(1), m.group(2)
        if a[:1].isupper():
            b = b[:1].upper() + b[1:]
        return a + "/" + b
    return GENDER.sub(g, s).replace("@", "[Tên người chơi]").strip()


def segments(source):
    """{câu EN: {(câu Việt, đường khóa), ...}}"""
    seg = collections.defaultdict(set)
    for path, e, v in game_pairs(source):
        v = THEO_TIM.sub("", v)
        se, sv = SPLIT.split(e), SPLIT.split(v)
        if len(se) != len(sv):
            continue
        for a, b in zip(se, sv):
            a, b = clean(a, True), clean(b)
            if not a or (a == b and re.search("[A-Za-z]", a)):
                continue
            if re.search("[A-Za-z]{2}", a) and not VN.search(b):
                continue
            seg[a].add((conv(b), path))
    return seg


def compose(src, seg, pages):
    """Wiki hay ghép nhiều hộp thoại liên tiếp của game thành một câu (nối bằng dấu cách).
    Tách src thành chuỗi các câu game; trả câu Việt ghép lại, hoặc None nếu không tách hết được."""
    n = len(src)
    cuts = [i for i, ch in enumerate(src) if ch == " "] + [n]
    memo = {}

    def go(i):
        if i == n:
            return []
        if i in memo:
            return memo[i]
        memo[i] = None
        for j in sorted((c for c in cuts if c > i), reverse=True):
            c = seg.get(src[i:j])
            if not c:
                continue
            v = pick(c, pages)
            if v is None:
                continue
            rest = go(j + 1 if j < n else n)
            if rest is not None:
                memo[i] = [(v, c)] + rest
                break
        return memo[i]

    parts = go(0)
    if not parts or len(parts) < 2:
        return None, set()
    return " ".join(v for v, _ in parts), set().union(*[c for _, c in parts])


def pick(cands, pages):
    """Chọn một câu Việt cho mục wiki; None nếu không chắc."""
    vs = {v for v, _ in cands}
    if len(vs) == 1:
        return next(iter(vs))
    pages = [p for p in pages if p]
    for want in (lambda path, p: p in os.path.basename(path.split(".json")[0]),   # tệp riêng của nhân vật
                 lambda path, p: p in path):
        hit = {v for v, path in cands if any(want(path, p) for p in pages)}
        if len(hit) == 1:
            return next(iter(hit))
    return None


def wcsv(p, head, rows):
    with open(p, "w", encoding="utf-8-sig", newline="") as f:
        w = csv.writer(f)
        w.writerow(head)
        w.writerows(rows)


def table(head, rows, limit=40):
    esc = lambda s: str(s).replace("|", "\\|").replace("\n", " ")[:160]
    s = "| " + " | ".join(head) + " |\n|" + "---|" * len(head) + "\n"
    for r in rows[:limit]:
        s += "| " + " | ".join(esc(x) for x in r) + " |\n"
    if len(rows) > limit:
        s += "\n_…và %d dòng nữa (xem CSV trong artifact)._\n" % (len(rows) - limit)
    return s


def run(source, i18n, ngoai_le_path, ghi=False):
    seg = segments(source)
    skip = set((load(ngoai_le_path, {}) or {}).get("ma", []))
    tmdir = os.path.join(i18n, "tm")
    sua, xung_dot, dirty, tms = [], [], set(), {}
    for f in sorted(glob.glob(os.path.join(tmdir, "*.json"))):
        name = os.path.basename(f)
        tm = tms[name] = load(f)
        for k, u in tm.items():
            src = (u.get("src") or "").strip()
            if len(src.split()) < 3 or k in skip or u.get("status") in SKIP_STATUS or u.get("kind") in SKIP_KIND:
                continue
            cands = seg.get(src)
            if cands:
                new = pick(cands, u.get("pages") or [])
            else:
                new, cands = compose(src, seg, u.get("pages") or [])
                if new is None:
                    continue
            paths = sorted({p for _, p in cands})
            if new is None:
                xung_dot.append((name, k, src, u.get("vi", ""), " ‖ ".join(sorted({v for v, _ in cands})),
                                 ", ".join(paths[:4]), ", ".join(u.get("pages") or [])))
                continue
            if new != u.get("vi"):
                sua.append((name, k, src, u.get("vi", ""), new, ", ".join(paths[:4]), ", ".join(u.get("pages") or [])))
                u["vi"] = new
                if u.get("status") in ("", None):
                    u["status"] = "DA_LAY_TU_GAME"
                dirty.add(name)
    if ghi:
        # Cùng định dạng các công cụ wiki khác ghi ra (indent=0, không xuống dòng cuối) để diff chỉ còn dòng đổi
        for name in sorted(dirty):
            with open(os.path.join(tmdir, name), "w", encoding="utf-8") as f:
                json.dump(tms[name], f, ensure_ascii=False, indent=0)
    return sua, xung_dot, sorted(dirty)


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--source", required=True)
    ap.add_argument("--i18n", required=True)
    ap.add_argument("--ngoai-le", required=True)
    ap.add_argument("--ra", required=True)
    ap.add_argument("--game-ref", default="")
    ap.add_argument("--ghi", action="store_true")
    a = ap.parse_args()
    os.makedirs(a.ra, exist_ok=True)
    sua, xung_dot, dirty = run(a.source, a.i18n, a.ngoai_le, a.ghi)
    head = ["tep_tm", "khoa", "en", "wiki_cu", "game", "nguon_game", "trang"]
    wcsv(os.path.join(a.ra, "sua_cau.csv"), head, sua)
    wcsv(os.path.join(a.ra, "xung_dot_cau.csv"), ["tep_tm", "khoa", "en", "wiki", "cac_ban_game", "nguon_game", "trang"],
         xung_dot)
    kq = {"game_ref": a.game_ref, "sua_cau": len(sua), "xung_dot_cau": len(xung_dot),
          "file_wiki_doi": dirty if a.ghi else []}
    with open(os.path.join(a.ra, "ket_qua.json"), "w", encoding="utf-8") as f:
        f.write(json.dumps(kq, ensure_ascii=False, indent=1) + "\n")
    md = ["# Báo cáo đồng bộ câu game và wiki", ""]
    if a.game_ref:
        md += ["Bản text game: `%s`" % a.game_ref, ""]
    md += ["| Mục | Số |", "|---|---|", "| Câu wiki sửa theo game | %d |" % len(sua),
           "| Xung đột không tự chọn được (để người xem) | %d |" % len(xung_dot), ""]
    if sua:
        md += ["## Câu wiki sửa theo game", "", table(["trang", "wiki cũ", "game"], [(r[6], r[3], r[4]) for r in sua])]
    if xung_dot:
        md += ["## Xung đột", "Một câu tiếng Anh có nhiều bản Việt trong game. Chọn một bản rồi sửa game cho thống nhất, "
               "hoặc thêm mã vào `wiki/dong_bo/ngoai_le_cau.json`.", "",
               table(["mã", "trang", "các bản game"], [(r[1], r[6], r[4]) for r in xung_dot])]
    with open(os.path.join(a.ra, "bao_cao.md"), "w", encoding="utf-8") as f:
        f.write("\n".join(md) + "\n")
    print("dong_bo_cau: sua_cau=%d xung_dot_cau=%d" % (len(sua), len(xung_dot)))


if __name__ == "__main__":
    main()

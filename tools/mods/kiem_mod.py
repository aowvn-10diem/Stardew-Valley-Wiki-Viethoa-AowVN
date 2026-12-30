#!/usr/bin/env python3
"""Kiểm và cập nhật bản Việt hóa mod trong mods/<slug>/.

Dùng:
  python3 -I tools/mods/kiem_mod.py --mods mods --ra bao_cao_mod [--goc <thu_muc_goc>] [--mang] [--ghi]
                                    [--dong-goi <thu_muc_ra>] [--chi <slug>]

Mỗi mod (bỏ qua thư mục bắt đầu bằng "_"):
  mod.json          thông tin + nguồn + quyền (xem mods/_mau)
  vi.json           {khóa: tiếng Việt}
  trang_thai.json   {khóa: sha1 tiếng Anh} của bản gốc đã dịch theo
  goc/default.json  (tùy) tiếng Anh gốc; hoặc <--goc>/<slug>/default.json ngoài repo

Kiểm (khi có tiếng Anh gốc):
  THIEU     khóa có trong gốc mà vi.json chưa có         -> cần dịch
  THUA      khóa vi.json có mà gốc không còn              -> cần bỏ
  CU        tiếng Anh đổi so với lúc dịch (băm khác)      -> cần dịch lại
  TOKEN     {{token}} trong bản dịch khác bản gốc         -> LỖI, mod sẽ hiện sai
  TEN_GAME  câu gốc có tên vật phẩm/NPC của game mà bản dịch không dùng đúng tên Việt của game V4 (cảnh báo)
--mang: hỏi bản mới ở nguồn: GitHub (raw default.json) và/hoặc Nexus (cần biến môi trường NEXUS_API_KEY).
        Tải gốc mới về thư mục tạm để so; chỉ ghi vào goc/ nếu quyền cho lưu gốc và có --ghi.
--ghi:  cập nhật trang_thai.json cho khóa đã dịch mà gốc chưa đổi (chốt mốc), phien_ban_goc khi có bản mới.
--dong-goi: xuất <thu_muc_ra>/<slug>/i18n/<ten_tep> để chép vào thư mục mod (chỉ mod quyen.trang_thai=duoc_phep).
Thoát mã 1 khi có lỗi TOKEN hoặc mod.json hỏng.
"""
import argparse, hashlib, json, os, re, sys, urllib.request

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(HERE), "dong_bo"))
import kiem_lech  # noqa: E402  (dùng chung luật nhận tên của luồng đồng bộ game ↔ wiki)

TOKEN = re.compile(r"\{\{\s*([^}|\s]+)[^}]*\}\}")


def jload(p, default=None):
    if not os.path.exists(p):
        return default
    with open(p, encoding="utf-8-sig") as f:
        return json.load(f)


def jsave(p, obj):
    os.makedirs(os.path.dirname(p) or ".", exist_ok=True)
    with open(p, "w", encoding="utf-8") as f:
        json.dump(obj, f, ensure_ascii=False, indent=1, sort_keys=True)
        f.write("\n")


def h(s):
    return hashlib.sha1(s.encode("utf-8")).hexdigest()[:12]


def tokens(s):
    return sorted(TOKEN.findall(s or ""))


def strip_comments(t):
    """i18n của SMAPI cho phép chú thích // và /* */ và dấu phẩy thừa."""
    out, i, n, ins = [], 0, len(t), False
    while i < n:
        c = t[i]
        if ins:
            out.append(c)
            if c == "\\" and i + 1 < n:
                out.append(t[i + 1]); i += 2; continue
            if c == '"':
                ins = False
            i += 1
        elif c == '"':
            ins = True; out.append(c); i += 1
        elif t.startswith("//", i):
            j = t.find("\n", i); i = n if j < 0 else j
        elif t.startswith("/*", i):
            j = t.find("*/", i + 2); i = n if j < 0 else j + 2
        else:
            out.append(c); i += 1
    return re.sub(r",(\s*[}\]])", r"\1", "".join(out))


def load_i18n_text(t):
    return json.loads(strip_comments(t.lstrip("﻿")))


def load_i18n(p):
    if not p or not os.path.exists(p):
        return None
    with open(p, encoding="utf-8-sig") as f:
        return load_i18n_text(f.read())


def http_get(url, headers=None):
    req = urllib.request.Request(url, headers=dict({"User-Agent": "viet-hoa-mod-checker"}, **(headers or {})))
    with urllib.request.urlopen(req, timeout=30) as r:
        return r.read().decode("utf-8")


def check_network(meta):
    """Trả về (goc_moi | None, phien_ban_nexus | None, ghi_chu)."""
    src = meta.get("nguon") or {}
    goc, ver, notes = None, None, []
    gh, path = src.get("github"), src.get("duong_dan_i18n")
    if gh and path and "cần điền" not in path:
        url = "https://raw.githubusercontent.com/%s/%s/%s" % (gh, src.get("nhanh") or "main", path.lstrip("/"))
        try:
            goc = load_i18n_text(http_get(url))
        except Exception as e:  # noqa: BLE001
            notes.append("GitHub lỗi: %s" % e)
    nid, key = src.get("nexus_id"), os.environ.get("NEXUS_API_KEY")
    if nid and key:
        try:
            info = json.loads(http_get("https://api.nexusmods.com/v1/games/stardewvalley/mods/%d.json" % int(nid),
                                       {"apikey": key, "accept": "application/json"}))
            ver = info.get("version")
        except Exception as e:  # noqa: BLE001
            notes.append("Nexus lỗi: %s" % e)
    elif nid:
        notes.append("có Nexus ID nhưng chưa có NEXUS_API_KEY")
    return goc, ver, notes


def check_mod(slug, d, args, names):
    meta = jload(os.path.join(d, "mod.json"))
    if not isinstance(meta, dict):
        return {"slug": slug, "loi": ["mod.json thiếu hoặc hỏng"]}
    vi = jload(os.path.join(d, "vi.json"), {}) or {}
    st = jload(os.path.join(d, "trang_thai.json"), {}) or {}
    goc = load_i18n(os.path.join(d, "goc", "default.json"))
    if goc is None and args.goc:
        goc = load_i18n(os.path.join(args.goc, slug, "default.json"))
    r = {"slug": slug, "ten": meta.get("ten"), "quyen": (meta.get("quyen") or {}).get("trang_thai"),
         "loi": [], "ghi_chu": [], "THIEU": [], "THUA": [], "CU": [], "TOKEN": [], "TEN_GAME": []}
    if args.mang:
        goc_moi, ver, notes = check_network(meta)
        r["ghi_chu"] += notes
        if ver and ver != meta.get("phien_ban_goc"):
            r["ban_moi_nexus"] = ver
        if goc_moi is not None:
            goc = goc_moi
            q = meta.get("quyen") or {}
            if args.ghi and q.get("luu_goc_trong_repo") and q.get("trang_thai") == "duoc_phep":
                jsave(os.path.join(d, "goc", "default.json"), goc_moi)
    if goc is None:
        r["ghi_chu"].append("chưa có tiếng Anh gốc để so (đặt goc/default.json, --goc, hoặc điền nguồn GitHub)")
    else:
        goc = {k: v for k, v in goc.items() if isinstance(v, str)}
        for k, en in goc.items():
            if k not in vi or not vi[k]:
                r["THIEU"].append(k)
            elif k in st and st[k] != h(en):
                r["CU"].append(k)
        r["THUA"] = sorted(k for k in vi if k not in goc)
        for k in goc:
            if vi.get(k) and tokens(goc[k]) != tokens(vi[k]):
                r["TOKEN"].append(k)
            if vi.get(k):
                for en_name, vi_name in names.items():
                    if kiem_lech.has_name(en_name, goc[k]) and vi_name.casefold() not in vi[k].casefold():
                        r["TEN_GAME"].append("%s: %s → %s" % (k, en_name, vi_name))
        if args.ghi:
            new_st = dict(st)
            for k, en in goc.items():
                if vi.get(k) and k not in r["CU"]:
                    new_st[k] = h(en)
            for k in list(new_st):
                if k not in goc:
                    del new_st[k]
            if new_st != st:
                jsave(os.path.join(d, "trang_thai.json"), new_st)
            if r.get("ban_moi_nexus"):
                meta["phien_ban_goc"] = r["ban_moi_nexus"]
                jsave(os.path.join(d, "mod.json"), meta)
    if r["TOKEN"]:
        r["loi"].append("%d câu sai {{token}}" % len(r["TOKEN"]))
    if args.dong_goi and r["quyen"] == "duoc_phep" and vi:
        out = {k: v for k, v in vi.items() if v and not (goc is not None and k not in goc)}
        tep = (meta.get("dong_goi") or {}).get("ten_tep") or "default.json"
        jsave(os.path.join(args.dong_goi, slug, "i18n", tep), out)
        r["dong_goi"] = len(out)
    return r


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--mods", default="mods")
    ap.add_argument("--ra", required=True)
    ap.add_argument("--goc")
    ap.add_argument("--ten-game", default="wiki/dong_bo/ten_game.json")
    ap.add_argument("--mang", action="store_true")
    ap.add_argument("--ghi", action="store_true")
    ap.add_argument("--dong-goi")
    ap.add_argument("--chi")
    a = ap.parse_args()
    snap = jload(a.ten_game, {}) or {}
    names, _ = kiem_lech.lint_names(snap.get("ten", snap) if isinstance(snap, dict) else {})
    res = []
    for slug in sorted(os.listdir(a.mods)):
        d = os.path.join(a.mods, slug)
        if slug.startswith(("_", ".")) or not os.path.isdir(d) or (a.chi and slug != a.chi):
            continue
        res.append(check_mod(slug, d, a, names))
    os.makedirs(a.ra, exist_ok=True)
    md = ["# Kiểm bản Việt hóa mod", "", "| Mod | Quyền | Thiếu | Thừa | Cũ | Sai token | Tên game | Bản mới | Ghi chú |",
          "|---|---|---|---|---|---|---|---|---|"]
    for r in res:
        md.append("| %s | %s | %d | %d | %d | %d | %d | %s | %s |" % (
            r.get("ten") or r["slug"], r.get("quyen") or "", len(r.get("THIEU", [])), len(r.get("THUA", [])),
            len(r.get("CU", [])), len(r.get("TOKEN", [])), len(r.get("TEN_GAME", [])), r.get("ban_moi_nexus", ""),
            "; ".join(r.get("loi", []) + r.get("ghi_chu", []))))
    if not res:
        md.append("| (chưa có mod nào trong mods/) | | | | | | | | |")
    for r in res:
        for t in ("TOKEN", "CU", "THIEU", "TEN_GAME"):
            if r.get(t):
                md += ["", "## %s: %s (%d)" % (r["slug"], t, len(r[t])), ""] + ["- `%s`" % x for x in r[t][:50]]
                if len(r[t]) > 50:
                    md.append("- … còn %d, xem ket_qua.json" % (len(r[t]) - 50))
    with open(os.path.join(a.ra, "bao_cao.md"), "w", encoding="utf-8") as f:
        f.write("\n".join(md) + "\n")
    tong = {"so_mod": len(res), "loi": sum(len(r.get("loi", [])) for r in res),
            "can_lam": sum(len(r.get("THIEU", [])) + len(r.get("CU", [])) for r in res),
            "ban_moi": [r["slug"] for r in res if r.get("ban_moi_nexus")]}
    jsave(os.path.join(a.ra, "ket_qua.json"), {"tong": tong, "mod": res})
    print(json.dumps(tong, ensure_ascii=False))
    return 1 if tong["loi"] else 0


if __name__ == "__main__":
    sys.exit(main())

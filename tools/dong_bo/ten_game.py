#!/usr/bin/env python3
"""Bảng tên trong game (EN -> VI) lấy thẳng từ source/ của text game.

Dùng: python3 -I ten_game.py <thu_muc_source> [ra.json]

EN lấy từ tệp *.es-ES.json đi kèm (đã đối chiếu: trùng 100% với tiếng Anh gốc 1.6.15),
VI lấy từ tệp không hậu tố locale. Chỉ lấy tên riêng (vật phẩm, nội thất, quần áo, vũ khí,
công cụ, công trình, gói, phù phép, NPC, quái, món rạp phim, nhiệm vụ đặc biệt).
Kết quả: {"<tep>:<khoa>": {"en": ..., "vi": ...}}, sắp theo khóa để diff gọn.
Không cần mạng, không cần bản game. 0 token.
"""
import json, os, re, sys

LOCALE = re.compile(r"\.[a-z]{2}-[A-Z]{2}\.json$")

# Tệp Strings/* lấy mọi khóa (toàn là tên)
STRINGS_ALL = {"Furniture", "NPCNames", "BundleNames", "EnchantmentNames"}
# Tệp Strings/* chỉ lấy khóa tên
STRINGS_NAME_KEY = re.compile(r"(_Name|DisplayName)$")
STRINGS_SKIP_KEY = {"UI:Character_Name"}
# Tệp Data/* dạng chuỗi "a/b/.../TênHiểnThị": lấy trường cuối
DATA_LAST_FIELD = {"hats", "Boots", "Monsters"}


def load(path):
    with open(path, encoding="utf-8-sig") as f:
        return json.load(f)


def pairs(src, rel):
    """Trả (en_dict, vi_dict) của một tệp; None nếu thiếu tệp EN tham chiếu."""
    vi_p = os.path.join(src, rel + ".json")
    en_p = os.path.join(src, rel + ".es-ES.json")
    if not (os.path.exists(vi_p) and os.path.exists(en_p)):
        return None
    vi, en = load(vi_p), load(en_p)
    if not isinstance(vi, dict) or not isinstance(en, dict):
        return None
    return en, vi


def build(src):
    out = {}
    sdir = os.path.join(src, "Strings")
    for fn in sorted(os.listdir(sdir)):
        if not fn.endswith(".json") or LOCALE.search(fn):
            continue
        base = fn[:-5]
        p = pairs(src, "Strings/" + base)
        if not p:
            continue
        en, vi = p
        for k, v in vi.items():
            key = "%s:%s" % (base, k)
            if key in STRINGS_SKIP_KEY or not isinstance(v, str):
                continue
            if base in STRINGS_ALL or STRINGS_NAME_KEY.search(k):
                e = en.get(k)
                if isinstance(e, str) and e.strip() and v.strip():
                    out["Strings/" + key] = {"en": e.strip(), "vi": v.strip()}
    for base in sorted(DATA_LAST_FIELD):
        p = pairs(src, "Data/" + base)
        if not p:
            continue
        en, vi = p
        for k, v in vi.items():
            e = en.get(k)
            if not (isinstance(v, str) and isinstance(e, str)):
                continue
            ev, vv = e.split("/")[-1].strip(), v.split("/")[-1].strip()
            if ev and vv and not ev.isdigit() and not ev.startswith("[LocalizedText"):
                out["Data/%s:%s" % (base, k)] = {"en": ev, "vi": vv}
    return dict(sorted(out.items()))


def main():
    if len(sys.argv) < 2:
        print(__doc__)
        return 2
    t = build(sys.argv[1])
    s = json.dumps(t, ensure_ascii=False, indent=1) + "\n"
    if len(sys.argv) > 2:
        with open(sys.argv[2], "w", encoding="utf-8") as f:
            f.write(s)
        print("ten_game: %d tên -> %s" % (len(t), sys.argv[2]))
    else:
        sys.stdout.write(s)
    return 0


if __name__ == "__main__":
    sys.exit(main())

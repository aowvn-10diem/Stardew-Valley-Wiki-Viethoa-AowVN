#!/usr/bin/env python3
"""Kiểm phần mã lệnh nằm trong ngoặc kép của kịch bản mà validator RC2 bỏ qua.

Kịch bản Events, Festivals gọi tệp hình và nhân vật bằng tên tiếng Anh, vd
`addTemporaryActor "White Chicken" ...`, `animate "Brown Chicken" ...`. Dịch các tên này là mất hình.
Phép kiểm: với mỗi lệnh không mang lời thoại, mọi tham số phải giống hệt bản tiếng Anh (*.es-ES.json),
trừ những chỗ game thật sự hiện chữ (liệt kê ở HIEN_CHU).

Dùng: python3 tools/kiem_ma_lenh.py [thư_mục_source]   (mã thoát 1 nếu có lỗi)
"""
import json, re, sys
from pathlib import Path

# Lệnh có chữ hiện cho người chơi: chỉ so tên lệnh và tham số đầu (người nói).
HIEN_CHU = {"speak", "message", "textabovehead", "splitspeak", "spritetext", "question", "quickquestion", "end", "playertext",
            "$y", "addobject", "itemabovehead", "awardfestivalprize", "loadactors"}


def tach(s, dau="/"):
    """Tách theo dấu, bỏ qua phần trong ngoặc kép và ký tự thoát."""
    out, cur, trong, i = [], "", False, 0
    while i < len(s):
        c = s[i]
        if c == "\\" and i + 1 < len(s):
            cur += s[i:i + 2]
            i += 2
            continue
        if c == '"':
            trong = not trong
        if c == dau and not trong:
            out.append(cur)
            cur = ""
        else:
            cur += c
        i += 1
    out.append(cur)
    return out


def lenh(s):
    return [t for t in tach(s.strip(), " ") if t]


def kiem(goc):
    goc, loi, dem = Path(goc), [], 0
    for thu_muc in ("Data/Events", "Data/Festivals"):
        for p in sorted((goc / thu_muc).glob("*.json")):
            if p.name.count(".") > 1:
                continue
            anh = p.with_name(p.name[:-5] + ".es-ES.json")
            if not anh.exists():
                continue
            vi, en = (json.loads(x.read_text(encoding="utf-8-sig")) for x in (p, anh))
            for k, v in vi.items():
                e = en.get(k)
                if not isinstance(v, str) or not isinstance(e, str) or "/" not in e:
                    continue
                a, b = tach(e), tach(v)
                if len(a) != len(b):
                    loi.append((p.name, k, f"lệch số lệnh {len(a)} và {len(b)}", ""))
                    continue
                for x, y in zip(a, b):
                    m, n = lenh(x), lenh(y)
                    if not m or not re.fullmatch(r"[A-Za-z$][A-Za-z]*", m[0]):
                        continue
                    dem += 1
                    if m[0].lower() in HIEN_CHU:
                        m, n = m[:2] if m[0].lower() in ("speak", "textabovehead", "splitspeak") else m[:1], \
                               n[:2] if m[0].lower() in ("speak", "textabovehead", "splitspeak") else n[:1]
                    if m != n:
                        loi.append((p.name, k, x.strip()[:120], y.strip()[:120]))
    return loi, dem


if __name__ == "__main__":
    goc = sys.argv[1] if len(sys.argv) > 1 else Path(__file__).resolve().parent.parent / "source"
    loi, dem = kiem(goc)
    for t in loi:
        print("LỖI", *t, sep=" | ")
    print(f"Đã so {dem} lệnh, {len(loi)} lỗi mã lệnh")
    sys.exit(1 if loi else 0)

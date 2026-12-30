#!/usr/bin/env python3
"""Kiểm nhanh trước khi luồng đồng bộ tự merge (0 token, không cần mạng).

Dùng: python3 -I tools/dong_bo/kiem_truoc_merge.py --i18n wiki/i18n --goc <ref git, vd HEAD>
 - Mọi tệp JSON trong wiki/i18n và wiki/dong_bo đọc được.
 - Mục bộ nhớ dịch nào đổi bản dịch so với <goc>: bản dịch không rỗng, giữ đủ mã định dạng ⟦n⟧ như câu gốc,
   không còn mã game thô (${...}$, $h, #$b#...).
Lỗi: in ra từng mục và thoát mã 1 (luồng đồng bộ để PR mở, không merge).
"""
import argparse, collections, glob, json, os, re, subprocess, sys

PH = re.compile(r"⟦/?\d+/?⟧")
RAW = re.compile(r"\$\{[^}]*\}\$|#\$[be]#|\$(?:[hsulak]|\d+)\b")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--i18n", required=True)
    ap.add_argument("--goc", default="HEAD")
    a = ap.parse_args()
    loi = []
    for p in sorted(glob.glob(os.path.join(a.i18n, "**", "*.json"), recursive=True)) + \
            sorted(glob.glob(os.path.join(os.path.dirname(a.i18n.rstrip("/")), "dong_bo", "*.json"))):
        try:
            with open(p, encoding="utf-8") as f:
                json.load(f)
        except ValueError as e:
            loi.append("%s: JSON hỏng (%s)" % (p, e))
    doi = subprocess.run(["git", "diff", "--name-only", a.goc, "--", os.path.join(a.i18n, "tm")],
                         capture_output=True, text=True, check=True).stdout.split()
    so = 0
    for p in doi:
        if not os.path.exists(p):
            continue
        try:
            cu = json.loads(subprocess.run(["git", "show", "%s:%s" % (a.goc, p)], capture_output=True,
                                           text=True, check=True).stdout)
        except (subprocess.CalledProcessError, ValueError):
            cu = {}
        with open(p, encoding="utf-8") as f:
            moi = json.load(f)
        for k, u in moi.items():
            if cu.get(k, {}).get("vi") == u.get("vi"):
                continue
            so += 1
            vi, src = u.get("vi") or "", u.get("src") or ""
            if not vi.strip():
                loi.append("%s %s: bản dịch rỗng" % (p, k))
            if collections.Counter(PH.findall(vi)) != collections.Counter(PH.findall(src)):
                loi.append("%s %s: lệch mã định dạng ⟦n⟧" % (p, k))
            if RAW.search(vi):
                loi.append("%s %s: còn mã game thô: %s" % (p, k, vi[:80]))
    print("kiem_truoc_merge: %d mục đổi, %d lỗi" % (so, len(loi)))
    for x in loi[:200]:
        print("::error::" + x)
    sys.exit(1 if loi else 0)


if __name__ == "__main__":
    main()

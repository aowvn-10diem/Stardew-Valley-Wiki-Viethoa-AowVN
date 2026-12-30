#!/usr/bin/env python3
"""Trích text tiếng Anh từ một bản game (PC, Android, iOS, Switch) ra JSON, cùng định dạng với xnb_dump.

Dùng:
  python3 -I tools/ban_moi/trich_text.py <dau_vao> <thu_muc_ra> --nen-tang pc|android|ios|switch \
      [--game-pc <thu_muc_ban_pc_co_DLL>] [--phien-ban 1.6.16]

<dau_vao> nhận:
  - thư mục đã giải nén (thư mục cài bản PC, romfs Switch đã trích, Payload iOS...)
  - tệp .apk / .xapk / .apks / .aab / .ipa / .zip (tự mở cả APK lồng trong XAPK/APKS)
Tìm mọi tệp .xnb nằm dưới một thư mục tên "Content", lấy tài sản chữ: Strings/*, Data/*, Characters/Dialogue/*
(bỏ bản dịch có hậu tố locale như .de-DE).

Đọc được ngay bằng Python: XNB nén LZ4 hoặc không nén, kiểu Dictionary<string|int,string> và List<string>
(đa số Android/iOS). XNB nén LZX (bản PC) và kiểu Data/* riêng của game cần .NET: thêm --game-pc trỏ tới bản PC
(có Stardew Valley.dll, StardewValley.GameData.dll, MonoGame.Framework.dll) và có dotnet SDK 8 + runtime 6;
script tự build tools/text_export/xnb_dump và đọc nốt. Không có thì tài sản đó ghi vào chua_doc.txt.

Ra:
  <thu_muc_ra>/en/<tài sản>.json   text tiếng Anh (như xnb_dump; dùng thẳng cho tools/text_export/build_export.py)
  <thu_muc_ra>/dump.log             dòng "OK<TAB>tài sản<TAB>kiểu" / "ERR..."
  <thu_muc_ra>/chua_doc.txt         tài sản chưa đọc được và lý do
  <thu_muc_ra>/manifest.json        nền tảng, phiên bản, SHA256 đầu vào, số tài sản
KHÔNG commit thư mục ra (chứa văn bản gốc của game). Không gửi tệp game lên đâu cả.
"""
import argparse, hashlib, io, json, os, re, shutil, struct, subprocess, sys, tempfile, zipfile

HERE = os.path.dirname(os.path.abspath(__file__))
TOOLS = os.path.dirname(HERE)
sys.path.insert(0, TOOLS)

LOCALE = re.compile(r"\.[a-z]{2}-[A-Z]{2}$")
SCOPE = ("Strings/", "Data/", "Characters/Dialogue/")
ZIP_EXT = (".apk", ".xapk", ".apks", ".aab", ".ipa", ".zip", ".obb")


def asset_name(path):
    """'assets/Content/Strings/UI.xnb' -> 'Strings/UI' (None nếu ngoài phạm vi)."""
    p = path.replace("\\", "/")
    m = re.search(r"(?:^|/)Content/(.+)\.xnb$", p, re.I)
    if not m:
        return None
    a = m.group(1)
    if not a.startswith(SCOPE) or LOCALE.search(a):
        return None
    return a


def iter_xnb(src, tmp):
    """Sinh (tên tài sản, bytes) từ thư mục hoặc tệp nén (kể cả APK lồng)."""
    if os.path.isdir(src):
        for dp, _, fs in os.walk(src):
            for f in fs:
                full = os.path.join(dp, f)
                if f.lower().endswith(".xnb"):
                    a = asset_name(os.path.relpath(full, src))
                    if a:
                        with open(full, "rb") as fh:
                            yield a, fh.read()
                elif f.lower().endswith(ZIP_EXT):
                    yield from iter_xnb(full, tmp)
        return
    with zipfile.ZipFile(src) as z:
        for i in z.infolist():
            n = i.filename
            if n.lower().endswith(".xnb"):
                a = asset_name(n)
                if a:
                    yield a, z.read(i)
            elif n.lower().endswith(ZIP_EXT):
                inner = os.path.join(tmp, "long_%d_%s" % (abs(hash(n)) % 10 ** 8, os.path.basename(n)))
                with z.open(i) as r, open(inner, "wb") as w:
                    shutil.copyfileobj(r, w, 1 << 20)
                try:
                    yield from iter_xnb(inner, tmp)
                finally:
                    os.remove(inner)


def read_py(data):
    """Đọc XNB bằng Python. Trả (obj, kiểu) hoặc raise lý do."""
    if data[:3] != b"XNB":
        raise ValueError("không phải XNB")
    fl = data[5]
    size = struct.unpack("<I", data[6:10])[0]
    if fl & 0x80:
        raise ValueError("nén LZX (cần --game-pc)")
    if fl & 0x40:
        import lz4.block
        body = lz4.block.decompress(data[14:size], uncompressed_size=struct.unpack("<I", data[10:14])[0])
    else:
        body = data[10:size]
    from build_apk_vi import parse  # dùng chung bộ đọc đã kiểm với APK
    pr = parse(body)
    if pr is None:
        raise ValueError("kiểu dữ liệu riêng của game (cần --game-pc)")
    _, kind, _, ent = pr
    if kind == "list":
        return [v for _, v in ent], "System.Collections.Generic.List`1[System.String]"
    key_t = "System.Int32" if kind == "id" else "System.String"
    return {str(k): v for k, v in ent}, "System.Collections.Generic.Dictionary`2[%s,System.String]" % key_t


def sha256(path):
    if os.path.isdir(path):
        return ""
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""):
            h.update(b)
    return h.hexdigest()


def run_dotnet(game_pc, pending, out_en, log_lines, tmp):
    """Đọc phần còn lại bằng xnb_dump + DLL bản PC. pending: {tài sản: bytes}."""
    if not shutil.which("dotnet"):
        return {a: "không có dotnet" for a in pending}
    content = os.path.join(tmp, "Content")
    for a, data in pending.items():
        p = os.path.join(content, a + ".xnb")
        os.makedirs(os.path.dirname(p), exist_ok=True)
        with open(p, "wb") as f:
            f.write(data)
    lst = os.path.join(tmp, "assets.txt")
    with open(lst, "w") as f:
        f.write("\n".join(sorted(pending)) + "\n")
    build = os.path.join(tmp, "xnbdump")
    env = dict(os.environ, GAME_DIR=os.path.abspath(game_pc))
    r = subprocess.run(["dotnet", "build", os.path.join(TOOLS, "text_export", "xnb_dump"), "-c", "Release", "-o", build],
                       env=env, capture_output=True, text=True)
    if r.returncode:
        return {a: "build xnb_dump lỗi: " + r.stdout[-300:] for a in pending}
    r = subprocess.run(["dotnet", os.path.join(build, "XnbDump.dll"), os.path.abspath(game_pc), lst, out_en, content],
                       capture_output=True, text=True)
    fail = {}
    for line in r.stdout.splitlines():
        log_lines.append(line)
        parts = line.split("\t")
        if parts[0] == "ERR" and len(parts) > 1:
            fail[parts[1]] = "xnb_dump: " + (parts[2] if len(parts) > 2 else "")
    for a in pending:
        if a not in fail and not os.path.exists(os.path.join(out_en, a + ".json")):
            fail[a] = "xnb_dump không ghi ra"
    return fail


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("dau_vao")
    ap.add_argument("ra")
    ap.add_argument("--nen-tang", required=True, choices=["pc", "android", "ios", "switch"])
    ap.add_argument("--game-pc", default="")
    ap.add_argument("--phien-ban", default="")
    a = ap.parse_args()
    out_en = os.path.join(a.ra, "en")
    if os.path.exists(out_en):
        sys.exit("Thư mục ra đã có en/: chọn thư mục mới cho mỗi lần trích.")
    os.makedirs(out_en)
    tmp = tempfile.mkdtemp(prefix="trich_")
    log, fail, pending, seen = [], {}, {}, set()
    try:
        for asset, data in iter_xnb(a.dau_vao, tmp):
            if asset in seen:          # tài sản trùng (vd APK gốc + gói tài nguyên): lấy bản gặp đầu
                continue
            seen.add(asset)
            try:
                obj, typ = read_py(data)
            except Exception as e:  # noqa: BLE001 - ghi lý do, đọc tiếp
                if a.game_pc:
                    pending[asset] = data
                else:
                    fail[asset] = str(e)
                continue
            p = os.path.join(out_en, asset + ".json")
            os.makedirs(os.path.dirname(p), exist_ok=True)
            with open(p, "w", encoding="utf-8") as f:
                json.dump(obj, f, ensure_ascii=False, indent=2)
            log.append("OK\t%s\t%s" % (asset, typ))
        if pending:
            fail.update(run_dotnet(a.game_pc, pending, out_en, log, tmp))
    finally:
        shutil.rmtree(tmp, ignore_errors=True)
    for asset, why in sorted(fail.items()):
        log.append("ERR\t%s\t%s" % (asset, why))
    with open(os.path.join(a.ra, "dump.log"), "w", encoding="utf-8") as f:
        f.write("\n".join(sorted(set(log), key=lambda s: s.split("\t")[1] if "\t" in s else s)) + "\n")
    with open(os.path.join(a.ra, "chua_doc.txt"), "w", encoding="utf-8") as f:
        f.write("".join("%s\t%s\n" % kv for kv in sorted(fail.items())))
    ok = sum(1 for l in log if l.startswith("OK\t"))
    man = {"nen_tang": a.nen_tang, "phien_ban": a.phien_ban, "dau_vao": os.path.basename(os.path.normpath(a.dau_vao)),
           "sha256_dau_vao": sha256(a.dau_vao), "tai_san_tim_thay": len(seen), "doc_duoc": ok, "chua_doc": len(fail)}
    with open(os.path.join(a.ra, "manifest.json"), "w", encoding="utf-8") as f:
        json.dump(man, f, ensure_ascii=False, indent=1)
    print(json.dumps(man, ensure_ascii=False))
    if not seen:
        print("Không thấy tệp .xnb nào dưới thư mục Content. Kiểm lại đầu vào (Switch: cần romfs đã giải nén).", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())

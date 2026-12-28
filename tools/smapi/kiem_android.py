#!/usr/bin/env python3
"""Quét mod viết cho PC xem SMAPI Android của AowVN có nạp được không, rồi ghi MenuMod/android-mod.json cho menu MOD.

Đây là kiểm mã: cho chính bộ nạp của SMAPI viết lại DLL của mod rồi tìm lời gọi không còn trong game Android.
Không thay được việc chơi thử trên điện thoại.

  kiem_android.py thu  --game-pc <game PC> --game-android <DLL tách từ APK> --smapi <thư mục dựng SMAPI Android>
      chạy thật phần android/smapi-mod-pc trên DLL game Android
  kiem_android.py quet (như trên) --mods <thư mục, mỗi mod một thư mục con có manifest.json>
      --game-pc phải có sẵn SMAPI để biết mod nào vốn đã hỏng trên PC

Cần .NET 9 (DOTNET_ROOT hoặc dotnet trong PATH). --lam là thư mục tạm.
"""
import argparse
import collections
import datetime
import glob
import hashlib
import json
import os
import re
import shutil
import struct
import subprocess
import sys
import urllib.error
import urllib.request

HERE = os.path.dirname(os.path.abspath(__file__))
CONG_CU = os.path.join(HERE, "KiemAndroid")
BANG = os.path.join(HERE, "MenuMod", "android-mod.json")
KHO = "https://sv.aow.vn/mod/api/v1/"
# Đã xem tay: chỗ lệch mà máy quét báo không ảnh hưởng, hoặc SMAPI Android có sẵn phần sửa riêng (Android/ModFixes)
DA_XEM = {"pathoschild.contentpatcher", "spacechase0.spacecore"}


def chay(*a, **k):
    env = dict(os.environ, DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_NOLOGO="1", **k)
    r = subprocess.run(list(map(str, a)), capture_output=True, text=True, env=env)
    if r.returncode:
        sys.exit("LỖI khi chạy %s\n%s%s" % (" ".join(map(str, a)), r.stdout[-4000:], r.stderr[-4000:]))
    return r.stdout


def dotnet():
    g = os.environ.get("DOTNET_ROOT")
    return os.path.join(g, "dotnet") if g else "dotnet"


def ghep_android(a):
    """Gộp DLL game và SMAPI Android vào một thư mục, bỏ thư viện hệ thống và đánh dấu lại DLL ARM64 để .NET máy tính nạp được."""
    d = os.path.join(a.lam, "android")
    shutil.rmtree(d, ignore_errors=True)
    os.makedirs(os.path.join(d, "smapi-internal"))
    rieng = ("System.Data", "System.Net.Http.Formatting")
    for g in (a.game_android, a.smapi):
        for p in glob.glob(os.path.join(g, "*.dll")):
            t = os.path.basename(p)
            if not t.startswith("System.") or t.startswith(rieng):
                shutil.copy(p, d)
    for t in ("config", "blacklist", "metadata"):
        shutil.copy(os.path.join(a.smapi, "SMAPI.%s.json" % t), os.path.join(d, "smapi-internal", t + ".json"))
    for p in glob.glob(os.path.join(d, "*.dll")):
        with open(p, "r+b") as f:
            b = f.read(1024)
            o = struct.unpack_from("<I", b, 60)[0] + 4
            if struct.unpack_from("<H", b, o)[0] == 0xAA64:
                f.seek(o)
                f.write(struct.pack("<H", 0x8664))
    return d


def quet(a, game, mods, ra, so=None, **env):
    out = chay(dotnet(), os.path.join(a.lam, "cong-cu", "KiemAndroid.dll"), game, mods, ra, *([so] if so else []), **env)
    with open(ra, encoding="utf-8") as f:
        return json.load(f), out


def hong(v):
    return bool(v["hong"] or (v["loi"] and "BadImage" not in v["loi"]))


def lech(v):
    """Chỗ mod sẽ không đúng như trên PC. Gọi thành phần nội bộ của SMAPI thì không tính: mod làm vậy đã tự xin quyền."""
    return v["va"] + v["may"] + [x for x in v["thieu"] if not x.startswith("KHONG CONG KHAI")]


def doc_manifest(p):
    with open(p, encoding="utf-8-sig") as f:
        s = f.read()
    # manifest của mod hay có chú thích và dấu phẩy thừa
    s = re.sub(r'("(?:\\.|[^"\\])*")|//[^\n]*|/\*.*?\*/', lambda m: m.group(1) or "", s, flags=re.S)
    m = json.loads(re.sub(r",(\s*[}\]])", r"\1", s), strict=False)
    return {k.lower(): v for k, v in m.items()}




def khoa_trang(ds):
    """{mã mod: khóa trang trong kho mod ("nexus-1915")}, để danh sách Tải mod cũng có nhãn."""
    nhom, ra = {}, {}
    for ma in ds:
        h = hashlib.sha1(ma.encode()).hexdigest()[:2]
        if h not in nhom:
            try:
                yeu_cau = urllib.request.Request(KHO + "tai/%s.json" % h, headers={"User-Agent": "kiem-android"})
                nhom[h] = json.load(urllib.request.urlopen(yeu_cau, timeout=60))
            except urllib.error.HTTPError as e:
                if e.code != 404:
                    raise
                nhom[h] = {}
        k = (nhom[h].get(ma) or {}).get("k")
        if k:
            ra[ma] = k
    return ra


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("viec", choices=["thu", "quet"])
    for t in ("--game-pc", "--game-android", "--smapi"):
        p.add_argument(t, required=True)
    p.add_argument("--mods")
    p.add_argument("--ban", help="số bản SMAPI Android, ghi vào bảng")
    p.add_argument("--lam", default="/tmp/kiem-android")
    p.add_argument("--ra", default=BANG)
    a = p.parse_args()
    a.lam = os.path.abspath(a.lam)
    os.makedirs(a.lam, exist_ok=True)
    chay(dotnet(), "build", CONG_CU, "-c", "Release", "-v", "q", "-p:WarningLevel=0", "-p:Cecil=" + os.path.abspath(os.path.join(a.smapi, "Mono.Cecil.dll")),
         "-p:BaseIntermediateOutputPath=" + os.path.join(a.lam, "obj", ""), "-o", os.path.join(a.lam, "cong-cu"))
    pc = os.path.join(os.path.abspath(a.game_pc), "Stardew Valley.dll")
    android = ghep_android(a)

    if a.viec == "thu":
        mod = os.path.join(a.lam, "mod-thu", "ThuPc")
        shutil.rmtree(os.path.dirname(mod), ignore_errors=True)
        chay(dotnet(), "build", os.path.join(CONG_CU, "ModThu"), "-v", "q", "-p:Game=" + os.path.abspath(a.game_pc),
             "-p:BaseIntermediateOutputPath=" + os.path.join(a.lam, "obj-thu", ""), "-o", os.path.join(a.lam, "mod-thu-ra"))
        os.makedirs(mod)
        shutil.copy(os.path.join(a.lam, "mod-thu-ra", "ThuPc.dll"), mod)
        kq, out = quet(a, android, os.path.dirname(mod), os.path.join(a.lam, "thu.json"), pc, THU_PC="1")
        print(out)
        if "TAT CA DAT" not in out or any(hong(v) or v["thieu"] for v in kq.values()):
            sys.exit("LỖI: phần thay thế cho mod PC chưa đúng.\n%s" % json.dumps(kq, ensure_ascii=False, indent=1))
        return

    if not a.mods:
        p.error("quet cần --mods")
    kq, _ = quet(a, android, a.mods, os.path.join(a.lam, "android.json"), pc)
    goc, _ = quet(a, os.path.abspath(a.game_pc), a.mods, os.path.join(a.lam, "pc.json"))
    theo, dem, bang = collections.defaultdict(list), collections.Counter(), {}
    for k, v in kq.items():
        theo[k.split("/")[0]].append((k, v))
    for thu_muc, ds in sorted(theo.items()):
        mf = [doc_manifest(x) for x in glob.glob(os.path.join(glob.escape(a.mods), glob.escape(thu_muc), "**", "manifest.json"), recursive=True)]
        chinh = next((m for m in mf if m.get("entrydll")), None)
        if not chinh:
            continue
        ma = chinh["uniqueid"].strip().lower()
        if any(hong(v) for _, v in ds):
            loai = "cu" if any(hong(goc[k]) for k, v in ds if k in goc) else "khong"
        else:
            loai = "mot_phan" if ma not in DA_XEM and any(lech(v) for _, v in ds) else "chay"
        bang[ma] = [loai, str(chinh.get("version") or "")]
        dem[loai] += 1
    khoa = khoa_trang(sorted(bang))
    # một trang có nhiều mod thì lấy nhãn xấu nhất
    xau = {}
    for ma, k in khoa.items():
        xau[k] = max(xau.get(k, "chay"), bang[ma][0], key=["chay", "mot_phan", "khong", "cu"].index)
    for ma, k in khoa.items():
        if bang[ma][0] == xau[k]:
            bang[ma].append(k)
    with open(a.ra, "w", encoding="utf-8", newline="\n") as f:
        dong = ",\n".join("    %s: %s" % (json.dumps(k), json.dumps(v)) for k, v in sorted(bang.items()))
        f.write('{\n  "smapi": %s,\n  "ngay": "%s",\n  "mod": {\n%s\n  }\n}\n' % (json.dumps(a.ban or ""), datetime.date.today(), dong))
    print("%d mod: %s" % (len(bang), dict(dem)))


if __name__ == "__main__":
    main()

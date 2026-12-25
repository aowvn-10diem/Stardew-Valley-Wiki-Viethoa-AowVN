#!/usr/bin/env python3
"""Gắn thẳng SMAPI việt hóa vào game: mở game lên là có SMAPI và menu MOD.

  python3 -I tools/smapi/tich_hop.py pc --game <thư mục game PC đã việt hóa> --smapi <zip của `va_smapi.py xuat pc`> --ra <thư mục mới>
  python3 -I tools/smapi/tich_hop.py android --apk <APK đã việt hóa> --lam <thư mục làm việc> --ra <tệp .apk mới>

PC và Android dùng hai SMAPI khác nhau: PC là bản chính thức, Android là nhánh của NRTnarathip dựng từ mã nguồn.
Android cần: .NET SDK 9.0.312 + workload android có gói chạy Mono 9.0.14 (đúng số này), Android SDK 35, JDK 17;
chỉ đường bằng DOTNET_ROOT, ANDROID_HOME, JAVA_HOME. Chạy lại cùng --lam thì dùng tiếp mã nguồn đã tải.

Kết quả có chứa game nên chỉ để thử nội bộ, không đưa lên GitHub, không phát tán.
"""
import argparse, glob, hashlib, io, json, os, re, shutil, subprocess, sys, zipfile

HERE = os.path.dirname(os.path.abspath(__file__))
CHU = os.path.join(os.path.dirname(os.path.dirname(HERE)), "mods", "smapi")
EXE = "Stardew Valley.exe"
EXE_GOC = "Stardew Valley - khong mod.exe"


def doi_exe(b):
    """Tệp .exe của game chỉ là vỏ gọi 'Stardew Valley.dll'. Đổi tên DLL nó gọi sang SMAPI, giữ nguyên biểu tượng game."""
    cu, moi = b"Stardew Valley.dll", b"StardewModdingAPI.dll"
    o = cu + b"\0" * (len(moi) - len(cu) + 1)
    if b.count(o) != 1:
        sys.exit("LỖI: %s có cấu trúc lạ, không tìm thấy đúng một chỗ ghi tên DLL." % EXE)
    b = bytearray(b.replace(o, moi + b"\0"))
    # SMAPI cần cửa sổ console (thiếu là lỗi ngay lúc đặt tiêu đề), nên đổi loại chương trình từ GUI (2) sang console (3).
    pe = int.from_bytes(b[0x3C:0x40], "little")
    if b[pe:pe + 4] != b"PE\0\0" or b[pe + 24 + 68] != 2:
        sys.exit("LỖI: %s không phải chương trình GUI như dự kiến." % EXE)
    b[pe + 24 + 68] = 3
    return bytes(b)


def tinh_lai_hash(content):
    """SMAPI so MD5 từng XNB với ContentHashes.json; tệp việt hóa lệch thì nó báo game bị sửa. Trả về số mục đã đổi."""
    p = os.path.join(content, "ContentHashes.json")
    with open(p, encoding="utf-8-sig") as f:
        d = json.load(f)
    doi = 0
    for k in d:
        t = os.path.join(content, *k.replace("\\", "/").split("/"))
        if os.path.exists(t):
            with open(t, "rb") as f:
                h = hashlib.md5(f.read()).hexdigest().upper()
            if h != d[k]:
                d[k] = h
                doi += 1
    with open(p, "w", encoding="utf-8") as f:
        json.dump(d, f, ensure_ascii=False, separators=(",", ":"))
    return doi


def pc(a):
    if os.path.exists(a.ra):
        sys.exit("LỖI: %s đã có, hãy chọn thư mục mới." % a.ra)
    if os.path.exists(os.path.join(a.game, "StardewModdingAPI.dll")):
        sys.exit("LỖI: thư mục game đã có SMAPI, hãy dùng bản chưa cài.")
    shutil.copytree(a.game, a.ra)
    with zipfile.ZipFile(a.smapi) as z:
        dat = next(i for i in z.namelist() if i.endswith("internal/windows/install.dat"))
        with zipfile.ZipFile(io.BytesIO(z.read(dat))) as y:
            if not any(i.endswith("AowVN.MenuMod.dll") for i in y.namelist()):
                sys.exit("LỖI: gói SMAPI không kèm menu MOD.")
            y.extractall(a.ra)
    v = lambda *t: os.path.join(a.ra, *t)
    shutil.copy2(v("Stardew Valley.deps.json"), v("StardewModdingAPI.deps.json"))  # trình cài SMAPI cũng làm vậy
    os.rename(v(EXE), v(EXE_GOC))
    with open(v(EXE_GOC), "rb") as f, open(v(EXE), "wb") as g:
        g.write(doi_exe(f.read()))
    open(v("smapi-internal", "aowvn-tich-hop"), "w").close()  # Dich.cs thấy tệp này thì thu nhỏ cửa sổ console
    print("Đã tính lại %d mục trong ContentHashes.json" % tinh_lai_hash(v("Content")))
    with open(v("DOC_TRUOC.txt"), "w", encoding="utf-8-sig", newline="\r\n") as f:
        f.write(DOC_PC)
    print("->", a.ra)


DOC_PC = """Stardew Valley 1.6.15 (PC) việt hóa, đã gắn sẵn SMAPI 4.5.2 và menu MOD.
Chỉ dùng nội bộ để thử, không phát tán.

Chơi: giải nén cả thư mục rồi chạy "Stardew Valley.exe". Nút MOD ở góc màn hình chính.
Tải mod: bấm nút MOD, chọn "Tải mod", rồi mở lại game. Mod phải có trước thì game tự kéo về.
Cài mod tay: chép thư mục mod vào thư mục Mods, mở lại game.
Cửa sổ đen của SMAPI tự thu xuống thanh tác vụ. Đừng đóng nó, đóng là game tắt theo.
Game không lên: bấm cửa sổ đen ở thanh tác vụ để đọc lỗi.
Chơi không mod: chạy "Stardew Valley - khong mod.exe".
File lưu dùng chung với bản game khác trên máy (%AppData%\\StardewValley), nên sao lưu thư mục đó trước khi thử.
"""


# ---------------------------------------------------------------- Android

NGUON = {  # mã nguồn gốc, ghim đúng commit; phần AowVN sửa nằm ở android/launcher.patch (GPL-3.0 như bản gốc)
    "launcher": ("https://github.com/NRTnarathip/SMAPILoader", "09ba36e90948c79bd43a2030c28a9016a13438e4"),
    "smapi": ("https://github.com/NRTnarathip/SMAPI-Android-1.6", "19124944b09267edad2f2a636d586e67c2779ada"),
}
BAN_GAME = "1.6.15.3"
TEP_MENU = ("AowVN.MenuMod.dll", "manifest.json", "SharpCompress.dll", "SharpCompress-LICENSE.txt")  # như va_smapi.py
MONO = "9.0.14"  # libmonosgen sửa sẵn của launcher chỉ khớp đúng bản này, lệch là app văng lúc mở


def chay(*a, **k):
    r = subprocess.run([str(x) for x in a], capture_output=True, text=True, encoding="utf-8", errors="replace", **k)
    if r.returncode:
        sys.exit("LỖI khi chạy %s\n%s%s" % (" ".join(map(str, a)), r.stdout[-4000:], r.stderr[-4000:]))
    return r.stdout


def lay_nguon(lam, tu):
    for ten, (url, commit) in NGUON.items():
        d = os.path.join(lam, ten)
        if not os.path.isdir(os.path.join(d, ".git")):
            chay("git", "init", "-q", d)
        if subprocess.run(["git", "-C", d, "cat-file", "-e", commit + "^{tree}"], capture_output=True).returncode:
            chay("git", "-C", d, "fetch", "-q", "--depth", "1", os.path.join(tu, ten) if tu else url, commit)
        chay("git", "-C", d, "checkout", "-q", "-f", commit)
        chay("git", "-C", d, "clean", "-q", "-fd")
    chay("git", "-C", os.path.join(lam, "launcher"), "apply", "--binary", os.path.join(HERE, "android", "launcher.patch"))


def thay_chu(goc, bang):
    """Thay nguyên chuỗi C# "..." bằng bản dịch. Không thấy là dừng, để biết mã gốc đã đổi câu."""
    n = 0
    for tep, cau in bang.items():
        p = os.path.join(goc, *tep.split("/"))
        with open(p, encoding="utf-8", newline="") as f:
            s = f.read()
        thay = {'"%s"' % en: '"%s"' % vi for en, vi in cau.items()}
        thieu = [x for x in thay if x not in s]
        if thieu:
            sys.exit("LỖI: %s không còn câu %s" % (tep, thieu))
        # thay một lượt để câu dịch của câu này không bị câu khác thay tiếp
        s = re.sub("|".join(re.escape(x) for x in sorted(thay, key=len, reverse=True)), lambda m: thay[m.group()], s)
        with open(p, "w", encoding="utf-8", newline="") as f:
            f.write(s)
        n += len(thay)
    return n


def zip_moi(p, muc):
    with zipfile.ZipFile(p, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for ten, d in sorted(muc.items()):
            z.writestr(zipfile.ZipInfo(ten, (2026, 1, 1, 0, 0, 0)), d, zipfile.ZIP_DEFLATED)


def doc_byte(*t):
    with open(os.path.join(*t), "rb") as f:
        return f.read()


def dong_smapi(bin_, src):
    """Cùng bố cục với công cụ PackSMAPIZip của bản gốc; chữ menu thay bằng tiếng Việt."""
    txt = b"".join(doc_byte(p) for p in glob.glob(os.path.join(src, "SMAPI", "Constants*.cs"))).decode("utf-8-sig", "ignore")
    so = {t: re.search(t + r'\s*=\s*"?([\d.]+)"?;', txt) for t in ("RawApiVersion", "AndroidPatchNumber")}
    if not all(so.values()):
        sys.exit("LỖI: không đọc được số bản SMAPI Android.")
    ban = so["RawApiVersion"][1] + "." + so["AndroidPatchNumber"][1]
    g = "SMAPI-Android-%s/" % ban
    # VdfConverter chỉ được dùng khi dựng trên Windows (dò thư mục Steam), dựng trên Linux thì không DLL nào gọi tới
    can = [t for t in doc_byte(src, "PackSMAPIZip", "dependencies.txt").decode("utf-8-sig").split() if t != "VdfConverter.dll"]
    muc = {g + t: doc_byte(bin_, t) for t in can}
    if any(b"VdfConverter" in d for d in muc.values()):
        sys.exit("LỖI: SMAPI có gọi VdfConverter.dll, cần kèm tệp này.")
    for t in ("config", "blacklist", "metadata"):
        muc[g + "smapi-internal/%s.json" % t] = doc_byte(bin_, "SMAPI.%s.json" % t)
    for p in glob.glob(os.path.join(bin_, "i18n", "*.json")):
        muc[g + "smapi-internal/i18n/" + os.path.basename(p)] = doc_byte(p)
    # game việt hóa thay vào ngôn ngữ mặc định (en), nên chữ Việt phải nằm ở default.json
    vi = doc_byte(CHU, "vi.json")
    khoa = lambda b: set(re.findall(rb'^\s*"([^"]+)"\s*:', b, re.M))  # tệp gốc có chú thích /* */ nên không đọc bằng json được
    if khoa(muc[g + "smapi-internal/i18n/default.json"]) != khoa(vi):
        sys.exit("LỖI: mods/smapi/vi.json lệch khóa với SMAPI Android.")
    muc[g + "smapi-internal/i18n/default.json"] = vi
    muc[g + ".smapi/settings.json"] = json.dumps({
        "Adb": False, "SkipIntro": False, "NoMods": False, "JoystickTextureStyle": "",
        "RewriteCache": {"Enabled": True, "MaxSizeBytes": 512 << 20}, "DisabledMods": []}, indent=2).encode()
    return ban, muc


def android(a):
    dn, sdk, java = (os.environ.get(x) or sys.exit("LỖI: chưa đặt " + x) for x in ("DOTNET_ROOT", "ANDROID_HOME", "JAVA_HOME"))
    dotnet, bt = os.path.join(dn, "dotnet"), os.path.join(sdk, "build-tools", "35.0.0")
    lam, ra = os.path.abspath(a.lam), os.path.abspath(a.ra)
    if os.path.exists(ra):
        sys.exit("LỖI: %s đã có, hãy chọn tên khác." % ra)
    m = re.search(r"versionName='([^']+)'", chay(os.path.join(bt, "aapt2"), "dump", "badging", a.apk))
    if m.group(1) != BAN_GAME:
        sys.exit("LỖI: APK là bản %s, công cụ này làm cho %s." % (m.group(1), BAN_GAME))
    mono = os.path.join(dn, "packs", "Microsoft.NETCore.App.Runtime.Mono.android-arm64", MONO, "runtimes", "android-arm64", "native", "libmonosgen-2.0.so")
    if not os.path.exists(mono):
        sys.exit("LỖI: thiếu gói chạy Mono %s trong %s" % (MONO, dn))
    os.makedirs(lam, exist_ok=True)
    env = dict(os.environ, DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_NOLOGO="1")
    opt = ["-c", "Release", "-v", "q", "-p:WarningLevel=0", "-p:AndroidSdkDirectory=" + sdk, "-p:JavaSdkDirectory=" + java]
    v = lambda *t: os.path.join(lam, *t)

    print("1/5 Lấy mã nguồn, áp phần sửa và chữ Việt", flush=True)
    lay_nguon(lam, a.nguon)
    with open(os.path.join(CHU, "android.vi.json"), encoding="utf-8") as f:
        chu = json.load(f)
    print("   thay %d câu" % (thay_chu(v("launcher", "Launcher"), chu["launcher"]) + thay_chu(v("smapi", "src", "SMAPI"), chu["smapi"])))

    print("2/5 Tách DLL game khỏi APK", flush=True)
    dll = v("Assemblies-" + BAN_GAME)
    shutil.rmtree(dll, ignore_errors=True)
    shutil.copytree(os.path.join(HERE, "android", "TachDll"), v("TachDll"), dirs_exist_ok=True)
    chay(dotnet, "build", v("TachDll"), "-c", "Release", "-v", "q", "-p:Launcher=" + v("launcher"), "-o", v("TachDll", "ra"), env=env)
    print("   " + chay(dotnet, v("TachDll", "ra", "TachDll.dll"), a.apk, dll, env=env).strip().splitlines()[-1])

    print("3/5 Dựng SMAPI Android và menu MOD", flush=True)
    src = v("smapi", "src")
    chay(dotnet, "build", os.path.join(src, "SMAPI", "SMAPI.csproj"), *opt[2:], "-c", "Android", "-p:Platform=ARM64", "-p:BuildType=Release", env=env)
    bin_ = os.path.join(src, "SMAPI", "bin", "ARM64", "Android")
    ban, muc = dong_smapi(bin_, src)
    shutil.rmtree(v("MenuMod"), ignore_errors=True)
    shutil.copytree(os.path.join(HERE, "MenuMod"), v("MenuMod"), ignore=shutil.ignore_patterns("bin", "obj"))
    chay(dotnet, "build", v("MenuMod"), *opt, "-p:MayAndroid=1", "-p:Game=" + dll, "-p:Smapi=" + bin_, "-p:Harmony=" + v("launcher", "SharedLibs"), "-o", v("MenuMod", "ra"), env=env)
    cfg = [k for k in muc if k.endswith("smapi-internal/config.json")][0]
    muc[cfg], so = re.subn(rb'("SMAPI\.SaveBackup")(\s*\])', rb'\1,\n        "AowVN.MenuMod"\2', muc[cfg])  # khỏi báo thiếu khóa cập nhật
    if so != 1:
        sys.exit("LỖI: config.json của SMAPI Android đã đổi cấu trúc.")
    zip_moi(v("smapi.zip"), muc)
    zip_moi(v("mods.zip"), {"AowVN.MenuMod/" + t: doc_byte(v("MenuMod", "ra", t)) for t in TEP_MENU})
    zip_moi(v("game.zip"), {t: doc_byte(dll, t) for t in os.listdir(dll)})

    print("4/5 Dựng vỏ app (SMAPI %s)" % ban, flush=True)
    shutil.copy2(v("launcher", "SharedLibs", "native", "arm64-v8a", "libmonosgen-2.0.so"), mono)
    shutil.rmtree(v("launcher", "Launcher", "bin"), ignore_errors=True)
    chay(dotnet, "build", v("launcher", "Launcher", "Launcher.csproj"), *opt, "-p:ApplicationDisplayVersion=%s-smapi%s" % (BAN_GAME, ban), env=env)
    vo = glob.glob(v("launcher", "Launcher", "bin", "Release", "net9.0-android", "com.aowvn.stardewvalley.apk"))[0]

    print("5/5 Gộp dữ liệu game, căn lề, ký", flush=True)
    tam = v("tam.apk")
    shutil.copyfile(vo, tam)
    with zipfile.ZipFile(a.apk) as g, zipfile.ZipFile(tam, "a", allowZip64=False) as o:
        for t in ("game.zip", "smapi.zip", "mods.zip"):
            o.writestr(zipfile.ZipInfo("assets/aowvn/" + t, (1981, 1, 1, 0, 0, 0)), doc_byte(v(t)))
        for i in g.infolist():
            if i.filename.startswith("assets/Content/") and not i.is_dir():
                o.writestr(zipfile.ZipInfo(i.filename, (1981, 1, 1, 0, 0, 0)), g.read(i), i.compress_type)
    chay(os.path.join(bt, "zipalign"), "-f", "-P", "16", "4", tam, v("can.apk"))
    os.remove(tam)
    # Mặc định ký bằng khóa thử công khai có sẵn trong mã nguồn launcher: ai cũng ký được như vậy, nên bản này không lấy được mod nền ở máy phát.
    # Bản phát hành phải dùng khóa riêng của AowVN và giữ mãi khóa đó, đổi khóa là người chơi phải gỡ ra cài lại.
    if a.khoa_ky and "AOWVN_KS_PASS" not in os.environ:
        sys.exit("LỖI: đặt mật khẩu của %s vào biến AOWVN_KS_PASS." % a.khoa_ky)
    khoa = ("--ks", os.path.abspath(a.khoa_ky), "--ks-pass", "env:AOWVN_KS_PASS") if a.khoa_ky else ("--ks", v("launcher", "Launcher", "debug.keystore"), "--ks-pass", "pass:android")
    chay(os.path.join(bt, "apksigner"), "sign", "--v4-signing-enabled", "false", *khoa, "--out", v("ky.apk"), v("can.apk"), env=dict(env, PATH=os.path.join(java, "bin") + os.pathsep + env["PATH"]))
    os.remove(v("can.apk"))
    kiem_apk(v("ky.apk"), a.apk, bt, dict(env, PATH=os.path.join(java, "bin") + os.pathsep + env["PATH"]))
    # gộp DLL đúng thứ tự vỏ app làm trên máy (game, vỏ app, SMAPI) rồi kiểm các bên gọi nhau có khớp không
    tach, gop = v("TachDll", "ra", "TachDll.dll"), v("gop")
    shutil.rmtree(gop, ignore_errors=True)
    shutil.copytree(dll, gop)
    chay(dotnet, tach, v("ky.apk"), v("gop_vo"), env=env)
    shutil.copytree(v("gop_vo"), gop, dirs_exist_ok=True)
    shutil.rmtree(v("gop_vo"))
    for t, d in list(muc.items()) + [(t, doc_byte(v("MenuMod", "ra", t))) for t in TEP_MENU]:
        if t.endswith(".dll"):
            with open(os.path.join(gop, os.path.basename(t)), "wb") as f:
                f.write(d)
    print("   kiểm: " + chay(dotnet, tach, "--kiem", gop, "SMAPIGameLoader.dll", "StardewModdingAPI.dll", "SMAPI.Toolkit.dll", "AowVN.MenuMod.dll", "SharpCompress.dll", "StardewValley.dll", "MonoGame.Framework.dll", "0Harmony.dll", env=env).strip())
    os.makedirs(os.path.dirname(ra), exist_ok=True)
    shutil.move(v("ky.apk"), ra)
    print("-> %s  %.0f MB  sha256 %s" % (ra, os.path.getsize(ra) / 1e6, hashlib.sha256(doc_byte(ra)).hexdigest()))


def kiem_apk(p, goc, bt, env):
    chay(os.path.join(bt, "zipalign"), "-c", "-P", "16", "4", p)
    ky = re.search(r"SHA-256 digest: ([0-9a-f]{64})", chay(os.path.join(bt, "apksigner"), "verify", "--print-certs", p, env=env))
    print("   chứng thư ký (CHUNG_THU ở kho-mod/may-phat/wrangler.jsonc): " + ky[1])
    with zipfile.ZipFile(p) as z, zipfile.ZipFile(goc) as g:
        crc = lambda y: {i.filename: i.CRC for i in y.infolist() if i.filename.startswith("assets/Content/") and not i.is_dir()}
        if crc(z) != crc(g):
            sys.exit("LỖI: dữ liệu game trong APK mới khác APK việt hóa.")
        thieu = {"assets/aowvn/game.zip", "assets/aowvn/smapi.zip", "assets/aowvn/mods.zip", "classes.dex", "lib/arm64-v8a/libmonosgen-2.0.so"} - set(z.namelist())
        if thieu or len(z.namelist()) != len(set(z.namelist())):
            sys.exit("LỖI: APK thiếu hoặc trùng mục: %s" % thieu)
        print("   kiểm: %d tệp dữ liệu game trùng khít, chữ ký và căn lề đạt" % len(crc(z)))


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    s = ap.add_subparsers(dest="viec", required=True)
    p = s.add_parser("pc")
    p.add_argument("--game", required=True)
    p.add_argument("--smapi", required=True)
    p.add_argument("--ra", required=True)
    p = s.add_parser("android")
    p.add_argument("--apk", required=True, help="APK việt hóa 1.6.15.3 một tệp")
    p.add_argument("--lam", required=True, help="thư mục làm việc, khoảng 3 GB")
    p.add_argument("--ra", required=True)
    p.add_argument("--khoa-ky", help="keystore riêng của AowVN để phát hành, mật khẩu ở biến AOWVN_KS_PASS")
    p.add_argument("--nguon", help="thư mục có sẵn hai bản git 'launcher' và 'smapi', khỏi tải lại")
    a = ap.parse_args()
    {"pc": pc, "android": android}[a.viec](a)


if __name__ == "__main__":
    main()

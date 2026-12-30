#!/usr/bin/env python3
"""Gắn thẳng SMAPI việt hóa vào game: mở game lên là có SMAPI và menu MOD.

  python3 -I tools/smapi/tich_hop.py pc --game <thư mục game PC đã việt hóa> --smapi <zip của `va_smapi.py xuat pc`> --ra <thư mục mới>
  python3 -I tools/smapi/tich_hop.py android --apk <APK đã việt hóa> --lam <thư mục làm việc> --ra <tệp .apk mới>
  python3 -I tools/smapi/tich_hop.py ios --game <thư mục game PC đã việt hóa> --smapi <zip của xuat pc> --ipa <IPA của `va_smapi.py xuat ios`> --ra <tệp .ipa mới>

PC và iOS cần .NET SDK để dựng.
PC và Android dùng hai SMAPI khác nhau: PC là bản chính thức, Android là nhánh của NRTnarathip dựng từ mã nguồn.
iOS chạy dữ liệu bản PC trong Garden Launcher (đã có SMAPI cho iOS), người cài tự ký IPA bằng Sideloadly, SideStore, TrollStore.
Android cần: .NET SDK 9.0.312 + workload android có gói chạy Mono 9.0.14 (đúng số này), Android SDK 35, JDK 17;
chỉ đường bằng DOTNET_ROOT, ANDROID_HOME, JAVA_HOME. Chạy lại cùng --lam thì dùng tiếp mã nguồn đã tải.

Kết quả có chứa game nên chỉ để thử nội bộ, không đưa lên GitHub, không phát tán.
"""
import argparse, glob, hashlib, io, json, os, plistlib, re, shutil, subprocess, sys, tempfile, time, zipfile

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)  # python3 -I không tự thêm
import va_launcher_ios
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


def dau_xnb(b, n=600):
    """n byte đầu của XNB sau khi giải nén LZ4. Trả None nếu nén kiểu LZX (tệp gốc của game, không cần xét)."""
    if b[5] & 0x80:
        return None
    if not b[5] & 0x40:
        return b[10:10 + n]
    ra, i = bytearray(), 14
    def dai(v, i):
        while v >= 15 and (v - 15) % 255 == 0:
            v, i = v + b[i], i + 1
            if b[i - 1] != 255:
                break
        return v, i
    while len(ra) < n and i < len(b):
        t = b[i]
        so, i = dai(t >> 4, i + 1)
        ra += b[i:i + so]
        i += so
        if i >= len(b):
            break
        lui = b[i] | b[i + 1] << 8
        so, i = dai(t & 15, i + 2)
        for _ in range(so + 4):
            ra.append(ra[-lui])
    return bytes(ra[:n])


def kiem_co_anh(content):
    """Bản Android ghi mỗi cạnh ảnh thành hai số 16 bit gộp lại. MonoGame của iOS và vài bản Switch không hiểu, vẽ ra ô đen."""
    hong = []
    for goc, _, tep in os.walk(content):
        for t in tep:
            if not t.lower().endswith(".xnb"):
                continue
            d = dau_xnb(doc_byte(goc, t))
            if not d or d[0] != 1:
                continue
            dai = d[1] & 127 | d[2] << 7 if d[1] & 128 else d[1]  # tệp ảnh: 1 bộ đọc, độ dài tên (1 hoặc 2 byte), tên
            i = (3 if d[1] & 128 else 2) + dai
            if b"Texture2DReader" not in d[:i]:
                continue
            i += 6  # số bản (4 byte), số tài nguyên chung (1), loại (1), rồi tới định dạng, rộng, cao
            if len(d) >= i + 12 and any(int.from_bytes(d[k:k + 4], "little") >> 16 for k in (i + 4, i + 8)):
                hong.append(os.path.relpath(os.path.join(goc, t), content))
    if hong:
        sys.exit("LỖI: ảnh ghi cỡ kiểu Android, trên iPhone sẽ thành ô đen: %s. Ghi lại rộng, cao thành số thường trong nguon-chung." % ", ".join(sorted(hong)))


def tat_soat_md5(d):
    """Bỏ bước SMAPI đọc và tính MD5 cả thư mục Content ở mỗi lần mở; menu MOD soát thay, chỉ đọc tệp có thay đổi (SoatTep.cs)."""
    d, so = re.subn(rb'("CheckContentIntegrity":\s*)(true|false)', rb'\1false', d)
    if so != 1:
        sys.exit("LỖI: config.json của SMAPI đã đổi cấu trúc.")
    return d


def khai_dll(deps, dll):
    """.NET chỉ nạp DLL có tên trong .deps.json."""
    with open(deps, encoding="utf-8-sig") as f:
        d = json.load(f)
    khoi = [m["runtime"] for t in d["targets"].values() for ten, m in t.items() if ten.startswith("Stardew Valley/")]
    if len(khoi) != 1:
        sys.exit("LỖI: %s đã đổi cấu trúc." % deps)
    khoi[0][dll] = {}
    with open(deps, "w", encoding="utf-8") as f:
        json.dump(d, f, indent=2)


def dung_va(tam):
    va = os.path.join(tam, "VaSmapi")
    shutil.copytree(os.path.join(HERE, "VaSmapi"), va, ignore=shutil.ignore_patterns("bin", "obj"))
    chay("dotnet", "build", va, "-c", "Release", "-v", "q", "-o", os.path.join(va, "ra"))
    return os.path.join(va, "ra", "VaSmapi.dll")


def soat_tep(content, menu):
    """Cho máy tính và Switch: bảng để menu MOD tìm tệp hỏng, và bản dự phòng để tự sửa (MenuMod/SoatTep.cs).
    Tệp nhạc trên 30 MB không đưa vào bản dự phòng (nặng gần 500 MB), hỏng thì menu MOD lấy từ gói game người chơi đã tải."""
    with open(os.path.join(menu, "tep-game.txt"), "wb") as f:
        f.write(bang_tep(content))
    p, bo = os.path.join(menu, "du-phong.zip"), []
    with zipfile.ZipFile(p, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as z:
        for goc, _, tep in sorted(os.walk(content)):
            for t in sorted(tep):
                q = os.path.join(goc, t)
                if os.path.getsize(q) > 30 << 20:
                    bo.append(t)
                else:
                    z.write(q, "Content/" + os.path.relpath(q, content).replace(os.sep, "/"))
    print("Bản dự phòng: %.0f MB, không gồm %s" % (os.path.getsize(p) / 1e6, ", ".join(bo)))


def pc(a):
    if os.path.exists(a.ra):
        sys.exit("LỖI: %s đã có, hãy chọn thư mục mới." % a.ra)
    if os.path.exists(os.path.join(a.game, "StardewModdingAPI.dll")):
        sys.exit("LỖI: thư mục game đã có SMAPI, hãy dùng bản chưa cài.")
    kiem_co_anh(os.path.join(a.game, "Content"))
    shutil.copytree(a.game, a.ra)
    with zipfile.ZipFile(a.smapi) as z:
        dat = next(i for i in z.namelist() if i.endswith("internal/windows/install.dat"))
        with zipfile.ZipFile(io.BytesIO(z.read(dat))) as y:
            if not all(any(i.endswith("AowVN.%s.dll" % k) for i in y.namelist()) for k in MOD_KEM):
                sys.exit("LỖI: gói SMAPI không kèm menu MOD.")
            y.extractall(a.ra)
    v = lambda *t: os.path.join(a.ra, *t)
    with tempfile.TemporaryDirectory() as tam:
        for t, d in ma_save(tam, dung_va(tam), a.game).items():
            with open(v(t), "wb") as f:
                f.write(d)
    khai_dll(v("Stardew Valley.deps.json"), "AowVN.MaSave.dll")
    shutil.copy2(v("Stardew Valley.deps.json"), v("StardewModdingAPI.deps.json"))  # trình cài SMAPI cũng làm vậy
    with open(v("smapi-internal", "config.json"), "rb") as f:
        cfg = tat_soat_md5(f.read())
    with open(v("smapi-internal", "config.json"), "wb") as f:
        f.write(cfg)
    os.rename(v(EXE), v(EXE_GOC))
    with open(v(EXE_GOC), "rb") as f, open(v(EXE), "wb") as g:
        g.write(doi_exe(f.read()))
    open(v("smapi-internal", "aowvn-tich-hop"), "w").close()  # Dich.cs thấy tệp này thì thu nhỏ cửa sổ console
    print("Đã tính lại %d mục trong ContentHashes.json" % tinh_lai_hash(v("Content")))
    soat_tep(v("Content"), v("Mods", "AowVN.MenuMod"))
    with open(v("DOC_TRUOC.txt"), "w", encoding="utf-8-sig", newline="\r\n") as f:
        f.write(DOC_PC)
    print("->", a.ra)


DOC_PC = """Stardew Valley 1.6.15 (PC) việt hóa, đã gắn sẵn SMAPI 4.5.2 và menu MOD.
Chỉ dùng nội bộ để thử, không phát tán.

Chơi: giải nén cả thư mục rồi chạy "Stardew Valley.exe". Nút MOD ở góc màn hình chính.
Tải mod: bấm nút MOD, chọn "Tải mod", rồi mở lại game. Mod phải có trước thì game tự kéo về.
Cài mod tay: chép thư mục mod vào thư mục Mods, mở lại game.
Mod viết cho bản game cũ: trong nút MOD, bấm "Chạy thử" ở mod đó. Game sao lưu ván trước rồi mới bật; mod làm văng game thì lần sau tự tắt.
Cửa sổ đen của SMAPI tự thu xuống thanh tác vụ. Đừng đóng nó, đóng là game tắt theo.
Game tự tìm và sửa tệp dữ liệu hỏng. Giữ lại tệp zip này trong thư mục Tải về: hai tệp nhạc lớn chỉ sửa được từ đó.
Game không lên: bấm cửa sổ đen ở thanh tác vụ để đọc lỗi.
Chơi không mod: chạy "Stardew Valley - khong mod.exe".
File lưu dùng chung với bản game khác trên máy (%AppData%\\StardewValley), nên sao lưu thư mục đó trước khi thử.
"""


# ---------------------------------------------------------------- Android

NGUON = {  # mã nguồn gốc, ghim đúng commit; phần AowVN sửa nằm ở android/<tên>.patch, giấy phép như bản gốc
    "launcher": ("https://github.com/NRTnarathip/SMAPILoader", "09ba36e90948c79bd43a2030c28a9016a13438e4"),
    "smapi": ("https://github.com/NRTnarathip/SMAPI-Android", "e1efc3e968a491de12e831f8b98a992597361d74"),
}
BAN_GAME = "1.6.15.3"
MOD_KEM = {  # như va_smapi.py
    "MenuMod": ("AowVN.MenuMod.dll", "manifest.json", "thu-vien/SharpCompress.dll", "SharpCompress-LICENSE.txt", "wiki.zip"),
    "TuongThich": ("AowVN.TuongThich.dll", "manifest.json"),
}
KHOI_BAO = rb'\1' + b"".join(b',\n        "AowVN.%s"' % k.encode() for k in MOD_KEM) + rb'\2'  # mod đi kèm thì khỏi báo thiếu khóa cập nhật


def nap_som(d):
    """Như va_smapi.py. config.json của SMAPI: nạp lớp tương thích trước mọi mod khác, để nó kịp đỡ mã cũ trong DLL của các mod sau."""
    if re.search(rb'"ModsToLoadEarly"\s*:\s*\[[^\]]*AowVN\.TuongThich', d):
        return d
    d, so = re.subn(rb'("ModsToLoadEarly"\s*:\s*\[)\s*\]', rb'\1 "AowVN.TuongThich" ]', d)
    if so != 1:
        sys.exit("LỖI: config.json của SMAPI không có ModsToLoadEarly như mong đợi.")
    return d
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
        chay("git", "-C", d, "apply", "--binary", os.path.join(HERE, "android", ten + ".patch"))


def ghep_mod_pc(smapi):
    """Thêm phần AowVN làm cho mod PC chạy trên Android: hàm game Android không có (smapi-mod-pc/) và chỗ nối vào SMAPI."""
    shutil.copytree(os.path.join(HERE, "android", "smapi-mod-pc"), os.path.join(smapi, "src", "SMAPI", "Android", "ModPc"))
    chay("git", "-C", smapi, "apply", "--binary", os.path.join(HERE, "android", "smapi-mod-pc.patch"))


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
        "Adb": False, "SkipIntro": False, "NoMods": False, "JoystickTextureStyle": "vanilla", "JoypadOpacity": 40,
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
    ghep_mod_pc(v("smapi"))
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
    mod_kem = {}
    for ten in MOD_KEM:  # chép đủ trước rồi mới dựng: MenuMod dùng chung tệp với TuongThich
        shutil.rmtree(v(ten), ignore_errors=True)
        shutil.copytree(os.path.join(HERE, ten), v(ten), ignore=shutil.ignore_patterns("bin", "obj"))
    for ten, tep in MOD_KEM.items():
        chay(dotnet, "build", v(ten), *opt, "-p:MayAndroid=1", "-p:Game=" + dll, "-p:Smapi=" + bin_, "-p:Harmony=" + v("launcher", "SharedLibs"), "-o", v(ten, "ra"), env=env)
        mod_kem.update({"AowVN.%s/%s" % (ten, t): doc_byte(v(ten, "ra", t)) for t in tep})
    shutil.copytree(os.path.join(HERE, "VaSmapi"), v("VaSmapi"), dirs_exist_ok=True, ignore=shutil.ignore_patterns("bin", "obj"))
    chay(dotnet, "build", v("VaSmapi"), "-c", "Release", "-v", "q", "-o", v("VaSmapi", "ra"), env=env)
    lop = [k for k in muc if k.endswith("/StardewModdingAPI.dll")][0]
    with open(v("smapi-goc.dll"), "wb") as f:
        f.write(muc[lop])
    print("   StardewModdingAPI.dll: " + chay(dotnet, v("VaSmapi", "ra", "VaSmapi.dll"), "--tuong-thich", v("smapi-goc.dll"), v("smapi-va.dll"), env=env).strip())
    muc[lop] = doc_byte(v("smapi-va.dll"))
    cfg = [k for k in muc if k.endswith("smapi-internal/config.json")][0]
    muc[cfg], so = re.subn(rb'("SMAPI\.SaveBackup")(\s*\])', KHOI_BAO, muc[cfg])  # khỏi báo thiếu khóa cập nhật
    if so != 1:
        sys.exit("LỖI: config.json của SMAPI Android đã đổi cấu trúc.")
    muc[cfg] = nap_som(muc[cfg])
    zip_moi(v("smapi.zip"), muc)
    with tempfile.TemporaryDirectory() as t, zipfile.ZipFile(a.apk) as z:  # bảng để menu MOD tìm tệp hỏng, bản gốc lấy ngay trong APK
        z.extractall(t, [i for i in z.namelist() if i.startswith("assets/Content/")])
        mod_kem["AowVN.MenuMod/tep-game.txt"] = bang_tep(os.path.join(t, "assets", "Content"))
    zip_moi(v("mods.zip"), mod_kem)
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
    for t, d in list(muc.items()) + list(mod_kem.items()):
        if t.endswith(".dll"):
            with open(os.path.join(gop, os.path.basename(t)), "wb") as f:
                f.write(d)
    print("   kiểm: " + chay(dotnet, tach, "--kiem", gop, "SMAPIGameLoader.dll", "StardewModdingAPI.dll", "SMAPI.Toolkit.dll", "AowVN.MenuMod.dll", "AowVN.TuongThich.dll", "SharpCompress.dll", "StardewValley.dll", "MonoGame.Framework.dll", "0Harmony.dll", env=env).strip())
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


# ---------------------------------------------------------------- iOS

GOI_IOS = "com.aowvn.stardewvalley"  # khác Garden Launcher gốc để cài song song, không đè file lưu của nhau
CAM_UNG = "/BundledMods/SDVMobileControls/SDVMobileControls.dll"  # trình khởi chạy so mã băm rồi tự chép bản này ra Mods mỗi lần mở
TOUCH = ("GardenLauncher.MobileControls", "com.deadakj.sdviostouchcontrols")
# tệp chỉ dùng trên máy tính; trình khởi chạy cũng bỏ những tệp này khi nhập game (sdvIsUnusedGameRootJunk trong Garden.m)
BO_DUOI = {".xml", ".exe", ".so", ".dylib", ".0", ".1", ".txt", ".json", ".hashdb", ".info", ".script"}
BO_DAU = ("api-ms-win-", "mscordaccore", "microsoft.diasymreader")
BO_TEP = set("""coreclr clrjit clrcompression clretwrc hostfxr hostpolicy ucrtbase msquic mscordbi mscorrc dbgshim galaxy galaxy64 galaxycsharpglue galaxypeer
sdl2 faudio soft_oal libskiasharp liblwjgl_lz4 stb_png_writer system.io.compression.native system.private.corelib lidgren.network""".split())
GIU_PDB = {"stardew valley.pdb", "stardewvalley.gamedata.pdb", "xtile.pdb", "bmfont.pdb"}


def tep_game_ios(game, co_san):
    """DLL của game cần cho iOS. Thư viện .NET, MonoGame, Lidgren thì trình khởi chạy đã có bản riêng cho iOS."""
    ra = []
    for t in sorted(os.listdir(game)):
        l = t.lower()
        goc, duoi = os.path.splitext(l)
        if not os.path.isfile(os.path.join(game, t)) or duoi in BO_DUOI or goc in BO_TEP or l.startswith(BO_DAU) or l in co_san or (duoi == ".pdb" and l not in GIU_PDB):
            continue
        ra.append(t)
    return ra


def bang_tep(content):
    """Cỡ và MD5 của từng tệp dữ liệu, để menu MOD tìm tệp hỏng mà không phải đọc cả game (MenuMod/SoatTep.cs)."""
    ra = []
    for goc, _, tep in os.walk(content):
        for t in tep:
            d = doc_byte(goc, t)
            ra.append("%d\t%s\t%s\n" % (len(d), hashlib.md5(d).hexdigest().upper(), os.path.relpath(os.path.join(goc, t), content).replace(os.sep, "/")))
    return "".join(sorted(ra, key=lambda i: i.split("\t")[2])).encode()


def ma_save(tam, va, game):
    """Mã đọc, ghi file lưu làm sẵn (README, mục "Tốc độ tải"). Trả về DLL của game đã nối vào mã đó, và DLL chứa mã."""
    ma, game = os.path.join(tam, "ma-save"), os.path.abspath(game)
    for t in ("SinhMaSave", "MaSave"):
        shutil.copytree(os.path.join(HERE, t), os.path.join(tam, t), ignore=shutil.ignore_patterns("bin", "obj"))
    chay("dotnet", "build", os.path.join(tam, "SinhMaSave"), "-c", "Release", "-v", "q", "-o", os.path.join(tam, "sinh"))
    print("Làm sẵn " + chay("dotnet", os.path.join(tam, "sinh", "SinhMaSave.dll"), game, ma).strip())
    chay("dotnet", "build", os.path.join(tam, "MaSave"), "-c", "Release", "-v", "q", "-p:Ma=" + ma, "-p:Game=" + game, "-o", os.path.join(tam, "ra-ma-save"))
    moi = os.path.join(tam, "game-va.dll")
    print("Stardew Valley.dll: " + chay("dotnet", va, "--ma-save", os.path.join(game, "Stardew Valley.dll"), moi).strip())
    return {"Stardew Valley.dll": doc_byte(moi), "AowVN.MaSave.dll": doc_byte(tam, "ra-ma-save", "AowVN.MaSave.dll")}


def ios(a):
    """Garden Launcher tự chép mọi thứ trong SDViOS.app/BundledGame ra thư mục Documents ở lần mở đầu, nên đặt game và menu MOD vào đó."""
    if os.path.exists(a.ra):
        sys.exit("LỖI: %s đã có, hãy chọn tên khác." % a.ra)
    if os.path.exists(os.path.join(a.game, "StardewModdingAPI.dll")):
        sys.exit("LỖI: hãy dùng game PC chưa gắn SMAPI, trình khởi chạy iOS có SMAPI riêng.")
    kiem_co_anh(os.path.join(a.game, "Content"))
    app = "Payload/SDViOS.app/"
    luc = time.localtime()[:6]
    def them(o, ten, d, kieu=zipfile.ZIP_DEFLATED):
        n = zipfile.ZipInfo(ten, luc)
        n.external_attr, n.create_system, n.compress_type = 0o100644 << 16, 3, kieu
        o.writestr(n, d)
    with tempfile.TemporaryDirectory() as tam:
        with zipfile.ZipFile(a.smapi) as z:
            dat = next(i for i in z.namelist() if i.endswith("internal/windows/install.dat"))
            with zipfile.ZipFile(io.BytesIO(z.read(dat))) as y:
                y.extractall(os.path.join(tam, "smapi"))
        mod_kem = {}
        for ten in MOD_KEM:
            shutil.copytree(os.path.join(HERE, ten), os.path.join(tam, ten), ignore=shutil.ignore_patterns("bin", "obj"))
        for ten, tep in MOD_KEM.items():
            ma, ra = os.path.join(tam, ten), os.path.join(tam, "ra-" + ten)
            chay("dotnet", "build", ma, "-c", "Release", "-v", "q", "-p:MayIos=1", "-p:Game=" + os.path.abspath(a.game), "-p:Smapi=" + os.path.join(tam, "smapi"),
                 "-o", ra, *(["-p:KhoaBan=" + os.path.abspath(a.khoa_ban)] if a.khoa_ban else []))
            mod_kem.update({"AowVN.%s/%s" % (ten, t): doc_byte(ra, t) for t in tep})
        va = dung_va(tam)
        game_va = ma_save(tam, va, a.game)
        content = os.path.join(tam, "Content")
        shutil.copytree(os.path.join(a.game, "Content"), content)
        print("Đã tính lại %d mục trong ContentHashes.json" % tinh_lai_hash(content))
        mod_kem["AowVN.MenuMod/tep-game.txt"] = bang_tep(content)
        with zipfile.ZipFile(a.ipa) as z, zipfile.ZipFile(a.ra, "w") as o:
            ten = z.namelist()
            if app + "SDViOS.dll" not in ten or any(i.startswith(app + "BundledGame/") for i in ten):
                sys.exit("LỖI: %s không phải IPA của `va_smapi.py xuat ios`." % a.ipa)
            if va_launcher_ios.TEP not in ten:
                sys.exit("LỖI: không thấy %s, chưa tắt được cập nhật của trình khởi chạy." % va_launcher_ios.TEP)
            if sum(i.endswith(CAM_UNG) for i in ten) != 1:
                sys.exit("LỖI: không thấy mod cảm ứng của trình khởi chạy (%s)." % CAM_UNG)
            khoa = {json.loads(z.read(i).decode("utf-8-sig")).get("UniqueID") for i in ten if i.endswith("/manifest.json")}
            if not khoa >= set(TOUCH):
                sys.exit("LỖI: mã mod cảm ứng của trình khởi chạy đã đổi, sửa cả trong MenuMod/Mod.cs: %s" % khoa)
            for i in z.infolist():
                if i.filename.startswith(app + "_CodeSignature/"):
                    continue  # chữ ký cũ không còn khớp; công cụ cài IPA sẽ ký lại
                d = z.read(i)
                if i.filename == app + "Info.plist":
                    p = plistlib.loads(d)
                    p.update(CFBundleIdentifier=GOI_IOS, CFBundleDisplayName="Stardew Valley", CFBundleName="Stardew Valley")
                    d = plistlib.dumps(p, fmt=plistlib.FMT_BINARY)
                elif i.filename.endswith("BundledSMAPI/StardewModdingAPI.dll"):
                    a1, a2 = os.path.join(tam, "smapi-goc.dll"), os.path.join(tam, "smapi-va.dll")
                    with open(a1, "wb") as f:
                        f.write(d)
                    print("StardewModdingAPI.dll: " + chay("dotnet", va, "--tuong-thich", a1, a2).strip())
                    d = doc_byte(a2)
                    # trình khởi chạy kiểm hai điều này lúc mở, sai là nó thay bằng SMAPI khác
                    if b"set_InputEncoding" in d or b"set_OutputEncoding" in d or b"ConsoleColorSchemes" not in d:
                        sys.exit("LỖI: DLL SMAPI đã vá không qua được phần kiểm của trình khởi chạy iOS.")
                elif i.filename.endswith(CAM_UNG):
                    a1, a2 = os.path.join(tam, "cam-ung-goc.dll"), os.path.join(tam, "cam-ung-va.dll")
                    with open(a1, "wb") as f:
                        f.write(d)
                    print("SDVMobileControls.dll: " + chay("dotnet", va, "--cam-ung", a1, a2).strip())
                    d = doc_byte(a2)
                elif i.filename == va_launcher_ios.TEP:
                    d = va_launcher_ios.tat_cap_nhat(d)
                    print("Đã tắt cập nhật của trình khởi chạy")
                elif i.filename.endswith("BundledSMAPI/smapi-internal/config.json"):
                    d, so = re.subn(rb'("SMAPI\.SaveBackup")(\s*\])', KHOI_BAO, d)
                    d = tat_soat_md5(d)
                    if so != 1:
                        sys.exit("LỖI: config.json của SMAPI iOS đã đổi cấu trúc.")
                    d = nap_som(d)
                n = zipfile.ZipInfo(i.filename, i.date_time)
                n.external_attr, n.create_system, n.compress_type = i.external_attr, i.create_system, i.compress_type
                o.writestr(n, d)
            co_san = {i[len(app):].lower() for i in ten if i.startswith(app) and "/" not in i[len(app):]}
            dll = tep_game_ios(a.game, co_san)
            for t in sorted(set(dll) | set(game_va)):
                them(o, app + "BundledGame/StardewValley/" + t, game_va.get(t) or doc_byte(a.game, t))
            so = 0
            for goc, _, tep in sorted(os.walk(content)):
                for t in sorted(tep):
                    p = os.path.join(goc, t)
                    them(o, app + "BundledGame/StardewValley/Content/" + os.path.relpath(p, content).replace(os.sep, "/"), doc_byte(p))
                    so += 1
            for t, d in mod_kem.items():
                them(o, app + "BundledGame/Mods/" + t, d)
    print("Kèm %d tệp dữ liệu và %s" % (so, ", ".join(dll)))
    print("-> %s  %.0f MB  sha256 %s" % (a.ra, os.path.getsize(a.ra) / 1e6, hashlib.sha256(doc_byte(a.ra)).hexdigest()))


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    s = ap.add_subparsers(dest="viec", required=True)
    p = s.add_parser("pc")
    p.add_argument("--game", required=True)
    p.add_argument("--smapi", required=True)
    p.add_argument("--ra", required=True)
    p = s.add_parser("soat-tep", help="chỉ làm tep-game.txt và du-phong.zip vào thư mục AowVN.MenuMod (bộ dựng Switch dùng)")
    p.add_argument("--content", required=True, help="thư mục Content đúng như sẽ nằm trên máy người chơi")
    p.add_argument("--menu", required=True, help="thư mục Mods/AowVN.MenuMod của gói")
    p = s.add_parser("android")
    p.add_argument("--apk", required=True, help="APK việt hóa 1.6.15.3 một tệp")
    p.add_argument("--lam", required=True, help="thư mục làm việc, khoảng 3 GB")
    p.add_argument("--ra", required=True)
    p.add_argument("--khoa-ky", help="keystore riêng của AowVN để phát hành, mật khẩu ở biến AOWVN_KS_PASS")
    p.add_argument("--nguon", help="thư mục có sẵn hai bản git 'launcher' và 'smapi', khỏi tải lại")
    p = s.add_parser("ios")
    p.add_argument("--game", required=True)
    p.add_argument("--smapi", required=True, help="gói SMAPI PC, chỉ để tham chiếu khi dựng menu MOD")
    p.add_argument("--ipa", required=True)
    p.add_argument("--ra", required=True)
    p.add_argument("--khoa-ban", help="như va_smapi.py: khóa để menu MOD lấy được mod nền ở máy phát")
    a = ap.parse_args()
    if a.viec == "soat-tep":
        return soat_tep(a.content, a.menu)
    {"pc": pc, "android": android, "ios": ios}[a.viec](a)


if __name__ == "__main__":
    main()

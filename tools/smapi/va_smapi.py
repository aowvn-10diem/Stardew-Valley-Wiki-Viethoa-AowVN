#!/usr/bin/env python3
"""Việt hóa SMAPI cho mọi hệ máy từ một nguồn chữ: mods/smapi/.

  python3 -I tools/smapi/va_smapi.py kiem                       # kiểm bản dịch, đối chiếu với SMAPI chính thức
  python3 -I tools/smapi/va_smapi.py xuat pc ios switch         # tải bản SMAPI đã ghim, nối bản dịch, đóng gói
  python3 -I tools/smapi/va_smapi.py xuat android --vao SMAPI-Android-4.x.zip

Nguồn chữ (chỉ sửa ở đây):
  mods/smapi/vi.json           menu cấu hình SMAPI trong game, định dạng ngày
  mods/smapi/console.vi.json   chữ ở cửa sổ console, lệnh, trình cài. {0} giữ nguyên, {0*} dịch tiếp phần bên trong
  mods/smapi/bo_cai/           chữ trong tệp .bat và README của trình cài PC
Bản SMAPI đang dùng cho từng hệ máy: tools/smapi/nguon.json (link tải + SHA-256).

Cần: dotnet SDK 8. Không chứa và không cần tệp game.
"""
import argparse, hashlib, io, json, os, re, shutil, subprocess, sys, tempfile, urllib.request, zipfile

HERE = os.path.dirname(os.path.abspath(__file__))
GOC = os.path.dirname(os.path.dirname(HERE))
CHU = os.path.join(GOC, "mods", "smapi")
DEM = os.path.join(os.path.expanduser("~"), ".cache", "va_smapi")
CHO = re.compile(r"\{\d\*?\}")
GAME = "/mnt/project-files/pc-game/game"  # chỉ để tham chiếu khi dựng menu MOD, không đóng gói tệp nào của game
DLL_DICH = "AowVN.SmapiViet.dll"


def doc(p):
    with open(p, encoding="utf-8-sig") as f:
        return json.load(f)


def console():
    ra = {}
    for nhom in doc(os.path.join(CHU, "console.vi.json")).values():
        ra.update({k.strip(): v.strip() for k, v in nhom.items()})
    return ra


def chay(*a, **k):
    r = subprocess.run(a, capture_output=True, text=True, encoding="utf-8", **k)
    if r.returncode:
        sys.exit("LỖI khi chạy %s\n%s%s" % (" ".join(map(str, a)), r.stdout[-3000:], r.stderr[-3000:]))
    return r.stdout


def dung_cong_cu(tam):
    """Dựng DLL dịch và công cụ nối. Trả về (đường dẫn DLL dịch, hàm chạy VaSmapi)."""
    tsv = os.path.join(tam, "console.tsv")
    with open(tsv, "w", encoding="utf-8", newline="\n") as f:
        # câu bọc câu khác ({0*} đứng đầu) rồi tới câu nhiều chữ cố định (cụ thể hơn) đứng trước, DLL thử theo thứ tự này
        for en, vi in sorted(console().items(), key=lambda x: (not x[0].startswith("{0*}"), -len(re.sub(r"\{\d\*?\}", "", x[0])))):
            if any(c in en + vi for c in "\t\n"):
                sys.exit("LỖI: câu có tab hoặc xuống dòng: %r" % en)
            f.write("%s\t%s\n" % (en, vi))
    for ten in ("SmapiViet", "VaSmapi"):
        shutil.copytree(os.path.join(HERE, ten), os.path.join(tam, ten), ignore=shutil.ignore_patterns("bin", "obj"))
    env = dict(os.environ, DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_NOLOGO="1")
    chay("dotnet", "build", os.path.join(tam, "SmapiViet"), "-c", "Release", "-v", "q", "-p:ConsoleTsv=" + tsv, "-o", os.path.join(tam, "o1"), env=env)
    chay("dotnet", "build", os.path.join(tam, "VaSmapi"), "-c", "Release", "-v", "q", "-o", os.path.join(tam, "o2"), env=env)
    va = os.path.join(tam, "o2", "VaSmapi.dll")
    return os.path.join(tam, "o1", DLL_DICH), lambda *a, **k: chay("dotnet", va, *a, env=env, **k)


def sha(b):
    return hashlib.sha256(b).hexdigest()


def tai(muc):
    os.makedirs(DEM, exist_ok=True)
    p = os.path.join(DEM, muc["url"].rsplit("/", 1)[1])
    if not (os.path.exists(p) and sha(open(p, "rb").read()) == muc["sha256"]):
        print("Đang tải", muc["url"])
        req = urllib.request.Request(muc["url"], headers={"User-Agent": "va-smapi"})
        with urllib.request.urlopen(req, timeout=300) as r, open(p + ".tam", "wb") as f:
            shutil.copyfileobj(r, f)
        if sha(open(p + ".tam", "rb").read()) != muc["sha256"]:
            sys.exit("LỖI: tệp tải về sai SHA-256, không dùng: " + p + ".tam")
        os.replace(p + ".tam", p)
    return p


def ten_muc(z):
    """Tên mục trong zip theo dấu / (gói Switch nén trên Windows dùng dấu \\) -> tên thật."""
    return {i.replace("\\", "/"): i for i in z.namelist()}


MOD_KEM = {  # mod AowVN đi kèm SMAPI: thư mục mã nguồn = tên sau "AowVN."
    "MenuMod": ("AowVN.MenuMod.dll", "manifest.json", "thu-vien/SharpCompress.dll", "SharpCompress-LICENSE.txt", "wiki.zip"),
    "TuongThich": ("AowVN.TuongThich.dll", "manifest.json"),
}


def nap_som(d):
    """config.json của SMAPI: nạp lớp tương thích trước mọi mod khác, để nó kịp đỡ mã cũ trong DLL của các mod sau."""
    if re.search(rb'"ModsToLoadEarly"\s*:\s*\[[^\]]*AowVN\.TuongThich', d):
        return d
    d, so = re.subn(rb'("ModsToLoadEarly"\s*:\s*\[)\s*\]', rb'\1 "AowVN.TuongThich" ]', d)
    if so != 1:
        sys.exit("LỖI: config.json của SMAPI không có ModsToLoadEarly như mong đợi.")
    return d


class May:
    def __init__(self, tam):
        self.tam = tam
        self.dll, self.va = dung_cong_cu(tam)
        self.menu = None  # tệp của các mod đi kèm, chỉ có ở gói PC
        self.i18n = open(os.path.join(CHU, "vi.json"), "rb").read()

    def dung_menu(self, vao, game, khoa=None):
        """Dựng các mod đi kèm dựa trên DLL game và DLL SMAPI trong chính bộ cài."""
        if not os.path.exists(os.path.join(game, "Stardew Valley.dll")):
            sys.exit("LỖI: không thấy Stardew Valley.dll ở %s. Chỉ đường bằng --game, hoặc bỏ menu bằng --khong-menu." % game)
        sm = os.path.join(self.tam, "smapi")
        with zipfile.ZipFile(vao) as z:
            dat = next(i for i in z.namelist() if i.endswith("internal/windows/install.dat"))
            with zipfile.ZipFile(io.BytesIO(z.read(dat))) as y:
                y.extractall(sm)
        self.menu = {}
        for ten in MOD_KEM:  # chép đủ trước rồi mới dựng: MenuMod dùng chung tệp với TuongThich
            shutil.copytree(os.path.join(HERE, ten), os.path.join(self.tam, ten), ignore=shutil.ignore_patterns("bin", "obj"))
        for ten, tep in MOD_KEM.items():
            ma, ra = os.path.join(self.tam, ten), os.path.join(self.tam, "ra-" + ten)
            chay("dotnet", "build", ma, "-c", "Release", "-v", "q", "-p:Game=" + game, "-p:Smapi=" + sm, "-o", ra, *(["-p:KhoaBan=" + os.path.abspath(khoa)] if khoa else []))
            self.menu.update({"AowVN.%s/%s" % (ten, t): open(os.path.join(ra, t), "rb").read() for t in tep})

    def noi(self, data):
        a, b = os.path.join(self.tam, "vao.dll"), os.path.join(self.tam, "ra.dll")
        with open(a, "wb") as f:
            f.write(data)
        print("  " + self.va(a, b, self.dll).strip().replace("vao.dll", "DLL"))
        with open(b, "rb") as f:
            return f.read()

    def vao_zip(self, vao, ra, them=None, console=True):
        """Chép zip, thay i18n; nếu console thì nối thêm bản dịch vào DLL SMAPI. Các mục khác giữ nguyên từng byte."""
        dem = {"dll": 0, "i18n": 0}
        with zipfile.ZipFile(vao) as z, zipfile.ZipFile(ra, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as o:
            goc_internal = set()
            for i in z.infolist():
                ten = i.filename.replace("\\", "/")
                d = b"" if i.is_dir() else z.read(i)
                n = zipfile.ZipInfo(ten, i.date_time)
                n.external_attr, n.create_system, n.compress_type = i.external_attr, i.create_system, i.compress_type
                goc = ten.rsplit("/", 1)[-1]
                if console and goc in ("StardewModdingAPI.dll", "SMAPI.Installer.dll"):
                    d = self.noi(d)
                    dem["dll"] += 1
                elif goc == "install.dat":
                    b = io.BytesIO()
                    con = self.vao_zip(io.BytesIO(d), b, console=console)
                    dem = {k: dem[k] + con[k] for k in dem}
                    d = b.getvalue()
                elif ten.endswith("smapi-internal/i18n/default.json"):
                    d = self.i18n
                    dem["i18n"] += 1
                    goc_internal.add(ten[:-len("i18n/default.json")])
                elif self.menu and ten.endswith("smapi-internal/config.json"):
                    # mod đi kèm SMAPI, không cần báo thiếu khóa cập nhật
                    d, so = re.subn(rb'("SMAPI\.SaveBackup")(\s*\])', rb'\1' + b"".join(b',\n        "AowVN.%s"' % k.encode() for k in MOD_KEM) + rb'\2', d)
                    # menu MOD soát tệp game thay (MenuMod/SoatTep.cs), SMAPI khỏi đọc cả game mỗi lần mở
                    d, so2 = re.subn(rb'("CheckContentIntegrity":\s*)true', rb'\1false', d)
                    if (so, so2) != (1, 1):
                        sys.exit("LỖI: config.json của SMAPI đã đổi cấu trúc.")
                    d = nap_som(d)
                elif them and goc in them:
                    d = them[goc]
                o.writestr(n, d)
            for g in sorted(goc_internal):
                muc = [(g + "i18n/vi.json", self.i18n)]
                if console:
                    muc.append((g + DLL_DICH, open(self.dll, "rb").read()))
                for t, p in (self.menu or {}).items():
                    muc.append((g[:-len("smapi-internal/")] + "Mods/" + t, p))
                for ten, p in muc:
                    n = zipfile.ZipInfo(ten, (2026, 1, 1, 0, 0, 0))
                    n.external_attr, n.create_system, n.compress_type = 0o100644 << 16, 3, zipfile.ZIP_DEFLATED
                    o.writestr(n, p)
            for g in sorted({i.rpartition("/")[0] for i in ten_muc(z) if console and i.endswith("System.Private.CoreLib.dll")}):
                self.du_ham(z, g)
        return dem

    def du_ham(self, z, g):
        """Gói mang theo .NET riêng (thường đã cắt gọn): DLL dịch gọi tới hàm nào thì hàm đó phải có thật ở đó."""
        with tempfile.TemporaryDirectory(dir=self.tam) as t:
            # Switch để System.Private.CoreLib và netstandard ở hai thư mục cạnh nhau, chạy chung một bộ.
            roi = g + "/netstandard.dll" not in ten_muc(z)
            cha = g.rpartition("/")[0]
            for i, that in ten_muc(z).items():
                d = i.rpartition("/")[0]
                if (d == g or (roi and d.rpartition("/")[0] == cha)) and i.endswith(".dll"):
                    with open(os.path.join(t, i.rsplit("/", 1)[-1]), "wb") as f:
                        f.write(z.read(that))
            self.va("--du", self.dll, t)
        print("  đủ hàm .NET: " + g)


def xuat(a):
    nguon = doc(os.path.join(HERE, "nguon.json"))
    os.makedirs(a.ra, exist_ok=True)
    bo_cai = {}
    for ten in os.listdir(os.path.join(CHU, "bo_cai")):
        b = open(os.path.join(CHU, "bo_cai", ten), "rb").read().replace(b"\r\n", b"\n")
        bo_cai[ten] = b.replace(b"\n", b"\r\n") if ten.endswith((".bat", ".txt")) else b
    with tempfile.TemporaryDirectory() as tam:
        m = May(tam)
        for he in a.he:
            muc = nguon[he]
            if a.vao:
                vao = a.vao
            elif muc.get("url"):
                vao = tai(muc)
            else:
                sys.exit("LỖI: %s chưa có link tải tự động. %s" % (he, muc["ghi_chu"]))
            m.menu = None
            if he == "pc" and not a.khong_menu:
                m.dung_menu(vao, a.game, a.khoa_ban)
            ra = os.path.join(a.ra, muc["ten_ra"])
            print("%s: %s" % (he, os.path.basename(vao)))
            dem = m.vao_zip(vao, ra, bo_cai if he == "pc" else None, muc["console"])
            if dem["dll"] < muc["so_dll"] or dem["i18n"] < muc["so_i18n"]:
                os.remove(ra)
                sys.exit("LỖI: %s chỉ thay được %s, cần %d DLL và %d i18n. Cấu trúc gói đã đổi?" % (he, dem, muc["so_dll"], muc["so_i18n"]))
            with open(ra, "rb") as f:
                print("  -> %s  %.1f MB  sha256 %s" % (ra, os.path.getsize(ra) / 1e6, sha(f.read())))


def kiem(a):
    loi, con = [], console()
    for en, vi in con.items():
        if sorted(set(CHO.findall(en))) != sorted(set(CHO.findall(vi))):
            loi.append("lệch chỗ trống {}: " + en)
        if not vi:
            loi.append("chưa dịch: " + en)
    if not a.nhanh:
        nguon = doc(os.path.join(HERE, "nguon.json"))
        with tempfile.TemporaryDirectory() as tam:
            m = May(tam)
            # 1. Từng câu dịch phải ra đúng khi đi qua DLL thật, kể cả câu có chỗ trống và tiền tố.
            mau = [CHO.sub(lambda k: "x" + k.group(0)[1], en) for en in con]
            ra = json.loads(m.va("--thu", m.dll, input=json.dumps(["[SMAPI] " + x for x in mau])))
            for en, x, r in zip(con, mau, ra):
                can = "[SMAPI] " + CHO.sub(lambda k: "x" + k.group(0)[1], con[en])
                if r != can:
                    loi.append("mẫu khác giành mất câu %r -> %r" % (x, r))
            # 2. Chữ cố định của mỗi câu phải còn trong SMAPI chính thức, nếu không là SMAPI đã đổi câu.
            tep = []
            with zipfile.ZipFile(a.vao or tai(nguon["pc"])) as z:
                for i in z.namelist():
                    if re.search(r"internal/(windows|linux)/SMAPI\.Installer\.dll$", i):
                        tep.append((i, z.read(i)))
                    if re.search(r"internal/(windows|linux)/install\.dat$", i):
                        with zipfile.ZipFile(io.BytesIO(z.read(i))) as y:
                            tep += [(j, y.read(j)) for j in y.namelist() if re.search(r"(StardewModdingAPI|SMAPI\.Toolkit|ConsoleCommands|SaveBackup)\.dll$", j)]
                            tep_json = b"".join(y.read(j) for j in y.namelist() if j.endswith(("metadata.json", "blacklist.json", "manifest.json"))).decode("utf-8")
            ds = []
            for n, (_, b) in enumerate(tep):
                p = os.path.join(tam, "chu%d.dll" % n)
                open(p, "wb").write(b)
                ds.append(p)
            kho = "\x00".join(json.loads(m.va("--chu", *ds))) + "\x00" + tep_json
            ghep = doc(os.path.join(CHU, "console_ghep.json"))  # câu SMAPI ghép từ nhiều mảnh: ghi mảnh nào cần tìm
            loi += ["console_ghep.json có câu không dùng: " + x for x in ghep if x not in con]
            for en in con:
                manh = ghep.get(en) or [x.strip() for x in CHO.split(en) if len(x.strip()) > 2]
                if not all(x in kho for x in manh):
                    loi.append("SMAPI không còn câu này: " + en)
    print("%d câu console, %d câu menu, %d lỗi" % (len(con), len(doc(os.path.join(CHU, "vi.json"))), len(loi)))
    for x in loi:
        print(" -", x)
    return 1 if loi else 0


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    s = ap.add_subparsers(dest="viec", required=True)
    k = s.add_parser("kiem")
    k.add_argument("--nhanh", action="store_true", help="chỉ kiểm tệp chữ, không cần dotnet và mạng")
    k.add_argument("--vao", help="zip trình cài SMAPI khác để đối chiếu (ví dụ bản mới)")
    x = s.add_parser("xuat")
    x.add_argument("he", nargs="+", choices=["pc", "android", "ios", "switch"])
    x.add_argument("--vao", help="dùng tệp SMAPI có sẵn thay cho bản tải tự động (chỉ khi xuất một hệ máy)")
    x.add_argument("--game", default=GAME, help="thư mục game PC có Stardew Valley.dll, để dựng menu MOD (mặc định %(default)s)")
    x.add_argument("--khoa-ban", help="tệp 'tên bản:64 số hex' để menu MOD lấy được mod nền ở máy phát (xem kho-mod/may-phat)")
    x.add_argument("--khong-menu", action="store_true", help="gói PC không kèm menu MOD trong game")
    x.add_argument("--ra", default="_smapi_viet")
    a = ap.parse_args()
    if a.viec == "kiem":
        return kiem(a)
    if a.vao and len(a.he) != 1:
        ap.error("--vao chỉ dùng khi xuất đúng một hệ máy")
    xuat(a)


if __name__ == "__main__":
    sys.exit(main())

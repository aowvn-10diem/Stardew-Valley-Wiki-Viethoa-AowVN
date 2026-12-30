#!/usr/bin/env python3
"""Làm bộ dựng SMAPI cho Switch (bo-dung.zip) từ SMAPI-NX Builder: chữ Việt, menu MOD, bộ tương thích mod, chỗ đặt gói Việt hóa.

  python3 -I tools/dung_ban/smapi_switch/chuan_bi.py            # đường dẫn lấy ở cau_hinh.json, mục "smapi_switch"
  python3 -I tools/dung_ban/smapi_switch/chuan_bi.py <tệp ra> <chứng chỉ gốc .pem>     # chỉ để thử qua proxy có chứng chỉ riêng, đừng giao bản này

Chỉ chạy lại khi SMAPI-NX, menu MOD hoặc chữ SMAPI đổi. Chữ và ảnh của game do `dung_ban.py xuat switch` tự bỏ vào mỗi lần xuất.
Kết quả không có tệp nào của game: game lấy từ bản PC trên máy người dùng lúc họ bấm Dựng.
"""
import hashlib, importlib.util, json, os, struct, subprocess, sys, tempfile, urllib.request, zipfile

DAY = os.path.dirname(os.path.abspath(__file__)); GOC = os.path.dirname(os.path.dirname(os.path.dirname(DAY)))
KHO_VIET = 'https://sv.aow.vn/mod/api/v1/viet-hoa.json'
G = 'payload/SD/switch/smapi-nx/game'


def doc(p):
    with open(p, 'rb') as f: return f.read()


def ghi(p, d):
    os.makedirs(os.path.dirname(p), exist_ok=True)
    with open(p, 'wb') as f: f.write(d)


def chay(*a, **k):
    r = subprocess.run(a, capture_output=True, text=True, **k)
    if r.returncode: sys.exit(f'LỖI khi chạy {" ".join(a)}\n{r.stdout[-3000:]}{r.stderr[-3000:]}')
    return r.stdout


def bung(z, ra):
    with zipfile.ZipFile(z) as f:
        for i in f.infolist():
            t = i.filename.replace('\\', '/').partition('/')[2]  # bỏ thư mục ngoài cùng, tên đổi theo từng bản
            if t.startswith('/') or '..' in t.split('/'): sys.exit('LỖI: đường dẫn lạ trong zip: ' + t)
            if not t.endswith('/'): ghi(os.path.join(ra, t), f.read(i))


def thay(goc, bang):
    """Thay từng câu trong tệp script. Câu nào không còn đúng số lần thì dừng: SMAPI-NX đã đổi."""
    for tep, cau in bang.items():
        p = os.path.join(goc, tep); d = doc(p).decode('utf-8-sig').replace('\r\n', '\n')
        for en, vi in cau:
            n = d.count(en)
            if not n: sys.exit(f'LỖI: {tep} không còn câu: {en}')
            d = d.replace(en, vi)
        # BOM + CRLF: Windows PowerShell 5 đọc tệp không BOM theo bảng mã của máy, chữ Việt sẽ hỏng
        ghi(p, d.encode() if tep.endswith('.sh') else b'\xef\xbb\xbf' + d.replace('\n', '\r\n').encode())


# Trình biên dịch của SMAPI-NX đòi glibc 2.43, chỉ Ubuntu 26.04 trở lên mới có. Kèm sẵn để máy có Ubuntu cũ vẫn dựng được.
GLIBC = ('http://archive.ubuntu.com/ubuntu/pool/main/g/glibc/libc6_2.43-2ubuntu2_amd64.deb', 'c13775dc0c984403f3fcad229d14507a9f387763bd07ace1e5f93897ee6b8434')


def glibc(tam, ra):
    with urllib.request.urlopen(GLIBC[0], timeout=60) as r: d = r.read()
    if hashlib.sha256(d).hexdigest() != GLIBC[1]: sys.exit('LỖI: gói glibc sai SHA-256')
    ghi(tam + '/libc6.deb', d); chay('dpkg-deb', '-x', tam + '/libc6.deb', tam + '/libc6'); g = tam + '/libc6/usr/lib/x86_64-linux-gnu/'
    for f in ('ld-linux-x86-64.so.2', 'libc.so.6', 'libm.so.6'): ghi(f'{ra}/turbo-kit/glibc/{f}', doc(g + f))
    ghi(ra + '/LICENSES/glibc-LGPL-2.1.txt', doc(tam + '/libc6/usr/share/doc/libc6/copyright') + f'\nNguồn / Source: {GLIBC[0]}\n'.encode())


def them_mang(menu, goc_tin):
    """Bộ chạy .NET của SMAPI-NX không có OpenSSL: đưa HTTPS và mã băm của mbedTLS vào menu MOD (mang/CongSwitch.cs)."""
    ghi(menu + '/KhoMod/CongSwitch.cs', doc(DAY + '/mang/CongSwitch.cs')); ghi(menu + '/chung-chi-goc.pem', doc(goc_tin))
    for tep, cu, moi in (('Mod.cs', 'android, bai: bai);', 'android, new CongSwitch(), bai);'),
                         ('GuiLoi/BaoLoi.cs', 'May = new GuiMay();', 'May = new GuiMay(new AowVN.KhoMod.CongSwitch());'),
                         # Switch không có trình duyệt: mod phải bấm tải ở Nexus thì tải bằng máy khác rồi chép vào thư mục tai-ve cạnh game
                         ('BaoCai.cs', 'NoiTaiVe.Tim(CuaMay.Value, NoiTaiVe.LaDienThoai ? NoiTaiVe.BoNhoAndroid : null)', 'NoiTaiVe.Tim(MangSwitch.ThuMucTaiVe(StardewModdingAPI.Constants.GamePath), null)'),
                         ('MenuTai.cs', 'if (!MoTrinhDuyet.Mo(u.AbsoluteUri, this.Mt.NhatKy))', 'b.Loi = MangSwitch.CachTaiTay(u.Host);\n                if (false)'),
                         ('KhoMod/ThoTai.cs', 'bool moi = f.LastWriteTimeUtc >= this.TuLuc || f.CreationTimeUtc >= this.TuLuc;', 'const bool moi = true;   // Switch: thư mục riêng, tệp luôn được chép vào từ trước'),
                         ('MenuMod.csproj', '</Project>', '  <PropertyGroup><AllowUnsafeBlocks>true</AllowUnsafeBlocks></PropertyGroup>\n'
                          '  <ItemGroup><EmbeddedResource Include="chung-chi-goc.pem" LogicalName="chung-chi-goc" /></ItemGroup>\n</Project>')):
        d = doc(f'{menu}/{tep}').decode()
        if d.count(cu) != 1: sys.exit(f'LỖI: {tep} của menu MOD đã đổi, không còn đúng một chỗ: {cu}')
        ghi(f'{menu}/{tep}', d.replace(cu, moi).encode())


def them_va(menu):
    """Phần chỉ Switch cần (va/): sửa văng khi zoom, đỡ tốn bộ nhớ khi có mod mở rộng lớn, đi trong màn cấu hình mod bằng tay cầm, mô tả tiếng Việt cho mod đã cài."""
    for tep in os.listdir(DAY + '/va'):
        if tep.endswith('.cs'): ghi(f'{menu}/{tep}', doc(f'{DAY}/va/{tep}'))
    # chữ sửa ở kho-mod/tieng-viet.json, trang kho mod đã ghép sẵn theo mã mod
    kho = json.loads(urllib.request.urlopen(KHO_VIET, timeout=60).read())
    mo_ta = {ma: m['mo_ta_vi'] for ma, m in kho.items() if m.get('mo_ta_vi')}
    if len(mo_ta) < 50: sys.exit(f'LỖI: {KHO_VIET} chỉ có {len(mo_ta)} mô tả')
    ghi(menu + '/mo-ta-viet.json', json.dumps(json.loads(doc(DAY + '/va/mo-ta-them.json')) | mo_ta, ensure_ascii=False, sort_keys=True).encode())
    for tep, cu, moi in (('Mod.cs', 'TayCam.TayCam.Noi(helper, this.Monitor, this.ModManifest.UniqueID);', 'TayCam.TayCam.Noi(helper, this.Monitor, this.ModManifest.UniqueID);\n            VaZoom.Noi(this.ModManifest.UniqueID);\n            VaBoNho.Noi(this.ModManifest.UniqueID, this.Monitor);\n            DieuKhienGmcm.Noi(helper, this.Monitor);'),
                         ('Mod.cs', 'm.Mon = MonCuaMod.Chon(m.Ten, m.MaMod, m.MoTa);', 'm.Mon = MonCuaMod.Chon(m.Ten, m.MaMod, m.MoTa);\n                m.MoTa = MoTaViet.Cua(m.MaMod, m.MoTa);'),
                         # .NET của SMAPI-NX không có OpenSSL, MD5.Create() báo lỗi
                         ('SoatTep.cs', 'using var h = MD5.Create();', ''), ('SoatTep.cs', 'h.ComputeHash(s)', 'Md5Switch.Bam(s)'),
                         # gói Switch là .7z, menu MOD không lấy lại tệp nhạc từ đó được
                         ('Mod.cs', 'Hãy để tệp zip của gói game vào thư mục Tải về rồi mở lại game, game sẽ tự sửa.', 'Hãy chép lại gói Switch vào thẻ nhớ.'),
                         # vừa nạp ván thì game chưa kịp nhận ra tay cầm, câu chỉ dẫn lại nói tới phím F3
                         ('Wiki/WikiTrongGame.cs', 'Game1.options.gamepadControls ? NutMo is', 'Game1.options != null ? NutMo is'),
                         ('Wiki/WikiTrongGame.cs', '"Tra cứu wiki (F3)"', '"Tra cứu wiki"'),
                         ('MenuMod.csproj', '</Project>', '  <ItemGroup><EmbeddedResource Include="mo-ta-viet.json" LogicalName="mo-ta-viet" /></ItemGroup>\n</Project>')):
        d = doc(f'{menu}/{tep}').decode()
        if d.count(cu) != 1: sys.exit(f'LỖI: {tep} của menu MOD đã đổi, không còn đúng một chỗ: {cu}')
        ghi(f'{menu}/{tep}', d.replace(cu, moi).encode())


def chia_bo_nho(d):
    """Lúc mở, SMAPI-NX chia bộ nhớ của Switch thành hai phần cố định: 60% cho hình, tiếng, trình điều khiển và 40% (1280 MB) cho mã .NET. Từ khi VaBoNho.cs
    chỉ nạp hình của nơi đang đứng, phần đầu dùng chưa tới 1200 trong 1984 MB, còn phần .NET thì Stardew Valley Expanded làm đầy sau vài ngày chơi. Chia lại 50/50.
    Trong tệp .o là hai lệnh ARM64 tính x*16-x (rồi nhân 4 ra 60), thay bằng x*số khác."""
    cu = struct.pack('<II', 0xD37CEC40, 0xCB020000) + struct.pack('<I', 0xB24063E2) + struct.pack('<I', 0x8B020062) + struct.pack('<I', 0x8B000840)
    # mov w0, #50 ; mul x0, x2, x0 ; (hai lệnh giữa giữ nguyên) ; add x0, x2, x0
    moi = struct.pack('<II', 0x52800640, 0x9B007C40) + cu[8:16] + struct.pack('<I', 0x8B000040)
    if d.count(cu) != 1: sys.exit('LỖI: base.o của SMAPI-NX đã đổi chỗ chia bộ nhớ')
    return d.replace(cu, moi)


def main():
    ra = sys.argv[1] if len(sys.argv) > 1 else None; goc_tin = sys.argv[2] if len(sys.argv) > 2 else DAY + '/mang/chung-chi-goc.pem'
    c = json.loads(doc(os.path.join(os.path.dirname(DAY), 'cau_hinh.json'))); s = c['smapi_switch']
    with tempfile.TemporaryDirectory() as t:
        bo, ma = t + '/bo', t + '/ma'; os.makedirs(ma)
        chay('bash', '-c', 'git -C "$1" archive "$2" tools/smapi mods/smapi | tar x -C "$3"', '_', GOC, s['nhanh_smapi'], ma)
        them_mang(ma + '/tools/smapi/MenuMod', goc_tin); them_va(ma + '/tools/smapi/MenuMod')
        sp = importlib.util.spec_from_file_location('va_smapi', ma + '/tools/smapi/va_smapi.py'); va = importlib.util.module_from_spec(sp); sp.loader.exec_module(va)
        if hashlib.sha256(doc(s['bo_goc'])).hexdigest() != s['bo_goc_sha256']: sys.exit('LỖI: ' + s['bo_goc'] + ' sai SHA-256')
        bung(s['bo_goc'], bo)
        os.makedirs(t + '/cc'); m = va.May(t + '/cc')
        m.dung_menu(s['smapi_pc'], c['pc_game'], s['khoa_ban'])
        for ten, d in m.menu.items(): ghi(f'{bo}/mod-kem/{ten}', d)
        chay('dotnet', 'build', DAY + '/NoiBatTat', '-c', 'Release', '-v', 'q', '-o', t + '/noi', '--artifacts-path', t + '/noi-tam')
        dll = f'{bo}/{G}/StardewModdingAPI.dll'
        m.va('--tuong-thich', dll, t + '/1.dll'); chay('dotnet', t + '/noi/NoiBatTat.dll', t + '/1.dll', t + '/2.dll', m.dll)
        ghi(dll, doc(t + '/2.dll')); ghi(f'{bo}/{G}/smapi-internal/{va.DLL_DICH}', doc(m.dll))
        # lớp tương thích phải nạp trước mọi mod khác thì mới đỡ được mã cũ trong mod
        ghi(f'{bo}/{G}/smapi-internal/config.json', va.nap_som(doc(f'{bo}/{G}/smapi-internal/config.json')))
        for f in ('default', 'vi'): ghi(f'{bo}/{G}/smapi-internal/i18n/{f}.json', m.i18n)
        thay(bo, json.loads(doc(DAY + '/thay.json')))
        ghi(bo + '/builder/SoatTep.ps1', b'\xef\xbb\xbf' + doc(DAY + '/va/SoatTep.ps1').replace(b'\n', b'\r\n'))
        glibc(t, bo)
        ghi(bo + '/turbo-kit/base.o', chia_bo_nho(doc(bo + '/turbo-kit/base.o')))
        ghi(bo + '/turbo-kit/aowvn_mang.o', doc(s['mang_o'])); ghi(bo + '/LICENSES/mbedtls-Apache-2.0.txt', doc(DAY + '/mang/mbedtls-LICENSE.txt'))
        os.rename(bo + '/SMAPI-NX Builder.cmd', bo + '/DUNG-SMAPI-SWITCH.cmd')
        ghi(bo + '/LICENSES/SMAPI-NX-MIT.txt', doc(DAY + '/SMAPI-NX-LICENSE.txt'))
        ghi(bo + '/viet-hoa/Content/.giu', b'')
        co = [f for g, _, d in os.walk(bo) for f in d if f.lower() in ('stardew valley.dll', 'stardewvalley.gamedata.dll', 'monogame.framework.dll') or f.endswith('.xnb')]
        if co: sys.exit('LỖI: bộ dựng có tệp game: ' + ', '.join(co[:5]))
        ra = ra or s['bo_dung']; os.makedirs(os.path.dirname(ra), exist_ok=True)
        with zipfile.ZipFile(ra + '.tam', 'w', zipfile.ZIP_DEFLATED, compresslevel=6) as z:
            for g, _, d in sorted(os.walk(bo)):
                for f in sorted(d): z.write(os.path.join(g, f), os.path.relpath(os.path.join(g, f), bo))
        os.replace(ra + '.tam', ra)
        print('xong', ra, os.path.getsize(ra) >> 20, 'MB')


if __name__ == '__main__': main()

#!/usr/bin/env python3
"""Làm bộ dựng SMAPI cho Switch (bo-dung.zip) từ SMAPI-NX Builder: chữ Việt, menu MOD, bộ tương thích mod, chỗ đặt gói Việt hóa.

  python3 -I tools/dung_ban/smapi_switch/chuan_bi.py            # đường dẫn lấy ở cau_hinh.json, mục "smapi_switch"

Chỉ chạy lại khi SMAPI-NX, menu MOD hoặc chữ SMAPI đổi. Chữ và ảnh của game do `dung_ban.py xuat switch` tự bỏ vào mỗi lần xuất.
Kết quả không có tệp nào của game: game lấy từ bản PC trên máy người dùng lúc họ bấm Dựng.
"""
import hashlib, importlib.util, json, os, subprocess, sys, tempfile, urllib.request, zipfile

DAY = os.path.dirname(os.path.abspath(__file__)); GOC = os.path.dirname(os.path.dirname(os.path.dirname(DAY)))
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


def main():
    c = json.loads(doc(os.path.join(os.path.dirname(DAY), 'cau_hinh.json'))); s = c['smapi_switch']
    with tempfile.TemporaryDirectory() as t:
        bo, ma = t + '/bo', t + '/ma'; os.makedirs(ma)
        chay('bash', '-c', 'git -C "$1" archive "$2" tools/smapi mods/smapi | tar x -C "$3"', '_', GOC, s['nhanh_smapi'], ma)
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
        for f in ('default', 'vi'): ghi(f'{bo}/{G}/smapi-internal/i18n/{f}.json', m.i18n)
        thay(bo, json.loads(doc(DAY + '/thay.json')))
        glibc(t, bo)
        os.rename(bo + '/SMAPI-NX Builder.cmd', bo + '/DUNG-SMAPI-SWITCH.cmd')
        ghi(bo + '/LICENSES/SMAPI-NX-MIT.txt', doc(DAY + '/SMAPI-NX-LICENSE.txt'))
        ghi(bo + '/viet-hoa/Content/.giu', b'')
        co = [f for g, _, d in os.walk(bo) for f in d if f.lower() in ('stardew valley.dll', 'stardewvalley.gamedata.dll', 'monogame.framework.dll') or f.endswith('.xnb')]
        if co: sys.exit('LỖI: bộ dựng có tệp game: ' + ', '.join(co[:5]))
        os.makedirs(os.path.dirname(s['bo_dung']), exist_ok=True)
        with zipfile.ZipFile(s['bo_dung'] + '.tam', 'w', zipfile.ZIP_DEFLATED, compresslevel=6) as z:
            for g, _, d in sorted(os.walk(bo)):
                for f in sorted(d): z.write(os.path.join(g, f), os.path.relpath(os.path.join(g, f), bo))
        os.replace(s['bo_dung'] + '.tam', s['bo_dung'])
        print('xong', s['bo_dung'], os.path.getsize(s['bo_dung']) >> 20, 'MB')


if __name__ == '__main__': main()

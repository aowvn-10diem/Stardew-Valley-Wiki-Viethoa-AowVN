#!/usr/bin/env python3
"""Làm bộ dựng SMAPI cho Switch (bo-dung.zip) từ SMAPI-NX Builder: chữ Việt, menu MOD, bộ tương thích mod, chỗ đặt gói Việt hóa.

  python3 -I tools/dung_ban/smapi_switch/chuan_bi.py            # đường dẫn lấy ở cau_hinh.json, mục "smapi_switch"

Chỉ chạy lại khi SMAPI-NX, menu MOD hoặc chữ SMAPI đổi. Chữ và ảnh của game do `dung_ban.py xuat switch` tự bỏ vào mỗi lần xuất.
Kết quả không có tệp nào của game: game lấy từ bản PC trên máy người dùng lúc họ bấm Dựng.
"""
import importlib.util, json, os, re, shutil, subprocess, sys, tempfile, zipfile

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
            t = i.filename.replace('\\', '/').removeprefix('SMAPI-NX-Builder/')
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
        ghi(p, b'\xef\xbb\xbf' + d.replace('\n', '\r\n').encode())


def main():
    c = json.loads(doc(os.path.join(os.path.dirname(DAY), 'cau_hinh.json'))); s = c['smapi_switch']
    with tempfile.TemporaryDirectory() as t:
        bo, ma = t + '/bo', t + '/ma'; os.makedirs(ma)
        chay('bash', '-c', 'git -C "$1" archive "$2" tools/smapi mods/smapi | tar x -C "$3"', '_', GOC, s['nhanh_smapi'], ma)
        sp = importlib.util.spec_from_file_location('va_smapi', ma + '/tools/smapi/va_smapi.py'); va = importlib.util.module_from_spec(sp); sp.loader.exec_module(va)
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

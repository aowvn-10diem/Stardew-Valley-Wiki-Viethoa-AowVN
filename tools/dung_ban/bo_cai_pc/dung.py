#!/usr/bin/env python3
"""Đóng bộ cài PC một tệp .exe cho Steam, GOG, Epic.

  python3 -I tools/dung_ban/bo_cai_pc/dung.py --pc <zip của `dung_ban.py xuat pc`> --smapi <zip của `va_smapi.py xuat pc`> --game <thư mục game PC gốc 1.6.15> --ra <thư mục>

Trong .exe chỉ có tệp AowVN đã việt hóa và SMAPI. Tiếng Anh cho nút ENGLISH, tệp chạy của game được làm lúc cài, từ game
của chính người chơi. --game chỉ dùng để lấy mã băm bản gốc (biết máy người chơi có bị sửa từ trước không).
Cần: dotnet SDK 8, pillow. Dữ liệu có ảnh game đã sửa nên không đưa .exe lên GitHub.
"""
import argparse, datetime, hashlib, io, json, os, shutil, subprocess, sys, tempfile, zipfile
from PIL import Image

DAY = os.path.dirname(os.path.abspath(__file__))
ENG = '.ru-RU.xnb'


def goi(pc, smapi, game):
    """-> (byte của goi.zip, số tệp)"""
    muc, anh = {}, []
    with open(os.path.join(game, 'Content', 'ContentHashes.json'), encoding='utf-8-sig') as f:
        goc = {'Content/' + k.replace('\\', '/'): v for k, v in json.load(f).items()}
    with zipfile.ZipFile(pc) as z:
        for t in z.namelist():
            if t.endswith(ENG): anh.append(t[:-len(ENG)])   # y nguyên tệp tiếng Anh của game: để máy người chơi tự chép
            else: muc['game/' + t] = z.read(t)
    lech = [t for t in anh if hashlib.md5(zipfile.ZipFile(pc).read(t + ENG)).hexdigest().upper() != goc.get(t + '.xnb')]
    if lech: sys.exit('LỖI: tệp ENGLISH không trùng bản gốc: %s' % lech[:5])
    if not anh or any(not t[5:].startswith('Content/') for t in muc): sys.exit('LỖI: gói PC có cấu trúc lạ')
    with zipfile.ZipFile(smapi) as z:
        dat = next(i for i in z.namelist() if i.endswith('internal/windows/install.dat'))
        with zipfile.ZipFile(io.BytesIO(z.read(dat))) as y:
            muc.update({'game/' + i: y.read(i) for i in y.namelist() if not i.endswith('/')})
    for t in ('StardewModdingAPI.exe', 'Mods/AowVN.MenuMod/AowVN.MenuMod.dll', 'Mods/AowVN.TuongThich/AowVN.TuongThich.dll'):
        if 'game/' + t not in muc: sys.exit('LỖI: gói SMAPI thiếu ' + t)
    muc['game/smapi-internal/aowvn-tich-hop'] = b''   # Dich.cs thấy tệp này thì thu nhỏ cửa sổ console
    can = {t[5:] for t in muc if t.startswith('game/Content/')} | {t + ENG for t in anh}
    muc['goc.txt'] = ''.join('%s\t%s\n' % (t, goc[t]) for t in sorted(can) if t in goc).encode()
    muc['tieng-anh.txt'] = ''.join(t + '\n' for t in sorted(anh)).encode()
    b = io.BytesIO()
    with zipfile.ZipFile(b, 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for t, d in sorted(muc.items()): z.writestr(zipfile.ZipInfo(t, (2026, 1, 1, 0, 0, 0)), d, zipfile.ZIP_DEFLATED)
    return b.getvalue(), len(muc) - 2 + len(anh)


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    for t in ('pc', 'smapi', 'game', 'ra'): p.add_argument('--' + t, required=True)
    p.add_argument('--ban', default=datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).strftime('%Y%m%d-%H%M'))
    a = p.parse_args(); os.makedirs(a.ra, exist_ok=True)
    with tempfile.TemporaryDirectory() as t:
        d, n = goi(a.pc, a.smapi, a.game)
        with open(t + '/goi.zip', 'wb') as f: f.write(d)
        Image.open(os.path.join(DAY, '..', 'bo_cai_switch', 'icon.jpg')).save(t + '/icon.ico', sizes=[(s, s) for s in (16, 32, 48, 256)])
        shutil.copytree(DAY, t + '/ma', ignore=shutil.ignore_patterns('bin', 'obj', 'build'))
        r = subprocess.run(['dotnet', 'build', t + '/ma', '-c', 'Release', '-v', 'q', '-nologo', '-p:Goi=' + t + '/goi.zip', '-p:BieuTuong=' + t + '/icon.ico', '-p:Ban=' + a.ban, '-o', t + '/ra'],
                           capture_output=True, text=True, env=dict(os.environ, DOTNET_CLI_TELEMETRY_OPTOUT='1'))
        if r.returncode: sys.exit(r.stdout[-5000:] + r.stderr[-2000:])
        ra = os.path.join(a.ra, 'AowVN-Viet-hoa-Stardew-1.6.15.exe')
        shutil.copy(t + '/ra/AowVN-Viet-hoa-Stardew.exe', ra)
    with open(ra, 'rb') as f: b = f.read()
    with open(os.path.join(DAY, 'HUONG_DAN.md'), encoding='utf-8') as f, open(os.path.join(a.ra, 'HUONG_DAN.md'), 'w', encoding='utf-8') as g: g.write(f.read().replace('{BAN}', a.ban))
    print('%s  %d tệp  %.1f MB  sha256 %s' % (ra, n, len(b) / 1e6, hashlib.sha256(b).hexdigest()))


if __name__ == '__main__': main()

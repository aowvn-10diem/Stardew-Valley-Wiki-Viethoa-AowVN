#!/usr/bin/env python3
"""Thử bộ cài .exe trên bản sao game: cài, cập nhật, gỡ, đứt giữa chừng, Steam ghi đè, có SMAPI sẵn, sai phiên bản.

  python3 -I tools/dung_ban/bo_cai_pc/kiem.py --exe <bộ cài> --game <game PC gốc> --pc <zip `dung_ban.py xuat pc`> --o-c <thư mục drive_c của Wine> --chay <lệnh chạy Wine>

Cần Wine 9 + wine-mono 8.1. Bản sao game dùng liên kết cứng nên --game và --o-c phải cùng ổ đĩa. Mất khoảng một phút.
"""
import argparse, hashlib, json, os, re, shutil, subprocess, sys, time, zipfile
from concurrent.futures import ThreadPoolExecutor

p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
for t in ('exe', 'game', 'pc', 'o-c', 'chay'): p.add_argument('--' + t, required=True)
p.add_argument('--chi', default='', help='chỉ chạy kịch bản có tên hàm chứa chữ này')
a = p.parse_args()
GOC = os.path.join(a.o_c, 'kiem bộ cài'); loi = 0
shutil.rmtree(GOC, ignore_errors=True); os.makedirs(GOC)


def bam(f):
    with open(f, 'rb') as h: return hashlib.md5(h.read()).hexdigest().upper()


def cay(d): return {os.path.relpath(os.path.join(x, f), d): bam(os.path.join(x, f)) for x, _, fs in os.walk(d) for f in fs}


def moi(ten):
    d = os.path.join(GOC, ten); subprocess.run(['cp', '-al', a.game, d], check=True)
    os.makedirs(d + '.exe'); shutil.copy(a.exe, d + '.exe/' + may(d)); return d


def may(d): return 'bc-%s.exe' % hashlib.md5(d.encode()).hexdigest()[:8]   # tên riêng để tắt đúng bản đang thử


def ghi(d, rel, b):   # thay cả tệp, không ghi xuyên liên kết cứng
    f = os.path.join(d, rel); os.makedirs(os.path.dirname(f), exist_ok=True)
    if os.path.exists(f): os.remove(f)
    with open(f, 'wb') as h: h.write(b)


def lenh(d, viec): return [*a.chay.split(), 'wine', d + '.exe/' + may(d), '--im', viec, 'C:\\' + os.path.relpath(d, a.o_c).replace('/', '\\')]
def chay(d, viec): return subprocess.run(lenh(d, viec), capture_output=True, timeout=120).returncode


def xet(ten, dung, them=''):
    global loi
    loi += not dung; print('ĐẠT ' if dung else 'HỎNG', ten, '' if dung else them, flush=True)


def lech(x, y): return sorted(k for k in x.keys() | y.keys() if x.get(k) != y.get(k))[:8]


goc = cay(a.game)
with zipfile.ZipFile(a.pc) as z: pc = {t: hashlib.md5(z.read(t)).hexdigest().upper() for t in z.namelist()}


def du(d):
    """Đã Việt hóa đủ: khớp từng byte với gói pc, SMAPI tại chỗ, mã băm trong ContentHashes.json đúng hết."""
    c = cay(d); h = json.load(open(d + '/Content/ContentHashes.json', encoding='utf-8-sig'))
    sai = [t for t in pc if c.get(t) != pc[t]] + ['hash ' + k for k, v in h.items() if c['Content/' + k] != v]
    if c.get('Stardew Valley - khong mod.exe') != goc['Stardew Valley.exe'] or c['Stardew Valley.exe'] == goc['Stardew Valley.exe']: sai.append('exe')
    if c.get('StardewModdingAPI.deps.json') != goc['Stardew Valley.deps.json'] or 'StardewModdingAPI.dll' not in c: sai.append('smapi')
    return sai


def dut(ten, dieu_kien):
    """Bấm tắt bộ cài giữa chừng lúc dieu_kien đúng."""
    d = moi(ten); q = subprocess.Popen(lenh(d, '--cai'), stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL); het = time.time() + 60
    while not dieu_kien(d) and q.poll() is None and time.time() < het: time.sleep(.002)
    subprocess.run(['pkill', '-9', '-f', may(d)]); q.wait(); return d


def cai_go():
    d = moi('Trò chơi')
    xet('cài mới, đường dẫn có dấu', chay(d, '--cai') == 0 and not du(d), str(du(d)[:5]))
    xet('cài đè lần hai', chay(d, '--cai') == 0 and not du(d))
    os.makedirs(d + '/Mods/ModRieng'); ghi(d, 'Mods/ModRieng/manifest.json', b'{}')
    os.rename(d + '/Mods/ConsoleCommands', d + '/Mods/.ConsoleCommands')
    ghi(d, 'smapi-internal/aowvn-bat-tat-mod.txt', b'x'); ghi(d, 'smapi-internal/config.json', b'{"chinh":1}'); ghi(d, 'Mods/AowVN.MenuMod/config.json', b'{}')
    xet('cập nhật giữ mod riêng, mod đang tắt', chay(d, '--cai') == 0 and os.path.exists(d + '/Mods/.ConsoleCommands/ConsoleCommands.dll') and not os.path.exists(d + '/Mods/ConsoleCommands') and os.path.exists(d + '/Mods/ModRieng/manifest.json'))
    xet('gỡ: về y bản gốc, chỉ còn mod riêng', chay(d, '--go') == 0 and lech(cay(d), goc) == ['Mods/ModRieng/manifest.json'], str(lech(cay(d), goc)))
    xet('gỡ lần hai báo lỗi, không đụng gì', chay(d, '--go') == 1 and lech(cay(d), goc) == ['Mods/ModRieng/manifest.json'])


def steam():
    d = moi('Steam ghi de'); chay(d, '--cai')
    for t in ('Stardew Valley.exe', 'Content/Strings/UI.xnb', 'Content/ContentHashes.json'): ghi(d, t, open(os.path.join(a.game, t), 'rb').read())
    xet('Steam kiểm tra tệp rồi cài lại', chay(d, '--cai') == 0 and not du(d), str(du(d)[:5]))
    moi_ui = b'ban game moi'; ghi(d, 'Content/Strings/UI.xnb', moi_ui)
    chay(d, '--go'); c = cay(d)
    xet('gỡ sau khi Steam cập nhật: giữ tệp mới của Steam', lech(c, goc) == ['Content/Strings/UI.xnb'] and open(d + '/Content/Strings/UI.xnb', 'rb').read() == moi_ui, str(lech(c, goc)))


def smapi_rieng():
    d = moi('co SMAPI'); them = {'StardewModdingAPI.dll': b'smapi rieng', 'smapi-internal/config.json': b'{"rieng":1}', 'smapi-internal/rieng.txt': b'1', 'Mods/ModRieng/a.txt': b'1', 'StardewModdingAPI.deps.json': b'{}'}
    for t, b in them.items(): ghi(d, t, b)
    truoc = cay(d)
    xet('game có SMAPI cài riêng: cài rồi gỡ trả lại đủ', chay(d, '--cai') == 0 and not du(d) and chay(d, '--go') == 0 and not lech(cay(d), truoc), str(lech(cay(d), truoc)))


def sai_ban():
    d = moi('sai ban'); b = bytearray(open(a.game + '/Stardew Valley.dll', 'rb').read()); n = 0
    for m in re.finditer(re.escape('1.6.15.'.encode('utf-16le')), bytes(b)): b[m.start():m.end()] = '1.6.14.'.encode('utf-16le'); n += 1
    ghi(d, 'Stardew Valley.dll', bytes(b)); truoc = cay(d)
    xet('game bản khác: từ chối, không đụng gì', n and chay(d, '--cai') == 1 and not lech(cay(d), truoc))


def chi_doc():
    d = moi('chi doc'); os.remove(d + '/Content/Strings/UI.xnb'); shutil.copy(a.game + '/Content/Strings/UI.xnb', d + '/Content/Strings/UI.xnb'); os.chmod(d + '/Content/Strings/UI.xnb', 0o444)
    xet('tệp game bị đặt chỉ đọc', chay(d, '--cai') == 0 and not du(d) and chay(d, '--go') == 0 and not lech(cay(d), goc), str(lech(cay(d), goc)))


def dut_sao_luu(ten='dut luc sao luu', dk=lambda d: os.path.exists(d + '/aowvn-viethoa/sao-luu/Content/Data')):
    d = dut(ten, dk); giua = bool(du(d))
    xet(ten + ': cài lại rồi gỡ', giua and chay(d, '--cai') == 0 and not du(d) and chay(d, '--go') == 0 and not lech(cay(d), goc), 'giữa chừng=%s %s' % (giua, lech(cay(d), goc)))


def dang_thay(d): return os.path.exists(d + '/StardewModdingAPI.dll') or os.path.exists(d + '/smapi-internal')
def dut_thay(): dut_sao_luu('dut luc thay tep', dang_thay)


def dut_go():
    d = dut('dut roi go', dang_thay); giua = bool(du(d))
    xet('đứt lúc thay tệp rồi gỡ luôn', giua and chay(d, '--go') == 0 and not lech(cay(d), goc), 'giữa chừng=%s %s' % (giua, lech(cay(d), goc)))


with ThreadPoolExecutor(4) as ex:
    list(ex.map(lambda f: f(), [f for f in (cai_go, steam, smapi_rieng, sai_ban, chi_doc, dut_sao_luu, dut_thay, dut_go) if a.chi in f.__name__]))
xet('bản game gốc dùng để thử còn nguyên', not lech(cay(a.game), goc))
if not loi: shutil.rmtree(GOC)
print('%d lỗi' % loi); sys.exit(bool(loi))

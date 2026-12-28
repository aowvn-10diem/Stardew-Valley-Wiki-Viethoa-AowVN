#!/usr/bin/env python3
"""Thử cài, cập nhật, gỡ trên thẻ nhớ giả (thư mục tạm). Dùng: python3 -I kiem.py [<thư mục thẻ thật đã xuất>]"""
import os, subprocess, sys, tempfile
DAY = os.path.dirname(os.path.abspath(__file__)); BO = os.path.dirname(DAY); sys.path.insert(0, BO)
import nro
G = 'atmosphere/contents/0100E65002BB8000/romfs/Content/'


def ghi(p, d): os.makedirs(os.path.dirname(p), exist_ok=True); open(p, 'wb').write(d)
def cay(r): return {os.path.relpath(os.path.join(a, f), r): open(os.path.join(a, f), 'rb').read() for a, _, fs in os.walk(r) for f in fs}
def dir_(r): return sorted(os.path.relpath(os.path.join(a, x), r) for a, ds, _ in os.walk(r) for x in ds)


with tempfile.TemporaryDirectory() as t:
    exe = t + '/thu'
    subprocess.run(['gcc', '-Wall', '-Wno-format-truncation', '-g', '-fsanitize=address,undefined', '-o', exe, DAY + '/thu.c', BO + '/source/cai.c', BO + '/source/man.c', BO + '/source/nhat_ky.c'], check=True)
    def chay(*a, loi=0):
        r = subprocess.run([exe, *a], capture_output=True, text=True); assert r.returncode == loi, (a, r.stdout, r.stderr); return r.stdout.strip()
    A, B = {G + 'Strings/UI.xnb': b'a' * 3000000, G + 'Data/Mail.xnb': b'mail', G + 'Fonts/x.xnb': b''}, {G + 'Strings/UI.xnb': b'b' * 10, G + 'Maps/town.xnb': b'town'}
    for ten, bo in (('1', A), ('2', B)):
        for k, v in bo.items(): ghi(f'{t}/n{ten}/{k}', v)
        nro.nguon(f'{t}/n{ten}', 'ban' + ten, f'{t}/r{ten}')
    r1, r2, the = t + '/r1/', t + '/r2/', t + '/the/'
    goc = {'atmosphere/config/a.ini': b'1', G + 'Data/Mail.xnb': b'mod khac', G + 'Data/Rieng.xnb': b'rieng', 'atmosphere/contents/01/x': b'x'}
    for k, v in goc.items(): ghi(the + k, v)
    os.mkdir(the + 'switch')   # máy có hbmenu luôn có sẵn thư mục này
    d0 = dir_(the)
    assert chay('xem', r1, the) == '|ban1|3|0|0'
    chay('go', r1, the, loi=1); assert cay(the) == goc
    chay('cai', r1, the); c = cay(the); assert all(c[k] == v for k, v in A.items()) and c[G + 'Data/Rieng.xnb'] == b'rieng'
    chay('cai', r1, the); assert cay(the) == c                                    # cài lại không đổi gì
    assert chay('xem', r2, the) == 'ban1|ban2|2|0|0'
    chay('cai', r2, the); c = cay(the)                                             # cập nhật: tệp thừa đi, tệp mod khác về
    assert all(c[k] == v for k, v in B.items()) and G + 'Fonts/x.xnb' not in c and c[G + 'Data/Mail.xnb'] == b'mod khac'
    chay('go', r2, the); assert cay(the) == goc and dir_(the) == d0, cay(the).keys()
    # đứt giữa chừng: nguồn thiếu một tệp, sau đó gỡ vẫn sạch
    chay('cai', r1, the); os.remove(r2 + 'the/' + G + 'Strings/UI.xnb'); chay('cai', r2, the, loi=1)
    assert 'chưa cài xong' in chay('xem', r1, the); chay('go', r1, the); assert cay(the) == goc and dir_(the) == d0
    # mod XNB: áp tệp mới, không đè tệp Việt hóa, bỏ mod SMAPI; gỡ thì sạch, thư mục mod còn nguyên
    M = 'switch/aowvn-viethoa/mod/'
    for k, v in ((M + 'Meo/Content/Animals/cat.xnb', b'meo'), (M + 'Goi/ngoai/content/Strings/UI.xnb', b'en'), (M + 'Smapi/manifest.json', b'{}'),
                 (M + 'Goi/Portraits/khong-co-content.xnb', b'0'), ('atmosphere/crash_reports/0000000001_0100e65002bb8000.log', b'loi cu'),
                 ('atmosphere/crash_reports/0000000002_0100e65002bb8000.log', b'loi moi\n'), ('atmosphere/crash_reports/0000000003_0100000000001000.log', b'may khac')): ghi(the + k, v)
    truoc, log = cay(the), t + '/log.txt'
    assert chay('xem', r1, the) == '|ban1|3|1|0'; chay('cai', r1, the, log); c = cay(the)
    assert c[G + 'Animals/cat.xnb'] == b'meo' and c[G + 'Strings/UI.xnb'] == A[G + 'Strings/UI.xnb'] and G + 'Portraits/khong-co-content.xnb' not in c
    l = open(log, encoding='utf8').read(); assert 'loi moi' in l and 'loi cu' not in l and 'may khac' not in l and 'Bỏ qua mod SMAPI' in l and '1 tệp mod' in l, l
    ghi(the + G + 'Strings/UI.xnb', b'hong'); os.remove(the + G + 'Fonts/x.xnb'); assert chay('xem', r1, the) == 'ban1|ban1|3|1|2'
    chay('cai', r1, the); assert cay(the) == c
    chay('go', r1, the); assert cay(the) == truoc
    # nhật ký SMAPI: thiếu thì không tạo tệp; có thì giữ đầu và đuôi tệp dài
    assert not os.path.exists(log + '.smapi'); X = 'switch/smapi-nx/'; L = X + 'home/.config/StardewValley/ErrorLogs/SMAPI-latest.txt'
    for k, v in ((X + 'smapi_nx.nro', b'NRO0'), (L, b'DAU' + b'x' * 500000 + b'CUOI'), (X + 'game/smapi-nx-error.txt', b'')): ghi(the + k, v)
    chay('xem', r1, the, log); s = open(log + '.smapi', 'rb').read()
    assert b'DAU' in s and b'CUOI' in s and s.count(b'x') < 300100 and 'cắt bớt'.encode() in s and 'dữ liệu game THIẾU' in open(log, encoding='utf8').read(), len(s)
    # sổ hỏng hoặc trỏ ra ngoài: không đụng tệp nào
    so = the + 'switch/aowvn-viethoa/da-cai.txt'
    for x in (b'v\n1 atmosphere/contents/../../a\n', b'v\n1 Nintendo/save\n', b'v\nrac\n'):
        ghi(so, x); truoc = cay(the); chay('go', r1, the, loi=1); chay('cai', r1, the, loi=1); assert cay(the) == truoc
    if len(sys.argv) > 1:   # bộ thật
        nro.nguon(sys.argv[1], 'that', t + '/r3'); m = t + '/moi/'; os.mkdir(m); chay('cai', t + '/r3/', m); c = cay(m)
        g = cay(sys.argv[1]); assert {k: v for k, v in c.items() if k.startswith('atmos')} == {k: v for k, v in g.items() if k.startswith('atmos')}; print('bộ thật:', len(c) - 1, 'tệp')
        chay('go', t + '/r3/', m); assert not cay(m)
print('ĐẠT')

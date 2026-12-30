#!/usr/bin/env python3
"""Ghép bộ PNG việt hóa (1x, alpha thẳng) vào XNB của APK Android và gói PC.

Dùng: python3 -I tools/ghep_anh/ghep_anh.py <apk_goc> <png_goc> <png_viet> <thu_muc_ra> [LanguageButtons_android.png]
  apk_goc   APK 1.6.15.3 CHƯA việt hóa (nguồn điểm ảnh gốc)
  png_goc   thư mục PNG gốc tiếng Anh (goi_2_toan_bo_png.zip đã giải nén, chứa LooseSprites/ Maps/ ...)
  png_viet  thư mục PNG đã vẽ, cùng cây thư mục (vd anh-viet-hoa-V9/png_1x_V9)
Ra: <ra>/apk/assets/Content/*.xnb (đưa vào build_apk_vi.py hoặc thay_tep_apk.py) và <ra>/pc/Content/*.xnb

Nguyên tắc: chỉ thay điểm ảnh mà PNG việt khác PNG gốc, điểm còn lại giữ nguyên từng byte của game.
- XNB lưu màu ĐÃ nhân alpha, PNG giao đội vẽ là alpha thẳng nên phải nhân lại.
- Android: texture đệm tới lũy thừa 2, trường w/h = 2 số 16 bit (cỡ đệm | cỡ thật); giữ nguyên.
- PC: cùng điểm ảnh, không đệm. Không cần giải LZX vì điểm ảnh gốc hai bản trùng nhau; chỗ nào lệch
  (MobileAtlas) thì lấy từ PNG gốc xuất từ PC.
- LanguageButtons do đội vẽ trả ở dạng ảnh đệm, màu đã nhân alpha: dùng thẳng.
Cần: lz4, pillow, numpy. Không commit PNG/XNB của game vào repo.
"""
import os, struct, sys, zipfile
from concurrent.futures import ProcessPoolExecutor
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
import build_apk_vi as B
import lz4.block
import numpy as np
from PIL import Image


def doc_tex(body):
    """-> (mảng h×w×4 đã đệm, (w thật, h thật), vị trí ngay sau type id, vị trí dữ liệu)"""
    n, p = B.r7(body, 0); ten, p = B.rstr(body, p); p += 4
    assert n == 1 and 'Texture2DReader' in ten, ten
    _, p = B.r7(body, p); _, p = B.r7(body, p)
    dau = p
    fmt, w, h, mip, sz = struct.unpack('<5I', body[p:p + 20]); p += 20
    assert fmt == 0 and mip == 1, (fmt, mip)
    tw, th = w, h
    if w >> 16: tw, w = w >> 16, w & 0xFFFF
    if h >> 16: th, h = h >> 16, h & 0xFFFF
    assert sz == w * h * 4 == len(body) - p, (w, h, sz)
    return np.frombuffer(body[p:], np.uint8).reshape(h, w, 4), (tw, th), dau, p


def nhan_alpha(a):
    a = a.astype(np.uint16); o = a.copy()
    o[..., :3] = (a[..., :3] * a[..., 3:] + 127) // 255
    return o.astype(np.uint8)


def bo_nhan(a):   # đúng công thức của công cụ đã xuất PNG gốc (làm tròn lên)
    al = a[..., 3:].astype(np.float64)
    c = np.where(al > 0, np.minimum(np.ceil(a[..., :3] * (255 / np.maximum(al, 1))), 255), 0)
    return np.concatenate([c, al], 2).astype(np.uint8)


def khac(x, y):   # khác nhau và ít nhất một bên nhìn thấy được
    return (x != y).any(2) & ((x[..., 3] > 0) | (y[..., 3] > 0))


def png(p): return np.array(Image.open(p).convert('RGBA'))


def goi(body, nen):
    c = lz4.block.compress(body, mode='high_compression', store_size=False)
    return b'XNB' + nen + bytes([5, 0x40]) + struct.pack('<II', 14 + len(c), len(body)) + c


def ghi(p, d):
    os.makedirs(os.path.dirname(p), exist_ok=True)
    with open(p, 'wb') as f: f.write(d)


def mot_anh(viec):
    ten, xnb, png_goc, png_viet, ra, da_dem = viec
    body = B.xnb_load(xnb)[1]
    a, (w, h), dau, p = doc_tex(body)
    moi = a.copy(); that = a[:h, :w]
    if da_dem:
        v = png(png_viet); assert v.shape == a.shape, (ten, v.shape, a.shape)
        d = khac(v, a); assert not d[h:].any() and not d[:, w:].any(), ten + ': vẽ ra ngoài vùng ảnh thật'
        moi[d] = v[d]; pc = moi[:h, :w]
    else:
        g, v = png(png_goc), png(png_viet)
        assert g.shape == v.shape == that.shape, (ten, g.shape, v.shape, that.shape)
        d = khac(v, g); m = nhan_alpha(v)
        moi[:h, :w][d] = m[d]
        pc = that.copy(); lech = khac(bo_nhan(that), g)
        pc[lech] = nhan_alpha(g)[lech]; pc[d] = m[d]
    ghi(f'{ra}/apk/assets/Content/{ten}.xnb', goi(body[:p] + moi.tobytes(), b'a'))
    ghi(f'{ra}/pc/Content/{ten}.xnb',
        goi(body[:dau] + struct.pack('<5I', 0, w, h, 1, w * h * 4) + pc.tobytes(), b'w'))
    return ten, int(d.sum())


def main(apk, goc, viet, ra, nut=None):
    z = zipfile.ZipFile(apk); viec = []
    for dp, _, fs in os.walk(viet):
        for f in sorted(fs):
            if not f.endswith('.png'): continue
            ten = os.path.relpath(os.path.join(dp, f), viet)[:-4].replace(os.sep, '/')
            viec.append((ten, z.read(f'assets/Content/{ten}.xnb'), f'{goc}/{ten}.png', f'{viet}/{ten}.png', ra, False))
    if nut:
        ten = 'LooseSprites/LanguageButtons'
        viec.append((ten, z.read(f'assets/Content/{ten}.xnb'), None, nut, ra, True))
    with ProcessPoolExecutor() as ex:
        for ten, n in ex.map(mot_anh, viec): print(f'{n:6d} điểm ảnh  {ten}')
    print('xong', len(viec), 'ảnh')


if __name__ == '__main__':
    main(*sys.argv[1:6])

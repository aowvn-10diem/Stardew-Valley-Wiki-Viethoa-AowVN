"""Vẽ lại ảnh nút chọn ngôn ngữ LooseSprites/LanguageButtons.

- Ô ENGLISH (vị trí đầu menu, mã en)  -> "Tiếng Việt" (vì bản Việt hóa thay vào tệp tiếng Anh gốc)
- Ô РУССКИЙ  (vị trí 3 trên Android, 2 trên PC, mã ru) -> "ENGLISH" (đi cùng chep_ngon_ngu_ru.py
  để nút này mở tiếng Anh gốc)

Chữ "Tiếng Việt" ghép từ chính nét chữ trong ảnh gốc của máy người dùng (không phát tán ảnh gốc):
T hoa (TÜRKÇE), Ê (PORTUGUÊS) thêm dấu sắc / dấu nặng vẽ tay, n (ESPAÑOL bỏ dấu ngã), g, t (PORTUGUÊS),
i (thân chữ l của ESPAÑOL), V hoa vẽ tay theo độ dày nét chữ gốc.

Bố cục ảnh (đo từ mã LanguageSelectionMenu 1.6.15 PC và Android): mỗi ô 174x39, hai trạng thái
(thường, rê chuột) xếp dọc 78 px. SpriteIndex 0..6 ở cột trái, 7..11 ở cột phải. en = 0, ru = 3.

Dùng: python3 -I tools/apk_font/language_buttons.py <LanguageButtons.xnb gốc> <xnb ra> [a|w] [preview.png]
"""
import os, sys, struct
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import xnb
from sdict import pack
from PIL import Image

CW, CH, STEP = 174, 39, 78
TXT_N, TXT_H = (206, 82, 82, 255), (238, 116, 116, 255)   # màu chữ: thường / rê chuột


def cell(idx):
    return (0, idx * STEP) if idx <= 6 else (CW, (idx - 7) * STEP)


def la_chu(p):
    return p[3] > 0 and p[0] - p[1] > 90 and abs(p[1] - p[2]) < 15


def read_tex(path):
    pl, ver, fl, body = xnb.load(path)
    rd, sh, p = xnb.header(body)
    assert 'Texture2DReader' in rd[0][0]
    p += 1  # type id
    fmt, w, h, mips = struct.unpack('<iiii', body[p:p + 16]); p += 16
    sz = struct.unpack('<i', body[p:p + 4])[0]; p += 4
    if not (fmt == 0 and sz == w * h * 4):
        # Bản Android ghi mỗi trường w/h là 2 số 16 bit: cỡ texture (lũy thừa 2) và cỡ ảnh thật.
        assert fmt == 0, fmt
        w, h = w & 0xFFFF, h & 0xFFFF
        assert sz == w * h * 4, (w, h, sz)
    return body, Image.frombytes('RGBA', (w, h), body[p:p + sz])


def write_tex(body, img, plat):
    rd, sh, p = xnb.header(body)
    out = bytearray(body[:p + 1])
    data = img.tobytes()
    if plat == 'a':   # giữ nguyên trường w/h gốc của bản Android (dạng 16+16 bit)
        out += body[p + 1:p + 13] + struct.pack('<i', 1) + struct.pack('<i', len(data)) + data
    else:
        out += struct.pack('<iiii', 0, img.width, img.height, 1) + struct.pack('<i', len(data)) + data
    return pack(bytes(out), plat)


def nhat(img, idx, box, extra=()):
    """Lấy mặt nạ chữ trong bbox (tọa độ trong ô, gồm cả 2 biên) của ô idx -> tập điểm tương đối."""
    ox, oy = cell(idx)
    x0, y0, x1, y1 = box
    pts = {(x - x0, y) for x in range(x0, x1 + 1) for y in range(y0, y1 + 1)
           if la_chu(img.getpixel((ox + x, oy + y)))}
    for b in extra:
        bx0, by0, bx1, by1 = b
        pts |= {(x - x0, y) for x in range(bx0, bx1 + 1) for y in range(by0, by1 + 1)
                if la_chu(img.getpixel((ox + x, oy + y)))}
    return pts


def ve_V(top=11, bot=29, w=14, day=4):
    pts = set()
    n = bot - top
    for i in range(n + 1):
        xl = round(i * (w / 2 - day / 2) / n)
        xr = w - 1 - xl
        for k in range(day):
            pts.add((xl + k, top + i)); pts.add((xr - k, top + i))
    return pts


def glyphs(img):
    EN, ES, PT, TR = 0, 1, 2, 9          # SpriteIndex của ô nguồn
    T = nhat(img, TR, (39, 11, 51, 29))
    i = {(x, y) for x, y in nhat(img, ES, (122, 15, 125, 29))}
    E_mu = nhat(img, PT, (124, 14, 136, 27), extra=[(126, 9, 132, 12)])
    # dấu sắc vẽ tay, bên phải dấu mũ, 2 px dày
    sac = {(x, y) for y, x0 in ((8, 13), (9, 12), (10, 11)) for x in (x0, x0 + 1)}
    nang = {(x, y) for x in (5, 6, 7) for y in (29, 30)}
    n = nhat(img, ES, (93, 15, 108, 29))
    g = nhat(img, PT, (94, 13, 108, 28))
    t = nhat(img, PT, (69, 15, 81, 28))
    V = ve_V()
    return [T, i, E_mu | sac, n, g, None, V, i, E_mu | nang, t]


def ve_chu(img, idx, gl, mau, gap=2, space=6):
    ox, oy = cell(idx)
    # xóa chữ cũ: thay điểm chữ bằng màu nền phổ biến của cùng hàng
    for y in range(8, 33):
        row = [img.getpixel((ox + x, oy + y)) for x in range(21, 153)]
        nen = max(set(p for p in row if not la_chu(p)), key=row.count)
        for x in range(21, 153):
            if la_chu(img.getpixel((ox + x, oy + y))):
                img.putpixel((ox + x, oy + y), nen)
    widths = [space if g is None else max(x for x, _ in g) + 1 for g in gl]
    total = sum(widths) + gap * (len(gl) - 1)
    x = (CW - total) // 2 + 1
    for g, w in zip(gl, widths):
        if g:
            for gx, gy in g:
                img.putpixel((ox + x + gx, oy + gy), mau)
        x += w + gap


def main(src, out, plat='a', prev=None):
    body, img = read_tex(src)
    goc = img.copy()
    gl = glyphs(goc)
    # ô ru (3) <- ô ENGLISH gốc (cả 2 trạng thái)
    ex, ey = cell(0); rx, ry = cell(3)
    img.paste(goc.crop((ex, ey, ex + CW, ey + STEP)), (rx, ry))
    # ô en (0) -> Tiếng Việt, trạng thái thường và rê chuột
    ve_chu(img, 0, gl, TXT_N)
    hx, hy = cell(0)
    tmp = img.crop((hx, hy + CH, hx + CW, hy + STEP))
    sub = Image.new('RGBA', (CW * 2, STEP * 7), (0, 0, 0, 0))
    sub.paste(tmp, (0, 0))
    ve_chu(sub, 0, gl, TXT_H)
    img.paste(sub.crop((0, 0, CW, CH)), (hx, hy + CH))
    open(out, 'wb').write(write_tex(body, img, plat))
    read_tex(out)
    if prev:
        bb = img.getbbox(); v = Image.new('RGBA', img.size, (40, 40, 90, 255)); v.alpha_composite(img)
        v = v.crop((0, 0, CW, STEP * 4)); v.resize((v.width * 4, v.height * 4), Image.NEAREST).save(prev)
    print('đã ghi', out)


if __name__ == '__main__':
    main(*sys.argv[1:5])

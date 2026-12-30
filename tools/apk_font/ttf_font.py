"""Sinh SpriteFont XNB (SmallFont, SpriteFont1) từ font TTF pixel "Stardew Valley" (RRDome).

TTF này vẽ đúng lưới pixel của font game: 1 pixel = 64 đơn vị (unitsPerEm 1024).
SmallFont phóng 2 lần, SpriteFont1 phóng 3 lần. Đã đối chiếu: 86/94 ký tự ASCII
trùng khít từng pixel với font gốc; 8 ký tự khác ($ * + < = @ ` P) phần lớn là
biểu tượng game (đồng vàng, tim, sao...) nên GIỮ glyph gốc, trừ chữ P.

Glyph không có trong TTF (ä ö ü ñ ç ß...) và dấu cách giữ nguyên từ XNB nền.

Dùng:
  python3 -I tools/apk_font/ttf_font.py <font.ttf> <xnb_nen> <scale> <xnb_ra> [a|w] [preview.png]
    xnb_nen : SpriteFont XNB đã giải nén được (LZ4 hoặc không nén), ví dụ bản vi-v4
    scale   : 2 = SmallFont, 3 = SpriteFont1
    a|w     : nền tảng ghi vào đầu XNB (a = Android, w = PC). Mặc định a.
Cần: pip install fonttools pillow lz4
"""
import os, sys, struct
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import xnb, font as F
from sdict import w7, pack
from fontbuild import get_ids
from PIL import Image, ImageDraw, ImageChops
from fontTools.ttLib import TTFont
from fontTools.pens.boundsPen import BoundsPen
from fontTools.pens.recordingPen import RecordingPen

UNIT = 64          # đơn vị TTF cho 1 pixel
BASELINE = 12      # hàng pixel của đường chân chữ, tính từ đỉnh ô (đo trên font gốc)
GIU_GOC = set('$*+<=@` ')   # biểu tượng game + dấu cách: giữ glyph nền
# Lỗi trong TTF gốc: Ệ vẽ y hệt Ẹ (thiếu dấu mũ). Ghép lại từ Ê (dấu mũ) và Ẹ (dấu nặng).
GHEP = {'Ệ': ('Ê', 'Ẹ')}

# Trong phông của game, = < > là hình (ngôi sao, tim, mũi tên). Dấu toán thật đặt ở mã khác để menu MOD, wiki trong game dùng.
# (các hàng điểm, đỉnh chữ tính từ chân chữ)
VE_THEM = {
    '＝': (['####', '....', '####'], 6),
    '＜': (['...#', '..#.', '.#..', '#...', '.#..', '..#.', '...#'], 8),
    '＞': (['#...', '.#..', '..#.', '...#', '..#.', '.#..', '#...'], 8),
    '≤': (['...#', '.##.', '#...', '.##.', '...#', '....', '####'], 8),
    '≥': (['#...', '.##.', '...#', '.##.', '#...', '....', '####'], 8),
    '→': (['...#..', '....#.', '######', '....#.', '...#..'], 7),
    '–': (['#####'], 5),
}


class Glyph:
    __slots__ = ('img', 'cx', 'cy', 'cw', 'chh', 'kern')


def raster_ttf(tt, ch):
    """Trả (ảnh L 1px/pixel, x0, top, advance) theo pixel; None nếu glyph rỗng."""
    cm = tt.getBestCmap(); gs = tt.getGlyphSet(); gn = cm[ord(ch)]
    adv = round(tt['hmtx'][gn][0] / UNIT)
    bp = BoundsPen(gs); gs[gn].draw(bp)
    if bp.bounds is None:
        return None
    x0, y0, x1, y1 = [round(v / UNIT) for v in bp.bounds]
    W, H, S = x1 - x0, y1 - y0, 8
    rp = RecordingPen(); gs[gn].draw(rp)
    polys, cur = [], []
    for op, args in rp.value:
        if op == 'moveTo': cur = [args[0]]
        elif op in ('lineTo', 'qCurveTo', 'curveTo'): cur.extend(args)
        elif op in ('closePath', 'endPath'): polys.append(cur); cur = []
    acc = Image.new('1', (W * S, H * S), 0)
    for p in polys:  # tô chẵn-lẻ để lỗ trong chữ (o, a, d...) giữ đúng
        layer = Image.new('1', acc.size, 0)
        ImageDraw.Draw(layer).polygon([((x / UNIT - x0) * S, (y1 - y / UNIT) * S) for x, y in p], fill=1)
        acc = ImageChops.logical_xor(acc, layer)
    out = Image.new('L', (W, H), 0)
    for yy in range(H):
        for xx in range(W):
            if acc.getpixel((xx * S + S // 2, yy * S + S // 2)):
                out.putpixel((xx, yy), 255)
    return out, x0, y1, adv


def raster_ghep(tt, parts):
    rs = [raster_ttf(tt, c) for c in parts]
    left = min(r[1] for r in rs); right = max(r[1] + r[0].width for r in rs)
    top = max(r[2] for r in rs); bottom = min(r[2] - r[0].height for r in rs)
    out = Image.new('L', (right - left, top - bottom), 0)
    for im, x0, t, _ in rs:
        out.paste(255, (x0 - left, top - t), im)
    return out, left, top, max(r[3] for r in rs)


def raster_ve(ch):
    hang, top = VE_THEM[ch]
    im = Image.new('L', (len(hang[0]), len(hang)), 0)
    for y, h in enumerate(hang):
        for x, d in enumerate(h):
            if d == '#':
                im.putpixel((x, y), 255)
    return im, 0, top, im.width + 1


def load_base(path):
    pl, ver, fl, body = xnb.load(path)
    f = F.parse_font(body)
    assert f['fmt'] == 0, 'chỉ hỗ trợ texture Color (fmt 0)'
    atlas = Image.frombytes('RGBA', (f['w'], f['h']), f['tex'])
    G = {}
    for i, c in enumerate(f['chars']):
        x, y, w, h = f['glyphs'][i]
        g = Glyph(); g.img = atlas.crop((x, y, x + w, y + h)).copy()
        g.cx, g.cy, g.cw, g.chh = f['crops'][i]; g.kern = list(f['kern'][i])
        G[c] = g
    return body, f, G


def build(ttf, base, scale):
    body, f, G = load_base(base)
    tt = TTFont(ttf)
    chh = G['A'].chh
    da_thay = []
    for c in sorted({chr(code) for code in tt.getBestCmap()} | set(VE_THEM)):
        if c in GIU_GOC:
            continue
        r = raster_ve(c) if c in VE_THEM else raster_ghep(tt, GHEP[c]) if c in GHEP else raster_ttf(tt, c)
        if r is None:
            continue
        im1, x0, top, adv = r
        w, h = im1.size
        img = Image.new('RGBA', (w * scale, h * scale), (0, 0, 0, 0))
        white = Image.new('RGBA', img.size, (255, 255, 255, 255))
        img.paste(white, (0, 0), im1.resize(img.size, Image.NEAREST))
        g = Glyph(); g.img = img
        g.cx, g.cy, g.cw, g.chh = 0, (BASELINE - top) * scale, w * scale, chh
        g.kern = [float((1 + x0) * scale), float(w * scale), float((adv - x0 - w) * scale)]
        G[c] = g; da_thay.append(c)
    return body, f, G, da_thay


def pack_atlas(G, chars, W=512):
    items = sorted(chars, key=lambda c: (-G[c].img.height, ord(c)))
    x = y = 1; rowh = 0; pos = {}
    for c in items:
        w, h = G[c].img.size
        if x + w + 1 > W: x = 1; y += rowh + 1; rowh = 0
        pos[c] = (x, y); x += w + 1; rowh = max(rowh, h)
    H = (y + rowh + 1 + 3) // 4 * 4
    atlas = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    for c, p in pos.items():
        atlas.paste(G[c].img, p)
    return atlas, pos


def write_body(body, f, G):
    ids = get_ids(body)
    rd, sh, p = xnb.header(body)
    chars = sorted(G, key=ord)
    atlas, pos = pack_atlas(G, chars)
    b = bytearray(body[:p])
    b += w7(ids['sf']) + w7(ids['tex']) + struct.pack('<iiii', 0, atlas.width, atlas.height, 1)
    data = atlas.tobytes(); b += struct.pack('<i', len(data)) + data
    def rects(L):
        o = w7(ids['rect']) + struct.pack('<i', len(L))
        for r in L: o += struct.pack('<iiii', *r)
        return o
    b += rects([(pos[c][0], pos[c][1], G[c].img.width, G[c].img.height) for c in chars])
    b += rects([(G[c].cx, G[c].cy, G[c].cw, G[c].chh) for c in chars])
    b += w7(ids['chars']) + struct.pack('<i', len(chars)) + ''.join(chars).encode('utf8')
    b += struct.pack('<i', f['ls']) + struct.pack('<f', f['sp'])
    b += w7(ids['kern']) + struct.pack('<i', len(chars))
    for c in chars: b += struct.pack('<fff', *G[c].kern)
    b += b'\x01' + f['default'].encode('utf8')
    return bytes(b)


def preview(G, f, text, scale=2):
    lines = text.split('\n'); ls = f['ls']
    def width(s):
        return sum(sum((G.get(c) or G['*']).kern) for c in s) + f['sp'] * max(0, len(s) - 1)
    W = int(max(width(l) for l in lines)) + 40; H = ls * len(lines) + 60
    im = Image.new('RGBA', (W, H), (86, 22, 12, 255))
    for i, l in enumerate(lines):
        x = 10.0; y = 30 + i * ls
        for j, c in enumerate(l):
            g = G.get(c) or G['*']
            if j: x += f['sp']
            x += g.kern[0]
            glyph = Image.new('RGBA', g.img.size, (255, 230, 170, 255)); glyph.putalpha(g.img.split()[3])
            im.alpha_composite(glyph, (int(x + g.cx), int(y + g.cy)))
            x += g.kern[1] + g.kern[2]
    return im.resize((im.width * scale, im.height * scale), Image.NEAREST)


MAU = ('Nông Trại Tiêu Chuẩn: Mảnh đất mộc mạc với không gian rộng rãi,\n'
       'tha hồ để bạn tự do quy hoạch theo ý thích.\n'
       'TIẾNG VIỆT Ế Ệ Ổ Ữ Ặ Ẫ Ỹ Ỵ Đ ỳ ỷ ỹ ỵ ừ ứ ử ữ ự ờ ớ ở ỡ ợ\n'
       'Bỏ Phần Mở Đầu  Màu Mắt  Phụ Kiện  Điều Yêu Thích  1.000g')


def main(ttf, base, scale, out, plat='a', prev=None):
    scale = int(scale)
    body, f, G, da_thay = build(ttf, base, scale)
    nb = write_body(body, f, G)
    F.parse_font(nb)  # tự kiểm: đọc lại được
    open(out, 'wb').write(pack(nb, plat))
    if prev:
        preview(G, f, MAU).save(prev)
    print(f'{out}: {len(G)} glyph, thay {len(da_thay)} từ TTF, scale {scale}, nền tảng {plat}')


if __name__ == '__main__':
    main(*sys.argv[1:7])

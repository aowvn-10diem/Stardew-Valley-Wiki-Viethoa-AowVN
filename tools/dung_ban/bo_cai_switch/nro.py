#!/usr/bin/env python3
"""Gắn dữ liệu việt hóa vào bộ cài .nro (không cần devkitPro).

  python3 -I nro.py gan <nền.nro> <thư mục thẻ nhớ> <tên bản> <ra.nro>
  python3 -I nro.py romfs <thư mục> <ra.bin>      đóng một thư mục thành RomFS (để đối chiếu với elf2nro)
  python3 -I nro.py nguon <thư mục thẻ nhớ> <tên bản> <ra>   chỉ tạo cây romfs:/ (để thử)
"""
import os, shutil, struct, sys, tempfile
DAY = os.path.dirname(os.path.abspath(__file__))
TRONG = 0xFFFFFFFF


def can(n, k): return (n + k - 1) // k * k


def so_o(n):   # số ô bảng băm, giống build_romfs của switch-tools
    if n < 3: return 3
    if n < 19: return n | 1
    while any(n % p == 0 for p in (2, 3, 5, 7, 11, 13, 17)): n += 1
    return n


def bam(cha, ten):
    h = cha ^ 123456789
    for c in ten: h = ((h >> 5 | h << 27) & TRONG) ^ c
    return h


def romfs(goc):
    """Trả bytes RomFS của thư mục."""
    dirs, files = [], []   # mục: [tên, cha, em kế, con đầu / cỡ, tệp đầu / đường dẫn]
    def duyet(p, ten, cha):
        i = len(dirs); d = dict(ten=ten.encode(), cha=cha, em=None, con=None, tep=None); dirs.append(d)
        truoc_t = truoc_d = None
        for t in sorted(os.listdir(p), key=lambda s: s.encode()):
            q = os.path.join(p, t)
            if os.path.isdir(q):
                j = duyet(q, t, i)
                if truoc_d is None: d['con'] = j
                else: dirs[truoc_d]['em'] = j
                truoc_d = j
            else:
                j = len(files); files.append(dict(ten=t.encode(), cha=i, em=None, p=q, co=os.path.getsize(q)))
                if truoc_t is None: d['tep'] = j
                else: files[truoc_t]['em'] = j
                truoc_t = j
        return i
    duyet(goc, '', 0)
    v = 0
    for d in dirs: d['vt'] = v; v += 0x18 + can(len(d['ten']), 4)
    cd = v; v = 0
    for f in files: f['vt'] = v; v += 0x20 + can(len(f['ten']), 4)
    cf = v; dl = 0
    for f in files: dl = can(dl, 16); f['dl'] = dl; dl += f['co']
    vt = lambda ds, i: TRONG if i is None else ds[i]['vt']
    def bang(ds):
        b = [TRONG] * so_o(len(ds))
        for x in ds: k = bam(dirs[x['cha']]['vt'], x['ten']) % len(b); x['ke'] = b[k]; b[k] = x['vt']
        return struct.pack(f'<{len(b)}I', *b)
    hd, hf = bang(dirs), bang(files); ten = lambda t: struct.pack('<I', len(t)) + t.ljust(can(len(t), 4), b'\0')
    md = b''.join(struct.pack('<5I', dirs[d['cha']]['vt'], vt(dirs, d['em']), vt(dirs, d['con']), vt(files, d['tep']), d['ke']) + ten(d['ten']) for d in dirs)
    mf = b''.join(struct.pack('<2I2QI', dirs[f['cha']]['vt'], vt(files, f['em']), f['dl'], f['co'], f['ke']) + ten(f['ten']) for f in files)
    assert (len(md), len(mf)) == (cd, cf)
    than = bytearray(dl)
    for f in files:
        with open(f['p'], 'rb') as h: than[f['dl']:f['dl'] + f['co']] = h.read()
    a = can(0x200 + dl, 4); vtri = []
    for x in (hd, md, hf, mf): vtri += [a, len(x)]; a += len(x)
    dau = struct.pack('<10Q', 0x50, *vtri, 0x200).ljust(0x200, b'\0')
    return (dau + than).ljust(can(0x200 + dl, 4), b'\0') + hd + md + hf + mf


def phong(ra):
    """Phông màn hình bộ cài: chỉ các ký tự có trong mã nguồn C, từ DejaVu Sans (được phép nhúng)."""
    from PIL import Image, ImageDraw, ImageFont
    ky = set(map(chr, range(32, 127)))
    for f in ('main.c', 'cai.c'): ky |= {c for c in open(os.path.join(DAY, 'source', f), encoding='utf8').read() if ord(c) >= 0xA0}
    dau, diem, n = b'', b'', 0
    for co in (26, 36):
        font = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', co)
        for c in sorted(ky):
            x0, y0, x1, y1 = font.getbbox(c); w, h = max(x1 - x0, 0), max(y1 - y0, 0)
            if w and h:
                im = Image.new('L', (w, h)); ImageDraw.Draw(im).text((-x0, -y0), c, 255, font); d = im.tobytes()
            else: w = h = 0; d = b''
            dau += struct.pack('<2I4H2h', ord(c), len(diem), co, w, h, round(font.getlength(c)), x0, y0); diem += d; n += 1
    with open(ra, 'wb') as f: f.write(b'CHU1' + struct.pack('<I', n) + dau + diem)


def nguon(the, ban, ra):
    """Cây romfs:/ của bộ cài: chu.bin, ds.txt, the/<đường dẫn trên thẻ>."""
    shutil.copytree(os.path.join(the, 'atmosphere'), os.path.join(ra, 'the', 'atmosphere'))
    phong(os.path.join(ra, 'chu.bin'))
    with open(os.path.join(ra, 'ds.txt'), 'w', encoding='utf8', newline='\n') as f: f.write(so_cai(the, ban))


def so_cai(the, ban):
    d = [ban]
    for dp, ds, fs in os.walk(os.path.join(the, 'atmosphere')):
        ds.sort()
        for t in sorted(fs): p = os.path.join(dp, t); d.append(f'{os.path.getsize(p)} {os.path.relpath(p, the).replace(os.sep, "/")}')
    return '\n'.join(d) + '\n'


def gan(nen, the, ban, ra):
    b = open(nen, 'rb').read()
    assert b[0x10:0x14] == b'NRO0', 'nền không phải NRO'
    co = struct.unpack('<I', b[0x18:0x1C])[0]; a = b[co:]
    assert a[:4] == b'ASET', 'nền thiếu phần tên và biểu tượng'
    io, ic, no, nc, _, rc = struct.unpack('<6Q', a[8:0x38])
    assert rc == 0, 'nền đã có dữ liệu'
    with tempfile.TemporaryDirectory() as t:
        nguon(the, ban, t); r = romfs(t)
    dau = struct.pack('<4sI6Q', b'ASET', 0, 0x38, ic, 0x38 + ic, nc, can(0x38 + ic + nc, 16), len(r))
    with open(ra, 'wb') as f: f.write(b[:co] + (dau + a[io:io + ic] + a[no:no + nc]).ljust(can(0x38 + ic + nc, 16), b'\0') + r)


if __name__ == '__main__':
    l, *a = sys.argv[1:]
    if l == 'romfs': open(a[1], 'wb').write(romfs(a[0]))
    else: {'gan': gan, 'nguon': nguon}[l](*a)

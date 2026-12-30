#!/usr/bin/env python3
"""Ghep text viet hoa (source/) vao XNB Android (LZ4) trong APK Stardew Valley, ra APK moi.
Dung: python3 -I tools/build_apk_vi.py <source_dir> <apk_goc> <apk_ra> [bao_cao.json] [thu_muc_file_bo_sung]
Pham vi: XNB kieu Dictionary<string|int,string> va List<string> (189/238 file nguon).
Khong ghi de APK goc. Chua ky: chay zipalign + apksigner sau (xem docs/apk/QUY_TRINH.md).
Neu key khong khop: giu nguyen chuoi EN cua APK va liet ke vao bao cao."""
import sys, os, re, json, struct, zipfile, collections
import lz4.block
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))   # python3 -I không tự thêm
import credit_them

LOC = re.compile(r'\.[a-z]{2}-[A-Z]{2}\.')
SR = 'Microsoft.Xna.Framework.Content.StringReader'

def r7(b, p):
    r = s = 0
    while True:
        c = b[p]; p += 1; r |= (c & 0x7f) << s; s += 7
        if not c & 0x80: return r, p

def w7(n):
    o = bytearray()
    while True:
        c = n & 0x7f; n >>= 7
        if n: o.append(c | 0x80)
        else: o.append(c); return bytes(o)

def rstr(b, p):
    n, p = r7(b, p); return b[p:p+n].decode('utf8'), p + n

def wstr(s):
    b = s.encode('utf8'); return w7(len(b)) + b

def xnb_load(d):
    assert d[:3] == b'XNB', 'khong phai XNB'
    fl = d[5]; size = struct.unpack('<I', d[6:10])[0]
    if fl & 0x40:
        dsz = struct.unpack('<I', d[10:14])[0]
        return fl, lz4.block.decompress(d[14:size], uncompressed_size=dsz)
    if fl & 0x80: raise ValueError('LZX')
    return fl, d[10:size]

def xnb_pack(body):
    comp = lz4.block.compress(body, mode='high_compression', store_size=False)
    return b'XNB' + b'a' + bytes([5, 0x40]) + struct.pack('<II', 14 + len(comp), len(body)) + comp

def parse(body):
    n, p = r7(body, 0); rd = []
    for _ in range(n):
        s, p = rstr(body, p); p += 4; rd.append(s)
    _, p = r7(body, p)
    head = body[:p]; main = rd[0]
    sidx = [i for i, r in enumerate(rd) if r.startswith(SR)]
    if not sidx: return None
    sidx = sidx[0] + 1
    if 'DictionaryReader' in main:
        ks = main.split('[[')[1]; vs = main.split('],[')[1]
        if not vs.startswith('System.String,'): return None
        kind = 'id' if ks.startswith('System.Int32') else ('sd' if ks.startswith('System.String,') else None)
        if kind is None: return None
    elif 'ListReader' in main and 'System.String' in main: kind = 'list'
    else: return None
    t, p = r7(body, p); assert t == 1
    cnt = struct.unpack('<i', body[p:p+4])[0]; p += 4; ent = []
    for _ in range(cnt):
        if kind == 'id': k = struct.unpack('<i', body[p:p+4])[0]; p += 4
        elif kind == 'sd':
            t, p = r7(body, p); assert t == sidx; k, p = rstr(body, p)
        else: k = None
        t, p = r7(body, p); assert t == sidx; v, p = rstr(body, p); ent.append([k, v])
    assert p == len(body), 'du lieu thua sau dict'
    return head, kind, sidx, ent

def build(head, kind, sidx, ent):
    b = bytearray(head) + w7(1) + struct.pack('<i', len(ent))
    for k, v in ent:
        if kind == 'id': b += struct.pack('<i', int(k))
        elif kind == 'sd': b += w7(sidx) + wstr(k)
        b += w7(sidx) + wstr(v)
    return bytes(b)

def target(rel):
    d = rel.split('/')
    return 'Characters/Dialogue/' + d[1] if d[0] == 'Dialogue' else rel

def main(src, apk_in, apk_out, report_path=None, extra_dir=None):
    zin = zipfile.ZipFile(apk_in)
    names = {i.filename for i in zin.infolist()}
    new = {}; rep = {'files': {}, 'skipped_complex': [], 'missing_in_apk': []}
    tot = collections.Counter()
    for dp, _, fs in os.walk(src):
        if 'KIT_TESTER' in dp: continue
        for f in sorted(fs):
            if not f.endswith('.json') or LOC.search(f): continue
            rel = os.path.relpath(os.path.join(dp, f), src)[:-5].replace(os.sep, '/')
            en = 'assets/Content/' + target(rel) + '.xnb'
            if en not in names: rep['missing_in_apk'].append(rel); continue
            fl, body = xnb_load(zin.read(en))
            pr = parse(body)
            if pr is None: rep['skipped_complex'].append(rel); continue
            head, kind, sidx, ent = pr
            j = json.load(open(os.path.join(src, rel + '.json'), encoding='utf8'))
            r = {'apk_keys': len(ent), 'src_keys': len(j), 'replaced': 0, 'unchanged_same_as_en': 0,
                 'apk_only_keys_kept_en': [], 'src_only_keys_dropped': []}
            if kind == 'list':
                if len(j) != len(ent) and not credit_them.noi_cho_du(rel, ent, j): rep['skipped_complex'].append(rel + ' (list lech do dai)'); continue
                for i, v in enumerate(j):
                    if v == ent[i][1]: r['unchanged_same_as_en'] += 1
                    else: ent[i][1] = v; r['replaced'] += 1
            else:
                sj = {str(k): v for k, v in j.items()}
                for e in ent:
                    k = str(e[0])
                    if k not in sj: r['apk_only_keys_kept_en'].append(k); continue
                    if not isinstance(sj[k], str): r['apk_only_keys_kept_en'].append(k); continue
                    if sj[k] == e[1]: r['unchanged_same_as_en'] += 1
                    else: e[1] = sj[k]; r['replaced'] += 1
                ak = {str(e[0]) for e in ent}
                r['src_only_keys_dropped'] = sorted(set(sj) - ak)
            new[en] = xnb_pack(build(head, kind, sidx, ent))
            rep['files'][rel] = r
            for k in ('apk_keys', 'src_keys', 'replaced', 'unchanged_same_as_en'): tot[k] += r[k]
            tot['apk_only'] += len(r['apk_only_keys_kept_en']); tot['src_only'] += len(r['src_only_keys_dropped'])
            tot['files'] += 1
    rep['totals'] = dict(tot)
    rep['extra_files'] = []
    if extra_dir:  # file XNB dung san (vd font) ghi de theo duong dan assets/Content/...
        for dp, _, fs in os.walk(extra_dir):
            for f in fs:
                p = os.path.join(dp, f); en = os.path.relpath(p, extra_dir).replace(os.sep, '/')
                assert en in names, 'khong co trong APK: ' + en
                new[en] = open(p, 'rb').read(); rep['extra_files'].append(en)
    # ghi zip moi: giu nguyen thu tu, kieu nen, metadata; bo chu ky cu (ky lai sau)
    with zipfile.ZipFile(apk_out, 'w') as zout:
        for i in zin.infolist():
            if i.filename.startswith('META-INF/') and i.filename.split('/')[-1] in ('ANDROID.RSA', 'ANDROID.SF', 'MANIFEST.MF'): continue
            data = new.get(i.filename, None)
            if data is None: data = zin.read(i.filename)
            zi = zipfile.ZipInfo(i.filename, i.date_time)
            zi.compress_type = i.compress_type; zi.external_attr = i.external_attr; zi.create_system = i.create_system
            zout.writestr(zi, data)
    if report_path: json.dump(rep, open(report_path, 'w'), ensure_ascii=False, indent=1)
    print(json.dumps(rep['totals'], ensure_ascii=False)); print('skipped_complex', len(rep['skipped_complex']), 'missing_in_apk', len(rep['missing_in_apk']))

if __name__ == '__main__':
    main(*sys.argv[1:6])

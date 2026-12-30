#!/usr/bin/env python3
"""Hệ thống dựng bản việt hóa: một nguồn chữ + ảnh + font cho PC, Android, iOS, Switch.

  python3 -I tools/dung_ban/dung_ban.py kiem                  sau khi sửa: dựng thử, báo tệp nào đổi so với lần xuất trước
  python3 -I tools/dung_ban/dung_ban.py xuat pc|android|ios|switch|tat-ca [...]   chỉ chạy khi được bảo xuất

Nguồn duy nhất: chữ = source/ trong repo; ảnh, font = thư mục "nguon-chung" (đường dẫn ở cau_hinh.json).
Không sửa tay tệp đã xuất. Bản xuất chỉ chứa tệp đã việt hóa, không chứa game. Không commit XNB/PNG của game.
Cần: lz4, pillow, numpy.
"""
import argparse, datetime, hashlib, json, os, shutil, struct, subprocess, sys, tempfile, zipfile
from concurrent.futures import ProcessPoolExecutor
DAY = os.path.dirname(os.path.abspath(__file__))
GOC = os.path.dirname(DAY)
sys.path[:0] = [GOC, os.path.join(GOC, 'ghep_anh'), os.path.join(DAY, 'bo_cai_switch')]
import build_apk_vi as B
import credit_them
import ghep_anh as A
import nro

APK, IPA, PC = 'assets/Content/', 'Payload/StardewValley.app/Content/', 'Content/'
SW = 'atmosphere/contents/0100E65002BB8000/romfs/Content/'
BAN = {'pc': PC, 'android': APK, 'ios': IPA, 'switch': SW}   # bản -> tiền tố đường dẫn
MOBILE = ('android', 'ios')
MA_ENGLISH = 'ru-RU'   # ô Русский trên menu đã vẽ lại thành ENGLISH
NUT = 'LooseSprites/LanguageButtons'


def khong_nen(d):   # Switch: không nén để không phụ thuộc bộ giải nén của bản console
    body = B.xnb_load(d)[1]
    return b'XNBw' + bytes([5, 0]) + struct.pack('<I', 10 + len(body)) + body


def doc(p):
    with open(p, 'rb') as f: return f.read()


def cay(goc, duoi):
    for dp, _, fs in os.walk(goc):
        for f in sorted(fs):
            if f.endswith(duoi):
                p = os.path.join(dp, f); yield os.path.relpath(p, goc)[:-len(duoi)].replace(os.sep, '/'), p


def dich_chuoi(src, z):
    """source/ + XNB gốc -> {tên: thân XNB đã dịch}"""
    co = set(z.namelist()); ra = {}; bc = {'so_chuoi_thay': 0, 'khoa_game_khong_co_ban_dich': {},
                                          'khoa_dich_thua': {}, 'kieu_rieng_giu_nguyen': [], 'khong_co_trong_game': []}
    for dp, _, fs in os.walk(src):
        if 'KIT_TESTER' in dp: continue
        for f in sorted(fs):
            if not f.endswith('.json') or B.LOC.search(f): continue
            rel = os.path.relpath(os.path.join(dp, f), src)[:-5].replace(os.sep, '/')
            ten = B.target(rel); en = f'assets/Content/{ten}.xnb'
            if en not in co: bc['khong_co_trong_game'].append(rel); continue
            pr = B.parse(B.xnb_load(z.read(en))[1])
            with open(os.path.join(dp, f), encoding='utf8') as h: j = json.load(h)
            if pr is None or (pr[1] == 'list' and len(j) != len(pr[3]) and not credit_them.noi_cho_du(rel, pr[3], j)):
                bc['kieu_rieng_giu_nguyen'].append(rel); continue
            dau, kieu, sidx, ent = pr
            sj = dict(enumerate(j)) if kieu == 'list' else {str(k): v for k, v in j.items()}
            thieu = []; doi = 0
            for i, e in enumerate(ent):
                k = i if kieu == 'list' else str(e[0]); v = sj.pop(k, None)
                if not isinstance(v, str): thieu.append(str(k)); continue
                if v != e[1]: e[1] = v; doi += 1
            if thieu: bc['khoa_game_khong_co_ban_dich'][rel] = thieu
            if sj: bc['khoa_dich_thua'][rel] = sorted(map(str, sj))
            bc['so_chuoi_thay'] += doi
            if doi: ra[ten] = B.build(dau, kieu, sidx, ent)
    return ra, bc


def mot_chuoi(v):
    ten, body, ra, ban = v
    pc = A.goi(body, b'w')
    for b in ban:
        A.ghi(f'{ra}/{b}/{BAN[b]}{ten}.xnb', A.goi(body, b'a') if b in MOBILE else khong_nen(pc) if b == 'switch' else pc)


def dung(ch, ra, ban):
    """Dựng các bản vào <ra>/<bản>/..., trả báo cáo."""
    z = zipfile.ZipFile(ch['apk_goc'])
    ios = zipfile.ZipFile(ch['ipa_goc']) if 'ios' in ban else None
    co = set(z.namelist())
    if any(0x1E00 < ord(c) < 0x1F00 for c in B.xnb_load(z.read(APK + 'Strings/UI.xnb'))[1].decode('utf8', 'ignore')):
        sys.exit('apk_goc đã việt hóa, cần APK gốc')
    chuoi, bc = dich_chuoi(ch['source'], z)
    if not chuoi: sys.exit('Không ghép được chuỗi nào, kiểm lại source và apk_goc')

    def ghi(b, ten, d): A.ghi(f'{ra}/{b}/{BAN[b]}{ten}.xnb', d)

    # nút ENGLISH: chép nguyên tệp tiếng Anh gốc. PC và di động khác nhau vài câu (bấm/chạm), Switch theo PC
    duoi = f'.{MA_ENGLISH}.xnb'; n_en = 0
    for n in sorted(co):
        if not (n.startswith(APK) and n.endswith(duoi) and n[:-len(duoi)] + '.xnb' in co): continue
        t = n[len(APK):-len(duoi)]; n_en += 1
        for b in ban:
            ghi(b, f'{t}.{MA_ENGLISH}', z.read(f'{APK}{t}.xnb') if b in MOBILE else doc(f"{ch['pc_content']}/{t}.xnb"))

    tam = os.path.join(ra, '_tam'); viec = []; goc = zipfile.ZipFile(ch['png_goc'])
    for t, p in cay(os.path.join(ch['anh'], 'png_1x'), '.png'):
        A.ghi(f'{tam}/goc/{t}.png', goc.read(t + '.png'))
        khung = z.read(f'{APK}{t}.xnb'); viec.append((t, khung, f'{tam}/goc/{t}.png', p, f'{tam}/m', False))
        if ios and ios.read(f'{IPA}{t}.xnb') != khung:   # hiện chỉ MobileAtlas lệch
            viec.append((t, ios.read(f'{IPA}{t}.xnb'), f'{tam}/goc/{t}.png', p, f'{tam}/i', False))
    viec.append((NUT, z.read(f'{APK}{NUT}.xnb'), None, os.path.join(ch['anh'], 'menu_android', NUT.replace('/', '__') + '.png'), f'{tam}/m', True))
    with ProcessPoolExecutor() as ex:
        list(ex.map(mot_chuoi, [(t, b, ra, ban) for t, b in chuoi.items()], chunksize=16))
        list(ex.map(A.mot_anh, viec))
    anh = sorted({v[0] for v in viec})
    for t in anh:
        for b in ban:
            if b in MOBILE:
                p = f'{tam}/i/apk/{APK}{t}.xnb'
                ghi(b, t, doc(p if b == 'ios' and os.path.exists(p) else f'{tam}/m/apk/{APK}{t}.xnb'))
            else:
                d = doc(f'{tam}/m/pc/Content/{t}.xnb'); ghi(b, t, khong_nen(d) if b == 'switch' else d)
    shutil.rmtree(tam)
    for b in ban:
        for t, p in cay(os.path.join(ch['font'], 'mobile' if b in MOBILE else 'pc'), '.xnb'):
            d = doc(p); d = khong_nen(d) if b == 'switch' else d
            ghi(b, t, d)
            if t.startswith('Fonts/'):   # ô ENGLISH cũng cần chữ có dấu: menu MOD và mod dịch vẫn hiện tiếng Việt
                ghi(b, f'{t}.{MA_ENGLISH}', d)
    bc.update(so_tep_chuoi=len(chuoi), so_tep_english=n_en, so_anh=len(anh))
    bc['tep'] = {b: {t: hashlib.sha256(doc(p)).hexdigest() for t, p in cay(f'{ra}/{b}/{BAN[b]}', '.xnb')} for b in ban}
    return bc


def dong_apk(ch, moi, ra):
    """APK trọn bộ để cài thử nội bộ: thay tệp vào apk_nen, căn lề, ký khóa thử AOSP."""
    k = ch['khoa_ky']; t = ra + '.tam'
    for l in ([sys.executable, '-I', os.path.join(GOC, 'ghep_anh', 'thay_tep_apk.py'), ch['apk_nen'], moi, t],
              ['zipalign', '-f', '4', t, t + '2'],
              ['apksigner', 'sign', '--key', f'{k}/testkey.pk8', '--cert', f'{k}/testkey.x509.pem', '--out', ra, t + '2']):
        subprocess.run(l, check=True)
    os.remove(t); os.remove(t + '2')


def nen(thu_muc, ra):
    with zipfile.ZipFile(ra, 'w', zipfile.ZIP_DEFLATED) as zo:
        for dp, ds, fs in os.walk(thu_muc):
            ds.sort()
            for f in sorted(fs):
                p = os.path.join(dp, f); zo.write(p, os.path.relpath(p, thu_muc))


def goi_smapi_switch(ch, viet, ra):
    """Bộ dựng SMAPI cho Switch kèm gói Việt hóa PC. Game lấy từ máy người dùng lúc dựng, gói không có tệp game."""
    s = ch['smapi_switch']['bo_dung']
    if not os.path.exists(s): sys.exit('Chưa có ' + s + ', hãy chạy smapi_switch/chuan_bi.py trước.')
    os.makedirs(os.path.dirname(ra), exist_ok=True); shutil.copy(s, ra)
    with zipfile.ZipFile(ra, 'a', zipfile.ZIP_DEFLATED) as z:
        for g, _, fs in sorted(os.walk(os.path.join(viet, 'Content'))):
            for f in sorted(fs): z.write(os.path.join(g, f), 'viet-hoa/' + os.path.relpath(os.path.join(g, f), viet).replace(os.sep, '/'))
        z.write(os.path.join(DAY, 'huong_dan', 'switch_smapi.md'), 'HUONG_DAN.md')


def goi_switch(ch, the, viet, luc, ra):
    """Gói đưa người thử: zip bung thẳng thẻ nhớ, bộ cài một tệp .nro, bộ dựng SMAPI, hướng dẫn. Zip mang sẵn sổ cài đặt để .nro gỡ được."""
    A.ghi(f'{the}/switch/aowvn-viethoa/da-cai.txt', nro.so_cai(the, luc).encode())
    with tempfile.TemporaryDirectory() as t:
        os.makedirs(f'{t}/Cach-2-chep-tay'); os.makedirs(f'{t}/Cach-1-bo-cai')
        nen(the, f'{t}/Cach-2-chep-tay/bung-vao-the-nho.zip')
        nro.gan(ch['nro_nen'], the, luc, f'{t}/Cach-1-bo-cai/aowvn-viethoa.nro')
        goi_smapi_switch(ch, viet, f'{t}/Cach-3-co-SMAPI/bo-dung-smapi-switch.zip')
        for f in ('switch.md', 'phieu_bao_loi_switch.md'):
            chu = doc(os.path.join(DAY, 'huong_dan', f)).replace(b'{BAN}', luc.encode())
            A.ghi(f"{t}/{'HUONG_DAN' if f == 'switch.md' else 'PHIEU_BAO_LOI'}.md", chu)
        nen(t, ra); shutil.copytree(t, os.path.dirname(ra), dirs_exist_ok=True)


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument('lenh', choices=['kiem', 'xuat']); p.add_argument('ban', nargs='*', choices=[*BAN, 'tat-ca', []])
    p.add_argument('--cau-hinh', default=os.path.join(DAY, 'cau_hinh.json'))
    p.add_argument('--source'); p.add_argument('--ra', help='thư mục xuất, mặc định theo cau_hinh.json')
    p.add_argument('--apk-tron-bo', action='store_true', help='android: đóng thêm APK cài được, chỉ dùng nội bộ')
    o = p.parse_args()
    ch = json.loads(doc(o.cau_hinh)); ch['source'] = o.source or os.path.join(os.path.dirname(GOC), 'source')
    if o.lenh == 'xuat' and not o.ban: sys.exit('Chưa chọn bản xuất. Hỏi người yêu cầu: tat-ca, hay riêng ' + ', '.join(BAN))
    ban = [b for b in BAN if o.lenh == 'kiem' or 'tat-ca' in o.ban or b in o.ban]
    cu = json.loads(doc(ch['trang_thai'])) if os.path.exists(ch['trang_thai']) else {}
    with tempfile.TemporaryDirectory() as tam:
        bc = dung(ch, tam, ban + ['pc'] * ('switch' in ban and 'pc' not in ban)); tep = bc.pop('tep')
        print({k: v if isinstance(v, int) else len(v) for k, v in bc.items()})
        for b in ban:
            c = cu.get(b, {}).get('tep', {})
            doi = sorted(t for t in tep[b].keys() | c.keys() if tep[b].get(t) != c.get(t))
            print(f'{b}: {len(tep[b])} tệp, {len(doi)} đổi so với lần xuất trước' + (': ' + ', '.join(doi[:15]) if c and doi else ''))
        if o.lenh == 'kiem': return
        luc = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).strftime('%Y%m%d-%H%M')
        for b in ban:
            d = os.path.join(o.ra or ch['thu_muc_xuat'], luc, b); os.makedirs(d, exist_ok=True)
            f = os.path.join(d, f'VietHoa-Stardew-1.6.15-{b}-{luc}.zip')
            if b == 'switch': goi_switch(ch, os.path.join(tam, b), os.path.join(tam, 'pc'), luc, f)
            else: nen(os.path.join(tam, b), f); shutil.copy(os.path.join(DAY, 'huong_dan', b + '.md'), os.path.join(d, 'HUONG_DAN.md'))
            print('xuất', f, hashlib.sha256(doc(f)).hexdigest())
            if b == 'android' and o.apk_tron_bo: dong_apk(ch, os.path.join(tam, b), f[:-4] + '.apk')
            cu[b] = {'luc': luc, 'tep': tep[b]}
    A.ghi(ch['trang_thai'], json.dumps(cu, ensure_ascii=False, indent=1, sort_keys=True).encode())


if __name__ == '__main__': main()

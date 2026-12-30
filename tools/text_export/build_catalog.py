#!/usr/bin/env python3
"""Danh muc thuat ngu / nhan vat / dia danh tu data game (EN dump + VI source) va Notion.
Dung: python3 -I build_catalog.py <source_dir> <en_dump_dir> <out_dir>"""
import json, os, re, sys, collections
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from notion_ref import XUNG_HO, GIONG, THUAT_NGU, SAI, NOTION_SKIP, BIEN_THE_HOP_LE
SRC, EN, OUT = sys.argv[1:4]
def L(p):
    try: return json.load(open(p, encoding='utf-8-sig'))
    except FileNotFoundError: return {}
def en(f): return L(f'{EN}/{f}.json')
def vi(f): return L(f'{SRC}/{f}.json')
cacheE, cacheV = {}, {}
LT = re.compile(r'\[LocalizedText (Strings[\\/]+[A-Za-z0-9_/]+):([^\]\s]+)')
def res(ref):
    m = LT.search(ref or '')
    if not m: return None
    f = m.group(1).replace('\\', '/').replace('//', '/'); k = m.group(2)
    if f not in cacheE: cacheE[f] = en(f); cacheV[f] = vi(f)
    e, v = cacheE[f].get(k), cacheV[f].get(k)
    return (e, v, f'{f}:{k}') if isinstance(e, str) else None
CAT = {-2:'Đá quý',-4:'Cá',-5:'Trứng',-6:'Sữa',-7:'Món ăn',-8:'Chế tạo',-9:'Máy/đồ lớn',-12:'Khoáng sản',-14:'Thịt',-15:'Kim loại',-16:'Vật liệu xây dựng',-17:'Hàng bán ở tiệm Pierre',-18:'Hàng bán ở tiệm Pierre/Marnie',-19:'Phân bón',-20:'Rác',-21:'Mồi câu',-22:'Đồ câu',-23:'Hàng bán ở tiệm cá',-24:'Nội thất',-25:'Nguyên liệu',-26:'Hàng thủ công',-27:'Siro/nhựa cây',-28:'Đồ rơi từ quái',-29:'Trang bị',-74:'Hạt giống',-75:'Rau củ',-79:'Trái cây',-80:'Hoa',-81:'Đồ hái lượm',-95:'Mũ',-96:'Nhẫn',-98:'Vũ khí',-99:'Công cụ',0:'Khác',-999:'Rác/cỏ dại'}
G = []  # (loai, nhom_con, en, vi, nguon, id)
def addref(loai, sub, ref, iid):
    r = res(ref)
    if r and r[0].strip(): G.append((loai, sub, r[0], r[1] if isinstance(r[1], str) else '', r[2], iid))
for k, o in en('Data/Objects').items():
    addref('Vật phẩm', CAT.get(o.get('Category'), str(o.get('Category'))) + f' ({o.get("Type")})', o.get('DisplayName'), f'(O){k}')
for k, o in en('Data/BigCraftables').items(): addref('Vật phẩm', 'Máy/đồ lớn (BigCraftable)', o.get('DisplayName'), f'(BC){k}')
for k, o in en('Data/Weapons').items(): addref('Vật phẩm', 'Vũ khí', o.get('DisplayName'), f'(W){k}')
for k, o in en('Data/Tools').items(): addref('Vật phẩm', 'Công cụ', o.get('DisplayName'), f'(T){k}')
for k, o in en('Data/Shirts').items(): addref('Vật phẩm', 'Áo', o.get('DisplayName'), f'(S){k}')
for k, o in en('Data/Pants').items(): addref('Vật phẩm', 'Quần', o.get('DisplayName'), f'(P){k}')
for k, o in en('Data/Trinkets').items(): addref('Vật phẩm', 'Bùa (Trinket)', o.get('DisplayName'), f'(TR){k}')
fe, fv = en('Data/Furniture'), vi('Data/Furniture')
for k, s in fe.items():
    p = s.split('/')
    if len(p) > 7: addref('Vật phẩm', 'Nội thất', p[7], f'(F){k}')
for f, idx, sub, pre in (('Data/Boots', -1, 'Giày', '(B)'), ('Data/hats', 5, 'Mũ', '(H)')):
    E, V = en(f), vi(f)
    for k, s in E.items():
        a, b = s.split('/'), (V.get(k) or '').split('/')
        i = idx if idx >= 0 else len(a) - 1
        if i < len(a) and a[i]: G.append(('Vật phẩm', sub, a[i], b[i] if i < len(b) else '', f'{f}:{k}', pre + k))
E, V = en('Data/Monsters'), vi('Data/Monsters')
for k, s in E.items():
    a, b = s.split('/'), (V.get(k) or '').split('/')
    G.append(('Quái vật', '', a[-1], b[-1] if len(b) == len(a) else '', f'Data/Monsters:{k}', k))
for k, o in en('Data/Buildings').items(): addref('Công trình', '', o.get('Name'), k)
for k, o in en('Data/FarmAnimals').items(): addref('Vật nuôi', '', o.get('DisplayName'), k)
for k, o in en('Data/Pets').items(): addref('Vật nuôi', 'Thú cưng', o.get('DisplayName'), k)
for k, o in en('Data/Buffs').items(): addref('Hiệu ứng (buff)', '', o.get('DisplayName'), k)
for k, o in en('Data/Powers').items(): addref('Năng lực/sách đặc biệt', '', o.get('DisplayName'), k)
for k, o in en('Data/SpecialOrders').items(): addref('Đơn đặt hàng đặc biệt', '', o.get('Name'), k)
for o in en('Data/Movies'): addref('Phim', '', o.get('Title'), o.get('Id'))
for k, o in en('Data/PassiveFestivals').items(): addref('Lễ hội', 'Lễ hội thụ động', o.get('DisplayName'), k)
for f in sorted(os.listdir(f'{EN}/Data/Festivals')):
    n = f[:-5]; E, V = en(f'Data/Festivals/{n}'), vi(f'Data/Festivals/{n}')
    if 'name' in E: G.append(('Lễ hội', n, E['name'], V.get('name', ''), f'Data/Festivals/{n}:name', n))
E, V = en('Data/Achievements'), vi('Data/Achievements')
for k, s in E.items(): G.append(('Thành tựu', '', s.split('^')[0], (V.get(k) or '').split('^')[0], f'Data/Achievements:{k}', k))
E, V = en('Data/Quests'), vi('Data/Quests')
for k, s in E.items():
    a, b = s.split('/'), (V.get(k) or '').split('/')
    if len(a) > 1: G.append(('Nhiệm vụ', '', a[1], b[1] if len(b) > 1 else '', f'Data/Quests:{k}', k))
for f, loai in (('Strings/BundleNames', 'Gói (Bundle)'), ('Strings/EnchantmentNames', 'Phù phép'), ('Strings/NPCNames', 'Tên nhân vật')):
    E, V = en(f), vi(f)
    for k, s in E.items(): G.append((loai, '', s, V.get(k, ''), f'{f}:{k}', k))
# dia danh
LOC = {}
for k, o in en('Data/Locations').items():
    r = res(o.get('DisplayName'))
    if r: LOC.setdefault(r[2], [r[0], r[1], set()])[2].add(k)
for reg, o in en('Data/WorldMap').items():
    for a in o.get('MapAreas') or []:
        for t in a.get('Tooltips') or []:
            for m in LT.finditer(t.get('Text') or ''):
                r = res(m.group(0))
                if r: LOC.setdefault(r[2], [r[0], r[1], set()])[2].add(f'{reg}/{a["Id"]}')
for src, (e, v, ids) in LOC.items():
    G.append(('Địa danh', 'bản đồ', e.replace('\n', ' '), (v or '').replace('\n', ' '), src, ', '.join(sorted(ids))))
# Notion
nmap = {}
for e, v, cat, note in THUAT_NGU:
    for alias in re.split(r'\s*/\s*', re.sub(r'\s*\(.*?\)', '', e)):
        nmap.setdefault(alias.strip().lower(), (e, v, note))
# do bien the + doi chieu Notion
byen = collections.defaultdict(set)
for r in G:
    if r[3]: byen[r[2].strip().lower()].add(r[3].strip())
out = []
for loai, sub, e, v, src, iid in G:
    k = e.strip().lower(); notes = []
    st = 'TU_DATA_GAME'
    if not v or v == e:
        st = 'GIU_NGUYEN_HOAC_CHUA_DICH' if v == e else 'THIEU_VI'
    if len(byen[k]) > 1: st = 'NHIEU_BIEN_THE'; notes.append('Các bản VI đang dùng: ' + ' | '.join(sorted(byen[k])))
    if len(byen[k]) > 1 and k in BIEN_THE_HOP_LE: notes.append(BIEN_THE_HOP_LE[k])
    nv = ''
    if k in NOTION_SKIP:
        notes.append('Đã chốt: ' + NOTION_SKIP[k])
    elif k in nmap:
        nv = nmap[k][1]
        if nv.lower() != (v or '').lower() and not nv.startswith('Giữ nguyên'):
            st = 'LECH_NOTION'; notes.append(f'Notion chốt "{nv}"')
        elif 'CHỐT' in (nmap[k][2] or ''): st = 'DA_CHOT_AOWVN'; notes.append(nmap[k][2])
        elif st == 'TU_DATA_GAME': st = 'KHOP_NOTION'
    out.append({'loai': loai, 'nhom_con': sub, 'en': e, 'vi_trong_game': v, 'vi_notion': nv, 'trang_thai': st, 'ghi_chu': '; '.join(notes), 'nguon': src, 'id_game': iid})
seen = {o['en'].strip().lower() for o in out}
for e, v, cat, note in THUAT_NGU:
    gv = sorted({o['vi_trong_game'] for o in out if o['en'].strip().lower() == e.strip().lower() and o['vi_trong_game']})
    if gv and v not in gv:
        note = '; '.join(x for x in [note, ('Game dùng: ' + ' | '.join(gv) + (' (chỉ khác hoa/thường: theo game, quy ước viết hoa mọi tiếng 14/12/2026)' if any(g.lower() == v.lower() for g in gv) else ' (theo game)'))] if x)
    out.append({'loai': 'Notion: ' + cat, 'nhom_con': '', 'en': e, 'vi_trong_game': ' | '.join(gv), 'vi_notion': v, 'trang_thai': 'DA_CHOT_NOTION', 'ghi_chu': note, 'nguon': 'Notion trang 5/12', 'id_game': ''})
# nhan vat
CH, NN, NNv = en('Data/Characters'), en('Strings/NPCNames'), vi('Strings/NPCNames')
XH = {x[0]: x for x in XUNG_HO}
REL = {}
chars = []
for k, c in CH.items():
    dn = res(c.get('DisplayName'))
    fam = []
    for who, rel in (c.get('FriendsAndFamily') or {}).items():
        r = res(rel); fam.append(f'{who}: {r[1] or r[0]}' if r else f'{who}: {rel}')
    x = XH.get(k) or XH.get({'Mister Qi':'Mister Qi'}.get(k, k))
    gi = GIONG.get(k)
    chars.append({'id': k, 'ten_en': dn[0] if dn else k, 'ten_vi': (dn[1] if dn else '') or '', 'gioi_tinh': c.get('Gender'), 'tuoi': c.get('Age'), 'cach_cu_xu': c.get('Manner'),
                  'huong_noi_ngoai': c.get('SocialAnxiety'), 'lac_quan': c.get('Optimism'), 'sinh_nhat': (f"{c.get('BirthSeason')} {c.get('BirthDay')}" if c.get('BirthSeason') else ''),
                  'khu_vuc': c.get('HomeRegion'), 'hen_ho_duoc': c.get('CanBeRomanced'), 'nguoi_thuong': c.get('LoveInterest') or '', 'gia_dinh_ban_be': '; '.join(fam),
                  'tu_xung': x[1] if x else '', 'goi_nguoi_choi': x[2] if x else '', 'tinh_cach_notion': x[3] if x else '',
                  'chat_giong': gi[0] if gi else '', 'cau_cua_mieng': gi[1] if gi else '', 'nen_dung': gi[2] if gi else '', 'nen_tranh': gi[3] if gi else '',
                  'file_thoai': ', '.join(sorted({f'Dialogue/{k}', f'Dialogue/MarriageDialogue{k}', f'Strings/schedules/{k}'} & {p[:-5] for p in []})) })
for c in chars:
    fs = [f for f in (f'Dialogue/{c["id"]}', f'Dialogue/MarriageDialogue{c["id"]}', f'Dialogue/MarriageDialogue{c["id"]}Roommate', f'Strings/schedules/{c["id"]}') if os.path.exists(f'{SRC}/{f}.json')]
    c['file_thoai'] = ', '.join(fs)
# quet bien the sai tren toan corpus
sai = collections.Counter(); sai_where = collections.defaultdict(list)
for dp, _, fs in os.walk(SRC):
    if 'KIT_TESTER' in dp: continue
    for f in fs:
        if not f.endswith('.json') or re.search(r'\.[a-z]{2}-[A-Z]{2}\.json$', f): continue
        t = open(os.path.join(dp, f), encoding='utf-8-sig').read()
        for w, r in SAI:
            n = t.count(w)
            if n: sai[w] += n; sai_where[w].append(os.path.relpath(os.path.join(dp, f), SRC))
json.dump({'glossary': out, 'chars': chars, 'sai': [(w, dict(SAI)[w], sai[w], sai_where[w]) for w in sai]}, open(f'{OUT}/_catalog.json', 'w'), ensure_ascii=False)
print(len(out), collections.Counter(o['trang_thai'] for o in out), len(chars), dict(sai))

#!/usr/bin/env python3
"""Áp thuật ngữ sếp chốt 14/12/2026 (đồng bộ với wiki, xem HUONG_DAN bộ text sửa wiki mục 0) vào source/ + ThuatNgu.csv.

Dùng: python3 -I tools/text_export/apply_terms_20261214.py source <ThuatNgu.csv> <log.tsv> [--ghi]
Mặc định chỉ chạy thử và ghi log; thêm --ghi để ghi source/ và ThuatNgu.csv.

Quy tắc (nhãn trong log):
  WIZ   Wizard (NPC Rasmodius và bộ đồ nội thất mang tên ông) = Phù Thủy. Giữ "pháp sư" cho Mage/Shaman (quái),
        lớp nhân vật trong game nhập vai của Sebastian (SebastianRoom), mũ Arcane (giới pháp sư), "wizardry" của Sam.
  WITCH Witch ở Đầm Lầy = Mụ Phù Thủy, Witch's Hut = Lều Mụ Phù Thủy. Mũ/Chổi Phù Thủy giữ nguyên.
  BAR   thanh kim loại = Thỏi.
  SEED  tên hạt giống (EN ... Seed(s) / ... Starter) = Hạt Giống X.
  BRL   Barrel = Thùng Phuy (Crate giữ Thùng Gỗ).
  MONEY tiền "{0}đ", "50đ" = "g".
  CAP   tên riêng (vật phẩm, địa danh, lễ hội, gói, nhiệm vụ, thành tựu, chức danh NPC) hoa chữ đầu mọi tiếng.
        Tên phiên âm có gạch nối chỉ hoa âm tiết đầu (Hành Ba-rô, Bánh Sô-cô-la) theo chính tả tên riêng phiên âm.
        Không áp cho câu giờ mở cửa (MapPage), từ thường (mèo/chó). Trong câu văn chỉ đổi đúng chuỗi tên cũ
        (đúng hoa/thường) của địa danh, lễ hội, gói, nhiệm vụ, tên nhân vật; không đổi tên vật phẩm trong câu.
"""
import csv, io, json, os, re, sys

S, TN, LOG = sys.argv[1], sys.argv[2], sys.argv[3]
WRITE = '--ghi' in sys.argv
LOC = re.compile(r'\.[a-z]{2}-[A-Z]{2}\.json$')
L = r'\wà-ỹÀ-Ỹđ'  # chữ (cả tiếng Việt)

RAW, VI, EN = {}, {}, {}
for r, ds, fs in os.walk(S):
    if 'KIT_TESTER' in r:
        continue
    for f in fs:
        if f.endswith('.json') and not LOC.search(f):
            p = os.path.join(r, f); rel = os.path.relpath(p, S)[:-5]
            RAW[rel] = open(p, encoding='utf-8-sig').read(); VI[rel] = json.loads(RAW[rel])
            e = p[:-5] + '.es-ES.json'
            EN[rel] = json.load(open(e, encoding='utf-8-sig')) if os.path.exists(e) else None

def leaves(o, path=()):
    if isinstance(o, dict):
        for k, v in o.items(): yield from leaves(v, path + (k,))
    elif isinstance(o, list):
        for i, v in enumerate(o): yield from leaves(v, path + (i,))
    elif isinstance(o, str):
        yield path, o

def at(o, path):
    for k in path:
        try: o = o[k]
        except (KeyError, IndexError, TypeError): return None
    return o if isinstance(o, str) else None

def setat(o, path, v):
    for k in path[:-1]: o = o[k]
    o[path[-1]] = v

changed, log = set(), []
def put(f, path, old, new, rule):
    if old != new:
        setat(VI[f], path, new); changed.add(f); log.append((rule, f, '/'.join(map(str, path)), old, new))

def bounded(old):
    return re.compile(r'(?<![' + L + r'])' + re.escape(old) + r'(?![' + L + r'])')

def title(v):
    return re.sub(r"(?<![\w'’\-{])([a-zà-ỹđ])", lambda m: m.group(1).upper(), v)

# ---------- 1. Tên trong bảng thuật ngữ (nguon = File:key) ----------
rows = list(csv.DictReader(open(TN, encoding='utf-8-sig')))
SKIP_EN = re.compile(r'(?i)\bopen\b|\d:\d\d')
def name_rule(old, en, loai):
    v = old; tags = []
    if 'Wizard' in en:
        v2 = re.sub(r'Pháp [Ss]ư', 'Phù Thủy', v)
        if v2 != v: tags.append('WIZ'); v = v2
    if re.search(r'\bBar$', en):
        v2 = re.sub(r'^Thanh ', 'Thỏi ', v)
        if v2 != v: tags.append('BAR'); v = v2
    if re.search(r'\b(Seeds?|Starter)$', en) and v.startswith('Hạt '):
        v2 = 'Hạt Giống ' + re.sub(r'^Hạt ([Gg]iống )?', '', v)
        if v2 != v: tags.append('SEED'); v = v2
    brl = {'Barrel': 'Thùng Phuy', 'Barrel Brazier': 'Lò Than Thùng Phuy', 'Decorative Barrel': 'Thùng Phuy Trang Trí'}
    if en in brl and v != brl[en]: tags.append('BRL'); v = brl[en]
    if not SKIP_EN.search(en) and not (loai == 'Vật nuôi' and en.islower()):
        v2 = title(v)
        if v2 != v: tags.append('CAP'); v = v2
    return v, '+'.join(tags)

PROPAGATE = {'Địa danh', 'Lễ hội', 'Gói (Bundle)', 'Nhiệm vụ', 'Tên nhân vật', 'Năng lực/sách đặc biệt'}
rename, prop = {}, {}
for r in rows:
    if r['loai'].startswith('Notion') or ':' not in r['nguon']:
        continue
    old = r['vi_trong_game']; new, tag = name_rule(old, r['en'], r['loai'])
    if new == old:
        continue
    rename[(r['en'], old)] = (new, tag)
    f, key = r['nguon'].split(':', 1)
    if f not in VI or key not in VI[f]:
        print('KHONG TIM THAY NGUON', r['nguon']); continue
    rx = bounded(old)
    for path, s in leaves(VI[f][key], (key,)):
        if rx.search(s):
            put(f, path, s, rx.sub(new, s), 'NAME:' + tag)
    if r['loai'] in PROPAGATE and len(old.split()) >= 2:
        prop[old] = (new, tag)

# ---------- 2. Đổi trong câu ----------
NO_WIZ = {'Data/Events/SebastianRoom', 'Data/Monsters', 'Data/hats', 'Data/Events/SamHouse', 'Strings/Notes'}
seed_old = {old: new for (en, old), (new, t) in rename.items() if 'SEED' in t and len(old.split()) >= 2}
bar_rx = re.compile(r'\b([Tt])hanh (đồng|sắt|vàng|iridium|Đồng|Sắt|Vàng|Iridium)(?![' + L + r'])')
money_rx = re.compile(r'(?<=[\d}])đ(?![' + L + r'])')
prop_rx = [(bounded(o), n, t) for o, (n, t) in sorted(prop.items(), key=lambda x: -len(x[0]))]
seed_rx = [(bounded(o), n) for o, n in sorted(seed_old.items(), key=lambda x: -len(x[0]))]

for f in sorted(VI):
    en_doc = EN[f]
    for path, s in list(leaves(VI[f])):
        e = at(en_doc, path) if en_doc is not None else None
        if e is None or e == s:
            continue  # trường kỹ thuật giữ EN
        v = s
        v = money_rx.sub('g', v)
        if v != s: put(f, path, s, v, 'MONEY'); s = v
        if f not in NO_WIZ and re.search(r'(?i)\bwizard\b|\bwizard\'s|Rasmodius', e):
            v = re.sub(r'Pháp [Ss]ư', 'Phù Thủy', v)
            v = re.sub(r'(?<![' + L + r'])Phù thủy', 'Phù Thủy', v)
            if v != s: put(f, path, s, v, 'WIZ'); s = v
        if re.search(r'(?i)\bbars?\b', e):
            v = bar_rx.sub(lambda m: ('Thỏi ' if m.group(1) == 'T' else 'thỏi ') + m.group(2), v)
            if v != s: put(f, path, s, v, 'BAR'); s = v
        if re.search(r'\bSeeds?\b|Starter', e):
            for rx, n in seed_rx: v = rx.sub(n, v)
            if v != s: put(f, path, s, v, 'SEED'); s = v
        if re.search(r'\bBarrel\b', e):
            v = v.replace('Thùng gỗ', 'Thùng Phuy')
            if v != s: put(f, path, s, v, 'BRL'); s = v
        for rx, n, t in prop_rx: v = rx.sub(n, v)
        if v != s: put(f, path, s, v, 'CAP-TEXT'); s = v

# Witch (Quest 27): sửa tay, kiểm đúng chuỗi
q = VI['Data/Quests']['27']
for a, b in (("túp lều của mụ Phù thủy", "Lều Mụ Phù Thủy"), ("lều của Phù thủy", "Lều Mụ Phù Thủy")):
    if q.count(a) != 1: raise SystemExit(f'Quest 27 lech: {a!r}')
    q = q.replace(a, b)
put('Data/Quests', ('27',), VI['Data/Quests']['27'], q, 'WITCH')

# Tên công thức Wild Seeds (không có trong bảng thuật ngữ)
for k, mua in (('SpringSeeds', 'Xuân'), ('SummerSeeds', 'Hè'), ('FallSeeds', 'Thu'), ('WinterSeeds', 'Đông')):
    o = VI['Strings/Objects']['CraftingRecipe_' + k]
    if o == f'Hạt Hoang Dã ({mua})': put('Strings/Objects', ('CraftingRecipe_' + k,), o, f'Hạt Giống Hoang Dã ({mua})', 'SEED')
o = VI['Strings/StringsFromCSFiles']['CraftingRecipe.cs.574']
if o == 'Hạt giống Dại (Bất kỳ)': put('Strings/StringsFromCSFiles', ('CraftingRecipe.cs.574',), o, 'Hạt Giống Hoang Dã (Bất Kỳ)', 'SEED')

# Câu đố học giả: danh sách lựa chọn là tên riêng, hoa đồng loạt cho đều (chọn theo vị trí, không so chuỗi)
for k in ('Scholar_Question_0_0_Options', 'Scholar_Question_0_2_Answers'):
    s = VI['Strings/1_6_Strings'][k]
    put('Strings/1_6_Strings', (k,), s, ','.join(title(x) for x in s.split(',')), 'CAP-TEXT')

# ---------- 3. Bảng thuật ngữ ----------
NOTE = {'WIZ': 'Wizard = Phù Thủy', 'BAR': 'thanh kim loại = Thỏi', 'SEED': 'Hạt Giống X', 'BRL': 'Barrel = Thùng Phuy',
        'CAP': 'tên riêng hoa chữ đầu mọi tiếng'}
ntn = 0
for r in rows:
    k = (r['en'], r['vi_trong_game'])
    if k in rename and not r['loai'].startswith('Notion'):
        new, tag = rename[k]
        r['vi_trong_game'] = new; ntn += 1
        r['ghi_chu'] = (r['ghi_chu'] + '; ' if r['ghi_chu'] else '') + 'CHỐT 14/12/2026 (' + ', '.join(NOTE[t] for t in tag.split('+')) + ')'
        if tag != 'CAP':
            r['trang_thai'] = 'DA_CHOT_AOWVN'

with open(LOG, 'w', encoding='utf-8') as fo:
    fo.write('quy_tac\tfile\tkhoa\tcu\tmoi\n')
    for x in log:
        fo.write('\t'.join(str(c).replace('\t', ' ').replace('\n', '\\n') for c in x) + '\n')
import collections
print('thay doi', len(log), collections.Counter(x[0] for x in log), 'file', len(changed), 'dong thuat ngu', ntn)
if WRITE:
    for f in changed:
        open(f'{S}/{f}.json', 'w', encoding='utf-8').write(
            json.dumps(VI[f], ensure_ascii=False, indent=2) + ('\n' if RAW[f].endswith('\n') else ''))
    buf = io.StringIO(); w = csv.DictWriter(buf, fieldnames=rows[0].keys(), lineterminator='\r\n' if '\r\n' in open(TN, newline='', encoding='utf-8-sig').read(300) else '\n')
    w.writeheader(); w.writerows(rows)
    open(TN, 'w', encoding='utf-8-sig', newline='').write(buf.getvalue())
    print('DA GHI')

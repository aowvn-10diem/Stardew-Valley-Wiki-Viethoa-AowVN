#!/usr/bin/env python3
"""Nhap ban dich cua doi dich (cot vi_moi trong XLSX/CSV) nguoc vao source/ — mot nguon chung cho ban PC va APK.
Dung: python3 -I import_ban_dich.py <source_dir> <file.xlsx|file.csv|thu_muc_csv> [--ghi]
Mac dinh chi kiem tra (dry-run). --ghi moi sua file JSON.
Guard: vi_hien_tai trong bang phai trung gia tri hien tai trong source/ (neu khac -> XUNG_DOT, bo qua);
       doan su kien/ban ghi duoc ghep lai dung vi tri; kiem ma dieu khien EN vs vi_moi (lech -> bao loi, bo qua tru khi --cho-lech-ma)."""
import sys, os, json, csv, re, collections
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
args = [a for a in sys.argv[1:] if not a.startswith('--')]; flags = {a for a in sys.argv[1:] if a.startswith('--')}
SRC, INP = args[0], args[1]
QRE = re.compile(r'"(?:\\.|[^"\\])*"|(?<=quickQuestion )[^/"]*?(?=\(break\))')
RECORD = {'Data/Achievements':'^','Data/Boots':'/','Data/Bundles':'/','Data/CookingRecipes':'/','Data/CraftingRecipes':'/','Data/Monsters':'/','Data/Quests':'/','Data/NPCGiftTastes':'/','Data/hats':'/'}
GENDER = re.compile(r'\$\{(?:[^{}]|\{\d+\})*\}\$')
VARS = 'item|farm|kid1|kid2|kid|spouse|pet|name|firstnameletter|time|year|season|revealtaste|noun|adj|place|book|band|favorite|noturn|fork|endearmentlower|endearment|rival|town|spouseFirstName|seasonName|object'
TOK = re.compile(r'@|%(?:' + VARS + r')(?![a-z])|%%|\{\d+\}|\$\{|\}\$|\$(?:query|action|[a-z])\b|\$\d+\b|\|\||#|\[#\]|\[\(\w+\)[^\]]*\]|\[[A-Z][a-z]+[A-Z][A-Za-z]*(?: [^\]]*)?\]')
def toks(s): return collections.Counter(TOK.findall(GENDER.sub('', s)))
def read_rows(p):
    out = []
    if os.path.isdir(p):
        for f in sorted(os.listdir(p)):
            if f.startswith('C') and f.endswith('.csv'): out += read_rows(os.path.join(p, f))
        return out
    if p.endswith('.csv'):
        return list(csv.DictReader(open(p, encoding='utf-8-sig')))
    from openpyxl import load_workbook
    wb = load_workbook(p, read_only=True)
    for ws in wb.worksheets:
        if not re.match(r'C\d_', ws.title): continue
        it = ws.iter_rows(values_only=True); hdr = [str(h or '').split(' ')[0] for h in next(it)]
        for r in it: out.append({h: ('' if v is None else str(v)) for h, v in zip(hdr, r)})
    return out
rows = [r for r in read_rows(INP) if (r.get('vi_moi') or '').strip()]
J = {}; RAW = {}; CHANGED = set(); rep = collections.Counter(); log = []
def get(f):
    if f not in J:
        RAW[f] = open(f'{SRC}/{f}.json', encoding='utf-8-sig').read(); J[f] = json.loads(RAW[f])
    return J[f]
# gom theo (file,key) vi nhieu doan cung mot chuoi
byk = collections.defaultdict(list)
for r in rows: byk[(r['file'], r['key'])].append(r)
for (f, k), rs in byk.items():
    d = get(f); cur = d[k] if isinstance(d, dict) else d[int(k)]
    new = cur
    for r in sorted(rs, key=lambda x: int(x['doan']) if str(x['doan']).strip() != '' else -1, reverse=True):
        vm, vh, en = r['vi_moi'], r['vi_hien_tai'], r['en']
        if toks(en) != toks(vm) and '--cho-lech-ma' not in flags:
            rep['LECH_MA'] += 1; log.append(('LECH_MA', r['id'], dict(toks(en) - toks(vm)), dict(toks(vm) - toks(en)))); continue
        doan = str(r['doan']).strip()
        if doan == '':
            if new != vh: rep['XUNG_DOT'] += 1; log.append(('XUNG_DOT', r['id'])); continue
            new = vm
        elif f in RECORD:
            parts = new.split(RECORD[f]); i = int(doan)
            if parts[i] != vh: rep['XUNG_DOT'] += 1; log.append(('XUNG_DOT', r['id'])); continue
            if RECORD[f] in vm: rep['CHUA_KY_TU_PHAN_CACH'] += 1; log.append(('CHUA_KY_TU_PHAN_CACH', r['id'])); continue
            parts[i] = vm; new = RECORD[f].join(parts)
        else:
            pcs = [(m.start(), m.end()) for m in QRE.finditer(new)]; i = int(doan)
            a, b = pcs[i]; quoted = new[a] == '"'
            inner = new[a+1:b-1] if quoted else new[a:b]
            if inner != vh: rep['XUNG_DOT'] += 1; log.append(('XUNG_DOT', r['id'])); continue
            if quoted and re.search(r'(?<!\\)"', vm): rep['CHUA_NGOAC_KEP'] += 1; log.append(('CHUA_NGOAC_KEP', r['id'])); continue
            if not quoted and '/' in vm: rep['CHUA_KY_TU_PHAN_CACH'] += 1; log.append(('CHUA_KY_TU_PHAN_CACH', r['id'])); continue
            new = new[:a] + ('"' + vm + '"' if quoted else vm) + new[b:]
        rep['AP_DUNG'] += 1
    if new != cur:
        if isinstance(d, dict): d[k] = new
        else: d[int(k)] = new
        rep['CHUOI_DOI'] += 1; CHANGED.add(f)
if '--ghi' in flags:
    for f in sorted(CHANGED):  # giu dinh dang goc: indent 2, UTF-8, giu/khong dau xuong dong cuoi nhu ban cu
        t = json.dumps(J[f], ensure_ascii=False, indent=2) + ('\n' if RAW[f].endswith('\n') else '')
        open(f'{SRC}/{f}.json', 'w', encoding='utf-8').write(t)
    print('file da sua:', len(CHANGED))
print(json.dumps(dict(rep), ensure_ascii=False)); [print(*x, sep='\t') for x in log[:200]]
print('DA GHI' if '--ghi' in flags else 'CHUA GHI (them --ghi de ghi vao source/)')

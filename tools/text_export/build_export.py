#!/usr/bin/env python3
"""Xuat bo text chuan cho doi dich: ghep EN (dump tu XNB game) + VI (source/) theo file+key, tach doan, gan ngu canh, trang thai.
Dung: python3 -I build_export.py <source_dir> <en_dump_dir> <dump_log> <out_dir>
Khong chua file game; EN chi dung noi bo (khong day len GitHub)."""
import json, os, re, sys, collections, csv, hashlib
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from notion_ref import XUNG_HO, XUNG_HO_NPC, GIONG, THUAT_NGU, SAI, NOTION

SRC, EN, LOG, OUT = sys.argv[1:5]
def load(p): return json.load(open(p, encoding='utf-8-sig'))
TYPES = {}
for l in open(LOG, encoding='utf8'):
    if l.startswith('OK\t'):
        _, a, t = l.rstrip('\n').split('\t'); TYPES[a] = t
def rel_of(asset): return asset.replace('Characters/Dialogue/', 'Dialogue/', 1) if asset.startswith('Characters/Dialogue/') else asset
def asset_of(rel): return 'Characters/Dialogue/' + rel[9:] if rel.startswith('Dialogue/') else rel
FILES = sorted(rel_of(a) for a in TYPES)
CUSTOM = {rel_of(a) for a, t in TYPES.items() if 'StardewValley.GameData' in t}
TECH_FILES = {'Data/AquariumFish','Data/ChairTiles','Data/Fish','Data/Furniture','Data/HairData','Data/PaintData','Data/animationDescriptions'}
VI = {f: load(f'{SRC}/{f}.json') for f in FILES}
ENd = {f: load(f'{EN}/{asset_of(f)}.json') for f in FILES}

def leaves(e, v, path=()):
    if isinstance(e, dict):
        for k in e:
            if isinstance(v, dict) and k in v: yield from leaves(e[k], v[k], path + (str(k),))
            elif isinstance(e[k], str): yield path + (str(k),), e[k], None
    elif isinstance(e, list):
        for i, x in enumerate(e):
            if isinstance(v, list) and i < len(v): yield from leaves(x, v[i], path + (str(i),))
            elif isinstance(x, str): yield path + (str(i),), x, None
    elif isinstance(e, str):
        yield path, e, (v if isinstance(v, str) else None)

# ---------- tham chieu LocalizedText ----------
LT = re.compile(r'\[LocalizedText (Strings[\\/]+[A-Za-z0-9_/]+):([^\]\s]+)')
def resolve(ref, lang):
    m = LT.search(ref or '')
    if not m: return None
    f = m.group(1).replace('\\\\', '/').replace('\\', '/'); k = m.group(2)
    d = (ENd if lang == 'en' else VI).get(f)
    return d.get(k) if isinstance(d, dict) else None

# ---------- NPC ----------
CHARS = ENd['Data/Characters']
NPCS = sorted(set(CHARS) | {x[0] for x in XUNG_HO} | {'Kel','Dusty','Marlon','Gunther','Morris','Grandpa','Governor','Birdie','Bouncer','Henchman','Welwick','Lewis','Mister Qi','Qi','Junimo','Fizz','Professor Snail','Charlie','Jas'}, key=len, reverse=True)
NPC_RE = re.compile(r'^(' + '|'.join(re.escape(n) for n in NPCS if n not in ('???',)) + r')(?=$|[_\d\s-])')
XH = {x[0]: x for x in XUNG_HO}; XH['Qi'] = XH['Mister Qi']
def xh_note(npc):
    x = XH.get(npc)
    return f'{npc} tự xưng "{x[1]}", gọi người chơi "{x[2]}"' if x else ''

# ---------- ngu canh tu key ----------
SEASON = {'spring':'mùa Xuân','summer':'mùa Hạ','fall':'mùa Thu','winter':'mùa Đông'}
DOW = {'Mon':'Thứ Hai','Tue':'Thứ Ba','Wed':'Thứ Tư','Thu':'Thứ Năm','Fri':'Thứ Sáu','Sat':'Thứ Bảy','Sun':'Chủ Nhật'}
FEST = {'spring13':'Hội Trứng (Egg Festival)','spring24':'Vũ hội Hoa (Flower Dance)','summer11':'tiệc Luau','summer28':'Vũ điệu Sứa Ánh Trăng (Dance of the Moonlight Jellies)',
        'fall16':'Hội chợ Stardew Valley (Stardew Valley Fair)','fall27':'Lễ hội Linh Hồn (Spirit\'s Eve)','winter8':'Lễ hội Băng (Festival of Ice)','winter25':'Tiệc Sao Đông (Feast of the Winter Star)',
        'spring_cart':'?'}
TOPIC = [(r'^Introduction$','Lần đầu gặp người chơi (chương 0–1, còn khoảng cách)'),
 (r'_inlaw_(\w+)', lambda m: f'Khi người chơi đã cưới {m.group(1)} (họ hàng)'), (r'_roommate_(\w+)', lambda m: f'Khi người chơi sống chung với {m.group(1)}'),
 (r'^dating_(\w+)', lambda m: f'Chủ đề hội thoại (4 ngày): người chơi bắt đầu hẹn hò {m.group(1)}'), (r'^married_(\w+)', lambda m: f'Chủ đề: người chơi vừa cưới {m.group(1)}'),
 (r'^divorced', 'Chủ đề: người chơi vừa ly hôn'), (r'^eventSeen_(\d+)', lambda m: f'Chủ đề: sau sự kiện {m.group(1)}'), (r'^mineArea_(\d+)', lambda m: f'Chủ đề: người chơi vừa xuống tầng mỏ {m.group(1)}'),
 (r'_memory_(oneday|oneweek|twoweeks|fourweeks|eightweeks|oneyear)', lambda m: 'Nhắc chuyện cũ sau ' + {'oneday':'1 ngày','oneweek':'1 tuần','twoweeks':'2 tuần','fourweeks':'4 tuần','eightweeks':'8 tuần','oneyear':'1 năm'}[m.group(1)] + ' (giọng hoài niệm)'),
 (r'^Resort', 'Đi nghỉ ở Đảo Gừng (giọng thư giãn)'), (r'^GreenRain(_2)?$', lambda m: 'Ngày mưa xanh' + (' (năm 2 trở đi)' if m.group(1) else ' (lần đầu)')),
 (r'^AcceptGift|^AcceptBirthdayGift|^RejectItem|^AcceptBouquet|^RejectBouquet|^AcceptNut', 'Phản ứng khi nhận/từ chối quà'), (r'Birthday', 'Liên quan sinh nhật'),
 (r'^DumpsterDiveComment', 'Bắt gặp người chơi bới thùng rác'), (r'^HitBySlingshot', 'Bị người chơi bắn ná'), (r'^WipedMemory', 'Sau khi bị xóa ký ức (Đền Tối)'),
 (r'^(FlowerDance|danceRejection|WinterStar|Fair_|SpiritsEve|IceFestival|Luau|MoonlightJellies|EggFestival|DesertFestival)', 'Liên quan lễ hội'),
 (r'^Indoor_Day', 'Hôn nhân: chào đầu ngày trong nhà'), (r'^Rainy_Day', 'Hôn nhân: sáng ngày mưa'), (r'^Indoor_Night', 'Hôn nhân: buổi tối trong nhà'), (r'^Rainy_Night', 'Hôn nhân: tối ngày mưa'),
 (r'^funLeave', 'Hôn nhân: ra khỏi nhà đi chơi'), (r'^jobLeave', 'Hôn nhân: đi làm'), (r'^funReturn|^jobReturn', 'Hôn nhân: trở về nhà buổi chiều'),
 (r'^patio', 'Hôn nhân: ngoài hiên'), (r'^spouseRoom', 'Hôn nhân: trong phòng riêng'), (r'^Outdoor_', 'Hôn nhân: ngoài nông trại'),
 (r'^OneKid', 'Hôn nhân: trong bếp, có 1 con'), (r'^TwoKids', 'Hôn nhân: trong bếp, có 2 con'), (r'^NoBed', 'Hôn nhân: đêm trước không có giường (tủi thân)'),
 (r'^Good_', 'Hôn nhân hạnh phúc (≥10 tim, giọng nồng ấm)'), (r'^Neutral_', 'Hôn nhân bình thường'), (r'^Bad_', 'Hôn nhân lạnh nhạt (giọng nguội lạnh)'),
 (r'_Entry$', 'Bong bóng khi NPC bước vào khu vực; nhiều lựa chọn ngăn bằng "/" (giữ đúng số "/")'),
 (r'^breakUp|^Breakup', 'Chia tay'), (r'^spouse_|_spouse', 'Khi là vợ/chồng người chơi'), (r'^Krobus|_Roommate', 'Bạn cùng nhà (giọng bạn bè)')]
def key_context(f, key):
    n = []
    k = key
    m = re.match(r'^(spring|summer|fall|winter)_(\d+)(?:_(\d+))?$', k)
    if m: n.append(f'Ngày {m.group(2)} {SEASON[m.group(1)]}' + (f', năm {m.group(3)}+' if m.group(3) else ' (key chỉ có số ngày: thường là năm đầu)'))
    m = re.match(r'^(spring|summer|fall|winter)_(Mon|Tue|Wed|Thu|Fri|Sat|Sun)(\d*)(?:_(\d))?$', k)
    if m: n.append(f'{DOW[m.group(2)]} {SEASON[m.group(1)]}' + (f', ≥{m.group(3)} tim' if m.group(3) else '') + (f', năm {m.group(4)}' if m.group(4) else ''))
    m = re.match(r'^(Mon|Tue|Wed|Thu|Fri|Sat|Sun)(\d*)(?:_(\d))?$', k)
    if m: n.append(f'{DOW[m.group(1)]}' + (f', ≥{m.group(2)} tim' if m.group(2) else '') + (f', {"năm đầu" if m.group(3)=="1" else "năm 2 trở đi"}' if m.group(3) else ''))
    m = re.match(r'^(spring|summer|fall|winter)$', k)
    if m: n.append(f'Câu chung {SEASON[m.group(1)]}')
    m = re.match(r'^([A-Z][A-Za-z]+)_(\d+)_(\d+)$', k)
    if m: n.append(f'NPC đứng ở {m.group(1)} ô ({m.group(2)},{m.group(3)})')
    m = re.match(r'^([A-Z][A-Za-z]+?)(2|4|6|8|10)$', k)
    if m and m.group(1) not in DOW: n.append(f'Ở {m.group(1)}, ≥{m.group(2)} tim')
    for pat, note in TOPIC:
        mm = re.search(pat, k)
        if mm: n.append(note(mm) if callable(note) else note)
    return '; '.join(dict.fromkeys(n))

PREC = {'f': 'tình bạn', 'z': 'không diễn ra mùa', 't': 'khung giờ', 'w': 'thời tiết', 'y': 'năm ≥', 'e': 'đã xem sự kiện', 'n': 'đã nhận thư', 'O': 'đang cưới', 'd': 'không vào thứ', 'j': 'đã chơi ≥ ngày', 'H': 'chủ nhà', 'k': 'chưa xem sự kiện'}
def event_context(f, key):
    loc = f.split('/')[-1]
    parts = key.split('/')
    out = [f'Sự kiện cắt cảnh ở {loc}', f'ID {parts[0]}']
    for p in parts[1:]:
        w = p.split(' ')
        if w[0] == 'f' and len(w) >= 3:
            try: out.append(f'≥{int(w[2])//250} tim với {w[1]}')
            except: out.append(p)
        elif w[0] == 'z': out.append('không vào ' + ', '.join(SEASON.get(x, x) for x in w[1:]))
        elif w[0] == 't' and len(w) >= 3: out.append(f'{w[1]}–{w[2]}h')
        elif w[0] == 'w': out.append('trời ' + {'sunny':'nắng','rainy':'mưa'}.get(w[1] if len(w)>1 else '', ' '.join(w[1:])))
        elif w[0] == 'O': out.append('đang cưới ' + ' '.join(w[1:]))
        elif w[0] == 'y': out.append('năm ≥ ' + ' '.join(w[1:]))
        else: out.append(p)
    return '; '.join(out)

# ---------- token ----------
GENDER = re.compile(r'\$\{(?:[^{}]|\{\d+\})*\}\$')
VARS = 'item|farm|kid1|kid2|kid|spouse|pet|name|firstnameletter|time|year|season|revealtaste|noun|adj|place|book|band|favorite|noturn|fork|endearmentlower|endearment|rival|town|spouseFirstName|seasonName|object'
TOK = re.compile(r'@|%(?:' + VARS + r')(?![a-z])|%%|\{\d+\}|\$\{|\}\$|\$(?:query|action|[a-z])\b|\$\d+\b|\|\||#|\[#\]|\[\(\w+\)[^\]]*\]|\[[A-Z][a-z]+[A-Z][A-Za-z]*(?: [^\]]*)?\]')
def toks(s):
    s2 = GENDER.sub(lambda m: '', s)
    c = collections.Counter(TOK.findall(s2))
    if '$y' in s2: c['*'] = s2.count('*') - 2 * s2.count('**')
    return c
def gender_ok(s):
    return s.count('${') == len(GENDER.findall(s)) and all(('^' in g or '¦' in g) for g in GENDER.findall(s))
def tok_diff(en, vi):
    a, b = toks(en), toks(vi)
    if a == b: return ''
    miss = a - b; extra = b - a
    r = []
    if miss: r.append('thiếu ' + ' '.join(f'{k}×{v}' for k, v in miss.items()))
    if extra: r.append('thừa ' + ' '.join(f'{k}×{v}' for k, v in extra.items()))
    return '; '.join(r)
def pages(s): return len(re.findall(r'#\$e#|#\$b#|\$e\b', s))

STOP = set('the a an and or to of in on is are you your i it this that for with be have was my me we can will not do what at from by so if but all just get there here he she they his her our its how why when more one no yes go like good time day up out about know think want see make use been were has had would could should them their than then into only also very really oh well too'.split())
UIWORDS = set('cancel back ok yes no menu options exit save load quit delete close next continue start new previous accept decline confirm'.split())
def english_score(s):
    s = GENDER.sub('', s); s = TOK.sub(' ', s); s = re.sub(r'\[[^\]]*\]', ' ', s)
    w = re.findall(r"[A-Za-z']+", s)
    return sum(1 for x in w if x.lower() in STOP), len(w)
def looks_english(s):
    st, n = english_score(s)
    if st >= 2 or (st >= 1 and n >= 3): return True
    w = re.findall(r"[A-Za-z]+", s)
    return len(w) == 1 and w[0].lower() in UIWORDS
STOP_VI = set("the and you your is are of this that for with have was what from but just there here she they his our its how why when more like good about know think want been were has had would could should them their than then into only also very really well it's i'm don't can't you're that's i'll".split())
def vi_english(s):
    s = GENDER.sub('', s); s = TOK.sub(' ', s); s = re.sub(r'\[[^\]]*\]', ' ', s)
    w = re.findall(r"[A-Za-z']+", s)
    return sum(1 for x in w if x.lower() in STOP_VI) >= 2
VIET = re.compile(r'[àáạảãâầấậẩẫăằắặẳẵèéẹẻẽêềếệểễìíịỉĩòóọỏõôồốộổỗơờớợởỡùúụủũưừứựửữỳýỵỷỹđ]', re.I)

# ---------- phan nhom file ----------
def group_of(f):
    if f.startswith('Dialogue/MarriageDialogue') or f in ('Data/EngagementDialogue',): return '03_HonNhan'
    if f.startswith('Dialogue/'): return '01_ThoaiNPC'
    if f.startswith('Strings/schedules/'): return '02_LichTrinh'
    if f.startswith('Data/Events/'): return '04_SuKien'
    if f.startswith('Data/Festivals/'): return '05_LeHoi'
    if f in ('Data/mail','Data/SecretNotes','Data/Quests','Strings/Quests','Strings/SpecialOrderStrings','Data/TV/CookingChannel','Data/TV/TipChannel','Strings/Notes','Strings/Lexicon'): return '06_Thu_NhiemVu_TV'
    if f in ('Strings/Objects','Strings/BigCraftables','Strings/Furniture','Strings/Weapons','Strings/Tools','Strings/Shirts','Strings/Pants','Data/Boots','Data/hats','Strings/EnchantmentNames','Data/CookingRecipes','Data/CraftingRecipes','Strings/MovieConcessions','Strings/FarmAnimals','Strings/Buildings','Data/Monsters'): return '07_VatPham'
    if f in ('Strings/UI','Strings/StringsFromCSFiles','Strings/1_6_Strings','Data/Achievements','Strings/WorldMap','Strings/credits','Data/Bundles','Strings/BundleNames'): return '08_UI_HeThong'
    return '09_Khac'
GROUP_NAME = {'01_ThoaiNPC':'Thoại hằng ngày NPC','02_LichTrinh':'Thoại theo lịch trình','03_HonNhan':'Hôn nhân & đính hôn','04_SuKien':'Sự kiện cắt cảnh (Events)','05_LeHoi':'Lễ hội',
  '06_Thu_NhiemVu_TV':'Thư, nhiệm vụ, TV, ghi chú','07_VatPham':'Vật phẩm, công cụ, công thức','08_UI_HeThong':'Giao diện & chuỗi hệ thống','09_Khac':'Khác (phim, bản đồ, nhân vật, bong bóng...)'}

RECORD = {'Data/Achievements':'^','Data/Boots':'/','Data/Bundles':'/','Data/CookingRecipes':'/','Data/CraftingRecipes':'/','Data/Monsters':'/','Data/Quests':'/','Data/NPCGiftTastes':'/','Data/hats':'/'}
TEXT_FIELDS = {'Data/Achievements':[0,1],'Data/Boots':[1,6],'Data/Bundles':[6],'Data/CookingRecipes':[4],'Data/CraftingRecipes':[5],'Data/Monsters':[14],'Data/Quests':[1,2,3,9],'Data/NPCGiftTastes':[0,2,4,6,8],'Data/hats':[1,5]}
QRE = re.compile(r'"(?:\\.|[^"\\])*"|(?<=quickQuestion )[^/"]*?(?=\(break\))')
def script_pieces(s):
    return [(m.start(), m.end()) for m in QRE.finditer(s)]
def skeleton(s, pcs):
    o, last = [], 0
    for a, b in pcs: o.append(s[last:a]); o.append('\x00'); last = b
    o.append(s[last:]); return ''.join(o)
def piece_text(s, a, b):
    t = s[a:b]
    return t[1:-1] if t.startswith('"') else t
def speaker_before(s, a):
    seg = s[max(s.rfind('/', 0, a), s.rfind('(break)', 0, a) + 6) + 1:a].strip()
    w = seg.split()
    if not w: return '', ''
    c = w[0]
    if c in ('speak', 'textAboveHead', 'splitSpeak') and len(w) > 1: return w[1], {'speak':'thoại','textAboveHead':'bong bóng trên đầu (rất ngắn)','splitSpeak':'thoại tách nhánh (~)'}[c]
    if c == 'end' and len(w) > 2 and w[1] in ('dialogue','dialogueWarpOut'): return w[2], 'thoại kết thúc sự kiện'
    if c == 'message': return '(lời dẫn)', 'hộp thông báo'
    if c == 'question': return '(người chơi chọn)', 'câu hỏi + lựa chọn ngăn bằng #'
    if c == 'quickQuestion': return '(người chơi chọn)', 'câu hỏi nhanh: câu hỏi#lựa chọn 1#lựa chọn 2...'
    if c in ('showFrame','emote','pause'): return '', c
    return '', c

def length_class(f, key, en, kind):
    if kind == 'bong bóng trên đầu (rất ngắn)' or f == 'Strings/SpeechBubbles' or key.endswith('_Entry'): return 'BONG_BONG'
    if f.startswith(('Dialogue/','Strings/schedules/','Data/Events/','Data/Festivals/','Data/EngagementDialogue','Data/ExtraDialogue')) or f in ('Strings/MovieReactions','Strings/Characters','Strings/SimpleNonVillagerDialogues'): return 'HOP_THOAI'
    if f in ('Data/mail','Data/SecretNotes','Data/TV/CookingChannel','Data/TV/TipChannel','Strings/Notes','Strings/credits'): return 'THU_VAN_BAN'
    if re.search(r'(_Name|Name|DisplayName|_Title|Title)$', key) or (len(en) <= 30 and '.' not in en.rstrip('.')[:-1] and en.count(' ') <= 3): return 'TEN_NHAN'
    return 'MO_TA'
def length_limit(cls, en):
    n = len(en)
    if cls == 'TEN_NHAN': return max(n + 6, round(n * 1.4))
    if cls == 'BONG_BONG': return max(n + 10, round(n * 1.3))
    if cls == 'MO_TA': return max(n + 20, round(n * 1.5))
    return ''

# ---------- loi da biet / bang chung QA cu ----------
QA = os.path.join(os.path.dirname(SRC.rstrip('/')), 'qa')
ev = load(f'{QA}/evidence_rc1.json')['findings'] if os.path.exists(f'{QA}/evidence_rc1.json') else []
EVK = {(r['file'].replace('.json',''), r['key']) for r in ev}
tc = load(f'{QA}/token_candidates_remaining.json') if os.path.exists(f'{QA}/token_candidates_remaining.json') else []
TCK = {(r['file'].replace('.json',''), r['key']) for r in (tc if isinstance(tc, list) else [])}
BLACK = [r'(^|[.!?#] ?)Này,', r'(^|[.!?#] ?)Nè,', r'Thật tuyệt vời', r'Thật đáng kinh ngạc', r'[Bb]ạn biết đấy', r'Ý tôi là', r'[Tt]ôi đoán vậy']
DEEP = {'Dialogue/Leah', 'Dialogue/MarriageDialogueKrobus'}

rows = []; tech_err = []; stats = collections.Counter()
def add(f, key, doan, en, vi, speaker='', kind='', ctx='', prev='', nxt='', extra_note=''):
    g = group_of(f)
    issues = []
    lc = length_class(f, key, en, kind)
    lim = length_limit(lc, en)
    if vi is None:
        st = 'CHUA_DICH'; issues.append('key có trong game 1.6.15 nhưng thiếu trong source/'); vi = ''
    elif en == vi:
        if not en.strip(): st = 'GIU_NGUYEN'
        elif looks_english(en): st = 'CHUA_DICH'
        else: st = 'GIU_NGUYEN'
    else:
        d = tok_diff(en, vi)
        if d: issues.append('Lệch mã: ' + d)
        if not gender_ok(vi): issues.append('Khối ${nam^nữ}$ hỏng')
        if en.startswith('%') != vi.startswith('%'): issues.append('Dấu % đầu dòng (lời dẫn) lệch EN')
        if re.match(r'^\$e#', vi) or re.search(r'(?<!#)\$e#', vi): issues.append('"$e#" sai vị trí (mất # trước $e)')
        if 'ỽ' in vi: issues.append('Ký tự lạ "ỽ" (nghi "ỵ")')
        if '�' in vi: issues.append('Ký tự U+FFFD')
        if pages(en) != pages(vi): issues.append(f'Số trang thoại lệch EN {pages(en)} / VI {pages(vi)}')
        if re.match(r'^%(kid1|kid2|kid|pet|spouse)\b', vi) and not en.startswith('%'): issues.append('Bắt đầu bằng %biến → mất chân dung')
        hard = bool(issues)
        if english_score(vi)[0] >= 2 and not VIET.search(vi[:0] or 'x') is None: pass
        if vi_english(vi): issues.append('Còn cụm tiếng Anh')
        if lim and en and len(vi) > lim: issues.append(f'Dài {len(vi)} > khuyến nghị {lim}')
        if g in ('01_ThoaiNPC','02_LichTrinh','03_HonNhan','04_SuKien','05_LeHoi'):
            bad = [b for b in BLACK if re.search(b, vi)]
            if bad: issues.append('Sáo ngữ dịch máy (Notion tr.7 mục E): ' + ', '.join(re.sub(r'[\\^()?:|]', '', b) for b in bad))
        for wrong, right in SAI:
            if wrong in vi: issues.append(f'Thuật ngữ sai theo Notion: "{wrong}" → "{right}"')
        if (f, key) in EVK and doan == '': issues.append('Có trong báo cáo kiểm định RC1 (đã vá ở RC2, nên rà lại)')
        if (f, key) in TCK: issues.append('Cảnh báo token kế thừa RC2 (chưa triage)')
        st = 'LOI_KY_THUAT' if hard else ('CAN_BIEN_TAP' if issues else 'DA_DICH')
    xh = xh_note(speaker) if speaker in XH else ''
    rid = f'{f}|{key}' + (f'|{doan}' if doan != '' else '')
    rows.append({'id': rid, 'nhom': g, 'file': f, 'key': key, 'doan': doan, 'nguoi_noi': speaker, 'kenh': kind or lc, 'ngu_canh': ctx, 'xung_ho_goi_y': xh,
                 'cau_truoc_EN': prev, 'cau_sau_EN': nxt, 'en': en, 'vi_hien_tai': vi, 'trang_thai': st, 'van_de': '; '.join(issues), 'loai_do_dai': lc,
                 'gioi_han_khuyen_nghi': lim, 'do_dai_en': len(en), 'do_dai_vi': len(vi), 'ghi_chu': extra_note,
                 'vi_moi': '', 'nguoi_dich': '', 'trang_thai_moi': '', 'ghi_chu_doi_dich': ''})
    stats[st] += 1

def file_speaker(f, key):
    b = f.split('/')[-1]
    if f.startswith('Dialogue/MarriageDialogue'):
        n = b.replace('MarriageDialogue', '').replace('Roommate', '')
        return (n or '(vợ/chồng — dùng chung)'), ('bạn cùng nhà' if 'Roommate' in b else 'vợ/chồng')
    if f.startswith('Dialogue/') and b != 'rainy': return b, ''
    if f.startswith('Strings/schedules/'): return b, ''
    m = NPC_RE.match(key)
    if m and (f.startswith(('Data/Festivals/','Dialogue/rainy','Data/EngagementDialogue','Data/ExtraDialogue','Strings/SpeechBubbles','Strings/MovieReactions','Data/NPCGiftTastes')) or f == 'Strings/Characters'):
        return m.group(1), ''
    return '', ''

FILE_CTX = {}
for f in FILES:
    if f in CUSTOM:
        for p, en, vi in leaves(ENd[f], VI[f]):
            if vi is not None and vi != en: tech_err.append((f, '/'.join(p), en, vi))
        continue
    if f in TECH_FILES: continue
    E, V = ENd[f], VI[f]
    items = list(E.items()) if isinstance(E, dict) else list(enumerate(E))
    for k, en in items:
        k = str(k)
        vi = (V.get(k) if isinstance(V, dict) else (V[int(k)] if int(k) < len(V) else None))
        if not isinstance(en, str): continue
        sp, role = file_speaker(f, k)
        base_ctx = key_context(f, k)
        if role: base_ctx = (role + '; ' + base_ctx).strip('; ')
        if f.startswith('Data/Festivals/'):
            base_ctx = (f'Lễ hội: {FEST.get(f.split("/")[-1], f.split("/")[-1])}' + ('; ' + base_ctx if base_ctx else '')) 
            if re.search(r'_y2$', k): base_ctx += '; năm 2 trở đi'
            if re.search(r'_spouse', k): base_ctx += '; khi là vợ/chồng người chơi'
        if (f.startswith('Data/Events/') or f.startswith('Data/Festivals/')) and en.count('/') >= 3 and '"' not in en and 'quickQuestion' not in en and en == vi:
            continue  # kich ban thuan lenh, khong co chu hien thi
        if f.startswith('Data/') and en == vi and not looks_english(en) and (re.search(r'\d', en) or k in ('conditions', 'shop')):
            continue  # du lieu ky thuat
        is_script = (f.startswith('Data/Events/') or f.startswith('Data/Festivals/')) and ('/' in en and ('"' in en or 'quickQuestion' in en))
        if is_script and isinstance(vi, str):
            pe, pv = script_pieces(en), script_pieces(vi)
            ectx = event_context(f, k) if f.startswith('Data/Events/') else base_ctx + '; kịch bản lễ hội'
            if len(pe) == len(pv) and skeleton(en, pe) == skeleton(vi, pv) and pe:
                texts = [piece_text(en, a, b) for a, b in pe]
                spk_all = sorted({speaker_before(en, a)[0] for a, b in pe if speaker_before(en, a)[0] and not speaker_before(en, a)[0].startswith('(')})
                for i, ((a, b), (c, d)) in enumerate(zip(pe, pv)):
                    sp2, kind = speaker_before(en, a)
                    add(f, k, i, piece_text(en, a, b), piece_text(vi, c, d), sp2, kind,
                        ectx + (f'; nhân vật có thoại trong cảnh: {", ".join(spk_all)}' if spk_all else ''),
                        texts[i-1][:200] if i else '', texts[i+1][:200] if i + 1 < len(texts) else '',
                        'Chỉ sửa phần chữ; khung lệnh sự kiện được giữ ngoài bảng')
                continue
            else:
                add(f, k, '', en, vi, '', 'kịch bản nguyên khối', ectx, '', '', 'KHUNG LỆNH VI KHÁC EN: phải sửa nguyên chuỗi, giữ đúng lệnh như EN')
                rows[-1]['trang_thai'] = 'LOI_KY_THUAT'; rows[-1]['van_de'] = ('Khung lệnh sự kiện VI khác EN; ' + rows[-1]['van_de']).strip('; ')
                continue
        if f in RECORD and isinstance(vi, str):
            dl = RECORD[f]; fe, fv = en.split(dl), vi.split(dl)
            if len(fe) == len(fv):
                idx = [i for i in TEXT_FIELDS[f] if i < len(fe) and (fe[i] or fv[i])]
                for i in idx:
                    note = f'Trường thứ {i} của bản ghi (ngăn bằng "{dl}"); các trường khác là dữ liệu kỹ thuật, giữ ngoài bảng'
                    if fe[i] == '' and fv[i] != '': note += '. EN để trống (game tự lấy tên vật phẩm); VI đang điền tay → nên khớp đúng tên trong Strings/Objects hoặc để trống'
                    add(f, k, i, fe[i], fv[i], sp, '', base_ctx, '', '', note)
                continue
            add(f, k, '', en, vi, sp, '', base_ctx, '', '', f'Bản ghi ngăn bằng "{dl}" nhưng số trường VI ≠ EN: sửa nguyên chuỗi')
            rows[-1]['trang_thai'] = 'LOI_KY_THUAT'; rows[-1]['van_de'] = ('Số trường VI khác EN; ' + rows[-1]['van_de']).strip('; ')
            continue
        add(f, k, '', en, vi, sp, '', base_ctx)
    # key thua trong VI
    if isinstance(V, dict) and isinstance(E, dict):
        for k in V:
            if k not in E: tech_err.append((f, k, '(không có trong game 1.6.15)', V[k] if isinstance(V[k], str) else json.dumps(V[k], ensure_ascii=False)))

# re-count stats after overrides
stats = collections.Counter(r['trang_thai'] for r in rows)
json.dump(FILES, open(os.path.join(OUT, '_files.json'), 'w')); json.dump(sorted(CUSTOM), open(os.path.join(OUT, '_custom.json'), 'w'))
json.dump({'rows': rows, 'tech_err': tech_err, 'stats': stats}, open(os.path.join(OUT, '_rows.json'), 'w'), ensure_ascii=False)
print(len(rows), dict(stats), 'tech_err', len(tech_err))

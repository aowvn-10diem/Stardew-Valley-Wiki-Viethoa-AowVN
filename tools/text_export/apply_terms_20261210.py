# Sua thuat ngu theo quyet dinh 10/12/2026 (sep: Notion chi tham khao) + tra 61 truong ky thuat ve EN + tra truong ten cong thuc ve EN (trong)
import json, re, sys, os, collections
S = sys.argv[1]; EN = sys.argv[2]; WRITE = '--ghi' in sys.argv
RAW = {}; J = {}; changed = set(); log = []
def get(f):
    if f not in J: RAW[f] = open(f'{S}/{f}.json', encoding='utf-8-sig').read(); J[f] = json.loads(RAW[f])
    return J[f]
def sub(f, key, old, new, count=1):
    d = get(f); v = d[key]
    n = v.count(old)
    if n != count: raise SystemExit(f'MISMATCH {f}:{key} {old!r} x{n} (can {count}) trong {v!r}')
    d[key] = v.replace(old, new); changed.add(f); log.append((f, key, old, new))
def setv(f, key, old, new):
    d = get(f)
    if d[key] != old: raise SystemExit(f'MISMATCH {f}:{key} = {d[key]!r} (can {old!r})')
    d[key] = new; changed.add(f); log.append((f, key, old, new))
O, BC, U, CS = 'Strings/Objects', 'Strings/BigCraftables', 'Strings/UI', 'Strings/StringsFromCSFiles'
# Aquamarine -> Lam Ngọc
setv(O, 'Aquamarine_Name', 'Đá Ngọc Biển', 'Lam Ngọc')
setv(O, 'AquamarineRing_Name', 'Nhẫn Ngọc Biển', 'Nhẫn Lam Ngọc')
setv(O, 'AquamarineStone_Name', 'Đá Aquamarine', 'Đá Lam Ngọc')
sub(O, 'AquamarineStone_Description', 'đá Ngọc Biển', 'Lam Ngọc')
# Emerald -> Ngọc Lục Bảo
setv(O, 'EmeraldStone_Name', 'Đá Lục Bảo', 'Đá Ngọc Lục Bảo')
sub('Data/SecretNotes', '1007', '^Lục Bảo --', '^Ngọc Lục Bảo --')
# Geode -> Hốc Tinh (ca ho)
setv(O, 'Geode_Name', 'Địa Thạch', 'Hốc Tinh')
setv(O, 'GeodeStone_Name', 'Đá Địa Thạch', 'Đá Hốc Tinh')
setv(O, 'GeodeStone_Description', 'Phá vỡ để nhận địa thạch.', 'Phá vỡ để nhận hốc tinh.')
setv(O, 'FrozenGeode_Name', 'Khối Kết Tinh Băng', 'Hốc Tinh Băng')
setv(O, 'FrozenGeodeStone_Name', 'Đá Kết Tinh Băng', 'Đá Hốc Tinh Băng')
sub(O, 'FrozenGeodeStone_Description', 'các khối kết tinh băng', 'hốc tinh băng')
setv(O, 'MagmaGeode_Name', 'Khối Địa Nhiệt', 'Hốc Tinh Dung Nham')
setv(O, 'MagmaGeodeStone_Name', 'Đá Khối Địa Nhiệt', 'Đá Hốc Tinh Dung Nham')
sub(O, 'MagmaGeodeStone_Description', 'các khối địa nhiệt', 'hốc tinh dung nham')
setv(O, 'OmniGeode_Name', 'Đá Địa Chất Tổng Hợp', 'Hốc Tinh Vạn Năng')
setv(O, 'OmniGeodeStone_Name', 'Đá Thô Địa Chất Tổng Hợp', 'Đá Hốc Tinh Vạn Năng')
sub(O, 'OmniGeodeStone_Description', 'đá địa chất tổng hợp', 'hốc tinh vạn năng')
sub(O, 'OmniGeode_Description', 'Những khối đá địa chất này', 'Những hốc tinh này')
for k in ('GemStone_Description', 'MysticStone_Description', 'SnowyStone_Description', 'Stone_Node_Description'):
    sub(O, k, 'quặng hoặc khoáng thạch', 'quặng hoặc hốc tinh')
setv(BC, 'GeodeCrusher_Name', 'Máy Đập Đá Địa', 'Máy Đập Hốc Tinh')
sub(BC, 'GeodeCrusher_Description', 'đá địa', 'hốc tinh')
setv(BC, 'StandingGeode_Name', 'Địa Thạch Đứng', 'Hốc Tinh Đứng')
setv('Strings/Furniture', 'StandingGeode', 'Địa Thạch Đứng', 'Hốc Tinh Đứng')
sub(U, 'GeodeMenu_Description_NotEnoughMoney', 'mỗi viên đá địa', 'mỗi hốc tinh')
sub(U, 'GeodeMenu_Description', 'đặt đá địa lên', 'đặt hốc tinh lên')
sub(U, 'LevelUp_ProfessionDescription_Excavator', 'tinh thạch', 'hốc tinh')
sub('Strings/1_6_Strings', 'DwarfStatue_4', 'địa tinh', 'hốc tinh')
setv('Strings/SpecialOrderStrings', 'Marlon_DF_Item_0_LocalizedName', 'Đá Omni', 'Hốc Tinh Vạn Năng')
# Quality Bobber, Garden Pot, Mini-Jukebox, Training Rod, Rusty Key, Wild Bait
setv(O, 'QualityBobber_Name', 'Phao Câu Chất Lượng Cao', 'Phao Câu Chất Lượng')
sub('Data/Events/Farm', [k for k in get('Data/Events/Farm') if "'Chậu Vườn'" in get('Data/Events/Farm')[k]][0], "'Chậu Vườn'", "'Chậu Trồng Cây'", 2)
setv(BC, 'MiniJukebox_Name', 'Máy Jukebox Mini', 'Máy Hát Mini')
setv('Strings/Tools', 'FishingRod_Training_Name', 'Cần Thông Đỏ', 'Cần Câu Tập')
fk = [k for k in get('Data/Events/FishShop') if 'Cần Thông Đỏ' in get('Data/Events/FishShop')[k]][0]
sub('Data/Events/FishShop', fk, "'Cần Thông Đỏ'", "'Cần Câu Tập'", 2)
ek = [k for k in get('Data/Events/Farm') if 'Chìa Khóa Gỉ Sét' in get('Data/Events/Farm')[k]]
for k in ek: sub('Data/Events/Farm', k, 'Chìa Khóa Gỉ Sét', 'Chìa Khóa Rỉ Sét', get('Data/Events/Farm')[k].count('Chìa Khóa Gỉ Sét'))
mk = [k for k in get('Data/Events/Mountain') if 'Mồi Câu Hoang Dã' in get('Data/Events/Mountain')[k]]
for k in mk: sub('Data/Events/Mountain', k, 'Mồi Câu Hoang Dã', 'Mồi Hoang Dã', get('Data/Events/Mountain')[k].count('Mồi Câu Hoang Dã'))
# Luau, ban do
setv('Data/Festivals/summer11', 'name', 'Luau', 'Tiệc Luau')
setv(CS, 'MapPage.cs.11172', 'Quán Sao Sa', 'Quán rượu Stardrop')
sub(CS, [k for k in get(CS) if isinstance(get(CS)[k], str) and 'Chào mừng tới Quán Sao Sa' in get(CS)[k]][0], 'Quán Sao Sa', 'quán rượu Stardrop')
setv(CS, 'MapPage.cs.11105', 'Siêu thị JojaMart', 'Siêu thị Joja')
sub('Strings/StringsFromMaps', [k for k in get('Strings/StringsFromMaps') if 'Siêu thị JojaMart' in get('Strings/StringsFromMaps')[k]][0], 'Siêu thị JojaMart', 'Siêu thị Joja')
setv(CS, 'MapPage.cs.11081', 'Thợ Rèn', 'Tiệm rèn')
# Pan (mu doi dau) -> Sàng; Fish Stew -> Cá Hầm; quest titles
for k, m in (('71', 'đồng'), ('SteelPanHat', 'thép'), ('GoldPanHat', 'vàng'), ('IridiumPanHat', 'Iridium')):
    sub('Data/hats', k, f'chảo {m}', f'sàng {m}'); sub('Data/hats', k, f'Chảo {m[0].upper()+m[1:]}', f'Sàng {m[0].upper()+m[1:]}')
sub('Strings/Tools', 'Pan_Steel_Description', 'chảo đồng', 'sàng đồng'); sub('Strings/Tools', 'Pan_Gold_Description', 'chảo thép', 'sàng thép')
setv(O, 'FishStew_Name', 'Hầm cá', 'Cá Hầm')
sub('Data/Quests', [k for k in get('Data/Quests') if get('Data/Quests')[k].startswith('ItemDelivery/Hải Sản Hầm/')][0], 'ItemDelivery/Hải Sản Hầm/', 'ItemDelivery/Cá Hầm/')
sub('Data/Quests', '132', 'ItemHarvest/Bắt đầu/', 'ItemHarvest/Khởi Nghiệp/')
sub('Data/Quests', '15', 'Monster/Lễ Nhập Môn/', 'Monster/Nhập Môn/')
mon = get('Data/Monsters')['Truffle Crab']
if mon.endswith('/Rock Crab'): get('Data/Monsters')['Truffle Crab'] = mon[:-len('Rock Crab')] + 'Cua Đá'; changed.add('Data/Monsters'); log.append(('Data/Monsters', 'Truffle Crab', 'Rock Crab', 'Cua Đá'))
# Cong thuc: truong ten hien thi tra ve EN (de trong -> game lay ten vat pham, luon khop)
for f, i in (('Data/CookingRecipes', 4), ('Data/CraftingRecipes', 5)):
    e = json.load(open(f'{EN}/{f}.json')); d = get(f)
    for k in d:
        a, b = e[k].split('/'), d[k].split('/')
        if len(a) == len(b) and a[i] == '' and b[i] != '':
            old = b[i]; b[i] = ''; d[k] = '/'.join(b); changed.add(f); log.append((f, k, old, '(trống → tên vật phẩm)'))
# 61 truong ky thuat Data/* kieu rieng -> EN
def walk_fix(e, v, path, f):
    if isinstance(e, dict) and isinstance(v, dict):
        for k in e:
            if k in v:
                if isinstance(e[k], str) and isinstance(v[k], str) and e[k] != v[k]:
                    log.append((f, '/'.join(path + [k]), v[k], e[k])); v[k] = e[k]; changed.add(f)
                else: walk_fix(e[k], v[k], path + [k], f)
    elif isinstance(e, list) and isinstance(v, list):
        for i, (x, y) in enumerate(zip(e, v)):
            if isinstance(x, str) and isinstance(y, str) and x != y:
                log.append((f, '/'.join(path + [str(i)]), y, x)); v[i] = x; changed.add(f)
            else: walk_fix(x, y, path + [str(i)], f)
tech = 0
for l in open(sys.argv[3]):
    if l.startswith('OK\t') and 'StardewValley.GameData' in l:
        a = l.split('\t')[1]; n0 = len(log)
        walk_fix(json.load(open(f'{EN}/{a}.json')), get(a), [], a); tech += len(log) - n0
print('so thay doi', len(log), 'truong ky thuat', tech, 'file', len(changed))
json.dump(log, open('/home/user/work/fix/log.json', 'w'), ensure_ascii=False, indent=1)
if WRITE:
    for f in changed:
        open(f'{S}/{f}.json', 'w', encoding='utf-8').write(json.dumps(J[f], ensure_ascii=False, indent=2) + ('\n' if RAW[f].endswith('\n') else ''))
    print('DA GHI')

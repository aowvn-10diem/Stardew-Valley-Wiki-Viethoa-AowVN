#!/usr/bin/env python3
"""Ghi XLSX + CSV cho doi dich tu _rows.json va _catalog.json.  Dung: python3 -I write_outputs.py <out_dir> <source_dir>"""
import json, os, sys, csv, collections, re, datetime
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from openpyxl import Workbook
from openpyxl.styles import Font, PatternFill, Alignment
from openpyxl.worksheet.datavalidation import DataValidation
from notion_ref import XUNG_HO, XUNG_HO_NPC, NOTION
from file_context import describe
OUT, SRC = sys.argv[1:3]
R = json.load(open(f'{OUT}/_rows.json')); C = json.load(open(f'{OUT}/_catalog.json'))
rows, tech = R['rows'], R['tech_err']
COLS = ['id','trang_thai','van_de','nhom','file','key','doan','nguoi_noi','kenh','ngu_canh','xung_ho_goi_y','cau_truoc_EN','en','cau_sau_EN','vi_hien_tai','vi_moi','trang_thai_moi','nguoi_dich','ghi_chu_doi_dich','loai_do_dai','gioi_han_khuyen_nghi','do_dai_en','do_dai_vi','ghi_chu']
HEAD = {'id':'id (KHÔNG SỬA)','trang_thai':'trang_thai','van_de':'van_de (lý do)','vi_moi':'vi_moi (ĐỘI DỊCH ĐIỀN)','trang_thai_moi':'trang_thai_moi','nguoi_dich':'nguoi_dich','ghi_chu_doi_dich':'ghi_chu_doi_dich'}
FILL = {'LOI_KY_THUAT':'F8CBAD','CHUA_DICH':'FFE699','CAN_BIEN_TAP':'FCE4D6','DA_DICH':'E2EFDA','GIU_NGUYEN':'DDEBF7'}
H = Font(bold=True, color='FFFFFF'); HF = PatternFill('solid', fgColor='4472C4'); ED = PatternFill('solid', fgColor='FFF2CC')
WIDTH = {'id':28,'van_de':30,'file':22,'key':22,'ngu_canh':36,'xung_ho_goi_y':26,'cau_truoc_EN':30,'cau_sau_EN':30,'en':60,'vi_hien_tai':60,'vi_moi':60,'ghi_chu':30,'ghi_chu_doi_dich':30}
def sheet(wb, name, cols, data, widths=None, head=None, edit=()):
    ws = wb.create_sheet(name[:31])
    ws.append([(head or {}).get(c, c) for c in cols])
    for c in ws[1]: c.font = H; c.fill = HF; c.alignment = Alignment(wrap_text=True, vertical='top')
    for d in data: ws.append([d.get(c, '') if isinstance(d, dict) else d[i] for i, c in enumerate(cols)])
    for i, c in enumerate(cols, 1):
        ws.column_dimensions[ws.cell(1, i).column_letter].width = (widths or {}).get(c, 14)
    ws.freeze_panes = 'B2'; ws.auto_filter.ref = ws.dimensions
    return ws
wb = Workbook(); wb.remove(wb.active)
# --- 00 Huong dan nhanh
guide = [
 ['BỘ TEXT CHUẨN VIỆT HÓA STARDEW VALLEY 1.6.15 — dành cho đội dịch', ''],
 ['Ngày xuất', datetime.date.today().isoformat()],
 ['Phiên bản game', 'PC 1.6.15 (Stardew Valley.dll 1.6.15.24356). Key khớp APK Android 1.6.15.3. Bản 1.6.16 sẽ đối chiếu bổ sung sau.'],
 ['Nguồn VI', 'source/ trong repo dự án, nhánh claude/project-thread-rdbzhu (bản dịch V4 + rà text phần 1–4 + thuật ngữ chốt 10/12, 14/12, 17/12), một nguồn chung cho bản PC và APK'],
 ['Nguồn EN', 'Đọc thẳng từ file XNB của game PC 1.6.15 (không dùng file .es-ES cũ). TÀI LIỆU NỘI BỘ, không phát tán công khai.'],
 ['Đọc trước', 'BAN_GIAO.md (bàn giao, 1 trang) → README.md (chỉ dẫn đầy đủ) → sheet MaDinhDang → XungHo → ThuatNgu → 01_TongQuan_File'],
 ['Quy ước đã chốt', 'Tiền giữ g (15,000g) · Ngày: "Ngày 15 Mùa Xuân, Năm thứ 1" · Tên riêng viết hoa chữ đầu mọi tiếng · Wizard = Phù Thủy · Bar = Thỏi · Hạt Giống X · Mr. Qi = Kỳ Tiên Sinh. Bảng đầy đủ: README mục 8, thư mục tham_chieu/'],
 ['Cách làm', 'Chỉ điền cột vi_moi (và trang_thai_moi, nguoi_dich, ghi_chu_doi_dich). KHÔNG sửa cột id, en, vi_hien_tai. Để trống vi_moi = giữ bản hiện tại.'],
 ['trang_thai', 'LOI_KY_THUAT = phải sửa trước (mã điều khiển/khung lệnh) · CHUA_DICH = còn tiếng Anh · CAN_BIEN_TAP = máy phát hiện vấn đề (xem van_de) · DA_DICH = đã có bản Việt, CHƯA có người duyệt từng câu · GIU_NGUYEN = giống EN (tên riêng/số), kiểm tra xem có cần dịch không'],
 ['trang_thai_moi', 'Đội dịch điền: DA_SUA / DA_DUYET (giữ nguyên bản hiện tại, đã đọc) / CAN_HOI (ghi câu hỏi vào ghi_chu_doi_dich)'],
 ['Giới hạn độ dài', 'Cột gioi_han_khuyen_nghi là ƯỚC LƯỢNG theo độ dài EN, CHƯA đo trong game. Hộp thoại tự xuống dòng/sang trang nên không có giới hạn cứng, nhưng giữ đúng số trang (#$e#, #$b#) như EN. Tên vật phẩm/nút/bong bóng phải ngắn.'],
 ['Wiki Notion (nguồn quy tắc)', 'https://app.notion.com/p/3afba1548929805a94aed4f48a748090 (xin quyền AowVN nếu không mở được)'],
]
ws = wb.create_sheet('00_HuongDan')
for g in guide: ws.append(g)
ws.column_dimensions['A'].width = 24; ws.column_dimensions['B'].width = 140
for r in ws.iter_rows():
    for c in r: c.alignment = Alignment(wrap_text=True, vertical='top')
ws['A1'].font = Font(bold=True, size=14)
# --- 01 Tong quan
files = collections.OrderedDict()
for r in rows:
    d = files.setdefault(r['file'], collections.Counter()); d[r['trang_thai']] += 1; d['_n'] += 1; d['_nhom'] = r['nhom']
allf = sorted(set(json.load(open(f'{OUT}/_files.json'))))
custom = set(json.load(open(f'{OUT}/_custom.json')))
tot = []
for f in allf:
    d = files.get(f, collections.Counter())
    title, desc, note = describe(f, f in custom)
    tot.append({'file': f, 'nhom': d.get('_nhom', '(không có chữ)'), 'ten_nhom': title, 'so_dong': d.get('_n', 0), 'LOI_KY_THUAT': d['LOI_KY_THUAT'], 'CHUA_DICH': d['CHUA_DICH'],
                'CAN_BIEN_TAP': d['CAN_BIEN_TAP'], 'DA_DICH': d['DA_DICH'], 'GIU_NGUYEN': d['GIU_NGUYEN'], 'boi_canh': desc, 'luu_y': note})
sheet(wb, '01_TongQuan_File', ['file','nhom','ten_nhom','so_dong','LOI_KY_THUAT','CHUA_DICH','CAN_BIEN_TAP','DA_DICH','GIU_NGUYEN','boi_canh','luu_y'], tot, {'file':30,'ten_nhom':26,'boi_canh':80,'luu_y':40})
# --- chuoi theo nhom
GN = {'01_ThoaiNPC':'C1_ThoaiNPC','02_LichTrinh':'C2_LichTrinh','03_HonNhan':'C3_HonNhan','04_SuKien':'C4_SuKien','05_LeHoi':'C5_LeHoi','06_Thu_NhiemVu_TV':'C6_Thu_NhiemVu_TV','07_VatPham':'C7_VatPham','08_UI_HeThong':'C8_UI_HeThong','09_Khac':'C9_Khac'}
order = {'LOI_KY_THUAT':0,'CHUA_DICH':1,'CAN_BIEN_TAP':2,'GIU_NGUYEN':3,'DA_DICH':4}
dv_vals = '"DA_SUA,DA_DUYET,CAN_HOI"'
for g, sn in GN.items():
    data = [r for r in rows if r['nhom'] == g]
    ws = sheet(wb, sn, COLS, data, WIDTH, HEAD)
    ci = COLS.index('trang_thai') + 1
    for i, r in enumerate(data, 2):
        ws.cell(i, ci).fill = PatternFill('solid', fgColor=FILL[r['trang_thai']])
        for c in ('vi_moi','trang_thai_moi','nguoi_dich','ghi_chu_doi_dich'): ws.cell(i, COLS.index(c) + 1).fill = ED
        for c in ('en','vi_hien_tai','vi_moi','ngu_canh'): ws.cell(i, COLS.index(c) + 1).alignment = Alignment(wrap_text=True, vertical='top')
    dv = DataValidation(type='list', formula1=dv_vals, allow_blank=True); ws.add_data_validation(dv)
    col = ws.cell(1, COLS.index('trang_thai_moi') + 1).column_letter; dv.add(f'{col}2:{col}{len(data)+1}')
# --- danh muc
sheet(wb, 'XungHo_NPC_NguoiChoi', ['npc','tu_xung','goi_nguoi_choi','giong_tinh_cach','nhom'], [dict(zip(['npc','tu_xung','goi_nguoi_choi','giong_tinh_cach','nhom'], x)) for x in XUNG_HO], {'npc':14,'tu_xung':22,'goi_nguoi_choi':34,'giong_tinh_cach':80})
sheet(wb, 'XungHo_NPC_NPC', ['cap','xung_ho','ghi_chu'], [dict(zip(['cap','xung_ho','ghi_chu'], x)) for x in XUNG_HO_NPC], {'cap':36,'xung_ho':60,'ghi_chu':60})
CC = ['id','ten_en','ten_vi','gioi_tinh','tuoi','cach_cu_xu','huong_noi_ngoai','lac_quan','sinh_nhat','khu_vuc','hen_ho_duoc','nguoi_thuong','gia_dinh_ban_be','tu_xung','goi_nguoi_choi','tinh_cach_notion','chat_giong','cau_cua_mieng','nen_dung','nen_tranh','file_thoai']
sheet(wb, 'NhanVat', CC, C['chars'], {'gia_dinh_ban_be':36,'tinh_cach_notion':50,'chat_giong':40,'cau_cua_mieng':30,'nen_dung':36,'nen_tranh':30,'file_thoai':50,'goi_nguoi_choi':30})
GC = ['loai','nhom_con','en','vi_trong_game','vi_notion','trang_thai','ghi_chu','nguon','id_game']
gl = sorted(C['glossary'], key=lambda o: ({'DA_CHOT_AOWVN':0,'LECH_NOTION':0,'NHIEU_BIEN_THE':1,'GIU_NGUYEN_HOAC_CHUA_DICH':2}.get(o['trang_thai'], 5), o['loai'], o['en'].lower()))
sheet(wb, 'ThuatNgu', GC, [o for o in gl if o['loai'] != 'Địa danh'], {'loai':18,'nhom_con':24,'en':30,'vi_trong_game':30,'vi_notion':30,'ghi_chu':50,'nguon':36})
sheet(wb, 'DiaDanh', GC, [o for o in gl if o['loai'] in ('Địa danh','Notion: Địa danh')], {'en':40,'vi_trong_game':40,'vi_notion':30,'ghi_chu':50,'nguon':40,'id_game':50})
MD = [
 ('@','Tên người chơi','Giữ nguyên, đặt đúng chỗ theo ngữ pháp Việt'),
 ('%item %farm %kid1 %kid2 %spouse %pet %name %time %year %season %noun %adj %place %book %band %favorite %firstnameletter','Biến thay thế (game tự điền)','Giữ nguyên ký tự. %firstnameletter = nửa đầu tên người chơi'),
 ('% ở ĐẦU dòng','Lời dẫn trung lập (không có chân dung NPC)','Dịch giọng trung tính. KHÔNG mở đầu câu thoại bằng %kid1/%pet/%spouse (mất chân dung) → thêm chữ phía trước: "Bé %kid1..."'),
 ('{0} {1}...','Tham số','Giữ đủ, được đổi thứ tự trong câu'),
 ('#$e#','Hết trang thoại, sang trang mới','Giữ đúng số lượng như EN'),
 ('#$b#','Ngắt sang hộp thoại mới','Giữ đúng số lượng'),
 ('#','Phân tách đoạn/lựa chọn','Không thêm/bớt'),
 ('$h $s $a $l $u $k $0–$13','Biểu cảm chân dung / kết thúc hội thoại','Giữ ở cuối câu tương ứng. $u/$3 khác nhau theo NPC'),
 ('$q ID/ID key#câu hỏi','NPC hỏi','Chỉ dịch câu hỏi; giữ ID, key'),
 ('$r ID điểm key#câu đáp','Lựa chọn của người chơi','Chỉ dịch phần sau # cuối'),
 ('$p ID#A|B · $d cond#A|B · $query GSQ#A|B','Câu theo điều kiện','Dịch cả 2 vế, giữ đúng 1 dấu |, không dịch điều kiện'),
 ('$y \'hỏi_đáp1_phản hồi1_đáp2_phản hồi2\'','Hỏi đáp nhanh 1 dòng','Giữ số dấu _ và cặp nháy đơn; * = #$b#, muốn dấu sao thật gõ **'),
 ('$c 0.9#A#B','Xác suất A/B','Dịch cả 2 vế'),
 ('$t $v $action $1 mailKey','Lệnh','Giữ nguyên 100%; $v chỉ chạy ở đầu dòng'),
 ('${nam^nữ}$  (hoặc ${nam¦nữ}$)','Đổi chữ theo giới tính người chơi','Nam TRƯỚC ^, nữ SAU. Được thêm khối này khi tiếng Việt cần (ví dụ ${anh^chị}$)'),
 ('^ đứng một mình','Kiểu cũ: câu nam^câu nữ; trong Data/mail và SecretNotes ^ = XUỐNG DÒNG','Trong thoại: cả dòng chỉ 1 dấu ^. Trong thư: được đổi chỗ xuống dòng'),
 ('||','Xoay vòng theo tuần','Dịch đủ các vế, giữ số ||'),
 ('[(O)198 (O)202]','Tặng vật phẩm ngẫu nhiên','Giữ nguyên khối'),
 ('[LocalizedText ...] [EscapedText ...] [FarmName] ...','Token văn bản của game','Giữ nguyên'),
 ('%revealtaste:NPC:(O)id · %fork · %noturn','Cờ/lệnh','Giữ nguyên'),
 ('[#]Tiêu đề (cuối thư)','Tiêu đề thư','Giữ [#], dịch tiêu đề'),
 ('%item object 388 50 %%','Vật phẩm đính kèm thư','Giữ nguyên khối'),
 ('"/" trong key _Entry','Nhiều câu ngẫu nhiên','Giữ đúng số "/"'),
 ('g (gold)','Tiền','GIỮ g như game: 15,000g (chốt 14/12/2026, bỏ quy ước cũ đổi sang đ)'),
]
sheet(wb, 'MaDinhDang', ['ma','y_nghia','cach_xu_ly'], [dict(zip(['ma','y_nghia','cach_xu_ly'], x)) for x in MD], {'ma':50,'y_nghia':45,'cach_xu_ly':80})
MK = [
 ('Introduction','Lần đầu gặp'),('<mùa>_<ngày>','Ngày cụ thể; key chỉ có số thường là năm đầu'),('<mùa>_<Thứ>[tim]','Thứ trong mùa + số tim'),('<Thứ><tim>_<1|2>','Thứ + tim + năm đầu/năm sau'),
 ('<ĐịaĐiểm>_<X>_<Y>','NPC đứng ở ô tọa độ'),('<ĐịaĐiểm><2|4|6|8|10>','Ở địa điểm + đủ số tim'),('..._inlaw_<NPC>','Người chơi đã cưới NPC đó (họ hàng)'),('..._roommate_<NPC>','Người chơi sống chung NPC đó'),
 ('<ĐịaĐiểm>_Entry','Bong bóng khi vào khu vực, nhiều câu ngăn "/"'),('Resort_*','Đi nghỉ ở Đảo Gừng'),('GreenRain / GreenRain_2','Mưa xanh (lần đầu / năm 2+)'),
 ('dating_ / married_ / eventSeen_ / mineArea_ ...','Chủ đề thời sự 4 ngày — giọng "vừa xảy ra"'),('..._memory_oneday/oneweek/.../oneyear','Nhắc chuyện cũ — giọng hoài niệm'),
 ('Indoor_Day / Rainy_Day / Indoor_Night / Rainy_Night','Hôn nhân: đầu ngày/tối, trong nhà/mưa'),('funLeave/jobLeave/funReturn/jobReturn','Hôn nhân: đi chơi/đi làm/về nhà'),
 ('patio / spouseRoom / Outdoor_','Hôn nhân: hiên/phòng riêng/ngoài nông trại'),('OneKid / TwoKids','Hôn nhân: trong bếp khi có 1/2 con'),('NoBed','Đêm trước không có giường'),
 ('Good_ / Neutral_ / Bad_','Mức hạnh phúc hôn nhân (Good ≥10 tim, Bad nguội lạnh)'),('*Roommate','Bạn cùng nhà — giọng bạn bè'),
 ('Festivals: <NPC> / _y2 / _spouse','Thoại ở lễ hội / năm 2+ / khi là vợ chồng'),('Events key: ID/f NPC 1000/z winter/t 600 1200/w rainy...','ID sự kiện + điều kiện (f: điểm thân 250 = 1 tim; z: không vào mùa; t: giờ; w: thời tiết; O: đang cưới; y: năm)'),
]
sheet(wb, 'MauKey_NguCanh', ['mau_key','y_nghia'], [dict(zip(['mau_key','y_nghia'], x)) for x in MK], {'mau_key':55,'y_nghia':80})
# Danh sach truong ky thuat da tra ve EN (lay tu lan xuat truoc khi sua, neu co)
_tf = f'{OUT}/_tech_fixed.json'
TECH_FIXED = json.load(open(_tf)) if os.path.exists(_tf) else []
sheet(wb, 'KHONG_DICH_LoiData', ['file','duong_dan','en_goc','vi_dang_co','xu_ly'], [{'file': a, 'duong_dan': b, 'en_goc': c, 'vi_dang_co': d, 'xu_ly': 'Trả về EN (trường kỹ thuật/ID, dịch là hỏng tham chiếu)' if c != '(không có trong game 1.6.15)' else 'Key thừa, game 1.6.15 không dùng'} for a, b, c, d in tech] + [{'file': a, 'duong_dan': b, 'en_goc': c, 'vi_dang_co': c, 'xu_ly': f'ĐÃ trả về EN 10/12/2026 (RC2 từng dịch nhầm thành "{d}"). Không dịch.'} for a, b, c, d in TECH_FIXED], {'file':24,'duong_dan':44,'en_goc':30,'vi_dang_co':30,'xu_ly':50})
sheet(wb, 'Notion_Link', ['trang','link'], [{'trang': k, 'link': v} for k, v in NOTION.items()], {'trang':20,'link':70})
os.makedirs(f'{OUT}/pkg', exist_ok=True)
x = f'{OUT}/pkg/BoText_StardewValley_1.6.15_VI.xlsx'; wb.save(x)
# --- CSV
cd = f'{OUT}/pkg/csv'; os.makedirs(cd, exist_ok=True)
for g, sn in GN.items():
    with open(f'{cd}/{sn}.csv', 'w', newline='', encoding='utf-8-sig') as fh:
        w = csv.DictWriter(fh, COLS, extrasaction='ignore'); w.writeheader(); [w.writerow(r) for r in rows if r['nhom'] == g]
for name, cols, data in (('ThuatNgu', GC, gl), ('NhanVat', CC, C['chars']), ('TongQuan_File', list(tot[0].keys()), tot)):
    with open(f'{cd}/{name}.csv', 'w', newline='', encoding='utf-8-sig') as fh:
        w = csv.DictWriter(fh, cols, extrasaction='ignore'); w.writeheader(); [w.writerow(r) for r in data]
print('ok', x)

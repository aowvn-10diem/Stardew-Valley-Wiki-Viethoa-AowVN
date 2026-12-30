#!/usr/bin/env python3
"""Đổi định dạng ngày trong bản dịch wiki sang chuẩn game (sếp chốt 15/12/2026).

Chuẩn: "Ngày 15 Mùa Xuân, Năm thứ 1"  (game: Strings/StringsFromCSFiles Utility.cs.5678
"Ngày {0} {1}, Năm thứ {2}"). Thay quy ước cũ "Mùa Xuân thứ 15, Năm 1".

Quy tắc (chỉ đổi chỗ chắc chắn, không đoán):
  R1  "<Mùa X> thứ N[, Năm [thứ] Y]"  ->  "Ngày N Mùa X[, Năm thứ Y]"
      - giữ nguyên dấu liên kết ⟦k⟧...⟦/k⟧ quanh tên mùa
      - "Ngày" viết hoa khi đứng đầu cụm (đầu chuỗi, sau dấu câu, ngoặc);
        viết thường "ngày" khi đứng giữa câu sau một từ ("vào ngày 21 Mùa Xuân")
      - nếu ngay trước đã có chữ "ngày" thì không lặp lại
  R2  "Năm Y" đứng riêng (bản EN có "Year Y"/"Y2")  ->  "Năm thứ Y" (giữ hoa/thường)
Để ngỏ (ghi CSV, không sửa): khoảng ngày / nhiều ngày ("thứ 16 & 17", "thứ 15–17",
"thứ 1 và 2"), và mọi chỗ còn "thứ N" sau tên mùa mà R1 không bắt được.

Sau khi sếp duyệt cột de_xuat: chạy lại với --ghi --ap-de-xuat.

Chạy:  python3 wiki/tools/text_export/doi_dinh_dang_ngay.py [--ghi] [--log THƯ_MỤC]
Mặc định chỉ chạy thử (không ghi file).
"""
import argparse, csv, glob, json, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
I18N = os.path.join(ROOT, 'i18n')

SEASON = r'(?P<so>⟦\d+⟧)?(?P<mua>[Mm]ùa (?:Xuân|Hè|Thu|Đông))(?P<sc>⟦/\d+⟧)?'
MULTI = r'\s*(?:[–\-&,/]|và|đến|tới|hoặc)\s*(?:thứ\s*)?\d'
R1 = re.compile(SEASON + r' thứ (?P<d>\d{1,2})(?!\d)(?!' + MULTI + r')'
                r'(?P<y>(?:,\s*|\s+)(?P<nam>[Nn]ăm) (?:thứ )?(?P<yn>\d{1,2})(?!\d))?')
AMBIG = re.compile(SEASON + r' thứ \d')
# Khoảng/nhiều ngày: chỉ ĐỀ XUẤT, không tự áp (trừ khi chạy --ap-de-xuat sau khi sếp duyệt)
LIST = re.compile(SEASON + r' thứ (?P<ds>\d{1,2}(?:\s*(?:[–\-&,/]|và|đến|tới|hoặc)\s*(?:thứ\s*)?\d{1,2})+)(?!\d)')


def de_xuat(s):
    def f(m):
        before = s[:m.start()]
        _, w = ngay_word(before)
        ds = re.sub(r'thứ\s*', '', m.group('ds'))
        ds = re.sub(r'(\d)\s*[-–]\s*(\d)', r'\1–\2', ds)
        return f"{w} {ds} {m.group('so') or ''}Mùa {m.group('mua')[4:]}{m.group('sc') or ''}"
    return LIST.sub(f, s)
R2 = re.compile(r'(?<!\w)(?P<nam>[Nn]ăm) (?P<yn>\d{1,2})(?![\d\w])(?!\s*(?:tháng|năm|giờ|lần|ngày))')
EN_YEAR = re.compile(r'\b(?:[Yy]ear\s*\d|Y\d)\b')
AP_DE_XUAT = False
MARK_TAIL = re.compile(r'(?:\s|⟦/?\d+/?⟧|["“”\'‘’*])*$')


def ngay_word(before):
    """Chọn 'Ngày'/'ngày' và phần 'before' cần cắt (nếu đã có chữ ngày)."""
    m = re.search(r'([Nn]gày)\s+$', before)
    if m:  # "vào ngày Mùa Xuân thứ 15" -> giữ chữ ngày sẵn có
        return before[:m.start()], m.group(1)
    t = MARK_TAIL.sub('', before)
    if not t or not (t[-1].isalnum()):
        return before, 'Ngày'
    return before, 'ngày'


def convert(s, en=''):
    """Trả (chuỗi mới, số chỗ đổi, [chỗ để ngỏ])."""
    if not s:
        return s, 0, []
    n = 0
    out, pos = [], 0
    for m in R1.finditer(s):
        before = s[pos:m.start()]
        full_before = ''.join(out) + before
        trimmed, w = ngay_word(full_before)
        rep = f"{w} {m.group('d')} {m.group('so') or ''}Mùa {m.group('mua')[4:]}{m.group('sc') or ''}"
        if m.group('y'):
            rep += f", Năm thứ {m.group('yn')}"
        out = [trimmed, rep]
        pos = m.end()
        n += 1
    out.append(s[pos:])
    s2 = ''.join(out)
    # R2: năm đứng riêng
    if EN_YEAR.search(en or ''):
        def r2(m):
            return f"{m.group('nam')} thứ {m.group('yn')}"
        s3, k = R2.subn(r2, s2)
        n += k
        s2 = s3
    ambig = [s2[max(0, m.start() - 25):m.end() + 25] for m in AMBIG.finditer(s2)]
    if ambig and AP_DE_XUAT:
        s3 = de_xuat(s2)
        if s3 != s2:
            n += len(ambig)
            s2 = s3
            ambig = [s2[max(0, m.start() - 25):m.end() + 25] for m in AMBIG.finditer(s2)]
    return s2, n, ambig


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--ghi', action='store_true', help='ghi đè file i18n')
    ap.add_argument('--log', default=None, help='thư mục ghi CSV nhật ký')
    ap.add_argument('--ap-de-xuat', action='store_true',
                    help='áp luôn đề xuất cho khoảng/nhiều ngày (chỉ dùng khi sếp đã duyệt)')
    a = ap.parse_args()
    global AP_DE_XUAT
    AP_DE_XUAT = a.ap_de_xuat
    doi, ngo = [], []

    def handle(nguon, khoa, en, vi):
        new, k, amb = convert(vi, en)
        if k:
            doi.append((nguon, khoa, en, vi, new, k))
        if amb:
            ngo.append((nguon, khoa, en, new, de_xuat(new), ' ‖ '.join(amb)))
        return new

    for f in sorted(glob.glob(os.path.join(I18N, 'tm', '*.json'))):
        d = json.load(open(f, encoding='utf-8'))
        ch = False
        for key, v in d.items():
            vi = v.get('vi')
            if not vi:
                continue
            new = handle('tm/' + os.path.basename(f), key, v.get('src', ''), vi)
            if new != vi:
                v['vi'] = new
                ch = True
        if ch and a.ghi:
            with open(f, 'w', encoding='utf-8') as fo:
                json.dump(d, fo, ensure_ascii=False, indent=0)
    for name in ('labels.json', 'titles.json', 'sua_cau.json'):
        p = os.path.join(I18N, name)
        d = json.load(open(p, encoding='utf-8'))
        ch = False
        for key in list(d):
            vi = d[key]
            if not isinstance(vi, str):
                continue
            new = handle(name, key, key, vi)
            if new != vi:
                d[key] = new
                ch = True
        if ch and a.ghi:
            with open(p, 'w', encoding='utf-8') as fo:
                json.dump(d, fo, ensure_ascii=False, indent=0)

    print(f"Đã đổi: {sum(r[5] for r in doi)} chỗ trong {len(doi)} chuỗi; để ngỏ: {len(ngo)} chỗ")
    if a.log:
        os.makedirs(a.log, exist_ok=True)
        with open(os.path.join(a.log, 'da_doi.csv'), 'w', encoding='utf-8-sig', newline='') as fo:
            w = csv.writer(fo); w.writerow(['nguon', 'khoa', 'en', 'vi_cu', 'vi_moi', 'so_cho'])
            w.writerows(doi)
        with open(os.path.join(a.log, 'de_ngo_sep_xem.csv'), 'w', encoding='utf-8-sig', newline='') as fo:
            w = csv.writer(fo); w.writerow(['nguon', 'khoa', 'en', 'vi_hien_tai', 'de_xuat', 'doan_de_ngo'])
            w.writerows(ngo)


if __name__ == '__main__':
    main()

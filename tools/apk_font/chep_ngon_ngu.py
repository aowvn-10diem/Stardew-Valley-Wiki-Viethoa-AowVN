"""Biến một ngôn ngữ có sẵn (mặc định ru-RU) thành tiếng Anh gốc.

Với mọi tệp X.<ma>.xnb trong Content của bản game GỐC, ghi tệp X.xnb gốc (tiếng Anh) ra
<thu_muc_ra>/<cùng đường dẫn>/X.<ma>.xnb. Đi cùng language_buttons.py (nút Русский -> ENGLISH).

Bắt buộc đọc từ bản game CHƯA Việt hóa (APK gốc hoặc thư mục Content sạch): bản Việt hóa thay
vào chính tệp X.xnb nên nếu đọc từ bản đã vá thì "tiếng Anh" chép sang sẽ là tiếng Việt.
Công cụ tự kiểm: dừng nếu thấy chữ tiếng Việt trong Strings/UI.xnb của nguồn.

Dùng:
  python3 -I tools/apk_font/chep_ngon_ngu.py <apk_goc | thu_muc_Content_goc> <thu_muc_ra> [ma=ru-RU]
  APK: tệp ra nằm dưới <thu_muc_ra>/assets/Content/... (dùng làm thư mục bổ sung của build_apk_vi.py)
  PC : tệp ra nằm dưới <thu_muc_ra>/Content/...
"""
import os, re, sys, zipfile
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import xnb

VI = re.compile('[ăâđơưạảấầẩẫậắằẳẵặẹẻẽếềểễệỉịọỏốồổỗộớờởỡợụủứừửữựỳỵỷỹ]')


def kiem_sach(raw):
    import tempfile
    with tempfile.NamedTemporaryFile(suffix='.xnb', delete=False) as t:
        t.write(raw); p = t.name
    try:
        _, _, _, body = xnb.load(p)
        if VI.search(body.decode('utf8', 'ignore')):
            sys.exit('DỪNG: nguồn đã chứa tiếng Việt (Strings/UI.xnb), cần bản game gốc chưa vá.')
    except Exception as e:
        if 'LZX' not in str(e):
            raise
    finally:
        os.unlink(p)


def main(src, out, ma='ru-RU'):
    suf = '.' + ma + '.xnb'
    if zipfile.is_zipfile(src):
        z = zipfile.ZipFile(src)
        names = set(z.namelist())
        read = z.read
        prefix = 'assets/Content/'
        files = [n for n in names if n.startswith(prefix)]
    else:
        root = os.path.abspath(src)
        files = []
        for dp, _, fs in os.walk(root):
            for f in fs:
                files.append(os.path.relpath(os.path.join(dp, f), os.path.dirname(root)).replace(os.sep, '/'))
        names = set(files)
        read = lambda n: open(os.path.join(os.path.dirname(root), n), 'rb').read()
        prefix = os.path.basename(root) + '/'
    ui = prefix + 'Strings/UI.xnb'
    if ui in names:
        kiem_sach(read(ui))
    n = thieu = 0
    for f in sorted(files):
        if not f.endswith(suf):
            continue
        goc = f[:-len(suf)] + '.xnb'
        if goc not in names:
            thieu += 1
            print('  không có bản gốc, giữ nguyên:', f)
            continue
        dst = os.path.join(out, f)
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        open(dst, 'wb').write(read(goc))
        n += 1
    print(f'{ma}: đã chép {n} tệp tiếng Anh gốc, {thieu} tệp không có bản gốc')


if __name__ == '__main__':
    main(*sys.argv[1:4])

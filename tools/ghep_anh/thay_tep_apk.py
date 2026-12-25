#!/usr/bin/env python3
"""Thay tệp trong một APK/zip có sẵn, giữ nguyên thứ tự, kiểu nén và mọi tệp khác. APK ra CHƯA ký.

Dùng: python3 -I tools/ghep_anh/thay_tep_apk.py <vao.apk> <thu_muc_thay_the> <ra.apk>
Đường dẫn trong thư mục thay thế = đường dẫn trong APK. Tệp chưa có trong zip thì thêm vào cuối
(APK: coi là lỗi). Sau đó chạy zipalign rồi apksigner (docs/apk/QUY_TRINH.md).
"""
import os, sys, zipfile


def main(vao, thay, ra):
    moi = {}
    for dp, _, fs in os.walk(thay):
        for f in fs:
            p = os.path.join(dp, f); moi[os.path.relpath(p, thay).replace(os.sep, '/')] = p
    zi = zipfile.ZipFile(vao); co = set(zi.namelist()); la_apk = 'AndroidManifest.xml' in co
    thieu = sorted(set(moi) - co)
    if la_apk and thieu: sys.exit('Không có trong APK: ' + ', '.join(thieu))
    with zipfile.ZipFile(ra, 'w') as zo:
        for i in zi.infolist():
            if i.filename.startswith('META-INF/') and i.filename.upper().endswith(('.RSA', '.SF', '/MANIFEST.MF')): continue
            d = open(moi[i.filename], 'rb').read() if i.filename in moi else zi.read(i)
            n = zipfile.ZipInfo(i.filename, i.date_time)
            n.compress_type, n.external_attr, n.create_system = i.compress_type, i.external_attr, i.create_system
            zo.writestr(n, d)
        for t in thieu: zo.write(moi[t], t, zipfile.ZIP_DEFLATED)
    print(f'thay {len(moi) - len(thieu)}, thêm {len(thieu)}')


if __name__ == '__main__':
    main(*sys.argv[1:4])

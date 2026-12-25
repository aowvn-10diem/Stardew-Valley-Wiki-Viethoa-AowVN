# Ghép việt hóa vào APK Android (1.6.15.3)

Bản nguồn: `source/` (RC2). APK gốc: `com.chucklefish.stardewvalley_1.6.15.3-APK_Award.apk` (SHA256 d281e8f5…37af1). Không đưa APK/XNB vào repo (tài sản game).

## Chạy lại
```sh
pip install lz4 pillow
# 1. (một lần) lấy thân XNB font đã giải nén LZX bằng xnb.js (npm i @xnb-js/core; dump_lzx_body.cjs cần vá core.js để ghi buffer, xem đầu file)
# 2. sinh XNB font tiếng Việt  -> thư mục extra/assets/Content/Fonts/{SmallFont,SpriteFont1}.xnb  (tools/apk_font/fontbuild.py + fontgen.py)
# 3. ghép chuỗi + font, ra APK chưa ký
python3 -I tools/build_apk_vi.py source <apk_goc> out_unsigned.apk docs/apk/report_ghep_chuoi.json <extra>
# 4. căn lề + ký lại bằng AOSP test key (cùng chữ ký APK gốc nên cài đè được)
zipalign -P 16 -f 4 out_unsigned.apk out_aligned.apk
apksigner sign --key testkey.pk8 --cert testkey.x509.pem --out ...-vi.apk out_aligned.apk
```
Khóa test công khai: `android.googlesource.com/platform/build/+/main/target/product/security/` (testkey.pk8, testkey.x509.pem); fingerprint SHA-256 khớp chứng chỉ trong APK gốc (A4:0D:A8:0A:…).

## Phạm vi đã ghép
- 189/238 file nguồn (XNB `Dictionary<string|int,string>` và `List<string>`): Strings, Dialogue, Events, Festivals, TV, schedules, mail, Quests, Achievements… Thay đúng XNB không hậu tố locale (game chạy ngôn ngữ English sẽ hiện tiếng Việt).
- 49 file `Data/*` kiểu riêng (Objects, Shops, Crops… cần DLL game) KHÔNG đụng: chỉ 57 chuỗi có dấu tiếng Việt trong đó, đều là trường kỹ thuật bị dịch nhầm (xem BAO_CAO). Chữ hiển thị của vật phẩm nằm ở Strings/*.
- Font: `Fonts/SmallFont.xnb`, `Fonts/SpriteFont1.xnb` thêm 145 glyph (a ă â e ê i o ô ơ u ư y có đủ thanh, đ Đ). Font gốc chỉ có Latin-1 → chữ Việt hiện `*`. Glyph sinh tự động bằng cách ghép dấu lên chữ gốc, cần mắt người duyệt.

# Hệ thống dựng bản việt hóa: sửa một nơi, mọi hệ máy theo

| Muốn sửa | Sửa ở đâu |
| --- | --- |
| Chữ | `source/` trong repo |
| Ảnh có chữ | thư mục dự án `nguon-chung/anh/png_1x/` (cùng cây thư mục với game) |
| Nút ngôn ngữ | `nguon-chung/anh/menu_android/LooseSprites__LanguageButtons.png` |
| Font | `nguon-chung/font/pc/` (PC, Switch) và `nguon-chung/font/mobile/` (Android, iOS), sinh bằng `tools/apk_font/` |

## Quy trình (sếp chốt 24/12/2026)
1. Được bảo sửa chữ hay ảnh: **chỉ sửa đúng thành phần đó**, rồi chạy `kiem`. Không tự xuất bản.
2. Được bảo xuất: **hỏi xuất cả bộ hay riêng hệ máy nào**, rồi mới chạy `xuat`.
3. Không sửa tay tệp đã xuất, không giữ bản dữ liệu riêng cho từng hệ máy.

```sh
pip install lz4 pillow numpy
python3 -I tools/dung_ban/dung_ban.py kiem                 # dựng thử, báo tệp nào đổi so với lần xuất trước
python3 -I tools/dung_ban/dung_ban.py xuat switch ios      # hoặc pc, android, tat-ca
python3 -I tools/dung_ban/dung_ban.py xuat android --apk-tron-bo   # cần apt install zipalign apksigner
```
Không cần AI, chạy khoảng 10 giây. Đường dẫn đầu vào nằm trong `cau_hinh.json`. Bản xuất ra `ban-xuat/<ngày-giờ>/<hệ máy>/`.

## Khác nhau giữa các hệ máy (công cụ tự lo)
| | PC | Android | iOS | Switch |
| --- | --- | --- | --- | --- |
| Đường dẫn | `Content/` | `assets/Content/` | `Payload/StardewValley.app/Content/` | `atmosphere/contents/0100E65002BB8000/romfs/Content/` |
| Tệp XNB | LZ4 | LZ4, ảnh đệm lũy thừa 2 | như Android | không nén |
| Tiếng Anh cho nút ENGLISH | bản PC | bản di động | bản di động | bản PC |

- iOS: 3.540/3.550 tệp nội dung gốc trùng từng byte với Android; 10 ảnh MobileAtlas khác, công cụ lấy khung từ IPA.
- Switch: theo khung 1.6.15 của PC. Chưa đối chiếu với dữ liệu 1.6.15 thật của Switch, chưa chạy trên máy.

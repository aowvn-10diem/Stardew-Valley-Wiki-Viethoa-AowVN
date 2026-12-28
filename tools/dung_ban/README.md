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

## Gói Switch
`xuat switch` ra một zip gồm bộ cài `aowvn-viethoa.nro`, zip chép tay, hướng dẫn và phiếu báo lỗi. Mã bộ cài ở `bo_cai_switch/`:
- Sửa mã C thì đẩy lên, luồng `Bo cai Switch` dựng tệp nền chưa có dữ liệu. Tải artifact về `nguon-chung/bo-cai-switch/nen.nro` (`nro_nen` trong `cau_hinh.json`). Chữ, ảnh game đổi thì không cần dựng lại nền.
- `nro.py` gắn dữ liệu và phông vào nền. Luồng Actions so RomFS của nó với `elf2nro`, phải trùng từng byte.
- Thử cài, cập nhật, mod, gỡ, đứt giữa chừng trên thẻ giả: `python3 -I tools/dung_ban/bo_cai_switch/kiem/kiem.py`.
- Bộ cài chỉ cài khi game là 1.6.15. Thêm phiên bản khác thì phải có dữ liệu khớp bản đó rồi mới sửa điều kiện trong `main.c`.
- Tệp .nro đã gắn dữ liệu chứa ảnh game đã sửa: không đưa lên GitHub.

## Bộ cài PC (Steam, GOG, Epic)
Một tệp .exe tự tìm game, sao lưu, cài, gỡ, ghi nhật ký; kèm SMAPI Việt hóa và menu MOD. Mã ở `bo_cai_pc/` (C#, .NET Framework 4.8 có sẵn trong Windows 10, 11).
```sh
python3 -I tools/dung_ban/dung_ban.py xuat pc
python3 -I tools/smapi/va_smapi.py xuat pc --khoa-ban <khóa PC> --ra <thư mục>     # ở nhánh có tools/smapi
python3 -I tools/dung_ban/bo_cai_pc/dung.py --pc <zip pc> --smapi <zip SMAPI> --game <game PC gốc 1.6.15> --ra <thư mục>
python3 -I tools/dung_ban/bo_cai_pc/kiem.py --help     # thử cài, cập nhật, gỡ, đứt giữa chừng bằng Wine
```
- Không đóng tệp gốc nào của game: tệp cho nút ENGLISH và tệp chạy gọi SMAPI được làm trên máy người chơi, từ game của họ.
- Chỉ cài khi `Stardew Valley.dll` là bản 1.6.15 (`BanHoTro` trong `TimGame.cs`). Game ra bản mới thì phải dựng dữ liệu khớp bản đó trước.
- .exe có ảnh game đã sửa: không đưa lên GitHub.

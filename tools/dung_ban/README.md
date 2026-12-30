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
- `smapi_switch/chuan_bi.py` làm bộ dựng SMAPI (Cách 3) từ SMAPI-NX Builder (MIT) + menu MOD: đổi giao diện sang tiếng Việt theo `thay.json`, thêm bước chép gói Việt hóa và mod kèm. Chỉ chạy lại khi SMAPI-NX, menu MOD hoặc chữ SMAPI đổi; kết quả ở `nguon-chung/smapi-switch/bo-dung.zip`. `xuat switch` tự bỏ chữ và ảnh mới nhất vào.
- Lên bản SMAPI-NX mới: tải zip Windows ở trang phát hành về `nguon-chung/smapi-switch/`, sửa `bo_goc` và `bo_goc_sha256` trong `cau_hinh.json`. Đang dùng 1.1: bản 1.0 văng khi cắm dock và mở menu khoảng 20 lần.
- Màn Tải mod trên Switch: SMAPI-NX không có OpenSSL nên HTTPS và SHA của .NET đều hỏng. `smapi_switch/mang/` thay bằng mbedTLS: `aowvn_mang.c` nối vào `smapi_nx.nro`, `CongSwitch.cs` được `chuan_bi.py` chép vào menu MOD lúc dựng (mã menu MOD chung không đổi). Sửa `aowvn_mang.c` thì chạy `mang/dung.sh /mnt/project-files/nguon-chung/smapi-switch/aowvn_mang.o` (cần devkitPro) rồi chạy lại `chuan_bi.py`. Kiểm: `KiemMang/`, chạy trên Actions (`mang-switch.yml`).
- Switch không có trình duyệt: mod phải bấm tải ở Nexus thì người chơi tải bằng máy khác rồi chép vào `switch/smapi-nx/tai-ve`, menu MOD tự nhận.
- `smapi_switch/va/` là phần chỉ Switch mới cần, `chuan_bi.py` chép vào menu MOD lúc dựng. `VaZoom.cs`: SMAPI-NX đặt lại cửa sổ mỗi lần zoom và bỏ rơi bộ đệm khung hình cũ, vài chục lần zoom là đầy bộ nhớ rồi văng, nên bỏ qua lần gọi không đổi gì. `DieuKhienGmcm.cs`: lái Generic Mod Config Menu bằng tay cầm. `MoTaViet.cs`: mô tả tiếng Việt của mod đã cài, lấy từ kho mod lúc dựng, thiếu thì thêm vào `mo-ta-them.json`.
- Hết bộ nhớ khi có mod mở rộng lớn: `va/VaBoNho.cs`. Lúc tạo ván, game nạp hình của mọi bản đồ và SMAPI nạp thêm một bản trùng để xem hình có tồn tại không. Riêng Stardew Valley Expanded là 625 MB trong khi Switch chỉ có khoảng 1,8 GB. Nay tới nơi nào mới nạp hình nơi đó, và gần hết bộ nhớ thì bỏ hình các nơi khác. Phần bộ nhớ của .NET cũng đầy sau vài ngày chơi (SMAPI-NX chỉ cho 40%), nên `chuan_bi.py` chia lại 50/50 trong `base.o` và `aowvn_mang.c` đặt mốc 1300 MB để .NET dọn rác sớm. Đo bằng `KiemBoNho/` (cần DLL game và SMAPI, không chạy trên Actions).
- `nhanh_smapi` trong `cau_hinh.json` là `HEAD`: `tools/smapi` và bộ dựng nằm chung nhánh, nên gói Switch luôn lấy menu MOD và lớp tương thích của chính bản đang dựng. Lớp tương thích được nạp trước mọi mod khác, giống bản PC.
- Tệp game hỏng: `va/SoatTep.ps1` chạy lúc dựng, làm `tep-game.txt` và `du-phong.zip` trong thư mục menu MOD, kết quả giống `tich_hop.py soat-tep`. Mỗi lần mở, menu MOD tự chép lại tệp thiếu hoặc hỏng. Hai tệp nhạc trên 30 MB không có trong bản dự phòng, hỏng thì phải chép lại gói. Bộ chạy .NET không có MD5 nên thay bằng `va/Md5Switch.cs`. Dựng nhanh không qua `Build-Core.ps1` thì tự gọi `soat-tep` sau cùng.
- Kết nối kiểm chứng chỉ theo danh sách của Mozilla (`mang/chung-chi-goc.pem`), nên Switch phải đúng ngày giờ. Mỗi năm chép lại danh sách từ gói certifi một lần.
- Không gửi `smapi_nx.nro` hay thư mục `game` đã dựng: trong đó có mã và dữ liệu của game.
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

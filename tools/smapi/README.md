# SMAPI Việt hóa cho PC, Android, iOS, Switch

SMAPI là chương trình để chơi Stardew Valley với mod. Bản gốc không có tiếng Việt. Thư mục này lấy một nguồn chữ duy nhất ở `mods/smapi/` rồi nối vào bản SMAPI của từng hệ máy. Không cần và không chứa tệp game.

## Sửa chữ

| Muốn sửa | Tệp |
|---|---|
| Menu cấu hình SMAPI trong game, cách ghi ngày | `mods/smapi/vi.json` |
| Chữ ở cửa sổ console, lệnh, trình cài | `mods/smapi/console.vi.json` |
| Tệp `.bat` và README của trình cài PC | `mods/smapi/bo_cai/` |

Trong `console.vi.json`, `{0}` là chỗ SMAPI điền giá trị và phải giữ nguyên; `{0*}` nghĩa là phần bên trong cũng được dịch tiếp.

## Lệnh

```
python3 -I tools/smapi/va_smapi.py kiem                  # sau khi sửa chữ
python3 -I tools/smapi/va_smapi.py xuat pc ios switch    # chỉ khi được yêu cầu xuất
python3 -I tools/smapi/va_smapi.py xuat android --vao SMAPI-Android.zip
```

Cần dotnet SDK 8. Bản SMAPI đang dùng (link + SHA-256) ghim ở `nguon.json`. Khi SMAPI ra bản mới: chạy `kiem --vao <zip mới>`, dịch lại câu bị báo đã đổi, rồi cập nhật `nguon.json`.

## Từng hệ máy

| Hệ máy | SMAPI dùng | Dữ liệu game cần | Phần được Việt hóa |
|---|---|---|---|
| PC | [SMAPI chính thức 4.5.2](https://github.com/Pathoschild/SMAPI) | Bản PC Việt hóa | Menu, console, trình cài |
| Android | [SMAPI Android](https://github.com/NRTnarathip/SMAPI-Android-1.6), chạy trong trình khởi chạy riêng. Bản [birdmandareal](https://github.com/birdmandareal/SMAPI-Android-Launcher) cho chọn APK | APK 1.6.15.3 trở lên | Menu, console. Tệp SMAPI phải tự tải ở Nexus (mod 44436, cần đăng nhập) |
| iOS | [Garden Launcher](https://github.com/hanprm9-dot/Garden-Launcher-iOS) 3.0.15, phải sideload | Bản **PC** Việt hóa, không phải IPA | Menu. Giao diện trình khởi chạy đã có sẵn tiếng Việt |
| Switch | [SMAPI-NX](https://github.com/BlackDes1/SAMPI-NX) 1.0 (thử nghiệm), máy phải có Atmosphère | Bản **PC** Việt hóa | Menu |

Không cắm được SMAPI vào chính IPA iOS từ App Store ([SMAPI không hỗ trợ iOS](https://github.com/Pathoschild/SMAPI/issues/632)) hay bản Switch chính hãng.

iOS và Switch cố ý không vá console (`"console": false`): người chơi không thấy console ở hai máy này, và Garden Launcher dò các câu tiếng Anh như `Loading mods...` để vẽ thanh tiến trình.

## Cách nối

`SmapiViet/` là DLL nhỏ chép vào `smapi-internal/`; `VaSmapi/` chuyển các lệnh `Console.WriteLine/Write/Title` của SMAPI sang DLL đó. Tệp nhật ký `SMAPI-latest.txt` vẫn là tiếng Anh để [smapi.io/log](https://smapi.io/log) đọc được. Câu nào chưa dịch hoặc lỗi thì hiện nguyên tiếng Anh.

Trình cài SMAPI mang theo .NET đã cắt gọn, nên DLL dịch chỉ được dùng hàm cơ bản (không Regex, không LINQ). `xuat` tự dừng nếu thiếu hàm.

## Menu mod trong game (PC)

`MenuMod/` là mod SMAPI thêm nút MOD ở màn hình chính và nút "Danh sách mod" đầu trang Tùy chọn: xem mod nào đang chạy hay lỗi, bật, tắt, và mở phần cấu hình nếu có [Generic Mod Config Menu](https://github.com/spacechase0/StardewValleyMods) (MIT). Bật tắt có hiệu lực khi mở lại game: menu ghi lựa chọn vào `smapi-internal/aowvn-bat-tat-mod.txt`, SMAPI Việt hóa đổi tên thư mục mod (thêm hoặc bỏ dấu chấm) ngay đầu lần chạy sau.

`xuat pc` tự dựng và kèm menu này trong bộ cài. Khi dựng cần DLL game (`--game <thư mục>`, mặc định bản PC trong thư mục dự án) nên không chạy trên CI; gói xuất ra không chứa tệp game. Thêm `--khong-menu` nếu không muốn kèm. Đã chạy trên Linux với bản PC. Nút Cấu hình mới thử với mod giả lập API của Generic Mod Config Menu. Chưa thử tay cầm, Windows, Android.

## Giới hạn

- SMAPI luôn cảnh báo các tệp XNB Việt hóa là "đã bị sửa" vì chúng khác `Content/ContentHashes.json`. Game vẫn chạy. Muốn hết cảnh báo thì tính lại tệp đó khi xuất bản PC.
- Đã chạy thật trên Linux với bản PC. Chưa thử trên Windows, Android, iOS, Switch.

## Giấy phép

SMAPI theo LGPL-3.0: được sửa và phát lại, phải ghi rõ là bản đã sửa, giữ giấy phép và cung cấp mã nguồn phần sửa (chính là thư mục này). Garden Launcher và SMAPI-NX theo MIT.

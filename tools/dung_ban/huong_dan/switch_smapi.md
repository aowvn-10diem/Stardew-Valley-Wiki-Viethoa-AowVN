# Bản Switch có SMAPI, menu MOD và tiếng Việt

SMAPI không gắn được vào game Switch gốc. Cách này đưa **game bản PC** của bạn, SMAPI và bản Việt hóa lên chạy trên Switch, thành một mục riêng trong Homebrew Menu. Game Switch gốc và file lưu của nó không bị đụng tới.

## Cần có
- Switch đã mod, chạy Atmosphère. Thẻ nhớ còn trống ít nhất 1,5 GB.
- Máy tính Windows 10 hoặc 11, RAM từ 8 GB (nên 16 GB), đã bật ảo hóa trong BIOS, có mạng ở lần đầu.
- Game Stardew Valley **bản PC 1.6.15** trên máy tính đó (Steam, GOG hoặc bản PC nhóm đang thử). Gói này không kèm game.

## Dựng (trên máy tính)
1. Bung zip này vào thư mục tên ngắn, không dấu, ví dụ `C:\SMAPI-Switch`. Đừng chạy ngay trong tệp zip.
2. Cắm thẻ nhớ vào máy tính, nhấp đúp `DUNG-SMAPI-SWITCH.cmd`. Windows hỏi thì chọn **More info**, rồi **Run anyway**.
3. Lần đầu: bấm **Cài công cụ** (WSL và devkitPro, tải khoảng 1 GB). Nếu máy đòi khởi động lại thì khởi động lại, mở lại và bấm lần nữa, tới khi mục 5 hiện dấu ✓.
4. Mục 1: chọn thư mục game PC. Mục 2: muốn thêm mod thì chọn thư mục Mods, mỗi mod đã giải nén thành một thư mục có `manifest.json`. Không có thì để trống. Mục 3: chọn thẻ nhớ.
5. Bấm **Dựng**, đợi 10 đến 20 phút tới khi hiện **Xong**. Rút thẻ an toàn.

Bộ dựng tự chép game, chép bản Việt hóa đè lên, thêm menu MOD và biên dịch cho Switch.

## Chơi
1. Trên Switch, **giữ R** và mở một game bất kỳ để vào Homebrew Menu. Vào bằng Album thì không đủ bộ nhớ.
2. Chọn **smapi_nx**, hoặc mở bộ cài `aowvn-viethoa.nro` rồi nhấn **Y**.
3. Màn hình đen khoảng 1 phút là bình thường. Lần mở đầu có thể mất vài phút.

File lưu nằm ở `switch/smapi-nx/home/.config/StardewValley/Saves`, cùng kiểu với bản PC. Nên sao lưu trước khi dựng lại.

## Thêm mod sau này
- Nhanh: chép thư mục mod vào `switch/smapi-nx/game/Mods` trên thẻ. Mod chạy được nhưng chậm hơn.
- Mượt hơn: dựng lại với thư mục Mods mới, file lưu vẫn giữ.
- Chỉnh cấu hình mod: bật Generic Mod Config Menu, mở lại game, vào MOD, chọn mod rồi bấm **Cấu hình**. Phím hướng để di chuyển và chỉnh, A để chọn, B để quay lại, **Lưu và thoát** ở dưới cùng để lưu.
- Bật, tắt mod trong menu MOD có tác dụng ở lần mở game sau. Màn **Tải mod** tải và cài được ngay trên Switch khi có Wi-Fi. Mod ghi "Tải ở Nexus" thì tải tệp bằng máy khác, chép nguyên tệp vào `switch/smapi-nx/tai-ve`, mở game, tìm lại mod đó rồi bấm Tải và cài. Báo "Không vào được kho mod" thì kiểm tra Wi-Fi và ngày giờ của Switch.

## Khi lỗi
| Lỗi | Làm gì |
| --- | --- |
| Bộ dựng báo lỗi | Khởi động lại máy tính, dựng lại. Vẫn lỗi thì gửi `nhat-ky-dung.txt` nằm cạnh `DUNG-SMAPI-SWITCH.cmd` |
| Báo thiếu bộ nhớ hoặc văng ngay | Vào Homebrew Menu bằng cách giữ R khi mở game |
| Game lỗi hoặc văng khi chơi | Mở `aowvn-viethoa.nro` một lần, gửi `switch/aowvn-viethoa/nhat-ky-smapi.txt` |

## Gỡ
Xóa thư mục `switch/smapi-nx` trên thẻ. File lưu của bản này nằm trong đó, muốn giữ thì chép ra trước.

## Lưu ý
- Không gửi cho người khác `smapi_nx.nro` và thư mục `switch/smapi-nx/game`: trong đó có mã và dữ liệu của game.
- Dựa trên [SMAPI-NX](https://github.com/BlackDes1/SAMPI-NX) (MIT) và SMAPI (LGPL-3.0), giấy phép trong thư mục `LICENSES`. SMAPI trong gói là bản đã sửa: đọc tiếng Việt của mod và bật, tắt mod từ menu.
- Tác giả SMAPI-NX cho biết đã chạy trên máy thật. Bản ghép Việt hóa này đã chạy trên giả lập, **chưa chạy trên Switch nào**.

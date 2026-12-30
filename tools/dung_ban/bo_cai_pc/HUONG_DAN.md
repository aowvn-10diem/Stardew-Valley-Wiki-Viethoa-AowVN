# Stardew Valley Việt hóa cho PC: Steam, GOG, Epic (bản {BAN})

Một bộ cài dùng cho mọi bản game **1.6.15** trên Windows 10, 11. Kèm sẵn SMAPI 4.5.2 Việt hóa và menu MOD. Bộ cài không chứa game: máy phải có game cài sẵn.

## Cài

1. Tắt game. Chạy `AowVN-Viet-hoa-Stardew-1.6.15.exe`.
2. Windows hiện "Windows đã bảo vệ PC của bạn" thì bấm **Thông tin thêm**, rồi **Vẫn chạy**. Lý do: tệp chưa có chữ ký số.
3. Bộ cài tự liệt kê các bản game trên máy. Để nguyên dấu tích ở những bản muốn cài, bấm **Cài Việt hóa**. Không thấy game thì bấm **Chọn thư mục game...** và chỉ tới `Stardew Valley.exe`.
4. Mở game từ Steam, GOG Galaxy hoặc lối tắt như bình thường.

Cửa sổ đen của SMAPI tự thu xuống thanh tác vụ. Đừng đóng nó, đóng là game tắt theo. Muốn chơi không mod thì chạy `Stardew Valley - khong mod.exe` trong thư mục game.

## Gỡ

Mở lại bộ cài, đánh dấu bản game, bấm **Gỡ**. Game về như trước khi cài. Mod tự cài thêm trong `Mods` và file lưu không bị đụng tới.

## Cần biết

- Steam hoặc GOG cập nhật game, hay bấm kiểm tra tệp game, thì tiếng Việt mất một phần: chạy lại bộ cài.
- Game đã cài bản Việt hóa khác từ trước: bộ cài vẫn chạy và báo "khác bản gốc", nhưng nút ENGLISH có thể không ra tiếng Anh. Muốn sạch thì cho Steam hoặc GOG kiểm tra tệp game trước, rồi mới cài.
- File lưu dùng chung giữa các bản game trên một máy. Trước khi thử, chép riêng thư mục `%AppData%\StardewValley`.
- Tệp gốc được sao lưu trong `<thư mục game>\aowvn-viethoa`. Đừng xóa thư mục này nếu còn muốn gỡ.

## Thử gì

| # | Việc | Đúng thì |
|---|---|---|
| 1 | Mở bộ cài | Thấy đủ các bản game đã cài, đúng đường dẫn |
| 2 | Cài, mở game từ Steam hoặc GOG Galaxy | Vào màn hình chính tiếng Việt, có nút MOD |
| 3 | Steam: mở khi đang đăng nhập | Vẫn tính giờ chơi và thành tựu |
| 4 | Vào một ván, đi quanh thị trấn, nói chuyện | Chữ có dấu đủ, không tràn khung |
| 5 | Đổi ngôn ngữ sang ENGLISH rồi đổi lại | Ra tiếng Anh, rồi về tiếng Việt |
| 6 | Nút MOD, **Tải mod**, tải một mod, mở lại game | Mod ghi "Đang chạy" |
| 7 | Bấm **Gỡ**, mở game | Về tiếng Anh, không còn SMAPI |

Lỗi thì gửi `nhat-ky-viet-hoa.txt` (nằm cạnh bộ cài, hoặc bấm **Mở nhật ký**), ảnh màn hình, và `%AppData%\StardewValley\ErrorLogs\SMAPI-latest.txt` nếu game không lên.

SMAPI của Pathoschild và cộng đồng, giấy phép LGPL-3.0: https://github.com/Pathoschild/SMAPI. Bản kèm theo đã được AowVN sửa để có tiếng Việt.

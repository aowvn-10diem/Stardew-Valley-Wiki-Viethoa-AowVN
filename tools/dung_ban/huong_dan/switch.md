# Việt hóa Stardew Valley cho Switch, bản thử nội bộ {BAN}

Gói chỉ chứa tệp đã Việt hóa, không kèm game. Chỉ gửi trong nhóm thử, không đăng công khai.

## Cần có
- Switch **đã mod, chạy Atmosphère**. Máy chưa mod không cài được, vì máy gốc không đọc tệp ngoài thẻ nhớ.
- Game Stardew Valley đã cập nhật lên **1.6.15.x**. Xem phiên bản: chọn game, nhấn nút +. Bản khác chưa hỗ trợ: dữ liệu khác nhau, chép vào game có thể không mở được.
- Thẻ nhớ còn trống khoảng 150 MB nếu dùng bộ cài (tệp .nro khoảng 65 MB, phần cài ra thêm khoảng 65 MB). Cách 3 cần thêm khoảng 1,5 GB.

Nên sao lưu file lưu trước khi thử (JKSV hoặc công cụ bạn quen dùng). Tắt hẳn game trước khi cài hoặc gỡ. Nên dùng Cách 1.

| Muốn gì | Dùng |
| --- | --- |
| Chơi game Switch có tiếng Việt | Cách 1 (tự động) hoặc Cách 2 (chép tay) |
| Chơi có SMAPI, menu MOD và mod | Cách 3, cần máy tính Windows và game PC 1.6.15 |

Cách 3 nằm riêng trên thẻ, không đụng tới game Switch, nên cài cùng Cách 1 được. File lưu của hai bản tách nhau.

## Cách 1: bộ cài tự động
1. Chép `Cach-1-bo-cai/aowvn-viethoa.nro` vào thư mục `switch` trên thẻ nhớ.
2. Mở hbmenu (vào Album), chọn **Viet hoa Stardew Valley**.
3. Bộ cài tự tìm game và hiện phiên bản. Nhấn **A** để cài, đợi báo xong, nhấn **+** để thoát.
4. Mở game.

- Cập nhật: chép tệp .nro mới đè lên rồi nhấn A lần nữa.
- Game không phải 1.6.15: bộ cài báo chưa hỗ trợ và không chép gì. Nếu không đọc được phiên bản, nó chỉ cài khi bạn giữ L rồi nhấn A.
- Đang có mod khác trùng tệp: bộ cài cất tệp cũ, khi gỡ thì trả lại.

### Cài kèm mod
Bỏ mod vào `switch/aowvn-viethoa/mod/<tên mod>/Content/...` trên thẻ, giữ nguyên cây thư mục `Content` của mod, rồi mở bộ cài nhấn A. Bỏ bớt mod thì xóa thư mục mod đó và nhấn A lại.
- Chỉ nhận mod kiểu thay tệp `.xnb`. Mod trùng tệp với bản Việt hóa thì giữ bản Việt hóa.
- Mod SMAPI (có `manifest.json`) không chạy được trong game Switch gốc, bộ cài sẽ bỏ qua. Muốn chơi loại mod này thì dùng Cách 3.

## Cách 2: chép tay vào thẻ nhớ
1. Tắt máy, cắm thẻ nhớ vào máy tính.
2. Bung `Cach-2-chep-tay/bung-vao-the-nho.zip` **thẳng vào gốc thẻ**, gộp thư mục và ghi đè khi được hỏi.
3. Đúng chỗ thì trên thẻ có `atmosphere/contents/0100E65002BB8000/romfs/Content/`.
4. Cắm thẻ lại, vào Atmosphère, mở game.

Cách này ghi đè thẳng, không cất tệp của mod khác và không ghi nhật ký.

## Cách 3: bản có SMAPI và menu MOD
Bung `Cach-3-co-SMAPI/bo-dung-smapi-switch.zip` ra máy tính rồi làm theo `HUONG_DAN.md` trong đó. Dựng xong, mở `aowvn-viethoa.nro` nhấn **Y** để vào thẳng bản SMAPI (phải mở Homebrew Menu bằng cách giữ R khi mở một game).

## Trong game
Game để tiếng Anh là hiện tiếng Việt. Ở màn chọn ngôn ngữ: ô **Tiếng Việt** là bản Việt hóa, ô **ENGLISH** (chỗ tiếng Nga cũ) là tiếng Anh gốc.

## Gỡ
- Cài bằng cách nào cũng gỡ được bằng bộ cài: mở `aowvn-viethoa.nro`, nhấn **X**. File lưu không bị đụng tới.
- Gỡ tay: xóa `atmosphere/contents/0100E65002BB8000/romfs/Content` và `switch/aowvn-viethoa`. Nếu có mod khác trong thư mục đó thì chúng cũng mất.

## Game không mở được
1. Gỡ như trên rồi mở lại game. Vào được nghĩa là lỗi do gói này, hãy ghi vào phiếu.
2. Muốn giúp khoanh vùng: cài lại, xóa riêng thư mục `Fonts` trong `romfs/Content`, thử mở. Chưa được thì xóa tiếp `LooseSprites`, rồi `Maps`, và ghi lại xóa tới đâu thì vào được.

## Gửi nhật ký khi lỗi
Mở lại bộ cài một lần **sau khi** game lỗi, rồi thoát. Gửi tệp `switch/aowvn-viethoa/nhat-ky.txt` trên thẻ kèm phiếu. Tệp này ghi firmware, phiên bản Atmosphère và game, tệp nào thiếu hoặc sai, mod nào bị bỏ qua, lỗi khi chép, và báo lỗi mới nhất của game do Atmosphère lưu. Nếu dùng Cách 3 thì gửi thêm `switch/aowvn-viethoa/nhat-ky-smapi.txt`, bộ cài tự gom nhật ký SMAPI vào đó.

## Tình trạng kiểm
Đã kiểm trên máy tính theo dữ liệu game PC 1.6.15. **Chưa đối chiếu với dữ liệu bản Switch và chưa chạy trên máy Switch nào**, kể cả bộ cài và bản SMAPI. Người thử đầu tiên nên thử trên máy phụ hoặc emuMMC.

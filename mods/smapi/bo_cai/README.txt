     ___           ___           ___           ___        ___     
    /  /\         /__/\         /  /\         /  /\      /  /\    
   /  /:/_       |  |::\       /  /::\       /  /::\    /  /:/    
  /  /:/ /\      |  |:|:\     /  /:/\:\     /  /:/\:\  /  /:/     
 /  /:/ /::\   __|__|:|\:\   /  /:/~/::\   /  /:/~/:/ /  /::\ ___ 
/__/:/ /:/\:\ /__/::::| \:\ /__/:/ /:/\:\ /__/:/ /:/ /__/:/\:\  /\
\  \:\/:/~/:/ \  \:\~~\__\/ \  \:\/:/__\/ \  \:\/:/  \__\/  \:\/:/
 \  \::/ /:/   \  \:\        \  \::/       \  \::/        \__\::/ 
  \__\/ /:/     \  \:\        \  \:\        \  \:\        /  /:/  
    /__/:/       \  \:\        \  \:\        \  \:\      /__/:/   
    \__\/         \__\/         \__\/         \__\/      \__\/    


SMAPI giúp bạn chơi Stardew Valley với mod. Mod phải tải riêng, không có sẵn trong gói này.

BẢN VIỆT HÓA BỞI AOWVN
--------------------------------
Đây là SMAPI chính thức của Pathoschild (https://smapi.io), giấy phép LGPL-3.0, đã được AowVN sửa để
hiện tiếng Việt ở cửa sổ console, các lệnh, trình cài và menu cấu hình SMAPI trong game. Đây không phải
bản phát hành chính thức của tác giả SMAPI: gặp lỗi về bản dịch, hãy báo AowVN.

- Tệp nhật ký (SMAPI-latest.txt) vẫn là tiếng Anh để trang https://smapi.io/log đọc được.
- Khi SMAPI báo có bản mới, tải bản tiếng Anh ở smapi.io cũng được, nhưng chữ sẽ trở lại tiếng Anh.
- Mã nguồn phần sửa: thư mục tools/smapi và mods/smapi trong repo của AowVN.
- Mã nguồn SMAPI: https://github.com/Pathoschild/SMAPI


Cài tự động (nên dùng)
--------------------------------
1. Giải nén gói này ra một thư mục.
2. Windows: chạy tệp "install on Windows.bat".
   macOS: chạy "install on macOS.command". Linux: chạy "install on Linux.sh".
3. Làm theo hướng dẫn trên màn hình.
Hướng dẫn đầy đủ (tiếng Anh): https://stardewvalleywiki.com/Modding:Player_Guide


Cài thủ công
--------------------------------
PHẦN LỚN NGƯỜI CHƠI KHÔNG NÊN DÙNG CÁCH NÀY. Hãy dùng cách tự động ở trên.
Nếu bạn vẫn muốn cài thủ công:

1. Giải nén "internal/windows/install.dat" (Windows), "internal/linux/install.dat" (Linux) hoặc
   "internal/macOS/install.dat" (macOS). Bạn có thể đổi đuôi '.dat' thành '.zip', đây là tệp zip
   bình thường được đổi tên cho đỡ nhầm.

2. Chép các tệp vừa giải nén vào thư mục game. Tệp `StardewModdingAPI.exe` phải nằm ngay cạnh tệp
   chạy của game.

3. Chép `Stardew Valley.deps.json` trong thư mục game thành một bản nữa, đổi tên bản đó thành
   `StardewModdingAPI.deps.json`.

4.
  - Chỉ với Windows: nếu dùng Steam, xem hướng dẫn cài ở trên để vẫn nhận thành tựu và dùng lớp phủ
    Steam. Nếu không, chạy StardewModdingAPI.exe trong thư mục game để chơi với mod.

  - Chỉ với Linux/macOS: đổi tên tệp "StardewValley" (không có đuôi) thành "StardewValley-original",
    và "StardewModdingAPI" (không có đuôi) thành "StardewValley". Sau đó mở game như bình thường.

Khi cài trên Linux hoặc macOS:
- Muốn đổi bảng màu, sửa tệp `smapi-internal/config.json` và xem hướng dẫn trong đó ở mục
  'ColorScheme'.

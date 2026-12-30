# Font mới, ngôn ngữ mặc định, màn đặt tên nông trại (17/12/2026)

Đối chiếu trên mã game thật: `Stardew Valley.dll` PC 1.6.15 (thư mục dự án `pc-game/game/`) và `StardewValley.dll`
Android 1.6.15.3 tách từ `lib/arm64-v8a/libassemblies.arm64-v8a.blob.so` của APK (khối `XALZ`, nén LZ4).
Giải mã bằng ilspycmd 8.2. Không đưa DLL hay mã giải mã vào repo.

## 1. Font mới

- Nguồn: `StardewValley-Regular.ttf` (RRDome, FontStruct, giấy phép phi thương mại). Không lưu trong repo;
  bản ở thư mục dự án `font-moi/`.
- TTF vẽ đúng lưới pixel của font game: 1 pixel = 64 đơn vị. SmallFont = phóng 2, SpriteFont1 = phóng 3.
  86/94 ký tự ASCII trùng khít từng pixel với font gốc. 7 ký tự là biểu tượng game (`$` đồng vàng, `<` tim,
  `=` sao, `@`, `*`, `+`, `` ` ``) giữ glyph gốc. Dấu cách và chữ Latin-1 không có trong TTF giữ từ XNB nền.
- Thay 226 glyph, trong đó toàn bộ chữ có dấu tiếng Việt (dấu vẽ tay thay cho dấu ghép tự động của bản v4).
- Lỗi trong TTF gốc: chữ Ệ (hoa) vẽ y hệt Ẹ, thiếu dấu mũ. Công cụ tự ghép Ệ từ Ê và Ẹ (bảng `GHEP`). Đã quét toàn bộ 234 ký tự, không còn chữ nào thiếu dấu.
- Công cụ: `tools/apk_font/ttf_font.py <ttf> <xnb_nen> <2|3> <xnb_ra> [a|w] [preview.png]`.
- Chưa đổi: `tinyFont`, `font_bold`, `font_colored` (kiểu chữ khác TTF này), giữ bản v4.
- 31/12/2026: thêm `＝ ＜ ＞ ≤ ≥ → –` (bảng `VE_THEM`). Trong phông game `= < >` là ngôi sao, tim, mũi tên, nên
  menu MOD và wiki trong game đổi sang ba mã rộng này khi vẽ. Ô ENGLISH (`Fonts/*.ru-RU`) dùng luôn phông Việt,
  vì menu MOD vẫn hiện tiếng Việt ở đó (trước đây "cầm" thành "c☆m").
- Wiki dùng chung font: thread wiki cần sinh lại webfont từ cùng TTF.

## 2 và 3. Tiếng Việt mặc định, English xuống vị trí 3

Cách làm không cần vá DLL:
- Bản Việt hóa nằm trong tệp không hậu tố (mã `en`), là mã game chọn khi mở lần đầu. Android: máy đặt tiếng Việt
  cũng rơi về `en`. Vì vậy chỉ cần đổi nhãn nút.
- `tools/apk_font/language_buttons.py`: vẽ lại ảnh `LooseSprites/LanguageButtons`.
  - Ô ENGLISH (SpriteIndex 0) thành "Tiếng Việt", ghép từ nét chữ của chính ảnh gốc (T của TÜRKÇE, Ê của
    PORTUGUÊS thêm dấu sắc/nặng, n của ESPAÑOL, g/t của PORTUGUÊS, V vẽ tay), cả trạng thái thường và rê chuột.
  - Ô Русский (SpriteIndex 3) thành ô ENGLISH gốc.
- `tools/apk_font/chep_ngon_ngu.py`: chép 217 tệp tiếng Anh gốc `X.xnb` sang `X.ru-RU.xnb` (đọc từ bản game
  chưa vá, tự dừng nếu nguồn đã có tiếng Việt).
- Vị trí trong menu (theo mã): Android xếp dọc English, Deutsch, Русский... nên ENGLISH ở ô thứ 3.
  PC xếp 3 cột en, ru, zh... nên ENGLISH ở ô thứ 2 hàng đầu.
- Hệ quả: mất tiếng Nga. Mã game có vài chỗ riêng cho `ru` (lệch vài pixel ở màn tạo nhân vật, SpriteText
  dùng font Latin), không ảnh hưởng chữ tiếng Anh.

## 4 và 5. Tên nông trại bị cắt, màn đặt tên

Nguyên nhân trên Android (`StardewValley.Menus.MobileCustomizer`):
- Ô tên trại có `textLimit = 9` (cứng trong mã). Tên trại mặc định = nhãn `Character_Farm`.
  Nhãn cũ "Tên Nông Trại" (13 ký tự) bị cắt còn 9, nên khác nhãn gốc: game tưởng người chơi đã nhập tên
  (chữ không đỏ, cho bấm tiếp với tên "Tên Nông") và hộp nhập hiện sẵn chữ "Tên Nô".
- Chiều rộng ô = rộng ô Tên trừ độ dài hậu tố `Character_FarmNameSuffix` ("Trang trại") đo bằng dialogueFont.

Đã sửa bằng chữ (PR #17, có trong bản build này): nhãn "Tên\nTrại" (8 ký tự, dưới giới hạn 9, ô hiện chữ đỏ
như "Tên", "Điều Yêu Thích"), hậu tố trống (ô rộng bằng ô Tên).

Còn chặn:
- Giới hạn 9 ký tự tên trại trên Android nằm trong mã. Bản Android biên dịch AOT
  (`libaot-StardewValley.dll.so`), sửa IL không có tác dụng nếu không bỏ ảnh AOT. Đề xuất: (a) vá IL
  `textLimit` 9 thành 15 trong kho assembly và bỏ `libaot-StardewValley.dll.so` để game chạy JIT (khởi động chậm
  hơn, phải thử trên máy thật); hoặc (b) vá thẳng lệnh ARM64 trong thư viện AOT. Cả hai cần máy Android để thử.
- Hộp nhập xám có CANCEL/OK là hộp thoại hệ điều hành; chữ nút theo ngôn ngữ của máy. Đổi giao diện cần sửa
  tài nguyên Android của APK.
- PC: ô tên trại không giới hạn ký tự (chỉ giới hạn theo chiều rộng ô), nhãn "Tên Trại" nằm trước ô đúng trật tự.

## Bản build test

- APK: thư mục dự án `apk-viet-hoa/com.chucklefish.stardewvalley_1.6.15.3-vi-v5.apk` (chi tiết THONG_TIN_APK.md).
- PC: `ban-test/pc-v2/pc-viet-hoa-1.6.15-test2.zip`.
- Chưa chạy trên máy thật.

## Co-op trên Android (17/12, bản vi-v6-coop)

- Bản Android CÓ mã chơi mạng (TitleMenu thêm nút "Co-op" khi `Game1.UnlockedMultiplayer`; menu `CoopMenu` có tab Host/Join).
- Nút bị ẩn mặc định. Game đọc `unlocked_multiplayer` từ SharedPreferences mặc định của app lúc khởi động.
  Mở thủ công: trên màn hình tiêu đề, bấm các lá cây trên logo theo thứ tự U U D D L R L R
  (lá 0 = D, 1 = U, 2 = R, 3 và 4 = L), game phát tiếng "wand" và hiện nút Co-op, nhớ vĩnh viễn.
- Mở mặc định: `tools/apk_dex/va_mainactivity.py` chèn vào `MainActivity.onCreate` (Java, trước khi game chạy)
  lệnh ghi `unlocked_multiplayer = true`. Không đụng DLL nên không vướng AOT.
- Cùng lúc gỡ mã do gói APK Award chèn vào `onCreate`: toast "APKAWARD.COM", hộp thoại "MOD Update Available"
  mở https://an1build.com/, và `com.savegame.SavesRestoringPortable`. Các lớp đó vẫn nằm trong dex nhưng không còn được gọi.
- PC: nút Co-op vốn hiện sẵn.
- Rủi ro: chưa chạy máy thật. Nếu bản v6 không mở được, quay về v5 (chỉ khác classes.dex).

## Texture Android
Trường width/height của Texture2D trong XNB Android là hai số 16 bit: cỡ texture (lũy thừa 2) và cỡ ảnh thật
(LanguageButtons: 512/348 và 1024/546). `language_buttons.py` giữ nguyên hai trường này khi ghi bản Android.

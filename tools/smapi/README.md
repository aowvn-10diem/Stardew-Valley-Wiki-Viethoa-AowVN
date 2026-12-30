# SMAPI Việt hóa cho PC, Android, iOS, Switch

SMAPI là chương trình để chơi Stardew Valley với mod. Bản gốc không có tiếng Việt. Thư mục này lấy một nguồn chữ duy nhất ở `mods/smapi/` rồi nối vào bản SMAPI của từng hệ máy. Không cần và không chứa tệp game.

## Sửa chữ

| Muốn sửa | Tệp |
|---|---|
| Menu cấu hình SMAPI trong game, cách ghi ngày | `mods/smapi/vi.json` |
| Chữ ở cửa sổ console, lệnh, trình cài | `mods/smapi/console.vi.json` |
| Tệp `.bat` và README của trình cài PC | `mods/smapi/bo_cai/` |
| Trình quản lý mod và màn hình tải trên Android | `mods/smapi/android.vi.json` |

Trong `console.vi.json`, `{0}` là chỗ SMAPI điền giá trị và phải giữ nguyên; `{0*}` nghĩa là phần bên trong cũng được dịch tiếp.

## Lệnh

```
python3 -I tools/smapi/va_smapi.py kiem                  # sau khi sửa chữ
python3 -I tools/smapi/va_smapi.py xuat pc ios switch    # chỉ khi được yêu cầu xuất
python3 -I tools/smapi/va_smapi.py xuat android --vao SMAPI-Android.zip
```

Cần dotnet SDK 8. Bản SMAPI đang dùng (link + SHA-256) ghim ở `nguon.json`. Khi SMAPI ra bản mới: chạy `kiem --vao <zip mới>`, dịch lại câu bị báo đã đổi, rồi cập nhật `nguon.json`.

## Gắn thẳng vào game (PC, Android, iOS)

`tich_hop.py` làm ra bản mở lên là có SMAPI và menu MOD, không cần trình khởi chạy riêng. Kết quả chứa cả game nên chỉ thử nội bộ, không đưa lên GitHub, không phát tán.

```
python3 -I tools/smapi/tich_hop.py pc --game <game PC Việt hóa> --smapi <zip của xuat pc> --ra <thư mục mới>
python3 -I tools/smapi/tich_hop.py android --apk <APK Việt hóa> --lam <thư mục làm việc> --ra <tệp .apk mới>
python3 -I tools/smapi/tich_hop.py ios --game <game PC Việt hóa> --smapi <zip của xuat pc> --ipa <IPA của xuat ios> --ra <tệp .ipa mới>
```

Hai máy dùng hai SMAPI khác nhau, mod cũng vậy: mod chỉ có dữ liệu (Content Patcher...) thường chạy cả hai, mod có DLL viết cho PC có thể lỗi trên Android.

| | PC | Android |
|---|---|---|
| SMAPI | Bản chính thức 4.5.2 | [Nhánh NRTnarathip](https://github.com/NRTnarathip/SMAPI-Android) 4.5.2.5, dựng từ mã nguồn |
| Cách gắn | `Stardew Valley.exe` gọi SMAPI thay cho game; tính lại `ContentHashes.json` nên hết cảnh báo tệp bị sửa | Vỏ app dựng từ [launcher NRTnarathip](https://github.com/NRTnarathip/SMAPILoader) với phần sửa `android/launcher.patch`: game, SMAPI, menu nằm trong một APK, bấm biểu tượng là vào game |
| Chơi không mod | `Stardew Valley - khong mod.exe` | Tắt mod trong menu MOD |
| Bật tắt mod | Đổi tên thư mục ở lần mở sau | Danh sách `DisabledMods` có sẵn của SMAPI Android |
| Thêm mod | Chép vào `Mods` | Menu MOD, nút Thêm mod; hoặc giữ biểu tượng game, chọn Quản lý mod |

Bản Android dùng tên gói `com.aowvn.stardewvalley` nên cài song song với game cũ và có file lưu riêng. Cần .NET SDK 9.0.312 với gói chạy Mono đúng 9.0.14 (thư viện `libmonosgen` sửa sẵn của launcher chỉ khớp bản này), Android SDK 35, JDK 17. Trước khi giao APK, công cụ kiểm chữ ký, dữ liệu game trùng khít, và mọi lời gọi giữa các DLL đều có thật.

### iOS

IPA là [Garden Launcher](https://github.com/hanprm9-dot/Garden-Launcher-iOS) cộng dữ liệu bản PC Việt hóa và menu MOD, đặt trong `SDViOS.app/BundledGame/`. Trình khởi chạy tự chép thư mục đó ra Documents ở lần mở đầu (tệp nào mới hơn thì chép lại ở lần cập nhật), nên người chơi không phải nhập game. Trong `BundledGame/` có hai quy tắc:

- Game phải nằm trong `StardewValley/`, không đặt thẳng ở gốc: trình khởi chạy dời tệp lẻ khỏi gốc Documents, lần sau lại chép trùng.
- `Mods/` chỉ để menu MOD. Mod khác đặt ở đó thì người chơi tắt đi cũng bị chép lại.

Ảnh XNB trong bản PC phải ghi rộng, cao thành số thường (2048), không ghi kiểu Android gộp hai số 16 bit (0x08000800): MonoGame của iOS không hiểu nên chữ thành ô đen. `tich_hop.py pc` và `ios` tự kiểm, gặp là dừng.

Công cụ bỏ thư viện .NET, MonoGame, Lidgren của bản PC vì trình khởi chạy có bản riêng cho iOS. IPA dùng mã `com.aowvn.stardewvalley`, chưa ký; người cài tự ký bằng Sideloadly, SideStore, TrollStore.

`va_launcher_ios.py` tắt việc tự kiểm tra và báo cập nhật của trình khởi chạy, vì bản cập nhật gốc không có game và chữ Việt. `tich_hop.py ios` tự gọi; nút Kiểm tra cập nhật còn đó nhưng chỉ hiện câu "Bản AowVN không dùng cập nhật này". Phần vá ghim theo Garden Launcher 3.0.15, đổi bản khác thì công cụ dừng để dò lại địa chỉ. Xem một IPA đã tắt chưa: `python3 -I tools/smapi/va_launcher_ios.py --kiem <tệp .ipa>`.

Menu MOD bản iOS dựng từ cùng mã với `-p:MayIos=1` (`#if IOS`, `CauIos.cs`): bật tắt đổi tên thư mục ngay như trình khởi chạy, khóa không cho tắt hai mod cảm ứng, bộ nhớ tạm và mở trang web gọi thẳng UIKit. Kiểm lời gọi giữa các DLL bằng `android/TachDll --kiem <thư mục DLL> <dll...>`.

### Điều khiển cảm ứng iOS

Trình khởi chạy có sẵn cần ảo, chạm để đi và chụm hai ngón để thu phóng trong mod `SDVMobileControls`, nhưng để mặc định chế độ cần ẩn: không vẽ gì, chạm đất không đi. Bản AowVN làm năm việc:

- **Bật sẵn chế độ chạm kèm cần và nút.** `MenuMod/CamUng/CaiCamUng.cs` ghi vào `Documents/.garden/sdv_mobile_ctrl.cfg` một lần duy nhất (dấu `.garden/aowvn-cam-ung`), chỉ khi đang ở chế độ mặc định, nên không đè lựa chọn của người chơi.
- **Màn "Điều khiển cảm ứng" trong menu MOD** (`MenuMod/CamUng/MenuCamUng.cs`, thẻ hình bàn tay, chỉ có trên iOS): năm kiểu điều khiển, chụm để thu phóng, tự chọn dụng cụ, tự động đánh, đổi bên cho tay trái, cỡ cần và nút, kéo thả nút. Mod cảm ứng tự đọc lại tệp sau khoảng một giây.
- **Thu phóng như Android.** `VaSmapi --cam-ung <vào> <ra>` sửa `SDVMobileControls.dll`: tối đa 4.0 (bản gốc 2.0), tối thiểu là cạnh dài chia 4096 (bản gốc 0.75). Riêng iOS chặn thêm ở 0.5 để máy màn hình nhỏ không phải vẽ quá rộng. `tich_hop.py ios` tự gọi, mod đổi cấu trúc thì công cụ dừng.
- **Nút và thông báo tiếng Việt.** Cũng `VaSmapi --cam-ung`: thay chữ theo `VaSmapi/cam-ung-vi.json` (muốn đổi chữ thì sửa tệp này; chữ nào không còn trong DLL thì công cụ dừng), chữ có dấu vẽ bằng `Game1.smallFont` vì phông của mod chỉ có chữ không dấu, luôn dùng tiếng Việt, dòng tả bản lưu nhanh ghi ngày theo kiểu của game. Thông báo của `SDViOSTouchControls` thì `MenuMod/CamUng/BaoCamUng.cs` đổi lúc hiện, vì trình khởi chạy chép lại DLL đó mỗi lần mở. Cũng vì vậy kiểu "Tay cầm ảo đủ nút" và màn cài đặt riêng của nó vẫn là tiếng Anh.
- **Nút và cần vẽ lại bằng pixel.** Hình nằm trong `MenuMod/CamUng/nut-cam-ung.txt`, mỗi chữ là một điểm màu, sửa thẳng trong tệp. Tên hình là chữ trên nút, nên đổi chữ trong `cam-ung-vi.json` thì đổi cả tên hình (`KiemCamUng` báo nếu quên). `VaSmapi --cam-ung` thêm hai chỗ nối `AowVNNut`, `AowVNCan` vào `PixelUi`, `MenuMod/CamUng/VeNut.cs` vẽ qua đó; không có menu MOD, hoặc người chơi tự đổi màu hay kiểu nút trong Mod Garden, thì vẽ như cũ. Nút Dùng hiện món đang cầm. Cũng bước vá này: thanh nút trên cao 9,2% màn hình thay cho 5,6%, nút trong túi đồ và rương xếp dọc bên trái để không che thẻ menu, nút Xoay, Đặt, Đặc biệt dời khỏi sổ nhiệm vụ. Bảng hướng dẫn chuột và phím E của game bị bỏ khi không dùng tay cầm.

Kiểm: `dotnet run --project tools/smapi/KiemCamUng`, thêm đường dẫn `SDVMobileControls.dll` đã vá và các thư mục DLL của game để kiểm cả mức thu phóng. Đã chạy trong game PC trên Linux với hai mod cảm ứng của trình khởi chạy (bỏ lời gọi riêng của iOS), ngón tay giả lập, 1280 x 720. Chưa thử trên iPhone, iPad thật.

## Tốc độ tải

iPhone không cho game biên dịch mã lúc chạy, nên hầu hết mã .NET chạy qua trình thông dịch, chậm hơn PC nhiều lần. Ba việc chiếm phần lớn thời gian chờ, và cách bỏ:

- **Mã đọc, ghi file lưu.** Lúc mở, game tạo năm `XmlSerializer`, mỗi cái .NET phải dò hàng nghìn trường rồi sinh mã. `SinhMaSave` sinh sẵn mã đó bằng đúng bộ sinh mã của .NET, `MaSave` dựng thành `AowVN.MaSave.dll`, `VaSmapi --ma-save <vào> <ra>` nối `Stardew Valley.dll` vào. `tich_hop.py ios` và `pc` tự làm cả ba; game đổi cấu trúc thì công cụ dừng. Kiểu nào không có mã làm sẵn (mod thêm) thì .NET tự sinh như cũ. File lưu không đổi.
- **SharpCompress.** SMAPI soát mọi DLL mà mod tham chiếu và nằm cạnh mod. Thư viện mở .rar, .7z này lớn nên giờ nằm ở `AowVN.MenuMod/thu-vien/` và chỉ nạp khi mở tệp nén (`KhoMod/GoiNenKhac.cs`). Áp dụng cho mọi hệ máy, đừng tham chiếu thẳng nó trong `MenuMod.csproj`.
- **Soát toàn vẹn dữ liệu.** SMAPI tính MD5 cả thư mục `Content` ở mỗi lần mở. Mọi bản AowVN làm đều đặt `CheckContentIntegrity` thành `false`, menu MOD soát thay (mục dưới).

Hai việc đầu áp dụng cho cả bản PC (`tich_hop.py pc` cũng làm sẵn mã file lưu và khai DLL đó vào `.deps.json`). Riêng Android:

- Game Android đã có sẵn mã đọc, ghi file lưu, SMAPI Android đã có bộ nhớ đệm mod và không tính MD5, nên hai chỗ đó không phải sửa.
- Vỏ app chép 3.556 tệp (360 MB) từ APK ra bộ nhớ ở lần mở đầu và **lại chép đủ sau mỗi lần cập nhật app**. Giờ chép 4 tệp một lúc, và khi cập nhật chỉ chép tệp có thay đổi (`GameAssetManager.VerifyAssets`, sổ `Stardew Assets/aowvn-da-chep.txt`; tệp chép xong mang giờ ghi trong APK).
- SMAPI Android nạp dữ liệu và mod mỗi khung hình một bước, bước ngắn cũng phải chờ màn hình vẽ lại. Giờ làm liền tới 50 mili giây rồi mới vẽ (`ContentLoadCoordinator`, `ModLoadCoordinator`).

### Tìm và tự sửa tệp game hỏng

`MenuMod/SoatTep.cs`, mọi hệ máy, không quét cả game:

- Mỗi lần mở chỉ xem danh sách tệp, so cỡ với bảng `tep-game.txt` làm lúc đóng gói. Tệp thiếu hoặc chép dở lộ ra ngay và được sửa trước khi game tải tiếp. Tệp lành thì game không chờ quá 0,3 giây.
- Nội dung chỉ đọc với tệp chưa soát hoặc đã đổi cỡ, đổi giờ sửa: khoảng 24 MB mỗi lần mở, chạy nền sau 30 giây (riêng tệp nhạc lớn phải đọc trọn trong một lần). Soát hết rồi thì không đọc nữa.
- Tệp người chơi tự thay thì giữ nguyên, chỉ ghi vào nhật ký. Chỉ soát `Content`, không soát DLL.

Bản gốc để sửa lấy ở đâu (`MenuMod/NguonGoc.cs`), luôn so MD5 trước khi thay:

| Bản | Nguồn | Không tự sửa được khi |
|---|---|---|
| iOS | `Content` nằm trong app | app hỏng |
| Android | chính tệp APK đang cài | APK hỏng |
| PC đóng gói sẵn, Switch | `AowVN.MenuMod/du-phong.zip` (60 MB, mọi tệp trừ hai tệp nhạc trên 30 MB); nhạc thì lấy từ tệp .zip gói game còn trong Tải về hoặc cạnh thư mục game | hỏng nhạc mà không còn gói game: menu MOD nhắc để tệp zip vào Tải về rồi mở lại |
| SMAPI cài vào game mua ở Steam, GOG | không có; dùng bảng MD5 `ContentHashes.json` của game để phát hiện | luôn luôn: menu MOD nhắc dùng Steam, GOG kiểm tra tệp |

`tich_hop.py pc`, `ios`, `android` tự làm bảng và bản dự phòng. Bộ dựng Switch gọi `tich_hop.py soat-tep --content <Content> --menu <Mods/AowVN.MenuMod>` ở bước cuối, sau khi `Content` không đổi nữa. Kiểm: `dotnet run --project tools/smapi/KiemSoatTep`.

### Số đo

PC, .NET 6 trên Linux, ba lần: tới màn hình chính 7,0 giây còn 3,1 giây; từ lúc chọn file lưu tới khi vào ván 3,0 giây còn 2,7 giây. Android chưa có số, vì không có máy thật; mới đo phần chép tệp trên Linux.

iPhone: đo trên Linux x64 bằng Mono 8 chế độ thông dịch (`MONO_ENV_OPTIONS=--interpreter`), DLL lấy từ IPA trước và sau, trung vị ba lần: tới màn hình chính 20,7 giây còn 4,6 giây; từ lúc chọn file lưu tới khi vào ván 8,4 giây còn 7,1 giây. Chế độ JIT (gần Switch hơn): phần nạp mod 1,2 giây còn 0,37 giây. Đây là số để so trước và sau, không phải số của iPhone hay Switch; chưa thử trên máy thật.

Kiểm mã file lưu: `dotnet run --project tools/smapi/KiemMaSave -p:Game=<thư mục game> -- <thư mục game>`, thư mục đó có sẵn `AowVN.MaSave.dll`. Bài kiểm mở game, nhét mọi vật phẩm, quái, cây, nhiệm vụ vào nông trại rồi so từng byte với mã .NET tự sinh.

## Từng hệ máy (cài SMAPI riêng)

| Hệ máy | SMAPI dùng | Dữ liệu game cần | Phần được Việt hóa |
|---|---|---|---|
| PC | [SMAPI chính thức 4.5.2](https://github.com/Pathoschild/SMAPI) | Bản PC Việt hóa | Menu, console, trình cài |
| Android | [SMAPI Android](https://github.com/NRTnarathip/SMAPI-Android), chạy trong trình khởi chạy riêng. Bản [birdmandareal](https://github.com/birdmandareal/SMAPI-Android-Launcher) cho chọn APK | APK 1.6.15.3 trở lên | Menu, console. Tệp SMAPI phải tự tải ở Nexus (mod 44436, cần đăng nhập) |
| iOS | [Garden Launcher](https://github.com/hanprm9-dot/Garden-Launcher-iOS) 3.0.15, phải sideload | Bản **PC** Việt hóa, không phải IPA | Menu. Giao diện trình khởi chạy đã có sẵn tiếng Việt |
| Switch | [SMAPI-NX](https://github.com/BlackDes1/SAMPI-NX) 1.0 (thử nghiệm), máy phải có Atmosphère | Bản **PC** Việt hóa | Menu |

Không cắm được SMAPI vào chính IPA iOS từ App Store ([SMAPI không hỗ trợ iOS](https://github.com/Pathoschild/SMAPI/issues/632)) hay bản Switch chính hãng.

iOS và Switch cố ý không vá console (`"console": false`): người chơi không thấy console ở hai máy này, và Garden Launcher dò các câu tiếng Anh như `Loading mods...` để vẽ thanh tiến trình.

## Cách nối

`SmapiViet/` là DLL nhỏ chép vào `smapi-internal/`; `VaSmapi/` chuyển các lệnh `Console.WriteLine/Write/Title` của SMAPI sang DLL đó. Tệp nhật ký `SMAPI-latest.txt` vẫn là tiếng Anh để [smapi.io/log](https://smapi.io/log) đọc được. Câu nào chưa dịch hoặc lỗi thì hiện nguyên tiếng Anh.

Trình cài SMAPI mang theo .NET đã cắt gọn, nên DLL dịch chỉ được dùng hàm cơ bản (không Regex, không LINQ). `xuat` tự dừng nếu thiếu hàm.

## Menu mod trong game (PC)

`MenuMod/` là mod SMAPI thêm nút MOD ở màn hình chính và nút "Danh sách mod" đầu trang Tùy chọn: xem mod nào đang chạy hay lỗi, tìm theo tên, tác giả hoặc mã mod (không cần dấu), bật, tắt, và mở phần cấu hình nếu có [Generic Mod Config Menu](https://github.com/spacechase0/StardewValleyMods) (MIT). Bật tắt có hiệu lực khi mở lại game: menu ghi lựa chọn vào `smapi-internal/aowvn-bat-tat-mod.txt`, SMAPI Việt hóa đổi tên thư mục mod (thêm hoặc bỏ dấu chấm) ngay đầu lần chạy sau.

**Luật bật, tắt, xóa** (`MenuMod/KhoMod/BatTat.cs`, kiểm bằng `dotnet run --project KiemTaiMod`):

| Việc | Cách làm |
|---|---|
| Bật một mod | Bật luôn các mod nền bắt buộc đang tắt, báo mod nền chưa cài. Thiếu mod nền thì SMAPI bỏ qua mod, người chơi tưởng nút bật hỏng |
| Cài trùng | SMAPI không nạp bản nào khi hai thư mục cùng `UniqueID` cùng bật, mod dựa vào nó cũng hỏng theo. Bật một bản thì tắt các bản kia; Túi mod ghi rõ "Cài trùng" |
| Tên thư mục đích đã có | Thêm số vào tên. Trước đây việc đổi tên bị bỏ qua lặng lẽ nên mod không bao giờ bật được |
| Xóa hẳn (nút thùng rác) | Hỏi lại trước. Mod không chạy thì xóa ngay. Mod đang chạy: PC, Switch chuyển vào `Mods/.aowvn-xoa` ở đầu lần mở sau rồi xóa; Android, iOS xóa ngay nhưng chỉ ở màn hình chính. Không xóa được hai mod AowVN |

`xuat pc` tự dựng và kèm menu này trong bộ cài. Khi dựng cần DLL game (`--game <thư mục>`, mặc định bản PC trong thư mục dự án) nên không chạy trên CI; gói xuất ra không chứa tệp game. Thêm `--khong-menu` nếu không muốn kèm. Đã chạy trên Linux với bản PC. Nút Cấu hình mới thử với mod giả lập API của Generic Mod Config Menu. Chưa thử Windows, Android. Bản Android của menu dựng từ cùng mã (`#if ANDROID`, `CauAndroid.cs`), đi kèm `tich_hop.py android`.

### Giao diện giống game

Mọi màn SMAPI dựng theo menu của Stardew Valley, bằng ảnh thật của game lấy lúc chạy. Không ảnh nào của game nằm trong repo.

| Phần | Mã | Cách vẽ |
|---|---|---|
| Menu MOD, Tải mod, hộp hỏi, nút MOD (PC, Android, iOS) | `MenuMod/GiaoDien.cs` (thành phần và khung chung `TrangMod`), `MenuDaCai.cs`, `MenuTai.cs` | Lấy ảnh có sẵn của game lúc chạy: khung, thẻ, hàng cửa hàng, thanh cuộn, ô tích, cuộn giấy, biển gỗ màn hình chính. Mod nào đổi ảnh menu của game thì menu MOD đổi theo. Danh sách mod là túi đồ: chế độ nhiều cột của `TrangMod` (`SoCot`, `CaoO`, `VungDs`) và bảng chi tiết trong `MenuDaCai.cs` |
| Trình quản lý mod Android | `Launcher/UI/` trong `android/launcher.patch`: `AnhGame.cs` (đọc ảnh), `KhungGo.cs` (khung), `CanhNen.cs`, `BienGo.cs`, `TheMenu.cs`, `ModViewHolder.cs`, `BangChiTiet.cs` | `AnhGame` đọc thẳng `assets/Content/*.xnb` của game trong cùng APK (XNB nén LZ4). Không đọc được thì vẽ bằng mã, vẫn dùng được đủ. Trang chủ dựng như màn hình chính của game, các trang khác là cửa sổ gỗ có thẻ nhô ra, nút X và nút Quay lại của máy đưa về Trang chủ. Là giao diện mặc định "Stardew Valley"; Tối và Giáng sinh vẫn chọn được trong Cài đặt. Phông chữ là phông của trang wiki (`wiki/site/assets/fonts/NGUON_FONT.md`, chỉ dùng phi lợi nhuận) |
| Trình khởi chạy iOS | không đổi được | Garden Launcher là IPA dựng sẵn, chỉ menu trong game đổi theo |

**Dòng ghi công ở màn hình chính.** `GiaoDien.GhiCong`: Android ghi "SMAPI bởi NRTnarathip" và "Tối ưu độc quyền AowVN", PC và iOS chỉ ghi "SMAPI tối ưu độc quyền AowVN". Bốn dòng gốc của SMAPI Android bỏ bằng `android/smapi.patch`, số bản vẫn có trong nhật ký. Trang ghi công của game trên Android có thêm mục SMAPI Android (`Mod.ThemGhiCong`).

**Icon trên nút.** Mọi nút dùng icon có sẵn của game, khai tọa độ ở một chỗ: `IconNut` trong `MenuMod/GiaoDien.cs` cho menu trong game, `IconGame.cs` trong `android/launcher.patch` cho trình quản lý Android. Thêm nút mới thì chọn icon ở đó, đừng thêm tệp ảnh. Giao diện Tối, Giáng sinh hoặc APK không kèm ảnh game thì trình quản lý giữ icon cũ. Nút nhật ký và nút đóng của SMAPI Android đổi bằng `android/smapi.patch`.

**Món đồ của mỗi mod.** Mỗi mod là một món đồ của game, chọn theo từ khóa trong tên, mã và mô tả. Mod tắt chỉ còn bóng đen, như món chưa tìm thấy ở trang Sưu tập. Bảng từ khóa có hai bản giống nhau: `MenuMod/MonCuaMod.cs` và `Launcher/UI/MonCuaMod.cs`, sửa thì sửa cả hai để một mod có cùng hình ở hai nơi. Bật tắt nhanh: giữ ô (trình quản lý Android), bấm chuột phải (PC).

Khi sửa cần nhớ: bảng chữ to của game (`SpriteText`) không có chữ Việt có dấu, nên tên màn vẽ bằng `dialogueFont` trên nền cuộn giấy. Chú thích khi rê chuột không có trên Android và iOS.

**Xoay máy và máy tính bảng.** Mỗi phần tự xếp lại theo cỡ màn hình, không giữ số đo cố định:

| Phần | Cách làm |
|---|---|
| Menu MOD | `TrangMod.XepCho` tính lại mọi chỗ mỗi khi màn hình đổi cỡ, giữ nguyên chữ đang tìm, mod đang tải và hộp đang hỏi. Màn hẹp thì bảng dời sang trái chừa thanh cuộn, câu báo dài thì xuống dòng. Lớp con có ô riêng thì ghi đè `XepCho`, đừng đặt chỗ trong hàm dựng. Đã thử trên PC từ 720 x 1280 (dọc) tới 1706 x 768 |
| Trình quản lý mod Android | `Launcher/UI/CoMan.cs` quyết định theo dp: điện thoại dọc thì thẻ nằm trên cửa sổ, bảng chi tiết mod nằm dưới túi; nằm ngang hoặc rộng từ 600dp thì thẻ sang trái, bảng chi tiết sang phải, file lưu xếp 2 tới 3 cột. Giao diện Tối và Giáng sinh giữ thanh chuyển trang ở dưới hoặc bên trái. `LauncherActivity` tự nhận đổi cỡ nên xoay máy không dựng lại trang: tệp JSON đang sửa, hộp thoại và việc cài mod đang chạy còn nguyên. View cần xếp lại thì cài `IDoiCo` |
| Ván chơi trên Android | Tự co giãn theo mọi tỉ lệ, xem mục dưới. `SMAPIActivity` vẫn khóa nằm ngang; khung dọc chỉ gặp khi chia đôi màn hình hoặc trên máy gập gần vuông |

Trình quản lý mod Android đã chạy trên máy ảo Android 9 (bản dựng x64, không kèm game), đủ điện thoại và máy tính bảng, dọc và ngang. Đổi cỡ máy ảo bằng `adb shell wm size`, `wm density` và `settings put system user_rotation`. Ở phông pixel, đừng in đậm giả: nét dày lên làm mất dấu mũ. Sửa vỏ app xong thì tạo lại `launcher.patch` bằng `git add -N` các tệp mới rồi `git diff --binary HEAD` trong bản gốc ghim commit, trước khi thay chữ Việt.

### Co giãn theo tỉ lệ màn hình (Android)

Game gốc chỉ đo màn hình một lần lúc mở và chọn cỡ theo inch, nên màn 1:1 thì menu tràn ra ngoài, gập hoặc mở máy thì giữ cỡ cũ. `MenuMod/CoGian/` lo phần này:

| Tệp | Việc |
|---|---|
| `TinhTiLe.cs` | Phép tính thuần: cỡ gốc như game, thu vừa đủ để khung giao diện còn ít nhất 1024 x 540 điểm (màn rộng: 960 x 540), dời nút cảm ứng. Không bao giờ phóng to hơn cỡ gốc, nên 16:9 và 21:9 thông thường giữ y như cũ |
| `TuCoGian.cs` | Mỗi nhịp so cỡ khung vẽ, mật độ và menu đang mở; có đổi thì đặt lại `MobileDisplay.MenuButtonScale` (mọi cỡ giao diện của game lấy từ đây) rồi dựng lại khung. Vá các chỗ chỉ đúng với màn ngang: đổi chỗ rộng cao trong `SetWindowSize`, logo, bàn may, chậu nhuộm, chữ tràn nút |
| `ManAndroid.cs` | Đọc cỡ, mật độ, khuyết màn hình từ hệ điều hành |

- Menu cần nhiều chỗ hơn mức chung thì khai trong `CanCho` (sổ tay 1200 hoặc 1280, bảng đơn hàng 1400 x 800, xây nhà 1200): giao diện thu nhỏ lúc menu đó mở, đóng thì trả lại.
- Menu biết tự xếp lại khi đổi cỡ thì nằm trong `TuXep`. Menu khác, kể cả của mod, được giữ nguyên khung lúc mở và thu cả khung cho vừa màn hình mới tới khi đóng, vì hàm đổi cỡ chung của game chỉ dời nền mà bỏ quên các nút.
- Cần và nút cảm ứng giữ khoảng cách tới mép gần nhất, gập rồi mở ra thì về chỗ cũ.

Kiểm: `dotnet run --project tools/smapi/KiemCoGian`. Đã chạy DLL game Android trên Linux (máy thử ở `/mnt/project-files/smapi-viet-hoa/co-gian/may-thu/`): khoảng 50 màn ở 720 x 720, 1440 x 1440, 1280 x 720, 1920 x 1080, 2520 x 1080, 2048 x 1536, 2160 x 1856, và gập, mở, chia đôi giữa chừng. Chưa thử trên điện thoại thật.

## Phím tay cầm

Thẻ "Phím tay cầm" trong menu MOD (cũng có nút trong Tùy chọn) cho người chơi tự gán nút: việc của game khi đang chơi, phím thêm mà tay cầm vốn không có (bản đồ, đi chậm, biểu cảm, cầm món 1 tới 12, 4 phím bàn phím cho mod khác), và nút trong menu. Ghép hai nút được, ví dụ giữ LB rồi bấm A. Có sẵn kiểu Nintendo, bỏ qua cần bị trôi, đổi hai cần, hình nút Xbox, PlayStation, Switch.

| Tệp | Việc |
|---|---|
| `MenuMod/TayCam/BoDoiPhim.cs` | Toàn bộ phần tính toán: bảng việc, ghép nút, tráo nút khi trùng. Không gọi game nên kiểm được riêng |
| `MenuMod/TayCam/TayCam.cs` | Nối vào game bằng Harmony, đọc và lưu cài đặt |
| `MenuMod/TayCam/MenuTayCam.cs` | Màn gán nút, hình nút lấy từ `ControllerMaps` của game |
| `MenuMod/DieuHuong.cs` | Đi trong mọi màn của menu MOD bằng tay cầm. Màn mới chỉ cần kể các nút trong `Diem()` |

Cách làm: vá sau `InputState.UpdateStates`, chỗ duy nhất game đọc tay cầm, nên game, SMAPI và mọi mod cùng thấy nút đã đổi. Việc nào tay cầm không có thì phát ra phím bàn phím đang gán cho việc đó trong Tùy chọn. Cần nhớ khi sửa:

- Game thấy phím bàn phím là chuyển sang kiểu chuột và bàn phím, và nó giữ trạng thái phím thêm một khung hình sau khi thả. `SauKhiXetKieu` giữ lại kiểu tay cầm, đừng bỏ khoảng 150 ms ở `PhimToi`.
- Thanh câu cá là menu nhưng phải dùng bảng "Khi chơi". Trong menu, "Chọn" và "Quay lại" luôn phải có nút.
- Nút giữ để ghép (LB, RB, LT, RT, LS, RS, Back) chỉ làm việc riêng của nó lúc thả ra.
- Lỡ gán hỏng thì giữ Back và Start 3 giây là về mặc định, ở đâu cũng được.
- Android báo nút Quay lại của máy bằng một tay cầm chưa nối, phải để nguyên.
- Cài đặt nằm trong dữ liệu chung của SMAPI (`mod-data/aowvn.menumod/tay-cam.json`), cập nhật mod không mất.

Kiểm phần tính toán, không cần tệp game: `dotnet run --project tools/smapi/KiemTayCam`. Đã chạy trong game PC trên Linux bằng tay cầm ảo của SDL, ở 1280 x 720, 720 x 1280, 960 x 480, 1024 x 768. Bản iOS và Android mới biên dịch với DLL của từng máy. Chưa thử tay cầm thật, Windows, điện thoại.

## Tra cứu wiki trong game

Wiki Việt hóa nằm sẵn trong mod, đọc ngay trong game, không cần mạng và không cần trình duyệt (Switch không có trình duyệt). Mở bằng: nút sách cạnh đồng hồ, F3, xuống cần trái (LS) của tay cầm, thẻ "Tra cứu wiki" trong menu MOD, nút trong Tùy chọn. Trỏ vào món đồ trong túi hay cửa hàng rồi bấm F3 hoặc LS là mở thẳng trang của món đó.

Khi chưa gõ gì, màn này đề xuất trang theo tình hình lúc mở: nơi đang đứng, người và vật ở gần, câu thoại vừa nghe, món đang cầm, nhiệm vụ, mùa, thời tiết, lễ hội sắp tới. Mỗi đề xuất ghi rõ lý do. Chơi năm đầu thì có thêm các trang nên đọc.

| Tệp | Việc |
|---|---|
| `wiki_goi.py` | Đóng wiki đã dựng thành `wiki.zip` (khoảng 5 MB, 2005 trang, chỉ chữ). `--tai` để lấy bản wiki mới nhất |
| `MenuMod/Wiki/KhoWiki.cs` | Đọc gói, tìm kiếm: có dấu, không dấu, tên tiếng Anh, gõ sai nhẹ. Nhận tên trang trong lời thoại |
| `MenuMod/Wiki/XepTrang.cs` | Xếp chữ, hình, bảng theo bề ngang màn hình. Bảng quá rộng thì đổi thành từng thẻ |
| `MenuMod/Wiki/GoiY.cs` | Lập đề xuất |
| `MenuMod/Wiki/HinhWiki.cs` | Hình lấy từ ảnh của game theo tên tiếng Anh, không kèm tệp ảnh |
| `MenuMod/Wiki/MenuWiki.cs`, `MenuWiki.Doc.cs` | Màn tìm, màn đọc, mục lục |
| `MenuMod/Wiki/WikiTrongGame.cs` | Phím mở, nút sách, lưu cài đặt |

Cần nhớ khi sửa:

- `wiki.zip` không để trong repo. Lúc dựng, mod lấy từ `/mnt/project-files/nguon-chung/wiki-game/wiki.zip` (đổi bằng `-p:WikiGoi=`), thiếu thì dừng dựng. Wiki đổi thì chạy lại `wiki_goi.py` trước khi xuất bản.
- `wiki_goi.py` viết lại vài bảng khó đọc trên màn hẹp: bảng cây trồng (`cay`), bảng loại nông trại (`trai`), giá và năng lượng theo 4 mức (`canh`), công thức món ở "Dùng trong" (`cong_thuc`). Gói và mã phải đi cùng nhau: mã cũ không hiểu dòng `a` (hàng hình lớn) của gói mới.
- Giá hạt giống ở Siêu Thị Joja kèm giá thành viên là do `wiki/tools/site/build_site.py` (`gia_thanh_vien`) thêm, nên web và game giống nhau.
- `KhoWiki.cs` và `XepTrang.cs` không gọi game nên kiểm được riêng. `GoiY` dùng tên tiếng Anh của món và nơi, `GoiY.TenHong` liệt kê tên không còn khớp trang nào.
- Wiki theo giấy phép CC BY-NC-SA 3.0, cuối mỗi trang có ghi nguồn, đừng bỏ.

Kiểm: `dotnet run --project tools/smapi/KiemWiki` (gói mẫu), thêm đường dẫn `wiki.zip` để kiểm cả gói thật. Đã chạy trong game PC trên Linux ở 1280 x 720, 720 x 1280, 960 x 480, bằng chuột, bàn phím và tay cầm ảo. Bản iOS và Android mới biên dịch với DLL của từng máy. Chưa thử Windows, Switch và điện thoại thật.

## Tải mod trong game

Nút "Tải mod" trong menu MOD (`MenuTai.cs`, phần xử lý ở `KhoMod/`): tìm mod trong [kho mod](https://sv.aow.vn/mod/), game tự tính các mod phải có trước rồi cài cả chuỗi.

| Trường hợp | Game làm gì |
|---|---|
| Tác giả phát hành trên GitHub | Tự tải, so mã SHA-256, cài |
| Mod nền giấy phép mở AowVN lưu sẵn | Lấy vé ở máy phát (`kho-mod/may-phat`), tự tải, so mã, cài |
| Chỉ có ở Nexus, ModDrop, CurseForge (các trang này cấm app tải tự động) | Mở đúng trang tệp; người chơi bấm tải, game thấy tệp trong Tải về thì tự giải nén và cài (xem "Tự nhận tệp tải ở ngoài") |
| Mod có tiếng Việt | Luôn xếp trước mod chưa có, bản AowVN việt hóa trước nhất, giống trang kho mod. Mod hỏng, quá cũ hoặc không chạy trên máy đang chơi thì xuống cuối |
| Mod có bản việt hóa của AowVN | Có dòng "AowVN việt hóa"; tự ghép vào `i18n` lúc cài. Mod đã cài thì chỉ ghép thêm bản dịch, có bản dịch mới thì thay |

Ô tìm nhận cả link: bấm "Dán link" (lấy từ bộ nhớ tạm) hoặc Ctrl+V. Hiểu link Nexus (kể cả `nxm://`), CurseForge, ModDrop, GitHub và `sv.aow.vn/mod/#...`. Link trúng một mod thì mở luôn danh sách cài (mod hỏng hoặc quá cũ thì dừng lại cho thấy cảnh báo trước), repo GitHub có nhiều mod thì cho chọn. Chỉ mod có trong kho mới tải được. Game tra link trong mục lục trước, không có thì tra `api/v1/link.json` của kho mod (`KhoMod/LienKet.cs`).

### Tự nhận tệp tải ở ngoài

`KhoMod/TrinhNhan.cs` giữ các bộ mod còn chờ tệp và xem thư mục Tải về mỗi giây, kể cả khi đã đóng menu. Danh sách chờ nằm ở `kho/dang-cho.json` của mod, nên tắt game mở lại vẫn nhận, trong 7 ngày. Chỉ tệp có `manifest.json` của đúng mod đang chờ mới được cài; tệp của người chơi không bị xóa hay di chuyển.

| Máy | Game xem ở đâu |
|---|---|
| Windows, macOS, Linux | Thư mục Tải về của tài khoản |
| Bản PC chạy trên điện thoại Android (trình khởi chạy khác) | `/storage/emulated/0/Download` và thư mục con một cấp. Trang mod mở qua Android hoặc SDL, không được thì chép link (`MoTrinhDuyet.cs`) |
| APK Android của AowVN | Như trên, sau khi người chơi bật quyền truy cập tệp; game mở sẵn trang bật quyền ở lần đầu (`QuyenAndroid.cs`). Không bật thì vẫn dùng nút Thêm mod |
| iPhone, iPad | Thư mục của game trong app Tệp. iOS không cho đọc thư mục Tải về chung |

### Quét mod trên máy

Nút "Quét mod trên máy" ở màn Tải mod (`MenuQuet.cs`, `KhoMod/QuetMay.cs`) tìm mod nằm ngoài thư mục Mods của game rồi cho chọn để chép vào. Chỉ đọc, bản ở chỗ cũ giữ nguyên, cấu hình cũ đi theo mod. Mod game đã có đủ bản thì ẩn, mỗi mod chỉ hiện bản mới nhất. Nhập xong còn thiếu mod nền thì có nút tải luôn. Chỗ có tên gợi tới Stardew, Steam, GOG, mod, Download được xem trước; quét tối đa 2 phút.

| Máy | Quét được tới đâu |
|---|---|
| Windows, macOS, Linux | Mọi ổ đĩa, trừ thư mục hệ thống |
| Android (APK AowVN, hoặc bản PC trên điện thoại) | Bộ nhớ chung và thẻ nhớ, cần quyền truy cập tệp. Từ Android 11, máy không cho đọc `Android/data` của app khác, nên mod nằm trong đó phải chép ra ngoài trước |
| iPhone, iPad | Chỉ thư mục của game trong app Tệp |
| Switch | Thẻ nhớ, trừ thư mục hệ thống. Nhận ra bản Switch nhờ lớp `MangSwitch` |

Nâng cấp mod giữ `config.json`, bản cũ nằm ở `Mods/.aowvn-cu`. Tệp tiếng Anh gốc của mod được giữ trong thư mục `aowvn-viet-hoa` của mod đó. Mở `.rar`, `.7z` bằng [SharpCompress](https://github.com/adamhathcock/sharpcompress) (MIT).

Kiểm thử, không cần tệp game: `cd tools/smapi/KiemTaiMod && dotnet run`.

Để bản phát hành lấy được mod nền lưu sẵn:

- PC: `va_smapi.py xuat pc --khoa-ban <tệp>`, tệp ghi `tên bản:64 số hex`, cùng giá trị với `KHOA_PC` ở máy phát.
- Android: `tich_hop.py android --khoa-ky <keystore của AowVN>`, rồi chép mã chứng thư mà công cụ in ra vào `CHUNG_THU` của máy phát.

Không để hai khóa này trong repo. Thiếu khóa thì game vẫn tải mod được, chỉ là mod nền phải bấm tay ở Nexus.

## Tương thích mod

Mod `TuongThich/` đi kèm mọi bản PC, Android, iOS, tự chạy khi người chơi có cài mod khác. SMAPI đã tự sửa lời gọi hàm cũ trong DLL của mod, nên phần này chỉ lo những chỗ bản Việt hóa va với mod.

| Va chạm | Cách xử lý |
|---|---|
| Mod thay cả tệp chữ, kéo theo câu tiếng Anh gốc | So với bản tiếng Anh gốc (`*.ru-RU`): câu mod để nguyên thì trả tiếng Việt, câu mod viết mới thì giữ. Tệp `Data/` gộp nhiều ô bằng dấu `/` thì so từng ô, không đụng ô tên nội bộ |
| Mod thay cả tấm ảnh có chữ (`Cursors`, `springobjects`...) | So từng vùng chữ: vùng còn y bản Anh thì trả vùng tiếng Việt, vùng mod đã vẽ lại thì giữ |
| Mod có sẵn `i18n/vi.json` | Vá SMAPI để đọc `vi-VN.json`, `vi.json`, rồi mới tới `default.json`. Người chọn ENGLISH thì mod nói tiếng Anh, không còn ra tiếng Nga |
| Mod XNB kiểu cũ (thư mục không có `manifest.json`) | Bỏ thẳng vào `Mods`: chỉ chồng những chỗ khác bản Anh gốc lên bản Việt hóa, không ghi đè tệp game. Nhận ảnh và tệp chữ, bỏ qua bản đồ và loại khác |

Không làm được: mod gọi hàm game đã bỏ mà bảng thay thế (mục "Đỡ mã cũ") chưa có, mod PC gọi thư viện Windows khi chạy trên Android, mod thiếu mod phụ thuộc. Lời thoại sự kiện, lễ hội, thư: chỉ trả tiếng Việt khi mod để nguyên cả câu.

Bản vá `vi.json` có ở cả PC, Android, iOS (`VaSmapi --tuong-thich`). Trên iOS, `tich_hop.py ios` vá DLL trong `BundledSMAPI/`; trình khởi chạy kiểm DLL đó lúc mở (không được có `set_InputEncoding`, `set_OutputEncoding`, phải có `ConsoleColorSchemes`) rồi tự vá tiếp.

### Đỡ mã cũ, chống văng, bù hình và tiếng

`tich_hop.py` và `va_smapi.py` ghi `ModsToLoadEarly: ["AowVN.TuongThich"]` vào `config.json` của SMAPI, để lớp này nạp trước mọi mod khác và sửa được mã của chúng trong bộ nhớ. Tệp của mod không bị đổi.

| Tệp | Việc |
|---|---|
| `VaMaCu.cs` | Trước khi SMAPI kiểm mod, đổi lời gọi hàm, trường, kiểu đã bị bỏ sang bảng thay thế. Thay đủ hết thì SMAPI tự nạp mod. Còn thiếu thì mod vẫn bị chặn; người chơi bấm Chạy thử thì chỗ thiếu chỉ báo lỗi khi chạy tới đúng câu lệnh đó, không làm game văng lúc dịch mã. Kiểu trước là struct nay là class (`ItemStockInformation`) và trường thiếu trong `StardewValley.GameData` thì SMAPI không xét tới nên luôn được sửa |
| `MaCu.cs`, `SuKienCu.cs` | Bảng thay thế: hàm và trường của game 1.5 trở về trước, sự kiện tĩnh của SMAPI 2 |
| `ChongVang.cs` | Bắt lỗi của mod ở các vòng vẽ, cập nhật, menu, và khi Harmony cài bản vá; ghi lại mod nào lỗi rồi cho game chạy tiếp |
| `BuHinhTieng.cs` | Ảnh hoặc tiếng của mod bị thiếu thì dùng bản tạm để mod không dừng. Chỉ áp dụng cho tài nguyên của mod, không che lỗi tệp game |
| `MenuSuCo.cs`, `DanhSachMod.cs` | Báo ở màn hình chính và trong ván, nói lỗi gì và người chơi làm gì tiếp (cài mod còn thiếu, cập nhật, chạy thử, tắt) |
| `ChuDam.cs`, `VeChu.cs` | Mod thay phông đậm (`font_bold`, `font_colored`) bằng tấm không có chữ Việt: xếp lại và ghép chữ có dấu, tô theo màu của mod. Bản dịch lưu dấu tách rời ("a" + dấu huyền): ghép lại trước khi game đo và vẽ |
| `GoiAi.cs`, `ChiDan.cs` | Nút "Gói cho AI" ghi tệp JSON |

Muốn đỡ thêm hàm cũ: thêm hàm tĩnh vào `MaCu.cs` trong lớp có `[Cu(...)]`.

Tệp JSON tự giải thích, dán cho AI nào cũng được: phần đầu là chỉ dẫn (việc cần làm, quy tắc, cách trả lời), tiếp theo là máy và phiên bản, danh sách mod, từng lỗi kèm nhật ký, lời gọi hỏng và hàm mới tương ứng, tệp văn bản liên quan của mod. Tên người dùng trong đường dẫn được che.

### Mod PC trên Android

Bản Android của game thiếu nhiều hàm menu so với bản PC, nên SMAPI Android chặn mod nào gọi tới các hàm đó. Khi dựng APK, `tich_hop.py` ghép thêm phần AowVN làm vào mã nguồn SMAPI Android:

| Phần | Việc |
|---|---|
| `android/smapi-mod-pc/PcMembers.cs`, `ShopMenuTabs.cs` | Viết lại các hàm chỉ có trên PC bằng hàm có thật của bản Android: menu thợ mộc, chuồng thú, hòm đồ, cửa hàng có thẻ lọc, trang chế tạo, âm thanh, file lưu |
| `android/smapi-mod-pc/ModPcRewriter.cs` | Lúc nạp mod, đổi lời gọi hàm PC sang các hàm trên. Khớp đủ chữ ký nên không đụng tới mod không cần |
| `android/smapi-mod-pc/HarmonyPc.cs` | Mod sửa vào hàm mà Android không có thì chỉ bỏ đúng chỗ sửa đó, ghi vào nhật ký, phần còn lại của mod vẫn chạy. Hàm Android có thêm tham số tùy chọn thì tự khớp lại (SpaceCore cần cái này). Trước đây một chỗ như vậy làm hỏng cả mod lúc khởi động |
| `android/smapi-mod-pc.patch` | Chỗ nối vào SMAPI, và sửa lỗi của bản gốc: hai lớp thay thế giữ biến riêng trong đối tượng của game nên ghi nhầm vùng nhớ, vài lớp để nội bộ nên mod gọi vào có thể bị lỗi quyền |

Muốn thêm hàm: viết hàm tĩnh trong lớp có `[PcMembersOf(typeof(X))]`. Không giữ trạng thái bằng biến của lớp thay thế, dùng `ExtraState<T>`.

`kiem_android.py thu` chạy thật một phần các hàm này trên DLL game Android (máy tính, không màn hình). `kiem_android.py quet` cho bộ nạp của SMAPI viết lại từng mod rồi tìm lời gọi còn thiếu, sau đó ghi `MenuMod/android-mod.json`. Menu MOD lấy nhãn từ bảng này (`KhoMod/NhanAndroid.cs`):

| Nhãn | Khi nào |
|---|---|
| Chạy được trên Android | Kiểm mã không thiếu gì, hoặc gói nội dung không có mã, hoặc tác giả ghi rõ có hỗ trợ |
| Chưa chắc | Nạp được nhưng thiếu chỗ phụ, hoặc mod chưa được quét |
| Không chạy | Thiếu hàm game mà chưa có phần thay |

Quét lại mỗi khi đổi bản SMAPI hoặc sửa phần thay thế. Kết quả ngày 28/12/2026 với 413 DLL của 398 mod, bỏ 26 DLL hỏng cả trên PC: số bị chặn giảm từ 37 xuống 6. Đây là kiểm mã, chưa phải chơi thử trên điện thoại.

SMAPI Android không có thư viện mod tối ưu riêng. Bản gốc chỉ sửa sẵn khoảng 10 mod trong `src/SMAPI/Android/ModFixes` (SpaceCore, Farm Type Manager, Fashion Sense, Generic Mod Config Menu...), bản này giữ nguyên.

### Chạy thử mod cũ

SMAPI chặn mod gọi hàm không còn trong game. Menu MOD có nút "Chạy thử" ở các mod đó, mặc định tắt.

1. Bấm nút: game nén toàn bộ `Saves` vào `aowvn-sao-luu-van/` cạnh `Saves` và đọc lại để kiểm. Sao lưu lỗi thì không bật. Giữ 10 bản mới nhất.
2. Lần mở sau, SMAPI đã vá cho nạp mod có tệp `aowvn-chay-thu`, và đổi tên tệp thành `aowvn-chay-thu-dang-mo` ngay trước khi nạp. Qua màn hình chính 2 giây thì menu đổi lại. Lúc vào ván cũng làm vậy.
3. Game văng giữa chừng thì tệp vẫn là `-dang-mo`, nên lần sau các mod chạy thử tự bị chặn và game mở lại được.
4. Hàng "Ván đã sao lưu" ở cuối danh sách, chỉ có ở màn hình chính, đưa ván về lúc sao lưu. Ván đang có được sao lưu trước khi thay.

Mod mà danh sách của SMAPI ghi rõ là hỏng cũng có nút này (`BoDanhSachHong` trong `VaSmapi/Program.cs`). Mod thiếu mod phải có trước thì không.

Kiểm thử phần tính toán, không cần tệp game: `cd tools/smapi/KiemTuongThich && dotnet run`.

### Gom log khi văng, nút "Gửi log lỗi"

`MenuMod/GuiLoi/`, chạy trên PC, Android, iOS và Switch. Mở lại game là SMAPI xóa nhật ký cũ, nên menu MOD ghi thêm một bản nhật ký riêng cho từng lần chơi.

| Lúc | Việc |
|---|---|
| Đang chơi | `GhiPhien.cs` ghi song song nhật ký SMAPI. Lỗi không ai bắt và lỗi làm SMAPI dừng cũng vào đây |
| Thoát bình thường | Xóa bản ghi, không để lại gì |
| Lần mở sau khi văng, treo hoặc bị hệ thống tắt | `GomLoi.cs` gom thành một tệp `AowVN-loi-<mã>.txt`: máy và bản game, lỗi chính, nhật ký, danh sách mod, và nhật ký riêng của từng hệ máy (Switch: `smapi-nx-boot.txt`, `native-log.txt`, báo cáo của Atmosphère; Android 11 trở lên: lý do hệ thống tắt game). Giữ 5 tệp mới nhất |
| Còn log chưa gửi | Hiện nút "Gửi log lỗi" ở Tùy chọn trong ván và ở menu MOD ngoài màn hình chính. Hết log thì nút tự ẩn |

Tệp gom nằm ở `AowVN-log-loi` trong thư mục dữ liệu của game (iOS: Documents, Switch: `switch/smapi-nx/log-loi`). Tên máy, tên tài khoản, tên ván, đường dẫn riêng, IP, email, khóa được che trước khi ghi (`CheLog.cs`). Người chơi xem đúng nội dung sẽ gửi, và được báo là log sẽ công khai, rồi mới bấm Gửi. Máy nhận và cách bật: `tools/nhan-loi/README.md`.

Kiểm thử, không cần tệp game: `dotnet run --project tools/smapi/KiemGuiLoi`. Đã thử thêm với DLL thật của SMAPI trên Linux: văng, bị tắt ngang, lỗi ở luồng nền, thoát bình thường. Chưa thử trên Windows, Android, iPhone, Switch thật. iOS không cho app đọc báo cáo văng của hệ thống, nên văng ở phần mã gốc thì chỉ có nhật ký tới lúc văng.

## Giới hạn

- Màn Tải mod đã chạy trong bản PC gắn thẳng qua Wine (tải mod nền từ máy phát, cài, mở lại, vào ván). Chưa thử trên Windows thật. Bản Android mới dựng APK và kiểm lời gọi giữa các DLL, chưa chạy trên máy.
- Trên Android, DLL của vỏ app được nạp trước DLL của SMAPI, trong đó Newtonsoft.Json cũ hơn bản PC. Menu chỉ được gọi hàm có ở cả hai bản; `tich_hop.py android` dừng nếu thiếu hàm.

- Cài SMAPI riêng vào bản PC Việt hóa thì SMAPI cảnh báo XNB "đã bị sửa" (khác `Content/ContentHashes.json`), game vẫn chạy. Bản gắn thẳng đã hết cảnh báo này.
- Bản PC gắn thẳng đã chạy qua Wine. Chưa thử trên Windows thật, Android, iOS, Switch.
- Bản iOS: phần vá game của trình khởi chạy chạy được trên DLL Việt hóa, lời gọi giữa các DLL đủ (thiếu một hàm Mono.Cecil có sẵn từ bản gốc), menu bản iOS đã thử trong game PC. Cảm ứng, bàn phím, bộ nhớ tạm, mở Safari chưa chạy trên iPhone nào.

## Giấy phép

Vỏ app Android theo GPL-3.0: mã gốc ghim commit trong `tich_hop.py`, phần sửa là `android/launcher.patch` và `mods/smapi/android.vi.json`. SMAPI (phần sửa cho Android là `android/smapi.patch`) theo LGPL-3.0: được sửa và phát lại, phải ghi rõ là bản đã sửa, giữ giấy phép và cung cấp mã nguồn phần sửa (chính là thư mục này). Garden Launcher và SMAPI-NX theo MIT.

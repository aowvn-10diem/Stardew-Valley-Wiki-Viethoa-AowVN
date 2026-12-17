# Tài liệu kỹ thuật: sửa 7 điểm trên bản game Stardew Valley Việt hóa (PC và Android)

Phiên bản tài liệu: 16/12/2026. Người dùng: đội test nội bộ AowVN.

> **Quy ước trong tài liệu**
> - **[ĐÃ LÀM]**: đã có mã hoặc thay đổi trong repo, đã chạy kiểm tra.
> - **[DỰ KIẾN]**: cách làm đã thiết kế nhưng **chưa đối chiếu với file game thật**. Tên lớp, hàm, trường ghi ở đây là giả định dựa trên hiểu biết chung về Stardew Valley 1.6, có thể sai. Mọi mục [DỰ KIẾN] phải kiểm lại khi có `Stardew Valley.dll` và bản build Android.

> **Cập nhật 17/12:** đã có `Stardew Valley.dll` PC 1.6.15 (thư mục dự án `pc-game/game/`) và DLL Android tách từ APK. Điểm 2, 3, 7 (font, nút ngôn ngữ, màn đặt tên trại) làm theo mã thật: xem `FONT_NGON_NGU_TEN_TRAI_1712.md`. Tên lớp thật: `LanguageSelectionMenu` (PC), `MobileCustomizer` (màn tạo nhân vật Android).

---

## 1. Tóm tắt trạng thái

| # | Yêu cầu | Trạng thái | Cách làm |
| --- | --- | --- | --- |
| 1 | Mở chế độ co-op bị ẩn | [DỰ KIẾN] | PC: nút Co-op vốn đã hiện. Android: vá IL hàm quyết định hiện nút, cần xác minh bản mobile có mã mạng hay không |
| 2 | English đổi thành Tiếng Việt mặc định | [DỰ KIẾN], một phần đã có | Bộ text Việt đang thay vào tệp tiếng Anh gốc nên ngôn ngữ "English" đã hiện tiếng Việt; còn phải vẽ lại nhãn nút và (tùy chọn) đổi thứ tự |
| 3 | Deutsch đổi thành English | [ĐÃ LÀM] phần công cụ, [DỰ KIẾN] phần nhãn nút | Thao tác `chep_ngon_ngu`: chép bản tiếng Anh gốc của chính máy đó sang các tệp `*.de-DE.xnb` |
| 4 | Bỏ toast apkaward trên Android | Không làm | Toast này do trang APK Award chèn vào gói đóng gói lại; bản chính hãng và bản build hãng cấp không có |
| 5 | Cho map phím mọi tay cầm trên APK | [DỰ KIẾN] | Thêm lớp đổi phím (đọc trạng thái tay cầm thô, áp bảng đổi phím) và một màn hình gán phím trong game |
| 6 | "Phụ" thành "Phụ Kiện" | [ĐÃ LÀM] | PR #17, khóa `Strings/UI: Character_Accessory` |
| 7 | Thiết kế lại màn nhập tên nông trại, thú cưng | [ĐÃ LÀM] phần chữ, [DỰ KIẾN] phần bố cục | PR #17 sửa 3 chuỗi; bố cục cần vá `CharacterCustomization` (PC) và đổi giao diện hộp nhập của Android |

Khung công cụ vá dùng chung (`tools/game_patcher/`) **[ĐÃ LÀM]**: đọc, kiểm, sao lưu, vá IL, chép tài nguyên, khôi phục, ghi nhật ký tiếng Việt. Đã chạy kiểm đầu-cuối trên DLL giả, chưa chạy trên DLL game thật.

---

## 2. Nguyên tắc và phạm vi

1. **Nguồn game phải chính hãng.**
   - PC: bản cài Steam hoặc GOG của người test.
   - Android: bản build test do hãng cấp cho đội bản địa hóa (game đang bị chặn vùng ở Việt Nam nên đội chưa tải được bản Google Play).
   - Không dùng gói APK Award `com.chucklefish.stardewvalley_1.6.15.3-APK_Award.apk` làm gốc: đó là bản đóng gói lại từ game trả phí, ký bằng khóa thử công khai của AOSP.
2. **Không phát tán tệp game đã vá.** Mỗi người test tự chạy công cụ trên bản game của mình. Repo chỉ chứa mã công cụ, danh sách vá (`patches.json`) và text Việt hóa.
3. **Không dùng SMAPI.** Vá thẳng vào `Stardew Valley.dll` bằng Mono.Cecil (sửa mã IL) và thay tài nguyên trong `Content`.
4. **Bản build hãng cấp**: trước khi vá và ký lại, đội nên xác nhận với hãng là được phép sửa bản build đó để test nội bộ (điều khoản hợp đồng bản địa hóa thường có quy định riêng).

---

## 3. Khung công cụ vá `tools/game_patcher/` [ĐÃ LÀM]

### 3.1 Cấu trúc

| Tệp | Vai trò |
| --- | --- |
| `src/Program.cs` | Ba lệnh `kiem`, `va`, `khoi-phuc`; sao lưu; ghi tệp an toàn |
| `src/IlPatches.cs` | Thao tác vá IL: `tra_ve_bool`, `thay_chuoi` |
| `src/PatchSpec.cs` | Đọc `patches.json` |
| `src/Log.cs` | Nhật ký tiếng Việt, ra màn hình và tệp `aowvn_va.log` |
| `patches.json` | Danh sách vá cho game thật (hiện toàn mục [DỰ KIẾN]) |
| `test/FakeGame/` | DLL giả mang tên `Stardew Valley.dll`, chỉ để kiểm công cụ |
| `test/run_test.sh` | Kiểm đầu-cuối |

Yêu cầu: .NET 8 SDK, gói NuGet `Mono.Cecil 0.11.6`.

### 3.2 Cách chạy

```sh
dotnet build -c Release -o out tools/game_patcher/src/GamePatcher.csproj
out/GamePatcher kiem      "<game>/Stardew Valley.dll" tools/game_patcher/patches.json "<game>/Content"
out/GamePatcher va        "<game>/Stardew Valley.dll" tools/game_patcher/patches.json "<game>/Content"
out/GamePatcher khoi-phuc "<game>/Stardew Valley.dll" "<game>/Content"
```

### 3.3 Cơ chế an toàn

- **Kiểm trước, ghi sau**: lượt vá kiểm hết mọi mục trước khi sửa. Mục `bat_buoc: true` không khớp thì dừng cả lượt, không ghi gì.
- **Sao lưu một lần**: lần vá đầu lưu `Stardew Valley.dll.aowvn-goc` và các tài nguyên bị ghi đè vào `Content/_aowvn_saoluu/`. Các lần sau luôn vá từ bản gốc, nên chạy lại bao nhiêu lần cũng ra cùng một kết quả.
- **Ghi tạm rồi thay**: DLL mới được ghi ra `*.aowvn-tmp`, đọc lại để chắc hợp lệ, rồi mới thay tệp thật.
- **Khôi phục**: `khoi-phuc` trả DLL và tài nguyên về bản gốc. Trên Steam, lệnh "Verify integrity of game files" cũng trả về bản gốc.
- **Nhật ký**: ghi SHA256 trước và sau khi vá để đối chiếu.

### 3.4 Định dạng `patches.json`

```jsonc
{
  "ma": "coop-hien-mac-dinh",          // mã ngắn
  "mo_ta": "…",
  "loai": "tra_ve_bool",               // tra_ve_bool | thay_chuoi | chep_tai_nguyen | chep_ngon_ngu
  "lop": "StardewValley.Menus.TitleMenu",
  "ham": "ShouldShowCoopButton",
  "gia_tri": true,                      // cho tra_ve_bool
  "chuoi_cu": "…", "chuoi_moi": "…",    // cho thay_chuoi
  "tu": "…", "den": "…",                // cho chep_tai_nguyen; chep_ngon_ngu chỉ dùng "den" = mã ngôn ngữ
  "da_xac_minh": false,                 // true khi đã đối chiếu với DLL thật
  "bat_buoc": false                     // true: không khớp thì dừng cả lượt
}
```

| Loại | Việc làm |
| --- | --- |
| `tra_ve_bool` | Thay toàn bộ thân một hàm trả về bool bằng `return true/false` |
| `thay_chuoi` | Đổi một chuỗi hằng (`ldstr`) trong một hàm |
| `chep_tai_nguyen` | Chép một tệp trong `Content` sang tên khác, có sao lưu |
| `chep_ngon_ngu` | Với mọi tệp `X.<den>.xnb`, chép `X.xnb` gốc đè lên |

### 3.5 Kết quả kiểm (16/12/2026)

`bash tools/game_patcher/test/run_test.sh` trên DLL giả: **TẤT CẢ ĐẠT**. Đã kiểm:
- `kiem` không ghi tệp (SHA256 giữ nguyên).
- `va` chạy hai lần ra cùng SHA256.
- Gọi thử hàm sau khi vá: hàm bool trả `true`, chuỗi đổi đúng.
- `chep_ngon_ngu` biến tệp `.de-DE` thành nội dung tiếng Anh; `khoi-phuc` trả về đúng.
- Mục bắt buộc không khớp: dừng, không ghi.

### 3.6 Còn thiếu trong công cụ

- Thao tác **chèn lời gọi hàm** (`goi_ham`): cần cho điểm 5 và 7 để gọi mã mới (màn gán phím, bố cục mới). Sẽ viết khi có DLL thật vì phải biết đúng điểm chèn.
- **Đóng gói lại APK**: giải nén, vá DLL, nén, căn lề, ký (mục 5).
- **Vẽ lại nhãn nút ngôn ngữ** trong ảnh `LooseSprites/LanguageButtons` (mục 4.2).

---

## 4. Chi tiết từng điểm

### 4.1 Điểm 6: "Phụ" thành "Phụ Kiện" [ĐÃ LÀM]

- Tệp: `source/Strings/UI.json`, khóa `Character_Accessory`: `Phụ` → `Phụ Kiện`.
- Viết hoa chữ đầu mỗi từ như các nút bên cạnh ("Màu Mắt", "Màu Tóc"). Game tự xuống dòng như các nút đó.
- PR #17, validator tĩnh đạt.
- Kiểm thử: mở màn tạo nhân vật trên PC và Android, xem chữ có tràn khỏi nút không.

### 4.2 Điểm 2 và 3: Tiếng Việt mặc định, Deutsch thành English

**Hiện trạng.** Bộ text Việt hóa đang thay vào **tệp tiếng Anh gốc** (tệp không hậu tố ngôn ngữ). Vì thế chọn "English" là game hiện tiếng Việt. Ngôn ngữ mặc định khi mở game lần đầu là tiếng Anh, nên **mặc định đã ra tiếng Việt**. Việc còn lại là nhãn nút và thứ tự.

**Nhãn nút là ảnh, không phải chữ.** [DỰ KIẾN] Các nút ENGLISH, DEUTSCH… trong màn chọn ngôn ngữ được vẽ từ ảnh `LooseSprites/LanguageButtons`, mỗi ngôn ngữ một ô.
- Vẽ lại ô ENGLISH thành **TIẾNG VIỆT** và ô DEUTSCH thành **ENGLISH**, cùng nét chữ, màu và viền với bản gốc.
- Công cụ sẽ đọc ảnh gốc trên máy người test, dán đè hai ô mới (ảnh nhãn do đội tự vẽ, là tài sản của AowVN), rồi ghi lại tệp XNB. Không phát tán ảnh gốc.
- Cần: đo tọa độ từng ô trên ảnh thật. Chữ có dấu (Ế, Ệ) cần vẽ tay.

**Deutsch mở tiếng Anh.** [ĐÃ LÀM phần công cụ] Thao tác `chep_ngon_ngu` với `den = de-DE`: với mọi tệp `X.de-DE.xnb` trong `Content`, chép `X.xnb` gốc (tiếng Anh) đè lên. Nút Deutsch khi đó nạp toàn bộ tài nguyên tiếng Anh.
- **Thứ tự bắt buộc**: chạy trên bản game **sạch**, trước khi chép bản Việt hóa đè lên tệp gốc. Nếu chạy sau, bản "tiếng Anh" chép sang sẽ là tiếng Việt. Công cụ chưa tự phát hiện được trường hợp này.
- Tài nguyên riêng của tiếng Đức (ảnh có chữ Đức) cũng bị thay bằng bản tiếng Anh. Đó là điều mong muốn.
- Phông chữ: tiếng Đức và tiếng Anh dùng chung phông Latin, nên không cần đổi phông.

**Đổi thứ tự trong danh sách.** [DỰ KIẾN, tùy chọn] Nếu chỉ đổi nhãn thì "TIẾNG VIỆT" đã đứng đầu và "ENGLISH" đứng thứ hai, đúng yêu cầu, không cần vá mã. Chỉ khi muốn sắp xếp khác mới phải vá danh sách trong `StardewValley.Menus.LanguageSelectionMenu` (tên giả định).

**Kiểm thử.**
1. Xóa tùy chọn khởi động (`startup_preferences`), mở game: phải ra tiếng Việt.
2. Mở màn chọn ngôn ngữ: ô đầu ghi TIẾNG VIỆT, ô thứ hai ghi ENGLISH.
3. Bấm ENGLISH: menu, hội thoại, tên vật phẩm ra tiếng Anh.
4. Bấm TIẾNG VIỆT: về tiếng Việt, chữ có dấu hiển thị đủ.

### 4.3 Điểm 1: Mở chế độ co-op [DỰ KIẾN]

- **PC**: nút Co-op ở màn hình chính vốn đã hiện. Không cần vá.
- **Android**: [DỰ KIẾN] bản mobile ẩn nút Co-op. Cách vá: ép hàm hoặc thuộc tính quyết định việc hiện nút trả về `true` bằng thao tác `tra_ve_bool`. Mục trong `patches.json` đang ghi tên giả định `StardewValley.Menus.TitleMenu.ShouldShowCoopButton`, **gần như chắc chắn phải sửa** khi có DLL.
- **Rủi ro lớn**: nếu bản mobile không có mã chơi mạng (máy chủ, kết nối, đồng bộ), hiện nút ra chỉ dẫn tới lỗi hoặc treo game. Phải đọc mã bản build trước khi quyết định. Nếu thiếu mã mạng, điểm này không làm được bằng vá.
- **Kiểm thử**: hai máy cùng mạng Wi-Fi, một máy tạo nông trại co-op, máy kia vào. Chơi một ngày, ngủ để lưu, thoát, vào lại.

### 4.4 Điểm 5: Map phím mọi tay cầm trên Android [DỰ KIẾN]

**Vấn đề.** Bản gốc tự map phím theo mã phím Android mà tay cầm gửi. Tay cầm không theo chuẩn thì bị map sai (ví dụ A và B đảo, cần analog lệch trục).

**Thiết kế.**
1. **Lớp đổi phím** (mã mới, viết trong một DLL riêng `AowVN.Runtime.dll`): đọc trạng thái tay cầm thô, tra bảng đổi phím rồi trả ra trạng thái đã sửa cho game.
2. **Điểm chèn**: chèn lời gọi lớp này tại chỗ game đọc trạng thái tay cầm mỗi khung hình (giả định quanh việc gọi `GamePad.GetState` hoặc hàm cập nhật input của `Game1`). Cần thao tác `goi_ham` (mục 3.6).
3. **Màn gán phím**: một menu trong game, mở từ phần Tùy chọn. Lần lượt hiện "Bấm nút A", "Bấm nút B"…, ghi lại mã phím thật, có nút "Đặt lại mặc định". Giao diện dùng khung và phông của game.
4. **Lưu cấu hình**: tệp `aowvn_gamepad.json` trong thư mục dữ liệu của game, mỗi tay cầm một bảng (nhận theo tên thiết bị).
5. **Android**: DLL mới phải được đóng vào gói cùng các DLL khác (mục 5).

**Rủi ro.** Đây là phần nặng nhất. Phải biết bản mobile xử lý input ở đâu, có lớp tay cầm riêng của Android hay không. Một số tay cầm báo cần analog như phím bấm. Chưa ước được khối lượng trước khi đọc mã.

**Kiểm thử.** Tối thiểu 3 loại tay cầm: một tay chuẩn Xbox/Android, một tay không thương hiệu, một tay Bluetooth giả lập bàn phím. Gán phím, chơi 10 phút, đóng mở game, kiểm cấu hình còn giữ.

### 4.5 Điểm 7: Màn nhập tên nông trại, thú cưng

**Phần chữ [ĐÃ LÀM, PR #17].**

| Khóa | Cũ | Mới | Lý do |
| --- | --- | --- | --- |
| `Strings/UI: Character_Farm` | Tên\nNông Trại | Tên\nTrại | Chữ gợi ý trong ô bị cắt còn "Tên Nô" trên Android |
| `Strings/UI: Character_FarmNameSuffix` | Trang trại | (trống) | Chữ đặt sau ô đọc thành "[tên] Trang trại", ngược với "Nông Trại {0}" ở mọi chỗ khác trong game |
| `Strings/StringsFromCSFiles: Event.cs.1236` | Đặt tên | Chọn một cái tên | Tiêu đề đặt tên thú cưng, sát bản gốc "Choose a name" |

**Phần bố cục [DỰ KIẾN].**
- **PC**: vá hàm đặt vị trí các ô trong `StardewValley.Menus.CharacterCustomization` (giả định tên `setUpPositions`):
  - Đưa nhãn "Nông Trại" ra **trước** ô tên, đúng trật tự tiếng Việt.
  - Nới rộng ô tên nông trại bằng ô "Tên".
  - Cần thao tác `goi_ham` để chạy hàm chỉnh vị trí sau hàm gốc.
- **Android**: hộp nhập màu xám có nút CANCEL/OK là **hộp nhập của hệ điều hành**, nên đổi chữ không làm nó hợp phong cách game hơn được. Hai hướng:
  1. **Đổi giao diện hộp** qua tài nguyên Android trong APK (tệp style/theme): nền màu gỗ của game, chữ nâu, nút ghi "Hủy"/"Xong". Ít rủi ro, không sửa mã game. Chỉ áp được nếu game dùng hộp thoại chuẩn của Android.
  2. **Thay bằng bàn phím trong game** (giống bàn phím của bản console): đẹp nhất nhưng nặng, phải vá chỗ game gọi hộp nhập.
- Đề xuất: làm hướng 1 trước, hướng 2 chỉ làm nếu đội test thấy vẫn lệch.

**Kiểm thử.** Nhập tên dài 12 ký tự có dấu ("Gió Đồng Nội") trên PC, trên Android màn 16:9 và màn 20:9. Xem không bị cắt, không đè lên ô khác. Đặt tên thú cưng ở sự kiện Marnie mang thú tới.

### 4.6 Điểm 4: Toast apkaward [Không làm]

Thông báo apkaward do trang APK Award chèn vào gói đóng gói lại. Bản Google Play và bản build hãng cấp không có thông báo này, nên khi đổi sang nguồn chính hãng thì điểm này tự hết. Không viết bản vá cho gói APK Award.

---

## 5. Quy trình Android cho bản build hãng cấp [DỰ KIẾN]

Chưa có bản build nên toàn bộ mục này chưa kiểm.

1. **Nhận diện cách đóng DLL trong APK.** Game Android viết bằng C# (MonoGame trên Xamarin/.NET). Tùy đời công cụ build, các DLL nằm theo một trong ba kiểu:
   - `assemblies/*.dll`, có thể nén LZ4 (đầu tệp `XALZ`): giải nén, vá, nén lại.
   - `assemblies/assemblies.blob` (đời .NET 6/7): cần công cụ tách và gộp blob.
   - `lib/<abi>/libassemblies.<abi>.blob.so` (đời .NET 8 trở lên): như trên, theo từng kiến trúc CPU.
   Công cụ sẽ tự nhận kiểu và báo nếu gặp kiểu chưa hỗ trợ.
2. **Vá DLL** bằng chính `GamePatcher` (cùng `patches.json`, có thể thêm mục riêng cho mobile).
3. **Thay tài nguyên**: tệp XNB trong `assets/Content/` (text Việt, phông có dấu, nhãn nút ngôn ngữ, tệp `.de-DE`). Phần ghép text và phông đã có ở `tools/build_apk_vi.py` và `tools/apk_font/`.
4. **Đóng gói lại**: nén lại APK, `zipalign -P 16 -f 4`.
5. **Ký**:
   - Ký bằng **khóa riêng của đội** (keystore tạo một lần, cất ngoài repo, không chia sẻ công khai).
   - APK ký khóa khác không cài đè được bản đang có. Phải gỡ bản cũ trước, nên **sao lưu save** trước (thư mục dữ liệu của game trên máy).
   - Nếu hãng dùng cơ chế phân phối build test riêng (bộ cài, kiểm chữ ký), hỏi hãng cách ký hợp lệ.
6. **Kiểm**: cài lên máy thật, chạy danh sách kiểm ở mục 6.

---

## 6. Quy trình PC (Steam/GOG)

1. Tìm thư mục game (Steam: `steamapps/common/Stardew Valley/`).
2. Chạy `GamePatcher kiem …` để xem mục nào khớp.
3. Chạy `GamePatcher va …` **trên bản game sạch**, rồi mới chép bản Việt hóa (do thứ tự ở mục 4.2).
4. Mở game kiểm theo mục 7.
5. Mỗi khi game cập nhật, Steam sẽ ghi đè tệp đã vá. Chạy lại công cụ. Nếu phiên bản game đổi, chạy `kiem` trước: mục bắt buộc không khớp thì công cụ dừng, không làm hỏng game.

---

## 7. Danh sách kiểm thử chung

| Hạng mục | PC | Android |
| --- | --- | --- |
| Mở game lần đầu ra tiếng Việt | ☐ | ☐ |
| Nhãn nút TIẾNG VIỆT / ENGLISH đúng, ENGLISH ra tiếng Anh | ☐ | ☐ |
| Nút Co-op hiện và vào được phòng | ☐ (vốn có) | ☐ |
| "Phụ Kiện" không tràn nút | ☐ | ☐ |
| Ô tên nông trại không bị cắt, đọc đúng trật tự | ☐ | ☐ |
| Đặt tên thú cưng hiển thị đúng | ☐ | ☐ |
| Gán phím tay cầm, giữ sau khi mở lại | — | ☐ |
| Lưu và tải save sau khi vá | ☐ | ☐ |
| `khoi-phuc` trả game về như cũ | ☐ | — |

Báo lỗi theo mẫu `source/KIT_TESTER/Mau_BaoLoi.md`, kèm `aowvn_va.log`.

---

## 8. Rủi ro

| Rủi ro | Mức | Cách giảm |
| --- | --- | --- |
| Tên lớp/hàm giả định sai | Cao, chắc chắn có | Mọi mục để `bat_buoc: false` tới khi đối chiếu; lệnh `kiem` báo trước |
| Bản mobile thiếu mã chơi mạng | Cao với điểm 1 | Đọc mã trước khi làm; không có thì báo không làm được |
| Chạy chép ngôn ngữ sau khi đã chép bản Việt | Trung bình | Ghi rõ thứ tự; sẽ thêm bước tự kiểm nội dung tệp |
| Ký lại APK làm mất save khi gỡ bản cũ | Trung bình | Sao lưu save trước khi gỡ |
| Game cập nhật làm lệch bản vá | Trung bình | `kiem` trước mỗi lần vá; khóa SHA256 phiên bản đã kiểm |
| Điều khoản của hãng về sửa build test | Chưa rõ | Hỏi hãng trước khi phát cho cả đội |

---

## 9. Việc cần để đi tiếp

1. `Stardew Valley.dll` bản PC (Steam hoặc GOG) của một người trong đội: để đối chiếu tên lớp/hàm, viết bản vá thật cho điểm 1, 2, 7 trên PC.
2. Bản build Android hãng cấp: để nhận kiểu đóng DLL, viết bản vá mobile (điểm 1, 5, 7) và quy trình đóng gói.
3. Ảnh nhãn nút TIẾNG VIỆT và ENGLISH theo phong cách game: đội vẽ, hoặc em vẽ thử từ nét chữ có sẵn khi có ảnh gốc.
4. Keystore riêng của đội cho bản Android.
5. Xác nhận với hãng về việc sửa và ký lại bản build test.

## 10. Tệp liên quan

- PR #17: sửa chữ màn tạo nhân vật.
- `tools/game_patcher/`: công cụ vá và bộ kiểm.
- `tools/build_apk_vi.py`, `tools/apk_font/`: ghép text và phông vào APK (đội trước làm).
- Báo cáo cho đội Việt hóa: `kiem-tra-wiki/bao_cao_doi_viet_hoa/SUA_MENU_GAME_1612.md` trong thư mục dự án.

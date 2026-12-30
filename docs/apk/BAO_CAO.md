# Báo cáo ghép APK 1.6.15.3 ← source RC2 (08/12/2026)

| Mục | Số |
| --- | --- |
| File nguồn cơ sở | 238 |
| File ghép được (XNB chuỗi) | 189 |
| File Data/* kiểu riêng, để nguyên | 49 |
| Key APK / key nguồn (trong 189 file) | 14.722 / 14.720 |
| Chuỗi thay bằng bản Việt | 13.359 |
| Chuỗi giống hệt EN (tên riêng, số, chưa dịch) | 1.361 |
| Key lệch | 2 (chỉ có ở APK, nguồn không có) |

## Key lệch (không đoán, giữ EN)
- `Strings/UI: mobile_options_auto_attack` = "Auto Attack"
- `Strings/UI: question_auto_attack` = "The mines are a dangerous place…" (khóa riêng bản Android, nguồn PC 1.6.16 không có; cần bản dịch của sếp)

## Phát hiện lỗi nguồn (không sửa, chờ sếp quyết)
1. 8 chuỗi bắt đầu bằng `$e#` (thứ tự đoạn bị đảo, mất `#` trước `$e`): Festivals summer11 Emily_spouse_y2 + Abigail_y2, summer28 Emily_spouse_y2, winter25 Shane_y2, winter8 Abigail_y2 + Haley_y2, Strings/1_6_Strings DesertFestival_Abigail + DesertFestival_Shane_marriage.
2. `Strings/UI: PondQuery_StatusRequestPending_Rude2_Female` có chữ `ỽ` ("Suỽt"), có thể là `ỵ`.
3. 57 chuỗi tiếng Việt trong trường kỹ thuật (đã bị loại khỏi APK): ConcessionTastes LovedTags (40), FarmAnimals AnimalIds (13), Buildings BuildingToUpgrade (2), Trinkets IgnoreLocations (1), MonsterSlayerQuests Targets (1). Dịch các trường này sẽ làm hỏng tham chiếu.
4. Lệch token so với EN APK: 1.490 mục (hầu hết là `^` do chuyển `${nam^nữ}$` sang xưng hô Việt, hợp lệ). Chi tiết `lech_token_vs_EN_APK.json`.
5. Credits chứa `ő ı ş`: font dùng glyph thay thế (ö, i không chấm, s).

## Chưa làm / rủi ro
- Chưa chạy trên máy thật. Glyph tiếng Việt sinh tự động, chưa ai nhìn trong game.
- `Fonts/tinyFont.xnb` chưa thêm chữ Việt (phong cách vẽ tay, cần xử lý riêng).
- `LooseSprites/font_bold`, `font_colored` (SpriteText: bong bóng thoại, vài tiêu đề menu) chưa kiểm; nhiều khả năng thiếu dấu Việt.
- Còn 49 XNB Data/* kiểu riêng chưa đối chiếu với 1.6.16 (cần DLL).

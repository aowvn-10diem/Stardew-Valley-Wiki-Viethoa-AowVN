# Bộ text Stardew Valley Wiki bản Việt hóa (dành cho đội dịch)

Xuất ngày 11/12/2026 bởi AowVN, từ bản export wiki gốc ngày 09/12/2026 (MediaWiki 1.43.12, {{TRANG}} trang bài viết).
Đây là bộ **đầy đủ** chuỗi cần dịch của wiki: {{TONG_DOAN}} chuỗi không trùng, khoảng {{TONG_TU}} từ tiếng Anh.

## 1. Bối cảnh

- **Stardew Valley Wiki** (stardewvalleywiki.com) là wiki cộng đồng tiếng Anh về game Stardew Valley: cây trồng, cá, dân làng, quà tặng, công thức, hầm mỏ, lễ hội, nhiệm vụ… Người chơi dùng nó để **tra cứu**.
- AowVN làm bản wiki **tiếng Việt phi thương mại**, đặt trên web tĩnh. Bản dịch của đội sẽ được ghép tự động vào wikitext gốc rồi dựng thành trang. Giao diện là giao diện pixel của riêng dự án.
- Giấy phép nội dung wiki gốc: **CC BY-NC-SA 3.0** (được dịch và chia sẻ, phải ghi nguồn, không thương mại, bản dịch giữ cùng giấy phép). Khác với bộ text game (nội bộ), text wiki trong gói này không bí mật, nhưng **vẫn chỉ gửi trong đội dịch** để tránh lẫn phiên bản.
- Quy tắc dự án: **game và wiki dùng chung thuật ngữ**. Tên vật phẩm, địa danh, công trình, quái vật phải đúng với bản game đã chốt (sheet `ThuatNgu_GameWiki`). Đội dịch **không tự chốt thuật ngữ riêng cho wiki**: gặp tên chưa có trong bảng thì đánh `CAN_HOI`.

## 2. Trong gói có gì

| File | Nội dung |
| --- | --- |
| `BoText_StardewWiki_VI.xlsx` | File làm việc chính (Excel, LibreOffice, Google Sheets đều mở được) |
| `csv/*.csv` | Cùng dữ liệu, mỗi sheet một CSV (UTF-8 có BOM) |
| `README.md` | Tài liệu này |
| `SHA256SUMS.txt` | Mã kiểm tra file |

| Sheet | Nội dung | Dòng | Số từ EN |
| --- | --- | --- | --- |
| `N1_NoiDung` | Đoạn văn, mục danh sách, nội dung phần thu gọn | {{N1_NoiDung_DOAN}} | {{N1_NoiDung_TU}} |
| `N2_Bang` | Ô trong bảng (nhãn, mô tả, ghi chú) | {{N2_Bang_DOAN}} | {{N2_Bang_TU}} |
| `N3_ThoaiSuKien` | Lời thoại nhân vật, lựa chọn trả lời, sự kiện tim. Có gợi ý lấy từ game | {{N3_ThoaiSuKien_DOAN}} | {{N3_ThoaiSuKien_TU}} |
| `N4_TieuDe` | Tiêu đề mục | {{N4_TieuDe_DOAN}} | {{N4_TieuDe_TU}} |
| `N5_TheThongTin` | Trường chữ trong hộp thông tin bên phải | {{N5_TheThongTin_DOAN}} | {{N5_TheThongTin_TU}} |
| `N7_NhanGiaoDien` | Nhãn tiêu đề cột/hàng (nhập vào bảng nhãn riêng, ghép khi dựng trang) sinh ra từ mẫu bảng (Image, Name, Sell Price, Mon…Sun…) | {{N7_DOAN}} | |
| `01_TongQuan_Trang` | {{TRANG}} trang xếp theo độ quan trọng (số từ), kèm mức ưu tiên | | |
| `ThuatNgu_GameWiki` | {{THUAT_NGU}} thuật ngữ đã dùng trong game (bản Việt đang dùng, bản Notion, trạng thái) | | |
| `MaGiuCho` | Giải thích các mã giữ chỗ ⟦…⟧ kèm ví dụ | | |

## 3. Mức ưu tiên (cột `uu_tien`)

Trang được xếp hạng theo số từ. Các hàng trong sheet đã sắp theo thứ tự nên dịch từ trên xuống.

| Mức | Gồm | Số từ EN |
| --- | --- | --- |
| **P1** | 100 trang đầu (dân làng, cây trồng, cá, nhiệm vụ, thư…) | {{P1_TU}} |
| **P2** | 300 trang tiếp theo | {{P2_TU}} |
| **P3** | các trang còn lại | {{P3_TU}} |

Một chuỗi xuất hiện ở nhiều trang chỉ có **một dòng** (cột `so_trang`, `so_lan` cho biết xuất hiện bao nhiêu nơi). Dịch một lần là áp cho tất cả.

## 4. Cách làm việc (đọc kỹ)

1. **Chỉ điền 4 cột tô vàng**: `vi_moi`, `trang_thai_moi`, `nguoi_dich`, `ghi_chu_doi_dich`.
2. **Không sửa** cột `id`, `en`, `loai`, `trang`… Công cụ nhập ngược dùng `id` và `en` để kiểm tra; sửa là dòng bị bỏ qua.
3. `trang_thai_moi`: `DA_DICH` (đã dịch), `DA_LAY_TU_GAME` (dùng lại bản trong game, xem mục 7), `GIU_NGUYEN` (tên riêng/số/ký hiệu, để nguyên tiếng Anh, `vi_moi` để trống), `CAN_HOI` (có thắc mắc, ghi vào `ghi_chu_doi_dich`).
4. Không thêm, xóa, đổi thứ tự dòng. Được lọc, sắp xếp, ẩn cột.
5. Chia việc theo sheet hoặc theo cột `trang` (nên giao theo trang để một người nắm trọn ngữ cảnh của trang đó).
6. Mỗi người trả lại đúng file đã nhận (XLSX hoặc CSV), giữ nguyên cột.

### Ý nghĩa cột

| Cột | Ý nghĩa |
| --- | --- |
| `id` | Mã duy nhất của chuỗi |
| `uu_tien` | P1 đến P3 |
| `trang`, `muc` | Trang (và mục) nơi chuỗi **xuất hiện đầu tiên**. Mở trang wiki gốc để xem ngữ cảnh thật |
| `loai`, `mo_ta_loai` | Kiểu chuỗi: đoạn văn, ô bảng, lời thoại, tiêu đề… |
| `so_trang`, `so_lan` | Số trang và số lần chuỗi này xuất hiện |
| `cau_truoc_EN`, `cau_sau_EN` | Chuỗi liền trước/sau trong trang, để nắm mạch |
| `en` | Bản gốc tiếng Anh (cần dịch) |
| `ma_giu_cho_nghia` | Mỗi mã ⟦…⟧ trong `en` đại diện cho cái gì (xem mục 5) |
| `thuat_ngu_gap` | Thuật ngữ game xuất hiện trong câu và bản Việt đã chốt. **Dùng đúng.** Máy tìm theo chữ nên có thể thừa hoặc thiếu |
| `goi_y_tu_game`, `nguon_game` | Với lời thoại: câu tương ứng trong game (đã bỏ mã điều khiển của game) |
| `vi_hien_tai` | Luôn trống ở lượt dịch đầu |
| `so_tu_en`, `so_ky_tu_en` | Độ dài. Nên giữ bản Việt không dài hơn quá nhiều (ô bảng, tiêu đề, hộp thông tin có chỗ hẹp) |

## 5. Mã giữ chỗ ⟦…⟧ (quan trọng nhất)

Wikitext có nhiều markup (in đậm, liên kết, mẫu `{{…}}`). Để bạn chỉ dịch chữ, markup đã được thay bằng mã:

- **`⟦1⟧chữ⟦/1⟧`** là một cặp: in đậm, in nghiêng, **liên kết** `[[Trang|chữ hiển thị]]`… **Dịch phần chữ ở giữa, giữ cặp mã.** Với liên kết, bạn dịch chữ hiển thị; trang đích hệ thống tự giữ nguyên.
- **`⟦2/⟧`** là một khối không dịch được: mẫu `{{Price|100}}`, ảnh, `<br>`, ký tự đặc biệt. **Giữ nguyên, đặt ở vị trí hợp lý trong câu.** Không tự gõ `{{…}}`.
- Số trong mã chỉ là số thứ tự trong câu. Được đổi chỗ mã cho đúng trật tự câu tiếng Việt, nhưng **phải đủ mã như bản gốc**, không thừa, không thiếu, cặp mở/đóng không lồng sai.
- Cột `ma_giu_cho_nghia` cho biết mỗi mã là gì, ví dụ `⟦1⟧=[[Pelican Town|; ⟦/1⟧=]]; ⟦2/⟧={{Price|1200}}`.

Ví dụ:
`⟦1⟧Strawberry⟦/1⟧ seeds can be bought for ⟦2/⟧.` → `Hạt giống ⟦1⟧dâu tây⟦/1⟧ có thể mua với giá ⟦2/⟧.`

Dòng nào mất/thừa mã sẽ **bị công cụ nhập từ chối** (không làm hỏng trang, nhưng dòng đó phải sửa lại).

## 6. Nguyên tắc dịch cho wiki

- **Giọng**: wiki là tài liệu tra cứu: **rõ ràng, chính xác, trung tính, dễ quét mắt**. Câu ngắn. Không văn hoa, không thêm ý, không bỏ ý. Khác với lời thoại trong game (giọng nhân vật).
- **Con số, điều kiện, đơn vị phải giữ chính xác** (giá, ngày, giờ, tỷ lệ, tên mùa). Dịch sai một con số là hỏng thông tin.
- **Thuật ngữ**: tên vật phẩm, địa danh, công trình, quái vật, nhiệm vụ… **theo bảng `ThuatNgu_GameWiki`** (nguồn chân lý là bản game đã chốt). Tên nhân vật giữ nguyên. Cùng một thuật ngữ phải dịch giống nhau xuyên suốt mọi trang.
- **Nhất quán hơn sáng tạo**: đã dịch một cách thì giữ. Muốn đổi, báo AowVN để sửa bảng thuật ngữ trước.
- Tiêu đề mục: ngắn, danh từ hóa, giống nhau cho cùng một ý (ví dụ mọi mục "Gifts" cùng một bản dịch). Tiêu đề không dài hơn bản gốc nhiều.
- Nhãn trong bảng và hộp thông tin (sheet N2, N5, N7): dịch ngắn gọn, vì chỗ hẹp.
- Tên trang (tiêu đề trang) và tên ảnh **không nằm trong gói này**, đừng bận tâm.
- Không dịch chữ trong khối mã giữ chỗ. Không thêm emoji, không thêm chú thích của người dịch vào `vi_moi` (đặt vào `ghi_chu_doi_dich`).

### Quy ước đã chốt (AowVN, 11/12/2026). Gặp ca lạ không có trong quy ước thì đánh `CAN_HOI`

| Vấn đề | Quy ước |
| --- | --- |
| **Cách viết ngày** | Chuẩn chung game + wiki (sếp chốt 15/12/2026, giống game): `Spring 15, Year 1` → **`Ngày 15 Mùa Xuân, Năm thứ 1`**; `Spring 15` → **`Ngày 15 Mùa Xuân`** (giữa câu viết thường: "vào ngày 15 Mùa Xuân"); `Year 2` → `Năm thứ 2`. Tên mùa theo game: Mùa Xuân, Mùa Hè, Mùa Thu, Mùa Đông. Khoảng/nhiều ngày: `Spring 15–17` → `Ngày 15–17 Mùa Xuân`, `Fall 9 and 23` → `Ngày 9 và 23 Mùa Thu`. Bỏ cách cũ "Mùa Xuân thứ 15". |
| **Xưng hô với người chơi** | Lời dẫn của wiki, giao diện, thông báo, mô tả vật phẩm, TV, thư không của nhân vật thân: **`bạn`** (sếp chốt 30/12/2026, thay `anh/chị`). Câu hướng dẫn nên bỏ chủ ngữ khi tự nhiên. Chỉ giữ `anh/chị` trong lời thoại, thư của nhân vật xưng "em" (Abigail, Haley, Maru, Alex, Emily, Leah, Penny, Jas, Leo) và câu người chơi tự xưng khi đáp họ, đúng bảng xưng hô ở `docs/chuan_van_phong/CHUAN_SVANI31.md` |
| **Lịch sử phiên bản** | Chỉ dịch **phiên bản mới nhất**, các phiên bản trước đã bị xóa khỏi bản wiki tiếng Việt (nên không có trong gói). Ghi chú lịch sử nhỏ trong từng trang (khung `history`) cũng không đưa vào gói |

## 7. Lời thoại nhân vật (sheet N3)

- Wiki trích nhiều câu thoại của dân làng (quà tặng, sự kiện tim). **{{GOI_Y_GAME}} dòng** khớp với một câu trong game; bản Việt của game nằm ở cột `goi_y_tu_game` (đã bỏ mã điều khiển của game, `${anh^chị}$` hiện thành "anh/chị", giữ nguyên như vậy).
- Có gợi ý: **dùng lại** (sửa nhẹ cho khớp mã giữ chỗ nếu cần; **giữ nguyên "anh/chị"**) và đặt `DA_LAY_TU_GAME`. Như vậy câu thoại trên wiki và trong game giống hệt nhau. Nếu thấy bản game sai, vẫn dịch bản đúng, ghi `ghi_chu_doi_dich` để AowVN sửa game.
- Không có gợi ý: tự dịch theo giọng nhân vật (xem sheet NhanVat trong bộ text game, nếu AowVN cung cấp). Câu ngắn, tự nhiên, không sáo ngữ dịch máy.
- Dòng `param:heart event.details` là diễn biến cảnh (kịch bản), `heart event.trigger` là điều kiện (giữ chính xác).

## 8. Nghiệm thu

AowVN kiểm mẫu ngẫu nhiên mỗi lô theo 4 tiêu chí: **đúng ý và đúng số liệu · mã giữ chỗ đủ · thuật ngữ đúng bảng · tiếng Việt tự nhiên**. Dòng sai số liệu hoặc sai thuật ngữ trả lại sửa. Nên tự soát: lọc cột `thuat_ngu_gap` và kiểm lại cột `vi_moi`.

## 9. Trả bài

- Trả lại file XLSX/CSV đã điền, **giữ nguyên tên sheet và cột**. Ghi tên người dịch ở `nguoi_dich`.
- AowVN nhập ngược bằng công cụ `import_wiki_dich.py` (có kiểm: `id` + `en` phải khớp, mã giữ chỗ phải đủ), rồi ghép vào wikitext và dựng thử trang để kiểm tra hiển thị.
- Gửi theo lô nhỏ (vài trăm đến vài nghìn dòng) để AowVN soát sớm, tránh dịch cả bộ rồi mới phát hiện sai quy ước.

## 10. Ngoài phạm vi gói này

- Tên trang, tên ảnh, chữ trong ảnh, giao diện/menu của trang web mới (AowVN làm riêng).
- Nhãn trong khung `Template:` ngoài danh sách N7 (nếu phát hiện thêm sẽ bổ sung).
- Trang thảo luận, trang người dùng, trang trợ giúp của wiki gốc.

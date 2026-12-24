# Quy trình đồng bộ text game, wiki và mod

Tài liệu cho đội Claude và đội Việt hóa của dự án Stardew Valley. Cập nhật 2026-12-16.

Quy ước gốc: **text game V4 là chuẩn**. Wiki (sv.aow.vn) và bản dịch mod dùng đúng tên vật phẩm, NPC, địa điểm, nhiệm vụ như trong game.

## 1. Bản đồ repo

Repo `aowvn-10diem/Stardew-Valley-Wiki-Viethoa-AowVN` (công khai) có hai nhánh chính:

| Nhánh | Chứa | Ghi chú |
|---|---|---|
| `claude/project-thread-xi5cml` (mặc định) | wiki (`wiki/`), site, `mods/`, luồng đồng bộ (`tools/dong_bo`, `tools/mods`) | Đổi nhánh này thì sv.aow.vn tự dựng lại |
| `claude/project-thread-rdbzhu` | text game V4 (`source/`), công cụ APK/XNB, trích text (`tools/text_export`), nhận bản mới (`tools/ban_moi`) | Nhánh text game chuẩn |

Đổi tên nhánh text game chuẩn: đặt biến repo `GAME_BRANCH` (Settings → Secrets and variables → Actions → Variables). Đổi nhánh wiki: biến `WIKI_BRANCH`.

**Không bao giờ commit** tệp game (APK, XAPK, IPA, XNB, DLL, romfs) hay bản trích tiếng Anh mới vào repo. Repo công khai. Chỉ commit text tiếng Việt, công cụ, và báo cáo chỉ có số liệu.

## 2. Luồng tự đồng bộ game → wiki (tên và câu)

**Quy tắc (sếp chốt 17/12/2026): wiki luôn theo text game, tự làm, tự gộp.** Game đổi thì luồng tự sửa wiki và tự merge khi kiểm tra đạt, không chờ người duyệt. Chỉ khi có xung đột không tự giải được mới để lại issue.

Tệp: `.github/workflows/dong-bo-game-wiki.yml` (nhánh wiki), `.github/workflows/bao-dong-bo.yml` (nhánh text game), `tools/dong_bo/`.

### Khi nào chạy

- Có commit đổi `source/` trên nhánh text game chuẩn → `bao-dong-bo.yml` gọi luồng đồng bộ ngay.
- Đổi `wiki/i18n/**` trên nhánh wiki, hoặc mở PR sửa wiki.
- Mỗi ngày 08:00 giờ Việt Nam.
- Chạy tay: tab Actions → "Dong bo ten game va wiki" → Run workflow (có thể nhập `game_ref` là nhánh hoặc commit text game).

### Làm gì

1. `dong_bo_cau.py` đồng bộ **câu**: ghép từng chuỗi game với bản tiếng Anh đi kèm (`*.es-ES.json`), tách theo dấu ngắt hộp thoại (`#$b#`, `#$e#`, `#`), bỏ mã chân dung, đổi `${anh^chị}$` thành "anh/chị" và `@` thành "[Tên người chơi]". Mục bộ nhớ dịch wiki nào có câu tiếng Anh trùng khít câu game (từ 3 chữ trở lên), hoặc là nhiều hộp thoại liền nhau của game ghép lại, thì bản dịch wiki được đặt đúng bằng câu game. Một câu tiếng Anh có nhiều bản Việt trong game: chọn bản của tệp mang tên nhân vật trùng trang wiki; vẫn không chọn được thì ghi xung đột (`xung_dot_cau.csv`), không sửa. Mục cố ý khác game: thêm mã vào `wiki/dong_bo/ngoai_le_cau.json`.
2. `ten_game.py` dựng bảng tên từ `source/` (khoảng 2.170 tên: vật phẩm, nội thất, NPC, quái, mũ, giày, bó Trung tâm, phù phép, nhiệm vụ...). So với ảnh chụp lần trước `wiki/dong_bo/ten_game.json`.
3. Tên nào đổi chữ Việt trong game → `kiem_lech.py` tìm chữ cũ trong wiki và thay bằng chữ mới. Chỉ thay khi câu tiếng Anh của mục đó có đúng tên tiếng Anh ấy, đúng ranh giới từ, và chữ cũ không nằm trong một tên dài hơn ("Súp Cá Hồi" không bị đụng khi đổi "Cá Hồi"). Tên cũ mà vẫn là tên game của mục khác cùng chữ tiếng Anh (vd "Golem Hoang Dã") thì không lan. Chỗ không chắc ghi vào `can_xem.csv`.
4. Quét lệch: mục wiki có tên tiếng Anh của game trong câu gốc nhưng bản dịch không có tên Việt của game.
5. Kết quả:
   - Có chỗ wiki được thay → `kiem_truoc_merge.py` kiểm (JSON đọc được; mục đổi không rỗng, giữ đủ mã ⟦n⟧, không còn mã game thô) và không có lệch tên mới → đẩy nhánh `dong-bo/tu-dong`, mở PR vào nhánh wiki rồi **tự merge**, sau đó gọi `site.yml` dựng lại sv.aow.vn (commit của Actions không tự kích hoạt workflow khác nên phải gọi tay). Không mở được PR thì đẩy thẳng vào nhánh wiki.
   - Kiểm tra không đạt → để PR mở, không merge, ghi vào issue.
   - Còn lệch tên MỚI, xung đột câu, hoặc PR chưa đạt → mở (hoặc cập nhật) issue **"[Đồng bộ] Wiki lệch tên game"**. Hết việc thì issue tự đóng.
   - PR sửa wiki tạo ra lệch tên mới → PR bị đánh trượt kiểm tra.
   - Báo cáo đầy đủ ở artifact `bao-cao-dong-bo` của lần chạy (`cau/bao_cao.md`, `cau/sua_cau.csv`, `cau/xung_dot_cau.csv`, `bao_cao.md`, `sua_wiki.csv`, `can_xem.csv`, `lech_moi.csv`, `lech_tat_ca.csv`).

Đợt đầu (17/12/2026): đưa wiki khớp các câu đã sửa ở phần 1–4 và mọi câu wiki trích từ game: 951 câu. Còn 13 câu xung đột, đều do chính game có nhiều bản dịch cho cùng một câu tiếng Anh (vd thoại vợ chồng chung và thoại riêng của Abigail); đội game thống nhất câu thì lần chạy sau wiki tự theo.

### Mốc ban đầu

Lần quét đầu (2026-12-16, text game `rdbzhu@4eb6023`) có **185 chỗ lệch**, đã ghi vào `wiki/dong_bo/ngoai_le.json` làm mốc để luồng chỉ báo lệch mới. 185 chỗ này **chưa được xử lý**, một số là có chủ đích (link theo ngữ cảnh). Lớn nhất:

| Tên tiếng Anh | Game V4 | Wiki đang viết | Số chỗ |
|---|---|---|---|
| Danger In The Deep | Nguy Hiểm Trong Vực Sâu | Hiểm Nguy Dưới Lòng Đất | 37 |
| Governor | Ngài Thủ Hiến | Thống đốc | 15 |
| Slime | Chất Nhờn | Slime (giữ tiếng Anh) | 14 |
| Angler | Cá Cần Câu (tên cá) | nhiều chỗ là nghề Angler ("Ngư Phủ"), không phải cá: lệch giả | 10 |
| Aquatic Overpopulation | Bùng Nổ Thủy Sinh | Bùng Nổ Sinh Vật Biển | 5 |

Còn lại: tên tranh (Checkers, Abstract...), tên nhiệm vụ (Skull Cavern Invasion, Robin's Resource Rush...). Danh sách đủ: `lech_tat_ca.csv` trong artifact mỗi lần chạy.

Xử lý một chỗ: sửa wiki theo tên game, hoặc nếu chỗ đó có chủ đích thì để nguyên. Chỗ nào hết lệch, lần chạy sau tự gỡ khỏi `ngoai_le.json`.

Trong game có 5 tên tiếng Anh mang 2 tên Việt (Skeleton, Sloth Skeleton L/M/R, Large Egg: "Trứng Trắng Lớn"/"Trứng Nâu Lớn"). Luồng bỏ qua các tên này; đội game nên xem lại.

### Chạy tay trên máy

```bash
# ở thư mục repo, nhánh wiki; text game ở ../game/source
python3 -I tools/dong_bo/kiem_lech.py --source ../game/source --i18n wiki/i18n \
  --snapshot wiki/dong_bo/ten_game.json --ngoai-le wiki/dong_bo/ngoai_le.json --ra /tmp/bao_cao_dong_bo
# thêm --ghi để ghi thay đổi vào wiki và cập nhật ảnh chụp
python3 -I tools/dong_bo/dong_bo_cau.py --source ../game/source --i18n wiki/i18n \
  --ngoai-le wiki/dong_bo/ngoai_le_cau.json --ra /tmp/bao_cao_cau   # thêm --ghi để ghi
python3 -I tools/dong_bo/kiem_truoc_merge.py --i18n wiki/i18n --goc HEAD
```

Không tốn token, không cần mạng, cả ba chạy dưới 30 giây.

### Cài đặt tùy chọn

- Cho Actions tự mở PR: Settings → Actions → General → Workflow permissions → bật **Allow GitHub Actions to create and approve pull requests**. Không bật thì luồng đẩy thẳng thay đổi đã kiểm vào nhánh wiki (vẫn có commit để lần lại) và ghi cảnh báo.
- PR do Actions mở không tự chạy các kiểm tra khác (giới hạn của GitHub), nên luồng tự kiểm bằng `kiem_truoc_merge.py` và quét lệch tên trước khi merge. Site dựng lại sau merge; lỗi dựng site hiện ở lần chạy `site.yml`.

## 3. Nhận bản game mới (PC, iOS, Android, Switch)

Tệp: `tools/ban_moi/trich_text.py`, `tools/ban_moi/so_sanh.py` (nhánh text game). Hướng dẫn ngắn: `docs/ban-moi/README.md` ở nhánh đó.

### Tự báo khi bản Switch có phiên bản mới

`.github/workflows/bao-ban-moi-switch.yml` chạy 08:20 giờ VN mỗi ngày, đọc blog stardewvalley.net, thông báo của tác giả trên Steam và bài theo dõi bản cập nhật Switch của Perfectly Nintendo. Có tin mới thì mở issue nhãn `ban-moi`, mỗi tin một lần. Luồng chỉ đọc chữ, không tải tệp game. Số phiên bản chính xác thì mở trang Console Version History trên wiki để xem (wiki chặn máy tự động nên luồng không đọc).

### Sếp đưa bản mới vào đâu

Một trong các cách (không đưa lên GitHub):

- Thư mục chung của dự án Stardew Valley: `/mnt/project-files/ban-game/<phiên bản>/{pc,android,ios,switch}/`
- Gửi tệp trong chat của dự án, hoặc link Pixeldrain/Google Drive.

Mỗi nền tảng nhận:

| Nền tảng | Đưa gì |
|---|---|
| Android | `.apk` / `.xapk` / `.apks` (cả APK lồng trong XAPK) |
| iOS | `.ipa` |
| PC | thư mục cài game (có `Content/` và `Stardew Valley.dll`) hoặc nén zip |
| Switch | thư mục **romfs đã trích sẵn** từ máy của sếp (có `Content/`). Đội không hướng dẫn giải mã và không nhận khóa máy. |

### Đội chạy thế nào

```bash
VER=1.6.16
BAN=/mnt/project-files/ban-game/$VER
RA=/tmp/ban_moi_$VER            # ngoài repo
# 1) trích text từng nền tảng (nền tảng nào có thì chạy nền tảng đó)
python3 -I tools/ban_moi/trich_text.py $BAN/android/*.apk  $RA/android --nen-tang android --phien-ban $VER
python3 -I tools/ban_moi/trich_text.py $BAN/ios/*.ipa      $RA/ios     --nen-tang ios     --phien-ban $VER
python3 -I tools/ban_moi/trich_text.py $BAN/pc             $RA/pc      --nen-tang pc      --phien-ban $VER --game-pc $BAN/pc
python3 -I tools/ban_moi/trich_text.py $BAN/switch/romfs   $RA/switch  --nen-tang switch  --phien-ban $VER --game-pc $BAN/pc
# 2) so với source/ đang dịch
python3 -I tools/ban_moi/so_sanh.py --source source --phien-ban $VER --ra $RA/bao_cao \
  android=$RA/android ios=$RA/ios pc=$RA/pc switch=$RA/switch
# 3) commit báo cáo số liệu (không chứa văn bản game)
mkdir -p docs/ban-moi && cp $RA/bao_cao/BAO_CAO.md docs/ban-moi/$VER.md
```

Đọc tệp: Android/iOS (nén LZ4) đọc được ngay bằng Python, cần `pip install lz4`. Bản PC/Switch nén LZX, và các tệp `Data/*` kiểu riêng của game, cần .NET: thêm `--game-pc` trỏ tới bản PC (có `Stardew Valley.dll`, `StardewValley.GameData.dll`, `MonoGame.Framework.dll`), máy có dotnet SDK 8 và runtime 6. Script tự build `tools/text_export/xnb_dump`. Tài sản chưa đọc được ghi ở `chua_doc.txt`.

### Kết quả và bước tiếp

`so_sanh.py` ra:

- `BAO_CAO.md`: số chuỗi MỚI, ĐỔI, BỊ XÓA, tệp mới, khóa lệch giữa các nền tảng, theo từng tệp. Commit vào `docs/ban-moi/<phiên bản>.md`.
- `viec_can_dich.csv`: từng chuỗi cần làm (tệp, khóa, loại, nền tảng, EN cũ, EN mới, VI hiện tại, cột trống `vi_moi`). **Không commit**, gửi đội dịch qua thư mục chung.
- `khac_nen_tang.csv`: khóa chỉ có ở một số nền tảng, hoặc cùng khóa mà tiếng Anh khác nhau.

Sau đó:
1. Dịch các dòng MỚI/ĐỔI (hoặc dùng `tools/text_export/build_export.py` trên thư mục `en/` để ra bảng XLSX cho dịch giả, như đợt 1.6.15).
2. Ghi bản dịch vào `source/`, cập nhật `source/*.es-ES.json` bằng tiếng Anh mới (để lần sau so đúng mốc). Mở PR vào nhánh text game.
3. Merge vào nhánh text game → luồng đồng bộ ở mục 2 tự chạy, đưa tên và câu mới sang wiki rồi tự merge.

### Đã kiểm và chưa kiểm

- Đã thử trên bản giả: XAPK chứa APK lồng, IPA, tệp LZ4 kiểu Dictionary, tệp mới, khóa mới/đổi/xóa, tệp hỏng, lệch giữa 2 nền tảng. Kết quả đúng.
- **Chưa thử trên bản game thật** (chưa có bản mới) và chưa thử nhánh .NET cho LZX. Lần đầu có bản thật, đội cần chạy và soát `chua_doc.txt`.

## 4. Việt hóa mod

Tệp: `mods/`, `tools/mods/kiem_mod.py`, `.github/workflows/mods.yml`. Chi tiết: `mods/README.md`.

- Mỗi mod một thư mục `mods/<slug>/` sao từ `mods/_mau/`: `mod.json` (nguồn, quyền), `vi.json` (bản dịch), `trang_thai.json` (mã băm tiếng Anh đã dịch theo, không lưu tiếng Anh).
- Luồng `mods.yml` mỗi thứ Hai hỏi bản mới của mod trên GitHub/Nexus (Nexus cần secret `NEXUS_API_KEY`), báo câu thiếu, câu cũ, câu sai `{{token}}`, tên game không khớp V4, và mở issue "[Mod] Có việc Việt hóa mod cần làm".
- 5 mod đề xuất, **chưa chốt**, chưa tải hay dịch: Stardew Valley Expanded, Lookup Anything, Ridgeside Village, East Scarp, Sword & Sorcery (`mods/danh_sach.json`). Nguồn (Nexus ID, GitHub) để trống, điền từ trang mod chính thức khi chốt.

### Quyền tác giả

- Bản dịch mod là tác phẩm phái sinh. Phát hành cần tác giả cho phép (xem "Permissions and credits" trên Nexus). Ghi kết quả vào `mod.json > quyen`.
- Không đưa tệp của mod hay tiếng Anh gốc vào repo khi chưa được phép.
- Gói phát hành chỉ chứa `i18n/*.json`, ghi công và link tác giả, người chơi tải mod gốc từ trang tác giả.

## 5. Việc cho đội Claude khi nhận yêu cầu

| Yêu cầu | Làm |
|---|---|
| Sếp gửi bản game mới | Mục 3: trích, so sánh, commit `docs/ban-moi/<ver>.md`, gửi `viec_can_dich.csv` vào thư mục chung, báo sếp số chuỗi cần dịch |
| Sửa text game | Sửa `source/` trên nhánh claude/*, PR vào nhánh text game. Merge xong luồng đồng bộ tự chạy |
| Sửa wiki | PR vào nhánh wiki. Kiểm tra "Dong bo ten game va wiki" phải xanh. Câu wiki trích từ game thì sửa ở game, wiki tự theo |
| Issue "[Đồng bộ] Wiki lệch tên game" | Lệch tên: sửa wiki theo tên game, hoặc thêm mã vào `ngoai_le.json` nếu có chủ đích. Xung đột câu: thống nhất câu trong game, hoặc thêm mã vào `ngoai_le_cau.json`. PR chưa đạt: xem lỗi ở lần chạy, sửa rồi chạy lại |
| PR từ `dong-bo/tu-dong` còn mở | Kiểm tra chưa đạt nên luồng không tự merge. Xem lỗi, sửa, chạy lại workflow |
| Thêm mod | Mục 4, chỉ khi sếp chốt mod và tác giả cho phép |

## Thuật ngữ đã chốt

Bảng tên đã chốt và lý do từng tên: `docs/thuat_ngu/QUYET_DINH_THUAT_NGU.md`. Luật nằm trong `docs/thuat_ngu/quyet_dinh.py`; muốn đổi lại một tên, sửa luật rồi chạy `python3 docs/thuat_ngu/ap_dung.py game <thư mục source>` trên nhánh text game và `python3 docs/thuat_ngu/ap_dung.py wiki wiki/i18n` trên nhánh wiki.

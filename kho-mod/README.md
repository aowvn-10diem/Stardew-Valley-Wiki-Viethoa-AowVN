# Kho mod

Cơ sở dữ liệu mod Stardew Valley của AowVN, chạy ở <https://sv.aow.vn/mod/>. Trang và JSON đều là tệp tĩnh trên GitHub Pages, không tốn phí, không gọi AI. Kho **không chứa tệp mod nào**, chỉ có thông tin và liên kết tới trang của tác giả.

| Tệp | Việc |
|---|---|
| `xay_kho.py` | Ghép dữ liệu nguồn thành `api/v1/` và trang tra cứu |
| `tieng-viet.json` | Tên, mô tả, ghi chú tiếng Việt do AowVN viết. **Sửa chữ ở đây** |
| `ghep-tay.json` | Ghép tay bản dịch tiếng Việt với mod gốc khi máy không tự ghép được |
| `github_tep.py` | Tìm bản phát hành trên GitHub của mod trong kho, tính SHA-256 để game tải tự động |
| `trang/` | HTML, CSS, JS của trang tra cứu |
| `day_len.sh` | Thay thư mục `mod/` trong repo site, giữ nguyên phần wiki |
| `test_kho.py` | Kiểm thử bằng dữ liệu giả |

Workflow `kho-mod.yml` dựng lại lúc 03:30 hằng ngày (giờ Việt Nam) và mỗi khi thư mục này đổi trên nhánh chính. Nguồn không đổi thì không đẩy gì. Báo cáo của mỗi lần chạy (số liệu, bản dịch chưa ghép được) nằm ở trang tóm tắt của lần chạy đó.

## Thêm hoặc sửa tiếng Việt

Khóa của mod là `<trang>-<số>`, ví dụ `https://www.nexusmods.com/stardewvalley/mods/541` có khóa `nexus-541`.

```json
"nexus-541": {"ten_vi": "...", "mo_ta_vi": "...", "ghi_chu_vi": "...", "android": "can_thu"}
```

Trường nào không cần thì bỏ. `android` ghi đè nhãn máy suy ra, dùng khi đã chạy thử thật. Thuật ngữ theo chuẩn bản dịch game.

Trong `ghep-tay.json`, giá trị của mỗi trang bản dịch là khóa mod gốc, hoặc một trong các chữ sau:

| Giá trị | Nghĩa |
|---|---|
| `game` | Bản dịch cả game |
| `khong` | Mod gốc không còn trên các trang mod, hiện thành mục riêng |
| `mod` | Không phải bản dịch, tên có chữ "Vietnam" vì nội dung |
| `bo` | Không đưa vào kho |

Mod AowVN dịch trong `mods/<slug>/` tự hiện "Có bản dịch của AowVN" khi `mod.json` ghi `quyen.trang_thai` là `duoc_phep`.

## JSON v1

Gốc: `https://sv.aow.vn/mod/api/v1/`. Trường đã có không đổi tên, không đổi nghĩa; trường rỗng thì không ghi. Có thể có thêm trường mới, nên bên đọc phải bỏ qua trường lạ. Đổi không tương thích thì ra `v2` và giữ `v1`.

| Tệp | Nội dung |
|---|---|
| `tom-tat.json` | `phien_ban`, `ngay_nguon`, `smapi_pc`, `smapi_android` (bản trên Nexus), `smapi_android_aowvn` (bản gắn trong APK Việt hóa), số liệu, nguồn |
| `viet-hoa.json` | Các mod đã có bản dịch hoặc có giới thiệu tiếng Việt, theo mã mod viết thường |
| `id/<xx>.json` | Mọi mod, theo mã mod viết thường. `xx` là 2 ký tự hex đầu của SHA-1 (mã mod viết thường, UTF-8) |
| `muc-luc.json` | Danh sách gọn cho trang tra cứu. Mỗi mod là một mảng, tên cột ở `cot`, danh mục là chỉ số trong `danh_muc` |
| `trang/<nhóm>.json` | Chi tiết theo khóa. Nhóm là `nexus-<số chia 500>`, `curseforge-<số chia 200000>`, `moddrop-<số chia 200000>` (chia lấy phần nguyên) |

| `tai/<xx>.json` | Cách tải từng mod và mod phụ thuộc, `xx` tính như `id/` |
| `github.json` | Kết quả đã kiểm của `github_tep.py`, để lần dựng sau khỏi tải lại. Game không cần đọc |

**Cho menu MOD trong game:** lấy `UniqueID` trong `manifest.json` của mod, viết thường, rồi tra trong `viet-hoa.json` (tải một lần, dùng cho cả danh sách). Không thấy thì tra `id/<xx>.json`. Không có mạng hoặc không thấy mod thì dùng tên và mô tả trong manifest.

```json
"pathoschild.contentpatcher": {
  "k": "nexus-1915", "ten": "Content Patcher", "ten_vi": "...", "mo_ta_vi": "...", "ghi_chu_vi": "...",
  "ban": "2.9.1", "link": "https://...", "pc": "chay", "android": "co_tep",
  "ban_dich": [{"ten": "...", "tac_gia": "...", "ban": "...", "ngay": "2026-07-29", "link": "https://..."}]
}
```

`chinh` chỉ có ở mod phụ nằm chung trang với mod khác, giá trị là mã của mod chính.

**Cho phần tải mod trong game** (`tai/<xx>.json`):

```json
"a.mod": {
  "ten": "...", "k": "nexus-10", "link": "https://...",
  "tep": {"noi": "nexus", "mod": 10, "tep": 160463, "ten": "A Mod.zip", "co": 389967, "ban": "2.9.1", "smapi": "4.4.0",
          "co_ma": ["A.Mod"], "can": [["Pathoschild.ContentPatcher", "2.0.0"]]},
  "tep_android": {"...": "như tep, chỉ có khi Android phải dùng tệp khác"},
  "chua_duoc_android": true,
  "tu_dong": {"url": "https://github.com/...", "sha256": "...", "co": 1, "ban": "2.9.1", "smapi": "4.4.0", "co_ma": [], "can": []}
}
```

`tep` là tệp mới nhất chạy được với SMAPI hiện tại. `can` là các mod bắt buộc và bản tối thiểu, đã trừ mod nằm sẵn trong tệp (`co_ma`) và mod đi kèm SMAPI. `tu_dong` chỉ có khi tác giả phát hành trên GitHub và bản đó không cũ hơn trang mod; bên đọc phải kiểm `sha256` trước khi giải nén. Không có `tu_dong` thì chỉ được mở trang tải cho người chơi tự bấm: Nexus, CurseForge và ModDrop không cho công cụ tải thay người dùng miễn phí.

| `pc` | Nghĩa |
|---|---|
| `chay` | Danh sách SMAPI ghi chạy được |
| `ban_va` | Cần bản vá không chính thức (`ban_va` trong tệp chi tiết) |
| `thay_the` | Hỏng, nên dùng mod khác |
| `loi` | Hỏng trên bản game mới |
| `bo` | Tác giả ngừng, hoặc game đã có sẵn |
| `xnb` | Thay tệp game, ghi đè bản Việt hóa |
| `cu` | Không có trong danh sách SMAPI, chưa cập nhật từ trước game 1.6 |
| `chua_ro` | Không có đánh giá, đã cập nhật sau game 1.6 |

| `android` | Nghĩa |
|---|---|
| `co_tep` | Tác giả nhắc tới Android ở mục tải về |
| `de_chay` | Gói nội dung, yêu cầu không vượt SMAPI Android |
| `can_thu` | Có mã riêng, phiên bản SMAPI đủ |
| `chua_duoc` | Đòi SMAPI hoặc mod nền mới hơn bản gắn trong APK Việt hóa |
| `xnb`, `cu`, `chua_ro` | Như bên PC |

Nhãn Android tính theo SMAPI gắn trong APK Việt hóa (`SMAPI_ANDROID_AOWVN` ở đầu `xay_kho.py`, đổi khi APK đổi bản). Mod có `android_can_smapi_moi: true` thì không chạy với SMAPI Android tải trên Nexus.

Nhãn Android do máy suy ra từ manifest và lời tác giả, **không phải kết quả chạy thử**.

## Chạy tay

```bash
git clone --depth 1 --branch nightly https://github.com/Pathoschild/StardewModDataset.git /tmp/dl
git clone --depth 1 https://github.com/Pathoschild/SmapiCompatibilityList.git /tmp/tt
python3 -I kho-mod/xay_kho.py --du-lieu /tmp/dl --tuong-thich /tmp/tt --ra /tmp/mod --bao-cao /tmp/bao-cao.md
python3 -m unittest discover -s kho-mod -p "test_*.py"
```

`--ra` bị xóa rồi ghi lại từ đầu, đừng trỏ vào thư mục có thứ khác.

## Nguồn và giấy phép

- [StardewModDataset](https://github.com/Pathoschild/StardewModDataset) của Pathoschild, MIT hoặc CC BY-SA 4.0. Mô tả trang mod vẫn thuộc về tác giả mod, nên kho chỉ trích tối đa 180 ký tự kèm liên kết.
- [SMAPI compatibility list](https://github.com/Pathoschild/SmapiCompatibilityList), MIT, phần cũ CC BY-NC-SA 3.0. Kho chỉ lấy trạng thái, bản làm hỏng và liên kết bản vá.
- Bỏ mod 18+ và bản dịch sang ngôn ngữ khác.

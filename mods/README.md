# Việt hóa mod Stardew Valley

Mỗi mod một thư mục `mods/<slug>/`, sao từ `mods/_mau/`. Danh sách mod đề xuất ở `danh_sach.json` (chưa chốt, chưa tải hay dịch mod nào).

## Quyền tác giả (đọc trước khi làm)

- Bản dịch mod là tác phẩm phái sinh. Phát hành bản dịch (đưa lên repo công khai, Nexus, nhóm Facebook) cần tác giả mod cho phép, trừ khi giấy phép của mod đã cho phép rõ.
- Trên Nexus, xem mục **Permissions and credits** của trang mod: "Translation permission" có thể là cho phép, phải hỏi, hoặc cấm. Ghi kết quả vào `mod.json > quyen`.
- Không đưa tệp của mod (DLL, ảnh, map, tiếng Anh gốc) vào repo khi chưa được phép. Repo này công khai.
- Phát hành bản dịch dưới dạng gói chỉ chứa `i18n/<tệp>.json`, ghi công tác giả và link trang mod gốc, yêu cầu người chơi tải mod gốc từ trang của tác giả.
- `quyen.trang_thai`: `chua_xin` → `da_xin` → `duoc_phep` hoặc `khong_cho_phep`. Chỉ mod `duoc_phep` mới được `kiem_mod.py --dong-goi` xuất gói.

## Luồng tự động

`.github/workflows/mods.yml` chạy khi `mods/**` đổi, mỗi thứ Hai, hoặc chạy tay:
1. `tools/mods/kiem_mod.py --mang` hỏi bản mới của từng mod: GitHub (raw `i18n/default.json` nếu mod có repo) và Nexus (cần secret `NEXUS_API_KEY`, lấy ở trang tài khoản Nexus của sếp, mục API Key).
2. So với bản đang dịch: câu THIẾU (mới), CŨ (tiếng Anh đổi), THỪA (đã bỏ), sai `{{token}}` (lỗi), và tên vật phẩm/NPC của game không khớp tên Việt của text game V4.
3. Mở hoặc cập nhật issue "[Mod] Có việc Việt hóa mod cần làm"; tự đóng khi hết việc. PR sửa `mods/**` bị chặn nếu có câu sai `{{token}}`.

## Thêm một mod

```bash
cp -r mods/_mau mods/<slug>
# điền mods/<slug>/mod.json: tên, UniqueID, link trang mod, nexus_id hoặc github + duong_dan_i18n, quyền
# đặt tiếng Anh gốc ở ngoài repo, ví dụ ~/goc_mod/<slug>/default.json (lấy từ thư mục i18n của mod đã tải)
python3 -I tools/mods/kiem_mod.py --mods mods --ra /tmp/bao_cao_mod --goc ~/goc_mod --chi <slug>
# dịch các khóa THIẾU vào mods/<slug>/vi.json, chạy lại tới khi 0 lỗi, rồi chốt mốc:
python3 -I tools/mods/kiem_mod.py --mods mods --ra /tmp/bao_cao_mod --goc ~/goc_mod --chi <slug> --ghi
```

`--ghi` ghi `trang_thai.json` (mã băm tiếng Anh của câu đã dịch). Lần sau mod ra bản mới, câu nào tiếng Anh đổi sẽ hiện là CŨ.

## Đóng gói cho người chơi

```bash
python3 -I tools/mods/kiem_mod.py --mods mods --ra /tmp/bao_cao_mod --goc ~/goc_mod --dong-goi dist_mod
# dist_mod/<slug>/i18n/<ten_tep> -> chép vào Mods/<thư mục mod>/i18n/
```

Tên tệp (`mod.json > dong_goi.ten_tep`): SMAPI đọc `i18n/default.json`, và đọc thêm `i18n/<mã ngôn ngữ>.json` khi game đang ở ngôn ngữ đó. Bản Việt hóa AowVN hiện thay chỗ tiếng Anh, nên mặc định xuất `default.json` (ghi đè tiếng Anh của mod). Nếu đội game thêm ngôn ngữ riêng (ví dụ mã `vi`) thì đổi thành `vi.json`. Chốt với đội game trước khi phát hành.

Mod Content Patcher (mod nội dung lớn như SVE, Ridgeside, East Scarp) thường cũng để chữ trong `i18n/`. Mod nào để chữ trong `content.json` hoặc tệp JSON khác thì cần thêm bước trích riêng; ghi vào `mod.json` khi gặp.

# Nhận bản game mới

Quy trình đầy đủ (đồng bộ game ↔ wiki, nhận bản mới, mod): `docs/QUY_TRINH_DONG_BO.md` ở nhánh wiki `claude/project-thread-xi5cml`.

Tóm tắt:

1. Sếp đưa bản mới vào `/mnt/project-files/ban-game/<phiên bản>/{pc,android,ios,switch}/` của dự án Stardew Valley (hoặc gửi trong chat/link). Không đưa lên GitHub.
2. Trích text từng nền tảng ra thư mục ngoài repo:
   `python3 -I tools/ban_moi/trich_text.py <tệp hoặc thư mục> <ra> --nen-tang android|ios|pc|switch --phien-ban <ver> [--game-pc <bản PC>]`
   Android/iOS đọc bằng Python (`pip install lz4`). PC/Switch (LZX) và `Data/*` kiểu riêng cần `--game-pc` + dotnet SDK 8, runtime 6. Switch nhận romfs đã trích sẵn.
3. So với `source/`:
   `python3 -I tools/ban_moi/so_sanh.py --source source --phien-ban <ver> --ra <ra>/bao_cao android=<ra_android> ios=<ra_ios> ...`
4. Commit `BAO_CAO.md` vào `docs/ban-moi/<ver>.md` (chỉ số liệu). `viec_can_dich.csv` chứa tiếng Anh: gửi đội dịch qua thư mục chung, không commit.
5. Dịch, ghi vào `source/`, cập nhật `source/*.es-ES.json` bằng tiếng Anh mới, PR vào nhánh này. Merge xong `bao-dong-bo.yml` gọi luồng đồng bộ wiki.

Đã thử trên bản giả (XAPK, IPA, LZ4). Chưa thử trên bản game thật và nhánh .NET.

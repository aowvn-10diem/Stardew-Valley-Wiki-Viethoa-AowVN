# Xuất bộ text cho đội dịch / nhập ngược bản dịch

Một nguồn chân lý: `source/` (dùng chung cho bản PC và APK). Bộ công cụ này đọc tiếng Anh gốc thẳng từ XNB của game,
ghép với `source/`, xuất XLSX/CSV có ngữ cảnh cho đội dịch, rồi nhập bản dịch trả về vào lại `source/` có kiểm tra.

**Không commit**: DLL/XNB của game, thư mục dump tiếng Anh, file XLSX/CSV xuất ra (có văn bản gốc của game).
Chạy trong session cloud có bản game PC (`/mnt/project-files/pc-game/game/`), không chạy trên CI.

## Quy trình

```sh
GAME=/mnt/project-files/pc-game/game; W=/tmp/textexport; mkdir -p $W/out
# 1) Đọc 238 asset từ XNB bằng ContentManager của game (cần .NET SDK 8 + runtime 6; DLL nạp lúc chạy, không đóng gói)
find source -name '*.json' -not -path '*/KIT_TESTER/*' | grep -vE '\.[a-z]{2}-[A-Z]{2}\.json$' \
  | sed 's|^source/||; s|\.json$||; s|^Dialogue/|Characters/Dialogue/|' | sort > $W/assets.txt
GAME_DIR=$GAME dotnet build tools/text_export/xnb_dump -c Release -o $W/xnbdump
dotnet $W/xnbdump/XnbDump.dll $GAME $W/assets.txt $W/en_dump > $W/dump.log
# 2) Ghép EN/VI, tách đoạn, ngữ cảnh, trạng thái
python3 -I tools/text_export/build_export.py source $W/en_dump $W/dump.log $W/out
python3 -I tools/text_export/build_catalog.py source $W/en_dump $W/out
python3 -I tools/text_export/write_outputs.py $W/out source      # -> $W/out/pkg/{xlsx,csv}
# 3) Nhập bản dịch trả về (mặc định chỉ kiểm, thêm --ghi để ghi vào source/)
python3 -I tools/text_export/import_ban_dich.py source <file.xlsx|file.csv|thu_muc_csv> [--ghi] [--cho-lech-ma]
```

| Script | Việc |
| --- | --- |
| `xnb_dump/` | C# nhỏ: nạp `StardewValley.GameData.dll` + MonoGame của game, `ContentManager.Load<object>` từng asset (tự giải LZX), xuất JSON |
| `build_export.py` | Ghép theo file+key; tách thoại sự kiện/lễ hội theo đoạn trong ngoặc kép (kèm người nói từ `speak`/`textAboveHead`/`end dialogue`), tách bản ghi `Data/*` theo trường chữ; suy ngữ cảnh từ key; kiểm mã điều khiển, số trang, ký tự lạ, sáo ngữ, thuật ngữ sai; gán trạng thái |
| `build_catalog.py` | Bảng thuật ngữ từ data game (tên vật phẩm, quái, công trình, địa danh…) + Notion; phát hiện lệch Notion / nhiều biến thể; hồ sơ nhân vật |
| `notion_ref.py` | Xưng hô, giọng nhân vật, thuật ngữ chép từ wiki Notion (09/12/2026) |
| `file_context.py` | Mô tả bối cảnh từng file |
| `write_outputs.py` | Ghi XLSX (20 sheet) + CSV |
| `import_ban_dich.py` | Nhập `vi_moi`: guard `vi_hien_tai` phải khớp `source/`, kiểm mã EN vs VI, ghép đoạn về vị trí, chỉ ghi file có thay đổi, giữ định dạng JSON gốc (indent 2) |

Đã thử khứ hồi: nhập lại toàn bộ `vi_hien_tai` không làm đổi byte nào của `source/`; sửa thử 35 chuỗi chỉ đổi đúng 35 dòng.

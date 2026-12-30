# Wiki Stardew Valley việt hóa

Xem `NOTICE.md` về nguồn và giấy phép (CC BY-NC-SA 3.0).

## Cấu trúc

| Đường dẫn | Nội dung |
| --- | --- |
| `raw/` | Bản xuất wikitext gốc (bất biến) + SHA256 |
| `tools/wikiseg.py` | Tách chuỗi cần dịch khỏi wikitext và ghép bản dịch trở lại không vỡ markup |
| `tools/wiki_cli.py` | `extract`: tách toàn bộ wiki, gộp chuỗi trùng, ghi `i18n/tm/` và `i18n/stats.json` |
| `tools/roundtrip_test.py` | Kiểm thử ghép lại trên mọi trang (chạy trong CI) |
| `tools/translatable_params.json` | Tham số template được trích để dịch (danh sách bảo thủ) |
| `i18n/tm/<aa>.json` | Bộ nhớ dịch: `{id: {src, vi, status, kind, n, pages}}`, chia 256 file theo 2 ký tự đầu của ID |

## Cách hoạt động

1. Mỗi dòng chữ của wikitext (thân bài, tiêu đề, ô bảng, mục danh sách, tham số template trong danh sách) là một **chuỗi**. Markup trong chuỗi được thay bằng ký hiệu giữ chỗ: `⟦1⟧chữ⟦/1⟧` cho cặp mở/đóng (link, in đậm, ref...), `⟦2/⟧` cho khối đóng (template, entity, ảnh, comment). Người dịch chỉ dịch chữ và giữ nguyên ký hiệu.
2. ID chuỗi = `sha1(chuỗi nguồn có ký hiệu)[:10]`. Chuỗi trùng ở nhiều trang dùng chung một bản dịch. Nguồn đổi thì ID đổi, chỉ chuỗi đó phải dịch lại.
3. Ghép lại: chuỗi chưa có bản dịch giữ nguyên byte gốc. Bản dịch sai bộ ký hiệu giữ chỗ bị từ chối.

## Chạy

```sh
pip install -r wiki/tools/requirements.txt
python3 -I wiki/tools/roundtrip_test.py wiki/raw/Stardew_Valley_Wiki-20261209.xml wiki/tools/translatable_params.json
python3 -I wiki/tools/wiki_cli.py extract wiki/raw/Stardew_Valley_Wiki-20261209.xml wiki/i18n wiki/tools/translatable_params.json
```

## Giới hạn hiện tại

- Chưa dựng trang HTML (cần thử MediaWiki + Scribunto trong CI).
- Tham số template chỉ trích danh sách bảo thủ; tên vật phẩm/NPC trong template (`name`, `description`...) chưa dịch vì có thể là khóa tra cứu của Lua.
- Chú thích ảnh `[[File:...|caption]]` và gallery chưa trích.
- Tiêu đề trang giữ tiếng Anh; link neo `#Mục` sẽ cần bảng ánh xạ khi dịch tiêu đề mục.

# Mẫu thư mục một mod

Sao cả thư mục này thành `mods/<slug>/` rồi điền:

| Tệp | Nội dung | Commit? |
|---|---|---|
| `mod.json` | Tên, UniqueID, nguồn (Nexus ID, GitHub), quyền tác giả, phiên bản gốc đang dịch theo | Có |
| `vi.json` | Bản dịch: cùng khóa với `i18n/default.json` của mod, giá trị tiếng Việt | Có (khi tác giả cho phép phát hành) |
| `trang_thai.json` | `{khóa: mã băm tiếng Anh}` của bản gốc đã dịch theo, để biết câu nào đổi mà không cần lưu tiếng Anh | Có |
| `goc/default.json` | Tiếng Anh gốc của mod | Chỉ khi `quyen.luu_goc_trong_repo = true` |

Không lưu tiếng Anh gốc thì đặt nó ở ngoài repo và chạy `kiem_mod.py --goc <thư mục>`.

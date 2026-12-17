# Nguồn font

| Tệp | Nguồn | Giấy phép | Dùng cho |
|---|---|---|---|
| `StardewValley-Regular.woff2` | Font "Stardew Valley" của RRDome (2016), bản 1.000 ngày 20/03/2024, đội AowVN gửi 17/12/2026; chuyển TTF sang WOFF2 bằng fontTools. Sửa đúng 1 glyph: Ệ hoa (U+1EC6) bản gốc vẽ giống Ẹ, thiếu dấu mũ, nên ghép Ê với chấm dưới của Ẹ (giống bản vá bên game, `tools/apk_font/ttf_font.py`) | FontStruct Non-Commercial License (chỉ dùng phi lợi nhuận) | Tiêu đề, logo, mục lục. Đủ 134 chữ Việt có dấu; thiếu gạch ngang dài (–) nên trình duyệt lấy từ font dự phòng |
| `SpriteFont1.woff2` | Font bitmap trong game + glyph Việt ghép dấu (`wiki/tools/webfont/make_webfont.py`) | Tài sản ConcernedApe, dùng nội bộ dự án phi lợi nhuận | Font dự phòng cho ký tự font trên thiếu |

Ô pixel của `StardewValley-Regular` là 1/16 em: nét sắc ở cỡ 16, 32, 48, 64px; cỡ 24, 20px sắc trên màn hình mật độ cao (điện thoại).

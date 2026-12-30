# Ghép ảnh việt hóa vào APK và PC

Không commit PNG/XNB của game. Cần `pip install lz4 pillow numpy`, `zipalign`, `apksigner`.

```sh
python3 -I tools/ghep_anh/ghep_anh.py <apk_goc> <png_goc> <png_viet> out [LanguageButtons_android.png]
python3 -I tools/ghep_anh/thay_tep_apk.py <apk_vi_truoc> out/apk un.apk
zipalign -f 4 un.apk al.apk
apksigner sign --key testkey.pk8 --cert testkey.x509.pem --out <ten_moi>.apk al.apk
python3 -I tools/ghep_anh/thay_tep_apk.py <zip_pc_truoc> out/pc <ten_moi>.zip
```

- `<apk_goc>`: APK 1.6.15.3 chưa việt hóa. `<png_goc>`: `goi_2_toan_bo_png.zip` đã giải nén.
- `<png_viet>`: bộ mới nhất là `anh-viet-hoa-V9.1/png_1x` trong thư mục dự án.
- Khóa ký: xem `docs/apk/QUY_TRINH.md`.

Lưu ý khi vẽ: một ô 16×16 của tilesheet có thể lặp ở nhiều chỗ trên bản đồ, nên không vẽ lấn sang ô bên cạnh nếu ô đó
dùng chung (V9 từng dính ở ô thùng Joja và bóng chân cột gỗ). Điểm bán trong suốt phải giữ nguyên alpha.

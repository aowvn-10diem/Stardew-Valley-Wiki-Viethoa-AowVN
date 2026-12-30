# Công cụ vá Stardew Valley (đội test nội bộ AowVN)

Vá thẳng vào `Stardew Valley.dll` và thư mục `Content` của **bản game chính hãng trên máy người test**, không dùng SMAPI. Repo chỉ chứa mã công cụ và danh sách vá, không chứa tệp game.

```sh
dotnet build -c Release -o out src/GamePatcher.csproj
out/GamePatcher kiem      "<thư mục game>/Stardew Valley.dll" patches.json "<thư mục game>/Content"
out/GamePatcher va        "<thư mục game>/Stardew Valley.dll" patches.json "<thư mục game>/Content"
out/GamePatcher khoi-phuc "<thư mục game>/Stardew Valley.dll" "<thư mục game>/Content"
```

- `kiem` chỉ đọc, in mục nào khớp. `va` sao lưu bản gốc (`*.aowvn-goc`, `Content/_aowvn_saoluu/`) rồi vá; chạy lại nhiều lần vẫn vá từ bản gốc. `khoi-phuc` trả lại bản gốc.
- Nhật ký tiếng Việt ghi ở `aowvn_va.log` cạnh DLL.
- Kiểm đầu-cuối trên DLL giả: `bash test/run_test.sh`.

Chi tiết kỹ thuật: `docs/sua-game/TAI_LIEU_KY_THUAT.md`.

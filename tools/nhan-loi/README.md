# Máy nhận log lỗi

Cloudflare Worker nhận log mà người chơi gửi từ nút "Gửi log lỗi" trong game rồi mở issue trên repo này. Khóa GitHub chỉ nằm trên Cloudflare, không có trong game hay trong repo. Chạy được trên gói miễn phí.

Đang chạy ở `aowvn-nhan-loi.aowvn-system.workers.dev`. Chưa có khóa thì máy trả `"mo":false` và game chỉ mời lưu tệp.

Phần gom log trong game: `tools/smapi/MenuMod/GuiLoi/`, giải thích ở `tools/smapi/README.md`.

## Đường đi của một log

1. Game đọc địa chỉ máy nhận ở `https://sv.aow.vn/mod/api/v1/gui-loi.json` (sửa ở `kho-mod/gui-loi.json`). Để trống thì game chỉ mời người chơi lưu tệp.
2. Game hỏi `GET /`: máy có đang mở không, kho nhận có công khai không. Người chơi xem đúng nội dung sẽ gửi rồi mới bấm Gửi.
3. `POST /gui`: máy nhận kiểm định dạng, che lần nữa (IP, email, đường dẫn riêng, khóa), so dấu vết của lỗi.
4. Lỗi mới thì mở issue có nhãn `log-loi-game` và `may: <hệ máy>`. Lỗi đã có issue đang mở thì tăng số lần trong issue đó và kèm tối đa 5 log. Issue cũ đã đóng thì mở issue mới, nhắc số cũ.

Ai cũng gọi được địa chỉ này, nên có giới hạn: 20 lần mỗi phút một IP, 10 log một người mỗi ngày, tổng 300 log và 30 issue mới mỗi ngày. Sửa trong `wrangler.jsonc`.

## Thử tại máy

```bash
node --test tools/nhan-loi/nhan-loi.test.mjs
```

Bài kiểm dùng GitHub giả, không mở issue thật.

## Bật lần đầu

**1. Tạo khóa GitHub** (Settings > Developer settings > Personal access tokens > Fine-grained tokens > Generate new token):

| Mục | Chọn |
|---|---|
| Resource owner | `aowvn-10diem` |
| Repository access | Only select repositories, chỉ chọn `Stardew-Valley-Wiki-Viethoa-AowVN` |
| Repository permissions | Issues: Read and write. Metadata: Read tự đi kèm. Không chọn gì thêm |
| Expiration | Có hạn, ghi lại ngày để thay |

Chỉ dán khóa vào Cloudflare ở bước 2. Không gửi qua chat, không ghi vào tệp.

**2. Đưa lên Cloudflare**, cùng tài khoản với `aowvn-kho-mod`:

```bash
cd tools/nhan-loi
npx wrangler deploy
npx wrangler secret put GITHUB_TOKEN
```

Không dùng dòng lệnh thì dán khóa ở trang Cloudflare: Workers & Pages > `aowvn-nhan-loi` > Settings > Variables and Secrets > Add, loại Secret, tên `GITHUB_TOKEN`.

**3. Kiểm:** mở `https://aowvn-nhan-loi.aowvn-system.workers.dev/`, phải thấy `"mo":true`.

**4. Địa chỉ trong game:** `kho-mod/gui-loi.json` đã ghi `https://aowvn-nhan-loi.aowvn-system.workers.dev`, nên dán khóa xong là nút Gửi dùng được. Đổi địa chỉ thì sửa tệp này rồi gộp vào nhánh chính. Workflow `kho-mod.yml` tự đăng, không phải xuất lại game. Game chỉ gửi tới tên miền của AowVN, xem `GuiMay.DuocPhep`.

Issue do khóa của ai tạo thì đứng tên người đó, và GitHub không báo cho chính người đó. Muốn đội được báo thì đội bấm Watch repo, hoặc tạo khóa bằng một tài khoản riêng có quyền trên repo.

## Khi cần đổi

| Việc | Cách làm |
|---|---|
| Ngừng nhận log | `TAM_DUNG` là `"1"` trong `wrangler.jsonc` rồi `npx wrangler deploy`, hoặc để trống `may` trong `gui-loi.json` |
| Chuyển sang repo riêng tư | Sửa `KHO` rồi deploy lại, khóa phải có quyền ở repo mới. Game tự đổi câu báo, không còn ghi "công khai" |
| Khóa hết hạn hoặc bị lộ | Thu hồi trên GitHub, tạo khóa mới, chạy lại `wrangler secret put GITHUB_TOKEN` |

// Nhật ký gỡ lỗi. Chưa gọi mo_log thì ghi_log không làm gì.
#pragma once
bool mo_log(const char *tep);   // nối tiếp vào tệp cũ, quá 1 MB thì bắt đầu lại
void ghi_log(const char *mau, ...) __attribute__((format(printf, 1, 2)));
void log_bao_loi_game(const char *the, const char *ma_game);   // chép báo lỗi mới nhất của Atmosphère về game này
// Gom các nhật ký của bản có SMAPI (switch/smapi-nx) vào một tệp để gửi. Trả false nếu trên thẻ chưa có bản đó.
bool gom_log_smapi(const char *the, const char *ra);

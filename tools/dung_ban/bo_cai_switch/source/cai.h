// Phần cài và gỡ, chỉ dùng C chuẩn nên biên dịch và thử được trên máy tính.
#pragma once
#include <stdbool.h>
#include <stdint.h>

typedef struct {
    const char *nguon;   // thư mục chứa ds.txt và the/ (trên máy: "romfs:/")
    const char *the;     // gốc thẻ nhớ, có dấu / ở cuối (trên máy: "sdmc:/")
    void (*tien_do)(int xong, int tong, void *u);
    void *u;
} Cai;

typedef struct {
    char ban[64];        // bản đang có trên thẻ, "" nếu chưa cài
    char ban_moi[64];    // bản mang theo trong bộ cài
    int so_tep, so_mod;  // so_mod: tệp lấy từ thư mục mod trên thẻ
    int hong;            // tệp đã cài mà nay thiếu hoặc sai cỡ
    uint64_t dung_luong;
} TinhTrang;

// Trả true khi xong. Khi lỗi, ghi câu báo vào loi.
bool xem(const Cai *c, TinhTrang *t, char *loi, int n);
bool cai_vao(const Cai *c, char *loi, int n);
bool go_ra(const Cai *c, char *loi, int n);

// Vẽ màn hình 1280x720 vào vùng nhớ RGBA. Không gọi libnx nên xem trước được trên máy tính.
#pragma once
#include <stdbool.h>
#include <stdint.h>
#define RONG 1280
#define CAO 720
typedef struct { const char *tieu_de, *dong[9], *nut; int phan_tram; uint32_t mau; } Man;   // phan_tram < 0: không vẽ thanh
bool nap_chu(const char *tep);
void ve_man(uint32_t *b, int buoc, const Man *m);   // buoc: số điểm ảnh mỗi hàng

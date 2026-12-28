// Chạy phần cài/gỡ và vẽ màn hình trên máy tính: thu cai|go|xem <nguồn/> <thẻ/>  |  thu ve <chu.bin> <ra.rgba>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include "../source/cai.h"
#include "../source/man.h"
int main(int n, char **a) {
    char l[600] = ""; if (n < 4) return 2;
    if (!strcmp(a[1], "ve")) {
        static uint32_t b[RONG * CAO]; if (!nap_chu(a[2])) return 1;
        Man m = {"Việt hóa Stardew Valley - AowVN", {"Hãy tắt hẳn game trước khi cài hoặc gỡ.", 0, "Game trên máy: 1.0.0", "Việt hóa trên thẻ: chưa cài", "Bản trong bộ cài: 20261228 (437 tệp, 64 MB)", 0,
            "Bản này làm cho game 1.6.15. Hãy cập nhật game trước,", "nếu cài khi game khác phiên bản thì game có thể không mở được."}, "Giữ L rồi nhấn A  Vẫn cài     X  Gỡ     +  Thoát", 40, 0};
        ve_man(b, RONG, &m); FILE *f = fopen(a[3], "wb"); fwrite(b, 4, RONG * CAO, f); return fclose(f);
    }
    Cai c = {a[2], a[3], 0, 0}; TinhTrang t; bool ok;
    if (!strcmp(a[1], "cai")) ok = cai_vao(&c, l, sizeof l);
    else if (!strcmp(a[1], "go")) ok = go_ra(&c, l, sizeof l);
    else { ok = xem(&c, &t, l, sizeof l); printf("%s|%s|%d\n", t.ban, t.ban_moi, t.so_tep); }
    if (!ok) puts(l);
    return !ok;
}

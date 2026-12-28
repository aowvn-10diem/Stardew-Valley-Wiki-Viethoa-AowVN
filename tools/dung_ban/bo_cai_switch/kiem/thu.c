// Chạy phần cài/gỡ và vẽ màn hình trên máy tính: thu cai|go|xem <nguồn/> <thẻ/>  |  thu ve <chu.bin> <ra.rgba>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include "../source/cai.h"
#include "../source/man.h"
#include "../source/nhat_ky.h"
int main(int n, char **a) {
    char l[600] = ""; if (n < 4) return 2;
    if (!strcmp(a[1], "ve")) {
        static uint32_t b[RONG * CAO]; if (!nap_chu(a[2])) return 1;
        Man m = {"Việt hóa Stardew Valley - AowVN", {"Hãy tắt hẳn game trước khi cài hoặc gỡ.", 0, "Game trên máy: 1.5.4", "Việt hóa trên thẻ: 20261228-1552, thiếu hoặc hỏng 437 tệp, nên cài lại", "Trong bộ cài: 20261228-1552, 437 tệp",
            "Mod kèm theo: 12 tệp, tổng cộng 64 MB", "Chưa hỗ trợ phiên bản này nên không cài. Hãy cập nhật game lên 1.6.15.", "Nhật ký: switch/aowvn-viethoa/nhat-ky.txt", "Bản có SMAPI: đã có trên thẻ, nhấn Y để mở. Nhật ký: nhat-ky-smapi.txt"}, "Y  Mở bản SMAPI     Giữ L rồi nhấn A  Vẫn cài     X  Gỡ     +  Thoát", 40, 0};
        ve_man(b, RONG, &m); FILE *f = fopen(a[3], "wb"); fwrite(b, 4, RONG * CAO, f); return fclose(f);
    }
    if (n > 4) { mo_log(a[4]); log_bao_loi_game(a[3], "0100e65002bb8000"); char s[600]; snprintf(s, sizeof s, "%s.smapi", a[4]); gom_log_smapi(a[3], s); }
    Cai c = {a[2], a[3], 0, 0}; TinhTrang t; bool ok;
    if (!strcmp(a[1], "cai")) ok = cai_vao(&c, l, sizeof l);
    else if (!strcmp(a[1], "go")) ok = go_ra(&c, l, sizeof l);
    else { ok = xem(&c, &t, l, sizeof l); printf("%s|%s|%d|%d|%d\n", t.ban, t.ban_moi, t.so_tep, t.so_mod, t.hong); }
    if (!ok) puts(l);
    return !ok;
}

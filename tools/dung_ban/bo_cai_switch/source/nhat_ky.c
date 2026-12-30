#include <stdbool.h>
#include "nhat_ky.h"
#include <dirent.h>
#include <stdarg.h>
#include <stdio.h>
#include <string.h>
#include <strings.h>
#include <sys/stat.h>
#include <time.h>
static char noi[512];

bool mo_log(const char *tep) {
    struct stat s; snprintf(noi, sizeof noi, "%s", tep);
    FILE *f = fopen(noi, !stat(noi, &s) && s.st_size < 1 << 20 ? "ab" : "wb");
    if (!f) { noi[0] = 0; return false; }
    time_t t = time(NULL); char b[40]; strftime(b, sizeof b, "%Y-%m-%d %H:%M:%S", localtime(&t));
    fprintf(f, "\n===== %s =====\n", b); fclose(f); return true;
}

// Mở, ghi, đóng từng dòng: máy treo giữa chừng thì dòng cuối vẫn còn trên thẻ
void ghi_log(const char *mau, ...) {
    if (!noi[0]) return;
    FILE *f = fopen(noi, "ab"); if (!f) return;
    va_list a; va_start(a, mau); vfprintf(f, mau, a); va_end(a); fputc('\n', f); fclose(f);
}

void log_bao_loi_game(const char *the, const char *ma_game) {   // tên tệp: <thời gian>_<mã game>.log
    char d[300], ten[256] = "", p[600]; snprintf(d, sizeof d, "%satmosphere/crash_reports", the);
    DIR *h = opendir(d); struct dirent *e;
    while (h && (e = readdir(h))) {
        const char *g = strchr(e->d_name, '_');
        if (!g || strncasecmp(g + 1, ma_game, strlen(ma_game))) continue;
        if (strlen(e->d_name) > strlen(ten) || (strlen(e->d_name) == strlen(ten) && strcmp(e->d_name, ten) > 0)) snprintf(ten, sizeof ten, "%.255s", e->d_name);
    }
    if (h) closedir(h);
    if (!*ten) { ghi_log("Báo lỗi game của Atmosphère: không có"); return; }
    snprintf(p, sizeof p, "%s/%s", d, ten); FILE *f = fopen(p, "rb"); if (!f) return;
    char s[512]; int n = 0; ghi_log("Báo lỗi game mới nhất: %s", ten);
    while (n < 200 && fgets(s, sizeof s, f)) { s[strcspn(s, "\r\n")] = 0; ghi_log("  | %s", s); n++; }
    fclose(f);
}

#define NX "switch/smapi-nx/"
// Chép phần cuối tệp (nhiều nhất toi_da byte); nhật ký SMAPI giữ thêm phần đầu vì ở đó có danh sách mod
static void noi_duoi(FILE *o, const char *the, const char *tep, long dau, long duoi) {
    char p[600], b[4096]; snprintf(p, sizeof p, "%s" NX "%s", the, tep);
    FILE *f = fopen(p, "rb"); fprintf(o, "\n##### %s\n", tep);
    if (!f) { fputs("(không có)\n", o); return; }
    fseek(f, 0, SEEK_END); long n = ftell(f), i = 0; rewind(f);
    fprintf(o, "(%ld byte)\n", n);
    while (i < n) {
        if (n > dau + duoi && i == dau) { fputs("\n... (cắt bớt) ...\n", o); i = n - duoi; fseek(f, i, SEEK_SET); }
        size_t k = sizeof b; if (n > dau + duoi && i < dau && (long)k > dau - i) k = dau - i;
        k = fread(b, 1, k, f); if (!k) break;
        fwrite(b, 1, k, o); i += k;
    }
    fclose(f);
}

bool gom_log_smapi(const char *the, const char *ra) {
    static const struct { const char *tep; long dau, duoi; } T[] = {
        {"game/smapi-nx-error.txt", 0, 60000}, {"home/.config/StardewValley/ErrorLogs/SMAPI-crash.txt", 60000, 120000},
        {"home/.config/StardewValley/ErrorLogs/SMAPI-latest.txt", 60000, 240000}, {"game/smapi-nx-boot.txt", 20000, 60000}, {"native-log.txt", 0, 30000}};
    char p[600]; struct stat s; snprintf(p, sizeof p, "%sswitch/smapi-nx", the);
    if (stat(p, &s)) return false;
    snprintf(p, sizeof p, "%s" NX "smapi_nx.nro", the); bool nro = !stat(p, &s); long co = nro ? (long)s.st_size : 0;
    snprintf(p, sizeof p, "%s" NX "game/Content/Strings/UI.xnb", the); bool game = !stat(p, &s);
    ghi_log("Bản có SMAPI: %s, dữ liệu game %s", nro ? "có smapi_nx.nro" : "THIẾU smapi_nx.nro (chưa dựng xong)", game ? "có" : "THIẾU");
    FILE *o = fopen(ra, "wb"); if (!o) { ghi_log("Không ghi được nhật ký SMAPI"); return nro; }
    fprintf(o, "smapi_nx.nro: %ld byte, dữ liệu game: %s\n", co, game ? "có" : "thiếu");
    for (unsigned i = 0; i < sizeof T / sizeof *T; i++) noi_duoi(o, the, T[i].tep, T[i].dau, T[i].duoi);
    fclose(o); return nro;
}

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

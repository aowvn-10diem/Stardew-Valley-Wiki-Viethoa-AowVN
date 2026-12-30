// Cài = chép từng tệp trong romfs:/the/ ra thẻ nhớ. Sổ ghi tệp đã cài: switch/aowvn-viethoa/da-cai.txt.
// Mod XNB: mỗi mod một thư mục trong switch/aowvn-viethoa/mod/, bên trong có Content/. Trùng tệp Việt hóa thì giữ Việt hóa.
// Tệp lạ (của mod khác) trùng tên thì cất vào switch/aowvn-viethoa/sao-luu/, gỡ bản Việt hóa sẽ trả lại.
#include "cai.h"
#include "nhat_ky.h"
#include <dirent.h>
#include <errno.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <strings.h>
#include <sys/stat.h>
#include <sys/statvfs.h>
#include <unistd.h>

#define NHA "switch/aowvn-viethoa/"
#define SO NHA "da-cai.txt"
#define SAO NHA "sao-luu/"
#define MOD NHA "mod"
#define DICH "atmosphere/contents/0100E65002BB8000/romfs/Content/"
#define DAI 768
#define KHOI (1 << 20)

typedef struct { char *ten; uint64_t co; char *tu; } Tep;   // tu: chép từ đâu, NULL là từ trong bộ cài
typedef struct { char ban[64]; Tep *t; int n; } Ds;

static void bo(Ds *d) { for (int i = 0; i < d->n; i++) { free(d->t[i].ten); free(d->t[i].tu); } free(d->t); memset(d, 0, sizeof *d); }

// Đường dẫn trong sổ phải nằm dưới atmosphere/contents/ và không được đi ngược lên
static bool hop_le(const char *s) { return !strncmp(s, "atmosphere/contents/", 20) && !strstr(s, "..") && strlen(s) < 512; }

static bool them(Ds *d, const char *ten, uint64_t co, const char *tu) {
    if (d->n % 512 == 0) { Tep *m = realloc(d->t, (d->n + 512) * sizeof *m); if (!m) return false; d->t = m; }
    d->t[d->n++] = (Tep){strdup(ten), co, tu ? strdup(tu) : NULL}; return true;
}

// Dòng đầu: tên bản. Mỗi dòng sau: "<cỡ> <đường dẫn>"
static bool doc_ds(const char *p, Ds *d) {
    memset(d, 0, sizeof *d);
    FILE *f = fopen(p, "rb"); if (!f) return false;
    char s[DAI]; bool ok = fgets(s, sizeof s, f) != NULL;
    if (ok) { s[strcspn(s, "\r\n")] = 0; snprintf(d->ban, sizeof d->ban, "%.63s", s); }
    while (ok && fgets(s, sizeof s, f)) {
        s[strcspn(s, "\r\n")] = 0; if (!*s) continue;
        char *q; uint64_t co = strtoull(s, &q, 10);
        if (*q != ' ' || !hop_le(q + 1)) { ok = false; break; }
        if (!them(d, q + 1, co, NULL)) { ok = false; break; }
    }
    fclose(f); if (!ok) bo(d);
    return ok;
}

static bool co_ten(const Ds *d, const char *ten) { for (int i = 0; i < d->n; i++) if (!strcasecmp(d->t[i].ten, ten)) return true; return false; }
static bool co_tep(const char *p) { struct stat s; return !stat(p, &s) && S_ISREG(s.st_mode); }

static void tao_cha(const char *goc, const char *p) {   // tạo mọi thư mục cha dưới gốc thẻ
    char s[DAI]; snprintf(s, sizeof s, "%s", p);
    for (char *q = s + strlen(goc); (q = strchr(q, '/')); q++) { *q = 0; mkdir(s, 0777); *q = '/'; }
}

static bool thay(const char *tu, const char *den) { remove(den); return !rename(tu, den); }

static bool chep(const char *tu, const char *den, uint64_t co, char *dem) {
    FILE *a = fopen(tu, "rb"); if (!a) return false;
    FILE *b = fopen(den, "wb"); if (!b) { fclose(a); return false; }
    uint64_t tong = 0; size_t k; bool ok = true;
    while (ok && (k = fread(dem, 1, KHOI, a)) > 0) { ok = fwrite(dem, 1, k, b) == k; tong += k; }
    if (ferror(a)) ok = false;
    fclose(a); if (fclose(b)) ok = false;
    return ok && tong == co;
}

static bool ghi_so(const Cai *c, const Ds *d) {
    char p[DAI], t[DAI]; snprintf(p, sizeof p, "%s" SO, c->the); snprintf(t, sizeof t, "%s.tam", p);
    tao_cha(c->the, p); FILE *f = fopen(t, "wb"); if (!f) return false;
    bool ok = fprintf(f, "%s\n", d->ban) > 0;
    for (int i = 0; i < d->n && ok; i++) ok = fprintf(f, "%llu %s\n", (unsigned long long)d->t[i].co, d->t[i].ten) > 0;
    if (fclose(f)) ok = false;
    return ok && thay(t, p);
}

// Sổ có nhưng hỏng thì dừng, không đoán tệp nào là của mình
static bool doc_so(const Cai *c, Ds *d, bool *co_so, char *loi, int n) {
    char p[DAI], t[DAI]; snprintf(p, sizeof p, "%s" SO, c->the); snprintf(t, sizeof t, "%s.tam", p);
    memset(d, 0, sizeof *d);
    if (!co_tep(p) && co_tep(t)) rename(t, p);   // mất điện đúng lúc thay sổ
    *co_so = co_tep(p); if (!*co_so || doc_ds(p, d)) return true;
    snprintf(loi, n, "Sổ cài đặt trên thẻ bị hỏng: " SO); return false;
}

static void don_rong(const char *goc, const char *p) {   // xóa thư mục cha đã rỗng, dừng ở atmosphere/contents
    char s[DAI]; snprintf(s, sizeof s, "%s", p); size_t dung = strlen(goc) + strlen("atmosphere/contents");
    for (char *q; (q = strrchr(s, '/')) && (size_t)(q - s) > dung;) { *q = 0; if (rmdir(s)) break; }
}

static bool bo_tep(const Cai *c, const char *ten) {   // gỡ một tệp, trả lại tệp cũ nếu có
    char p[DAI], s[DAI]; snprintf(p, sizeof p, "%s%s", c->the, ten); snprintf(s, sizeof s, "%s" SAO "%s", c->the, ten);
    if (remove(p) && errno != ENOENT) return false;
    if (co_tep(s)) { tao_cha(c->the, p); if (!thay(s, p)) return false; char g[DAI]; snprintf(g, sizeof g, "%s", s);
        for (char *q; (q = strrchr(g, '/')) && (size_t)(q - g) > strlen(c->the) + strlen(NHA);) { *q = 0; if (rmdir(g)) break; } }
    else don_rong(c->the, p);
    return true;
}

static bool mod_vao(Ds *m, const char *p, const char *trong, int sau) {   // trong: đường dẫn sau Content/, NULL nếu chưa gặp Content
    DIR *h = opendir(p); struct dirent *e; bool ok = true; if (!h) return true;
    while (ok && sau < 12 && (e = readdir(h))) {
        char q[DAI], t[DAI], d[DAI]; struct stat s; const char *n = e->d_name;
        if (n[0] == '.' || strlen(p) + strlen(n) > 500) continue;
        snprintf(q, sizeof q, "%s/%s", p, n); if (stat(q, &s)) continue;
        if (S_ISDIR(s.st_mode)) {
            if (trong) snprintf(t, sizeof t, "%s%s/", trong, n); else t[0] = 0;
            ok = mod_vao(m, q, trong ? t : !strcasecmp(n, "Content") ? "" : NULL, sau + 1); continue;
        }
        size_t k = strlen(n);
        if (!strcasecmp(n, "manifest.json")) ghi_log("Bỏ qua mod SMAPI (game Switch gốc không chạy được): %s", p);
        if (!trong || k < 5 || strcasecmp(n + k - 4, ".xnb")) continue;
        snprintf(d, sizeof d, DICH "%s%s", trong, n);
        if (co_ten(m, d)) { ghi_log("Mod trùng tệp Việt hóa hoặc mod khác, không áp: %s", q); continue; }
        ghi_log("Mod: %s", q); ok = them(m, d, s.st_size, q);
    }
    closedir(h); return ok;
}

// Mọi tệp sẽ cài: Việt hóa trước, rồi tới mod
static bool doc_moi(const Cai *c, Ds *m, int *so_viet, char *loi, int n) {
    char p[DAI]; snprintf(p, sizeof p, "%sds.txt", c->nguon);
    if (!doc_ds(p, m)) { snprintf(loi, n, "Bộ cài thiếu dữ liệu, hãy tải lại tệp .nro"); return false; }
    *so_viet = m->n; snprintf(p, sizeof p, "%s" MOD, c->the);
    if (mod_vao(m, p, NULL, 0)) return true;
    snprintf(loi, n, "Thiếu bộ nhớ khi đọc thư mục mod"); return false;
}

bool xem(const Cai *c, TinhTrang *t, char *loi, int n) {
    memset(t, 0, sizeof *t); char p[DAI]; Ds m = {0}, cu; bool co;
    if (!doc_moi(c, &m, &t->so_tep, loi, n)) { bo(&m); return false; }
    snprintf(t->ban_moi, sizeof t->ban_moi, "%s", m.ban); t->so_mod = m.n - t->so_tep;
    for (int i = 0; i < m.n; i++) t->dung_luong += m.t[i].co;
    bo(&m);
    if (!doc_so(c, &cu, &co, loi, n)) return false;
    if (co) snprintf(t->ban, sizeof t->ban, "%s", cu.ban);
    for (int i = 0; i < cu.n; i++) {
        struct stat s; snprintf(p, sizeof p, "%s%s", c->the, cu.t[i].ten);
        if (stat(p, &s)) ghi_log("Thiếu tệp đã cài: %s", cu.t[i].ten);
        else if ((uint64_t)s.st_size != cu.t[i].co) ghi_log("Sai cỡ %lld, đúng là %llu: %s", (long long)s.st_size, (unsigned long long)cu.t[i].co, cu.t[i].ten);
        else continue;
        t->hong++;
    }
    bo(&cu); return true;
}

bool cai_vao(const Cai *c, char *loi, int n) {
    char p[DAI], d[DAI], t[DAI], s[DAI]; Ds m = {0}, cu = {0}, so = {0}; bool co, ok = false; int so_viet; char *dem = malloc(KHOI);
    if (!dem) { snprintf(loi, n, "Thiếu bộ nhớ"); goto het; }
    if (!doc_moi(c, &m, &so_viet, loi, n)) goto het;
    if (!doc_so(c, &cu, &co, loi, n)) goto het;
    uint64_t can = 16 << 20; for (int i = 0; i < m.n; i++) can += m.t[i].co;
    struct statvfs v;
    if (!statvfs(c->the, &v) && (uint64_t)v.f_bavail * v.f_frsize < can) {
        snprintf(loi, n, "Thẻ nhớ không đủ chỗ, cần trống %d MB", (int)(can >> 20)); goto het; }

    // Cất tệp lạ TRƯỚC, rồi mới ghi sổ và chép: đứt giữa chừng thì tệp của mod khác vẫn còn trong sao-luu
    for (int i = 0; i < m.n; i++) {
        snprintf(d, sizeof d, "%s%s", c->the, m.t[i].ten);
        if (co_ten(&cu, m.t[i].ten) || !co_tep(d)) continue;
        snprintf(s, sizeof s, "%s" SAO "%s", c->the, m.t[i].ten);
        ghi_log("Cất tệp có sẵn của mod khác: %s", m.t[i].ten);
        tao_cha(c->the, s); if (!thay(d, s)) { snprintf(loi, n, "Không cất được tệp cũ: %s", m.t[i].ten); goto het; }
    }
    // Sổ gộp cả bản cũ lẫn mới, để lúc nào cũng gỡ sạch được
    snprintf(so.ban, sizeof so.ban, "chưa cài xong"); so.t = calloc(m.n + cu.n + 1, sizeof *so.t);
    if (!so.t) { snprintf(loi, n, "Thiếu bộ nhớ"); goto het; }
    for (int i = 0; i < m.n; i++) so.t[so.n++] = (Tep){strdup(m.t[i].ten), m.t[i].co, NULL};
    for (int i = 0; i < cu.n; i++) if (!co_ten(&m, cu.t[i].ten)) so.t[so.n++] = (Tep){strdup(cu.t[i].ten), cu.t[i].co, NULL};
    if (!ghi_so(c, &so)) { snprintf(loi, n, "Không ghi được lên thẻ nhớ"); goto het; }

    for (int i = 0; i < m.n; i++) {
        if (c->tien_do) c->tien_do(i, m.n, c->u);
        if (m.t[i].tu) snprintf(p, sizeof p, "%s", m.t[i].tu); else snprintf(p, sizeof p, "%sthe/%s", c->nguon, m.t[i].ten);
        snprintf(d, sizeof d, "%s%s", c->the, m.t[i].ten);
        snprintf(t, sizeof t, "%s.tam", d); tao_cha(c->the, d);
        if (!chep(p, t, m.t[i].co, dem) || !thay(t, d)) { ghi_log("errno %d (%s)", errno, strerror(errno)); remove(t); snprintf(loi, n, "Lỗi khi chép: %s", m.t[i].ten); goto het; }
    }
    for (int i = 0; i < cu.n; i++) if (!co_ten(&m, cu.t[i].ten)) bo_tep(c, cu.t[i].ten);   // tệp bản mới không còn dùng
    if (!ghi_so(c, &m)) { snprintf(loi, n, "Không ghi được sổ cài đặt"); goto het; }
    if (c->tien_do) c->tien_do(m.n, m.n, c->u);
    ghi_log("Đã chép %d tệp Việt hóa, %d tệp mod", so_viet, m.n - so_viet); ok = true;
het:
    free(dem); bo(&m); bo(&cu); bo(&so); return ok;
}

bool go_ra(const Cai *c, char *loi, int n) {
    Ds cu; bool co; char p[DAI];
    if (!doc_so(c, &cu, &co, loi, n)) return false;
    if (!co) { snprintf(loi, n, "Chưa cài bằng bộ cài này nên không có gì để gỡ"); return false; }
    for (int i = 0; i < cu.n; i++) {
        if (c->tien_do) c->tien_do(i, cu.n, c->u);
        if (!bo_tep(c, cu.t[i].ten)) { snprintf(loi, n, "Không gỡ được: %s", cu.t[i].ten); bo(&cu); return false; }
    }
    if (c->tien_do) c->tien_do(cu.n, cu.n, c->u);
    bo(&cu); snprintf(p, sizeof p, "%s" SO, c->the); remove(p);
    snprintf(p, sizeof p, "%s" SAO, c->the); p[strlen(p) - 1] = 0; rmdir(p);
    snprintf(p, sizeof p, "%s" NHA, c->the); p[strlen(p) - 1] = 0; rmdir(p);
    return true;
}

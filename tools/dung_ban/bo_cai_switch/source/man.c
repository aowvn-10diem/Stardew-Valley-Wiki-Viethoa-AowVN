// Phông nằm trong chu.bin do nro.py sinh: "CHU1", u32 số ô, rồi mỗi ô 20 byte, rồi độ đậm từng điểm.
#include "man.h"
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#define M(r, g, b) (0xFF000000u | (b) << 16 | (g) << 8 | (r))
typedef struct { uint32_t ma, vt; uint16_t co, w, h, buoc; int16_t x, y; } O;
static uint8_t *du; static O *o; static uint32_t so_o; static uint8_t *diem;

bool nap_chu(const char *tep) {
    FILE *f = fopen(tep, "rb"); if (!f) return false;
    fseek(f, 0, SEEK_END); long n = ftell(f); rewind(f); du = malloc(n);
    bool ok = du && n > 8 && fread(du, 1, n, f) == (size_t)n && !memcmp(du, "CHU1", 4); fclose(f);
    if (!ok) return false;
    memcpy(&so_o, du + 4, 4); o = (O *)(du + 8); diem = du + 8 + so_o * sizeof(O); return true;
}

static uint32_t doc_ma(const uint8_t **p) {
    const uint8_t *s = *p; uint32_t c = *s++; int k = c >= 0xE0 ? 2 : c >= 0xC0 ? 1 : 0;
    if (k) c &= k == 2 ? 15 : 31;
    while (k-- && *s) c = c << 6 | (*s++ & 63);
    *p = s; return c;
}

static void hop(uint32_t *b, int buoc, int x, int y, int w, int h, uint32_t m) {
    for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) b[j * buoc + i] = m;
}

static const O *tim(int co, uint32_t ma) { for (uint32_t i = 0; i < so_o; i++) if (o[i].co == co && o[i].ma == ma) return o + i; return NULL; }

static void chu(uint32_t *b, int buoc, int x, int y, int co, uint32_t m, const char *s) {
    for (const uint8_t *p = (const uint8_t *)s; *p;) {
        const O *g = tim(co, doc_ma(&p)); if (!g) g = tim(co, '?');
        if (!g) continue;
        if (x + g->buoc > RONG - 60) return;
        for (int j = 0; j < g->h; j++) for (int i = 0; i < g->w; i++) {
            int a = diem[g->vt + j * g->w + i], X = x + g->x + i, Y = y + g->y + j;
            if (!a || X < 0 || Y < 0 || X >= RONG || Y >= CAO) continue;
            uint32_t *q = b + Y * buoc + X, r = 0xFF000000u;
            for (int k = 0; k < 24; k += 8) r |= (((m >> k & 255) * a + (*q >> k & 255) * (255 - a)) / 255) << k;
            *q = r;
        }
        x += g->buoc;
    }
}

void ve_man(uint32_t *b, int buoc, const Man *m) {
    hop(b, buoc, 0, 0, RONG, CAO, M(58, 34, 20));
    hop(b, buoc, 24, 24, RONG - 48, CAO - 48, M(177, 78, 5));
    hop(b, buoc, 32, 32, RONG - 64, CAO - 64, M(255, 214, 143));
    hop(b, buoc, 32, 32, RONG - 64, 88, M(133, 54, 5));
    chu(b, buoc, 64, 52, 36, M(255, 236, 196), m->tieu_de);
    for (int i = 0; i < 9; i++) if (m->dong[i]) chu(b, buoc, 64, 156 + i * 46, 26, i ? M(66, 32, 10) : m->mau ? m->mau : M(66, 32, 10), m->dong[i]);
    if (m->phan_tram >= 0) {
        hop(b, buoc, 64, 540, RONG - 128, 36, M(133, 54, 5));
        hop(b, buoc, 68, 544, (RONG - 136) * m->phan_tram / 100, 28, M(76, 160, 48));
    }
    hop(b, buoc, 64, 604, RONG - 128, 3, M(177, 78, 5));
    if (m->nut) chu(b, buoc, 64, 624, 26, M(133, 54, 5), m->nut);
}

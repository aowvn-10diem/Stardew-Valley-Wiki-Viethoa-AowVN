// Bộ cài Việt hóa Stardew Valley cho Switch đã có Atmosphère (tệp .nro chạy từ hbmenu).
#include <stdio.h>
#include <string.h>
#include <switch.h>
#include "cai.h"
#include "man.h"
#define GAME 0x0100E65002BB8000ULL
#define DO 0xFF1E1EB4u
#define XANH 0xFF1E781Eu

static Framebuffer fb; static PadState pad; static int pt_cu;

static void hien(const Man *m) {
    u32 b; u32 *p = framebufferBegin(&fb, &b); ve_man(p, b / 4, m); framebufferEnd(&fb);
}
static void tien_do(int x, int t, void *u) {
    int pt = t ? x * 100 / t : 100; if (pt == pt_cu) return;
    pt_cu = pt; Man *m = u; m->phan_tram = pt; hien(m);
}
static u64 cho_nut(const Man *m) {
    while (appletMainLoop()) { padUpdate(&pad); u64 k = padGetButtonsDown(&pad); if (k) return k; hien(m); }
    return HidNpadButton_Plus;
}

// Phiên bản game đang cài, "" nếu không thấy
static void ban_game(char *s, size_t n) {
    static NsApplicationControlData d; u64 co = 0; *s = 0;
    if (R_FAILED(nsInitialize())) return;
    if (R_SUCCEEDED(nsGetApplicationControlData(NsApplicationControlSource_Storage, GAME, &d, sizeof d, &co)) && co >= sizeof d.nacp)
        snprintf(s, n, "%.15s", d.nacp.display_version);
    nsExit();
}

static void loi_som(const char *s) {   // chưa có phông thì dùng console ASCII
    consoleInit(NULL); printf("%s\n\nNhan + de thoat.\n", s);
    while (appletMainLoop()) { padUpdate(&pad); if (padGetButtonsDown(&pad) & HidNpadButton_Plus) break; consoleUpdate(NULL); }
    consoleExit(NULL);
}

int main(void) {
    padConfigureInput(1, HidNpadStyleSet_NpadStandard); padInitializeDefault(&pad);
    if (R_FAILED(romfsInit()) || !nap_chu("romfs:/chu.bin")) { loi_som("Tep .nro bi thieu du lieu, hay tai lai."); return 0; }
    framebufferCreate(&fb, nwindowGetDefault(), RONG, CAO, PIXEL_FORMAT_RGBA_8888, 2); framebufferMakeLinear(&fb);
    char game[16], loi[600] = "", d1[160], d2[160], d3[160]; ban_game(game, sizeof game);
    bool dung = !strncmp(game, "1.6.15", 6);
    Man m = {.tieu_de = "Việt hóa Stardew Valley - AowVN", .phan_tram = -1};
    Cai c = {"romfs:/", "sdmc:/", tien_do, &m}; TinhTrang t; const char *bao = NULL; u32 mau = 0;
    for (;;) {
        bool ok = xem(&c, &t, loi, sizeof loi);
        memset(m.dong, 0, sizeof m.dong); m.phan_tram = -1;
        m.mau = bao ? mau : ok ? 0 : DO; m.dong[0] = bao ? bao : ok ? "Hãy tắt hẳn game trước khi cài hoặc gỡ." : loi;
        snprintf(d1, sizeof d1, "Game trên máy: %s", *game ? game : "không tìm thấy"); m.dong[2] = d1;
        snprintf(d2, sizeof d2, "Việt hóa trên thẻ: %s", *t.ban ? t.ban : "chưa cài"); m.dong[3] = d2;
        snprintf(d3, sizeof d3, "Bản trong bộ cài: %s (%d tệp, %d MB)", t.ban_moi, t.so_tep, (int)(t.dung_luong >> 20)); m.dong[4] = d3;
        if (!dung) { m.dong[6] = "Bản này làm cho game 1.6.15. Hãy cập nhật game trước,"; m.dong[7] = "nếu cài khi game khác phiên bản thì game có thể không mở được."; }
        m.nut = !ok ? "+  Thoát" : dung ? "A  Cài hoặc cập nhật     X  Gỡ     +  Thoát" : "Giữ L rồi nhấn A  Vẫn cài     X  Gỡ     +  Thoát";
        u64 k = cho_nut(&m); bao = NULL;
        if (k & HidNpadButton_Plus) break;
        if (!ok) continue;
        bool cai = k & HidNpadButton_A, go = k & HidNpadButton_X;
        if (cai && !dung && !(padGetButtons(&pad) & HidNpadButton_L)) continue;
        if (!cai && !go) continue;
        memset(m.dong, 0, sizeof m.dong); m.mau = 0; m.dong[0] = cai ? "Đang cài, đừng tắt máy hay rút thẻ nhớ." : "Đang gỡ, đừng tắt máy hay rút thẻ nhớ."; m.nut = NULL;
        pt_cu = -1; appletLockExit(); appletSetAutoSleepDisabled(true);
        bool xong = cai ? cai_vao(&c, loi, sizeof loi) : go_ra(&c, loi, sizeof loi);
        appletSetAutoSleepDisabled(false); appletUnlockExit();
        static char l2[600]; snprintf(l2, sizeof l2, "%s", loi);
        bao = !xong ? l2 : cai ? "Đã cài xong. Mở game, để ngôn ngữ đầu tiên là có tiếng Việt." : "Đã gỡ xong, game trở về như cũ."; mau = xong ? XANH : DO;
    }
    framebufferClose(&fb); romfsExit(); return 0;
}

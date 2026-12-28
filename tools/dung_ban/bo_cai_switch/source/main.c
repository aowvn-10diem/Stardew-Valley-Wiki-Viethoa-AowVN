// Bộ cài Việt hóa Stardew Valley cho Switch đã có Atmosphère (tệp .nro chạy từ hbmenu).
#include <stdio.h>
#include <string.h>
#include <switch.h>
#include "cai.h"
#include "man.h"
#include "nhat_ky.h"
#include <sys/stat.h>
#define LOG "switch/aowvn-viethoa/nhat-ky.txt"
#define LOG_SMAPI "switch/aowvn-viethoa/nhat-ky-smapi.txt"
#define SMAPI "sdmc:/switch/smapi-nx/smapi_nx.nro"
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

static void ghi_may(const char *game) {
    u32 v = hosversionGet(); u64 ex = 0;
    if (R_SUCCEEDED(splInitialize())) { splGetConfig((SplConfigItem)65000, &ex); splExit(); }   // 65000: phiên bản Exosphère/Atmosphère
    ghi_log("Firmware %u.%u.%u, Atmosphère %u.%u.%u, kiểu chạy %d", HOSVER_MAJOR(v), HOSVER_MINOR(v), HOSVER_MICRO(v),
            (unsigned)(ex >> 56 & 255), (unsigned)(ex >> 48 & 255), (unsigned)(ex >> 40 & 255), (int)appletGetAppletType());
    ghi_log("Game 0100E65002BB8000: %s", *game ? game : "không đọc được");
    log_bao_loi_game("sdmc:/", "0100e65002bb8000");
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
    char game[16], loi[600] = "", d1[160], d2[160], d3[160], d4[160], nut[200]; ban_game(game, sizeof game);
    // Dữ liệu chỉ khớp game 1.6.15. Bản khác: không chép đè. Không đọc được phiên bản: chỉ cài khi người dùng giữ L.
    bool dung = !strncmp(game, "1.6.15", 6), khong_ro = !*game;
    mkdir("sdmc:/switch", 0777); mkdir("sdmc:/switch/aowvn-viethoa", 0777); mo_log("sdmc:/" LOG); ghi_may(game);
    bool smapi = gom_log_smapi("sdmc:/", "sdmc:/" LOG_SMAPI);
    if (!smapi) ghi_log("Chưa có bản SMAPI chạy được trên thẻ");
    Man m = {.tieu_de = "Việt hóa Stardew Valley - AowVN", .phan_tram = -1};
    Cai c = {"romfs:/", "sdmc:/", tien_do, &m}; TinhTrang t; const char *bao = NULL; u32 mau = 0;
    for (;;) {
        bool ok = xem(&c, &t, loi, sizeof loi);
        memset(m.dong, 0, sizeof m.dong); m.phan_tram = -1;
        m.mau = bao ? mau : ok ? 0 : DO; m.dong[0] = bao ? bao : ok ? "Hãy tắt hẳn game trước khi cài hoặc gỡ." : loi;
        snprintf(d1, sizeof d1, "Game trên máy: %s", *game ? game : "không tìm thấy"); m.dong[2] = d1;
        ghi_log("Đã cài: %s (%d tệp hỏng). Trong bộ cài: %s, %d tệp, %d tệp mod. %s", *t.ban ? t.ban : "chưa", t.hong, t.ban_moi, t.so_tep, t.so_mod, ok ? "" : loi);
        if (t.hong) snprintf(d2, sizeof d2, "Việt hóa trên thẻ: %s, thiếu hoặc hỏng %d tệp, nên cài lại", t.ban, t.hong);
        else snprintf(d2, sizeof d2, "Việt hóa trên thẻ: %s", *t.ban ? t.ban : "chưa cài");
        m.dong[3] = d2;
        snprintf(d3, sizeof d3, "Trong bộ cài: %s, %d tệp", t.ban_moi, t.so_tep); m.dong[4] = d3;
        snprintf(d4, sizeof d4, "Mod kèm theo: %d tệp, tổng cộng %d MB", t.so_mod, (int)(t.dung_luong >> 20)); m.dong[5] = d4;
        if (khong_ro) m.dong[6] = "Không đọc được phiên bản game. Chỉ cài nếu chắc chắn game là 1.6.15.";
        else if (!dung) m.dong[6] = "Chưa hỗ trợ phiên bản này nên không cài. Hãy cập nhật game lên 1.6.15.";
        m.dong[7] = "Nhật ký: " LOG;
        m.dong[8] = smapi ? "Bản có SMAPI: đã có trên thẻ, nhấn Y để mở. Nhật ký: nhat-ky-smapi.txt" : "Bản có SMAPI: chưa có, xem Cách 3 trong hướng dẫn.";
        snprintf(nut, sizeof nut, "%s%s", smapi ? "Y  Mở bản SMAPI     " : "", !ok ? "+  Thoát" : dung ? "A  Cài hoặc cập nhật     X  Gỡ     +  Thoát" : khong_ro ? "Giữ L rồi nhấn A  Vẫn cài     X  Gỡ     +  Thoát" : "X  Gỡ     +  Thoát"); m.nut = nut;
        u64 k = cho_nut(&m); bao = NULL;
        if (k & HidNpadButton_Plus) break;
        if (smapi && (k & HidNpadButton_Y)) {   // SMAPI cần trọn bộ nhớ, mở từ Album thì không đủ
            AppletType a = appletGetAppletType();
            if (a != AppletType_Application && a != AppletType_SystemApplication) { bao = "Thoát ra, giữ R và mở một game bất kỳ để vào Homebrew Menu, rồi thử lại."; mau = DO; continue; }
            if (envHasNextLoad() && R_SUCCEEDED(envSetNextLoad(SMAPI, "\"" SMAPI "\""))) { ghi_log("Mở bản SMAPI"); break; }
            bao = "Không mở được từ đây. Hãy chọn smapi_nx trong Homebrew Menu."; mau = DO; continue;
        }
        if (!ok) continue;
        bool cai = k & HidNpadButton_A, go = k & HidNpadButton_X;
        if (cai && !dung && !(khong_ro && (padGetButtons(&pad) & HidNpadButton_L))) continue;
        if (!cai && !go) continue;
        ghi_log(cai ? "Bắt đầu cài" : "Bắt đầu gỡ"); *loi = 0;
        memset(m.dong, 0, sizeof m.dong); m.mau = 0; m.dong[0] = cai ? "Đang cài, đừng tắt máy hay rút thẻ nhớ." : "Đang gỡ, đừng tắt máy hay rút thẻ nhớ."; m.nut = NULL;
        pt_cu = -1; appletLockExit(); appletSetAutoSleepDisabled(true);
        bool xong = cai ? cai_vao(&c, loi, sizeof loi) : go_ra(&c, loi, sizeof loi);
        appletSetAutoSleepDisabled(false); appletUnlockExit();
        ghi_log("%s: %s", xong ? "XONG" : "LỖI", loi); if (!xong) ghi_log("Mã lỗi hệ thống tệp: 0x%x", fsdevGetLastResult());
        static char l2[600]; snprintf(l2, sizeof l2, "%s", loi);
        bao = !xong ? l2 : cai ? "Đã cài xong. Mở game là có tiếng Việt." : "Đã gỡ xong, game trở về như cũ."; mau = xong ? XANH : DO;
    }
    framebufferClose(&fb); romfsExit(); return 0;
}

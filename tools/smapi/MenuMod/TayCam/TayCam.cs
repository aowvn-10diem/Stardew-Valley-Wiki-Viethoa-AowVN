#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace AowVN.MenuMod.TayCam
{
    public enum HinhNut { TuNhan, Xbox, PlayStation, Switch }

    /// <summary>Phần người chơi đã chỉnh, lưu chung cho mọi ván. Chỉ ghi các việc khác mặc định.</summary>
    public sealed class CaiDatTayCam
    {
        public Dictionary<string, string> Nut { get; set; } = new();
        /// <summary>Phím bàn phím của 4 ô "phím của mod".</summary>
        public Keys[] PhimMod { get; set; } = Array.Empty<Keys>();
        public int VungChet { get; set; }
        public bool DoiCan { get; set; }
        public HinhNut Hinh { get; set; }
    }

    /// <summary>
    /// Nối bộ đổi phím vào game: sửa trạng thái tay cầm ngay sau khi game đọc xong, trước khi game, SMAPI và mọi mod nhìn thấy.
    /// Nhờ vậy đổi một chỗ là câu cá, trò chơi nhỏ, menu và mod khác đều theo.
    /// </summary>
    internal static class TayCam
    {
        private const string KhoaLuu = "tay-cam";
        private static IModHelper Helper = null!;
        private static IMonitor NhatKy = null!;

        public static CaiDatTayCam CaiDat { get; private set; } = new();
        public static Dictionary<string, Gan> Bang { get; private set; } = BoDoiPhim.Doc(new Dictionary<string, string>());
        /// <summary>False khi máy không cho sửa vào chỗ đọc tay cầm: màn hình báo rõ thay vì cho chỉnh mà không có tác dụng.</summary>
        public static bool ChayDuoc { get; private set; }

        private sealed class MotNguoi { public readonly BoDoiPhim Bo = new(); public int Lan = -1; public long PhimToi; }
        private static readonly ConditionalWeakTable<InputState, MotNguoi> CacNguoi = new();
        private static int Lan;     // tăng mỗi lần đổi cài đặt, để bộ của từng người chơi nạp lại

        /// <summary>Đang chờ người chơi bấm nút để gán: game không được thấy nút nào.</summary>
        public static bool Nghe => Environment.TickCount64 < NgheToi;
        private static long NgheToi;
        /// <summary>Nút thật đang giữ và tay cầm có đang nối không, chưa qua đổi phím.</summary>
        public static Nut That { get; private set; }
        public static bool CoTayCam { get; private set; }
        /// <summary>Tay cầm đang chạy thẳng như game gốc, không qua bộ đổi phím, nên phím của việc thêm không được phát ra.</summary>
        public static bool DiThang { get; private set; } = true;

        public static void Noi(IModHelper helper, IMonitor nhatKy, string ma)
        {
            (Helper, NhatKy) = (helper, nhatKy);
            try
            {
                if (helper.Data.ReadGlobalData<CaiDatTayCam>(KhoaLuu) is { } luu) CaiDat = luu;
            }
            catch (Exception e) { nhatKy.Log("Không đọc được cài đặt tay cầm, dùng mặc định: " + e.Message, LogLevel.Warn); }
            CaiDat.Nut ??= new();
            CaiDat.PhimMod = (CaiDat.PhimMod ?? Array.Empty<Keys>()).Concat(new Keys[BoDoiPhim.SoPhimMod]).Take(BoDoiPhim.SoPhimMod).ToArray();
            Bang = BoDoiPhim.Doc(CaiDat.Nut);
            try
            {
                var h = new Harmony(ma + ".TayCam");
                h.Patch(AccessTools.Method(typeof(InputState), nameof(InputState.UpdateStates)), postfix: new HarmonyMethod(typeof(TayCam), nameof(SauKhiDoc)));
                h.Patch(AccessTools.Method(typeof(Game1), nameof(Game1.CheckGamepadMode)), postfix: new HarmonyMethod(typeof(TayCam), nameof(SauKhiXetKieu)));
                ChayDuoc = true;
            }
            catch (Exception e) { nhatKy.Log("Máy này không đổi phím tay cầm được: " + e, LogLevel.Warn); }
        }

        public static void Luu()
        {
            CaiDat.Nut = BoDoiPhim.Ghi(Bang);
            Lan++;
            try { Helper.Data.WriteGlobalData(KhoaLuu, CaiDat); }
            catch (Exception e) { NhatKy.Log("Không lưu được cài đặt tay cầm: " + e.Message, LogLevel.Warn); }
        }

        public static void VeGoc()
        {
            CaiDat = new CaiDatTayCam { PhimMod = CaiDat.PhimMod, Hinh = CaiDat.Hinh };
            Bang = BoDoiPhim.Doc(CaiDat.Nut);
            Luu();
        }

        /// <summary>Gọi lại mỗi khung hình khi còn nghe. Menu bị đóng ngang thì tự hết sau nửa giây, tay cầm không bị treo.</summary>
        public static void GiuNghe() => NgheToi = Environment.TickCount64 + 500;
        /// <summary>Thôi nghe. Nút vừa bấm phải thả ra thì game mới thấy lại, không thì nó bấm luôn vào menu.</summary>
        public static void ThoiNghe() { NgheToi = 0; Lan++; }

        private static Lop LopHienTai() =>
            Game1.currentMinigame != null && Game1.activeClickableMenu == null && Game1.textEntry == null ? Lop.Choi
            : Game1.textEntry != null || Game1.chatBox?.isActive() == true || Game1.activeClickableMenu is not (null or BobberBar) ? Lop.Menu     // thanh câu cá là menu nhưng bấm như đang chơi
            : Lop.Choi;

        private static Nut DocNut(GamePadState s)
        {
            Nut n = Nut.Khong;
            foreach (Nut x in BoDoiPhim.TatCa)
                if (s.IsButtonDown((Buttons)(int)x)) n |= x;
            return n;
        }

        private static void SauKhiDoc(InputState __instance, ref GamePadState ____currentGamepadState, ref KeyboardState ____currentKeyboardState)
        {
            try { Doi(__instance, ref ____currentGamepadState, ref ____currentKeyboardState); }
            catch (Exception e) { NhatKy.LogOnce("Lỗi khi đổi phím tay cầm: " + e, LogLevel.Error); }
        }

        private static void Doi(InputState may, ref GamePadState tay, ref KeyboardState banPhim)
        {
            bool nguoiDau = Game1.game1?.IsMainInstance != false;
            if (nguoiDau) (CoTayCam, That) = (tay.IsConnected, tay.IsConnected ? DocNut(tay) : Nut.Khong);
            MotNguoi nguoi = CacNguoi.GetOrCreateValue(may);
            if (banPhim.GetPressedKeys().Length > 0) nguoi.PhimToi = 0;     // người chơi gõ bàn phím thật
            if (!tay.IsConnected) return;       // Android báo nút Quay lại của máy bằng một tay cầm chưa nối, để nguyên
            if (Nghe) { tay = new GamePadState(Vector2.Zero, Vector2.Zero, 0f, 0f, (Buttons)0); return; }

            if (nguoi.Lan != Lan) { nguoi.Bo.Nap(CaiDat.Nut); nguoi.Lan = Lan; }
            Nut that = DocNut(tay);
            long luc = Environment.TickCount64;
            if (nguoi.Bo.DoiVeGoc(that, luc) && !nguoi.Bo.NhuGoc)
            {
                VeGoc();
                nguoi.Bo.Nap(CaiDat.Nut);
                nguoi.Lan = Lan;
                Game1.playSound("achievement");
                if (Context.IsWorldReady) Game1.addHUDMessage(new HUDMessage("Đã đưa nút tay cầm về mặc định", HUDMessage.newQuest_type));
                NhatKy.Log("Người chơi giữ Back và Start: đưa nút tay cầm về mặc định.", LogLevel.Info);
            }
            if (nguoiDau) DiThang = nguoi.Bo.NhuGoc && !nguoi.Bo.DangCho && CaiDat.VungChet <= 0 && !CaiDat.DoiCan;
            if (nguoi.Bo.NhuGoc && !nguoi.Bo.DangCho && CaiDat.VungChet <= 0 && !CaiDat.DoiCan) return;

            var (nut, phim) = nguoi.Bo.Buoc(that, LopHienTai(), luc);
            Vector2 Can(Vector2 v) { var (x, y) = BoDoiPhim.VungChet(v.X, v.Y, CaiDat.VungChet); return new(x, y); }
            Vector2 trai = Can(tay.ThumbSticks.Left), phai = Can(tay.ThumbSticks.Right);
            if (CaiDat.DoiCan) (trai, phai) = (phai, trai);
            // cò bấm nửa chừng vẫn cho game thấy lực thật nếu cò đó chưa đổi việc
            float Co(Nut co, float luc0) => (nut & co) == 0 ? 0f : (that & co) != 0 ? luc0 : 1f;
            Buttons ra = (Buttons)(int)nut;
            if (tay.IsButtonDown(Buttons.BigButton)) ra |= Buttons.BigButton;
            tay = new GamePadState(trai, phai, Co(Nut.LT, tay.Triggers.Left), Co(Nut.RT, tay.Triggers.Right), ra);

            Keys[] them = phim.Select(PhimThat).Where(k => k != Keys.None).ToArray();
            if (them.Length == 0) return;
            // game giữ trạng thái bàn phím thêm một khung hình sau khi thả nút, nên phải nhớ quá lúc thả một chút
            if (banPhim.GetPressedKeys().Length == 0) nguoi.PhimToi = luc + 150;
            banPhim = new KeyboardState(banPhim.GetPressedKeys().Union(them).ToArray(), banPhim.CapsLock, banPhim.NumLock);
        }

        /// <summary>Phím mà game hoặc mod đang chờ cho việc này. Lấy theo cài đặt bàn phím của người chơi.</summary>
        private static Keys PhimThat(string ten) =>
            ten == "wiki" ? Wiki.WikiTrongGame.Phim
            : ten.StartsWith("mod", StringComparison.Ordinal) ? CaiDat.PhimMod[ten[3] - '1']
            : AccessTools.Field(typeof(Options), ten)?.GetValue(Game1.options) is InputButton[] o ? Game1.options.getFirstKeyboardKeyFromInputButtonList(o) : Keys.None;

        // Game thấy có phím bàn phím là chuyển sang kiểu chuột và bàn phím. Phím do tay cầm phát ra thì phải tính là đang dùng tay cầm.
        private static void SauKhiXetKieu()
        {
            if (!Game1.options.gamepadControls && Game1.options.gamepadMode == Options.GamepadModes.Auto && Game1.input.GetGamePadState().IsConnected
                && CacNguoi.TryGetValue(Game1.input, out MotNguoi? n) && n.PhimToi > Environment.TickCount64)
                Game1.options.gamepadControls = true;
        }

        private static HinhNut HinhMay = HinhNut.Xbox;
        private static long LucNhan = -5000;

        /// <summary>Kiểu hình nút để vẽ. Tự nhận theo tên tay cầm hệ máy báo, không rõ thì vẽ kiểu Xbox như game.</summary>
        public static HinhNut HinhDangDung()
        {
            if (CaiDat.Hinh != HinhNut.TuNhan) return CaiDat.Hinh;
            long luc = Environment.TickCount64;
            if (luc - LucNhan > 2000)
            {
                LucNhan = luc;
                string ten = "";
                try { if (CoTayCam) ten = GamePad.GetCapabilities(Game1.playerOneIndex).DisplayName ?? ""; } catch { }
                bool Co(params string[] s) => s.Any(x => ten.Contains(x, StringComparison.OrdinalIgnoreCase));
                HinhMay = Co("PS3", "PS4", "PS5", "DualShock", "DualSense", "Sony", "PlayStation") ? HinhNut.PlayStation : Co("Nintendo", "Switch", "Joy-Con") ? HinhNut.Switch : HinhNut.Xbox;
            }
            return HinhMay;
        }
    }
}

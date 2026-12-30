#nullable enable
#if ANDROID
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Mobile;

namespace AowVN.MenuMod.CoGian
{
    /// <summary>
    /// Để game tự vừa mọi tỉ lệ màn hình. Bản gốc chỉ đo màn hình một lần lúc mở, theo cỡ máy tính bằng inch, nên màn vuông thì menu tràn ra ngoài,
    /// còn gập, mở máy hoặc chia đôi màn hình thì giữ cỡ cũ. Ở đây mỗi nhịp đều so cỡ màn hình và menu đang mở, có đổi mới xếp lại.
    /// </summary>
    internal static class TuCoGian
    {
        /// <summary>Cỡ khung vẽ và mật độ điểm ảnh thật lúc này; máy thử trên PC thay bằng số giả.</summary>
        internal static Func<(int W, int H, int MatDo)> DoMan = ManAndroid.Do;
        /// <summary>Lề phải chừa vì khuyết màn hình, tính bằng điểm ảnh; null là để nguyên số game đã đo.</summary>
        internal static Func<int, int, int?> DoLe = ManAndroid.Le;
        internal static Action<string> Ghi = _ => { };

        /// <summary>Menu tự xếp lại được khi đổi cỡ. Các menu khác được giữ nguyên khung cũ, cả khung thu vừa màn hình cho tới khi đóng.</summary>
        private static readonly Type[] TuXep = { typeof(GameMenu), typeof(TitleMenu), typeof(SpecialOrdersBoard), typeof(Billboard), typeof(DialogueBox), typeof(ShopMenu), typeof(CarpenterMenu) };

        private static readonly Type Man = typeof(Game1).Assembly.GetType("StardewValley.Mobile.MobileDisplay")!;
        private static readonly PropertyInfo CoGiaoDien = AccessTools.Property(Man, "MenuButtonScale"), CoCanh = AccessTools.Property(Man, "ZoomScale");
        private static readonly FieldInfo MenuDangMo = AccessTools.Field(typeof(Game1), "_activeClickableMenu"), MenuCon = AccessTools.Field(typeof(TitleMenu), "_subMenu");

        private static int nhipDoi, hong;
        private static bool leDaNoi;
        private static (int W, int H, int MatDo) da, cho;
        private static (int W, int H) khungNut;
        private static Options? tuyChon;
        private static WeakReference<IClickableMenu>? menuGiu;
        private static (int W, int H) khungGiu;

        internal static void Noi(Harmony h)
        {
            HarmonyMethod Ham(string ten) => new(typeof(TuCoGian), ten);
            void Va(MethodBase? dich, string? truoc = null, string? sau = null, string? ma = null, string? cuoi = null)
            {
                try { h.Patch(dich ?? throw new MissingMethodException(truoc ?? sau ?? ma), truoc == null ? null : Ham(truoc), sau == null ? null : Ham(sau), ma == null ? null : Ham(ma), cuoi == null ? null : Ham(cuoi)); }
                catch (Exception e) { Ghi($"Không vá được {dich?.DeclaringType?.Name}.{dich?.Name}: {e.Message}"); }
            }
            Va(AccessTools.Method(typeof(Game1), nameof(Game1.SetWindowSize)), ma: nameof(KhongDoiChoRongCao));
            Va(AccessTools.Method(typeof(TitleMenu), "ShouldShrinkLogo"), sau: nameof(LogoNho));
            Va(AccessTools.Constructor(typeof(TailoringMenu), Type.EmptyTypes), truoc: nameof(HaTran), cuoi: nameof(TraTran));
            Va(AccessTools.Constructor(typeof(DyeMenu), Type.EmptyTypes), truoc: nameof(HaTran), cuoi: nameof(TraTran));
            Va(AccessTools.Method(typeof(IClickableMenu), nameof(IClickableMenu.drawTextureBoxWithIconAndText)), truoc: nameof(ChuVuaNut));
            Va(AccessTools.Method(typeof(MobileCustomizer), "setUpPositions"), sau: nameof(ChuaChoNutXong));
        }

        /// <summary>Gọi sau mỗi lần game cập nhật, trước khi vẽ.</summary>
        internal static void Nhip()
        {
            if (hong > 2 || Game1.options == null || Game1.graphics?.GraphicsDevice == null || GameRunner.instance?.gameInstances.Count != 1) return;
            try { Lam(); }
            catch (Exception e) { hong++; Ghi("Không co giãn được theo màn hình: " + e); }
        }

        private static void Lam()
        {
            var m = DoMan();
            if (m.W < 200 || m.H < 200 || m.MatDo < 50) return;
            // lúc xoay hoặc gập, hệ điều hành báo vài cỡ trung gian: chờ số đứng yên. Màn dọc chờ lâu hơn vì thường chỉ là lúc máy chưa xoay xong
            if (m != cho) { cho = m; nhipDoi = 0; }
            if (m != da && da.W > 0 && ++nhipDoi < (m.H > m.W * 1.2f ? 30 : 4)) return;

            bool doiMan = m != da, lechKhung = Game1.graphics.PreferredBackBufferWidth != m.W || Game1.graphics.PreferredBackBufferHeight != m.H;
            var goc = TinhTiLe.Goc(m.W, m.H, m.MatDo);
            var it = TinhTiLe.ToiThieu(m.W, m.H);
            float nen = TinhTiLe.Vua(goc.GiaoDien, m.W, m.H, it.Rong, it.Cao);

            var menu = Game1.activeClickableMenu is TitleMenu ? TitleMenu.subMenu ?? Game1.activeClickableMenu : Game1.activeClickableMenu;
            var can = CanCho(menu, m.W < m.H * 1.5f);
            float tiLe = can.W > 0 ? TinhTiLe.Vua(nen, m.W, m.H, can.W, can.H) : nen;
            float dang = (float)CoGiaoDien.GetValue(null)!;
            if (doiMan || lechKhung || Math.Abs(tiLe - dang) > 0.003f)
            {
                float canhCu = (float)CoCanh.GetValue(null)!, canhMoi = TinhTiLe.Canh(goc.KhungCanh, m.W, m.H);
                CoGiaoDien.SetValue(null, tiLe);
                CoCanh.SetValue(null, canhMoi);
                if (doiMan && Math.Abs(PinchZoom.Instance.ZoomLevel - canhCu) < 0.003f) PinchZoom.Instance.SetZoomLevel(canhMoi);  // người chơi chưa tự thu phóng
                if ((doiMan && da.W > 0 || tiLe < 1f || leDaNoi) && DoLe(m.W, m.H) is { } le)
                {
                    leDaNoi = tiLe < 1f;
                    int diem = tiLe < 1f ? (int)Math.Ceiling(le / tiLe) : le;   // lề tính bằng điểm giao diện, giao diện nhỏ đi thì cần nhiều điểm hơn
                    Game1.xEdge = Math.Min(tiLe < 1f ? 180 : 90, diem);
                    Game1.toolbarPaddingX = diem;
                }
                Game1.graphics.PreferredBackBufferWidth = m.W;
                Game1.graphics.PreferredBackBufferHeight = m.H;
                Game1.options.platformClampValues();
                XepLai(menu);
                if (doiMan || lechKhung) Ghi($"Màn hình {m.W}x{m.H}, {m.MatDo} dpi: giao diện {tiLe:0.##} (gốc {goc.GiaoDien:0.##}), khung {Khung(m, tiLe)}.");
                da = m;
            }
            if (Math.Abs(tiLe - nen) < 0.003f) XepNut(Khung(m, nen));
        }

        private static (int W, int H) Khung((int W, int H, int) m, float tiLe) => ((int)Math.Ceiling(m.W / tiLe), (int)Math.Ceiling(m.H / tiLe));

        /// <summary>Các màn của mod này (menu MOD, wiki) tự xếp lại được như các menu trong TuXep.</summary>
        private static bool BietXep(IClickableMenu? menu) => menu != null && (menu.GetType().Assembly == typeof(TuCoGian).Assembly || Array.Exists(TuXep, t => t.IsInstanceOfType(menu)));

        /// <summary>Menu đang mở cần khung rộng cao bao nhiêu; 0 là không đòi gì hơn mức chung.</summary>
        private static (int W, int H) CanCho(IClickableMenu? menu, bool hep)
        {
            switch (menu)
            {
                case null: menuGiu = null; return default;
                case SpecialOrdersBoard: return (1400, 800);    // bảng cố định 1352 x 792
                case GameMenu: return (hep ? 1280 : 1200, 0);   // hẹp hơn thì trang Sưu tập mất cột đầu; màn gần vuông còn thêm tên mục đè sang cột bên
                case CarpenterMenu: return (1200, 0);
            }
            if (BietXep(menu)) return default;
            if (menuGiu == null || !menuGiu.TryGetTarget(out var cu) || cu != menu)
            {
                menuGiu = new(menu);
                khungGiu = (Game1.uiViewport.Width, Game1.uiViewport.Height);
            }
            return khungGiu;
        }

        /// <summary>Dựng lại khung vẽ. Menu không tự xếp lại được thì cất đi trong lúc đó, vì hàm đổi cỡ chung của game chỉ dời nền mà bỏ quên các nút.</summary>
        private static void XepLai(IClickableMenu? menu)
        {
            bool giu = menu != null && !BietXep(menu);
            FieldInfo o = menu != null && ReferenceEquals(MenuCon.GetValue(null), menu) ? MenuCon : MenuDangMo;
            if (giu) o.SetValue(null, null);
            try { Game1.game1.Window_ClientSizeChanged(null, null); }   // làm ngay; refreshWindowSettings hoãn tới lượt vẽ sau
            finally { if (giu) o.SetValue(null, menu); }
        }

        /// <summary>Cần và hai nút cảm ứng: giữ khoảng cách tới mép khi màn hình đổi cỡ, và không để nút nào nằm ngoài màn hình.</summary>
        private static void XepNut((int W, int H) moi)
        {
            var o = Game1.options;
            if (Game1.gameMode != 3 || Game1.virtualJoypad == null || o.joystickConfigs == null || ReferenceEquals(o, tuyChon) && moi == khungNut) return;
            var cu = ReferenceEquals(o, tuyChon) ? khungNut : moi;
            tuyChon = o;
            khungNut = moi;
            bool doi = false;
            foreach (int[] c in o.joystickConfigs.Values)
            {
                if (c.Length < 9) continue;
                for (int i = 0; i < 9; i += 3)
                {
                    if (c[i] <= 0 || c[i + 1] == 0 && c[i + 2] == 0) continue;     // chưa đặt, game tự chọn chỗ
                    var (x, y) = TinhTiLe.DoiCho(c[i + 1], c[i + 2], c[i], cu, moi);
                    doi |= x != c[i + 1] || y != c[i + 2];
                    (c[i + 1], c[i + 2]) = (x, y);
                }
                // màn hẹp đi nhiều thì hai nút bị dồn vào một chỗ: để game đặt lại chỗ mặc định
                if (c[4] + c[5] != 0 && new Rectangle(c[4], c[5], c[3], c[3]).Intersects(new Rectangle(c[7], c[8], c[6], c[6])) || c[1] + c[0] > c[4] && c[4] > 0 && Math.Abs(c[2] - c[5]) < c[0])
                {
                    for (int i = 0; i < 9; i += 3) c[i + 1] = c[i + 2] = 0;
                    doi = true;
                }
            }
            if (!doi || !o.joystickConfigs.TryGetValue(o.weaponControl, out int[]? d) || d.Length < 9) return;
            o.positionJoystick = new(d[1], d[2]);
            o.positionButtonA = new(d[4], d[5]);
            o.positionButtonB = new(d[7], d[8]);
            Game1.virtualJoypad.gameWindowSizeChanged(default, default);
        }

        // ---- các chỗ của game chỉ đúng với màn ngang ----

        /// <summary>Game coi màn cao hơn rộng là máy chưa xoay xong nên đổi chỗ hai số. Máy gập, máy vuông có khung vẽ cao hơn rộng thật, đổi chỗ là hình lệch và chạm trật.</summary>
        internal static IEnumerable<CodeInstruction> KhongDoiChoRongCao(IEnumerable<CodeInstruction> ma)
        {
            var ds = ma.ToList();
            int i = ds.FindIndex(c => c.opcode == OpCodes.Bge || c.opcode == OpCodes.Bge_S);
            if (i < 1 || ds[i - 1].operand is not FieldInfo { Name: "Height" }) { Ghi("SetWindowSize khác bản đã biết, để nguyên."); return ds; }
            ds[i] = new CodeInstruction(OpCodes.Br, ds[i].operand);
            ds.InsertRange(i, new[] { new CodeInstruction(OpCodes.Pop), new CodeInstruction(OpCodes.Pop) });
            return ds;
        }

        /// <summary>Logo màn hình chính rộng 1200 điểm nhưng game chỉ xét chiều cao.</summary>
        internal static void LogoNho(TitleMenu __instance, ref bool __result) => __result |= __instance.width < 1240;

        /// <summary>Bàn may và chậu nhuộm lấy bề rộng hình theo chiều cao màn hình, màn vuông thì hình chiếm hết chỗ của chữ: cho chúng dựng như màn ngang.</summary>
        internal static void HaTran(out int __state)
        {
            __state = Game1.uiViewport.Height;
            Game1.uiViewport.Height = Math.Min(__state, Game1.uiViewport.Width * 3 / 5);
        }
        internal static void TraTran(int __state) { if (__state > 0) Game1.uiViewport.Height = __state; }

        /// <summary>Chữ dài hơn nút thì xuống dòng; game chỉ biết bỏ hình đi cho rộng thêm.</summary>
        internal static void ChuVuaNut(SpriteFont font, ref string text, int width, int height)
        {
            if (string.IsNullOrEmpty(text) || text.Contains('\n') || height < 64 || font.MeasureString(text).X <= width - 16) return;
            text = TinhTiLe.HaiDong(text);
        }

        /// <summary>Chữ "Bỏ phần Mở đầu" bị nút xong đè lên.</summary>
        internal static void ChuaChoNutXong(MobileCustomizer __instance)
        {
            if (__instance.skipIntroButton is not { } o || __instance.okButton is not { } xong) return;
            float nua = Game1.smallFont.MeasureString(Game1.content.LoadString("Strings\\UI:Character_SkipIntro")).X / 2f;
            int thua = (int)(o.bounds.Center.X + nua) + 12 - xong.bounds.X;
            if (thua > 0) o.bounds.X -= thua;
        }
    }
}
#endif

#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace AowVN.MenuMod.Wiki
{
    public sealed class CaiDatWiki
    {
        public bool HienNut { get; set; } = true;
        public bool DaChiDan { get; set; }
        public List<string> VuaDoc { get; set; } = new();
    }

    /// <summary>
    /// Các lối mở wiki: phím F3, bấm cần trái của tay cầm, nút sách cạnh đồng hồ, trang Tùy chọn, thẻ trong menu MOD.
    /// Đang rê vào một món trong túi, rương, cửa hàng thì mở thẳng trang của món đó, đóng lại là về đúng menu cũ.
    /// </summary>
    internal static class WikiTrongGame
    {
        public const Keys Phim = Keys.F3;       // game bản phát hành và các mod hay dùng không lấy phím này
        private const string KhoaLuu = "wiki";
        private static IModHelper Helper = null!;
        private static IMonitor May = null!;
        private static CaiDatWiki CaiDat = new();

        public static volatile KhoWiki? Kho;
        public static string Loi { get; private set; } = "";
        public static IReadOnlyList<string> VuaDoc => CaiDat.VuaDoc;
        public static void NhatKy(string s) => May.LogOnce(s, LogLevel.Trace);

        public static void Noi(IModHelper helper, IMonitor may)
        {
            (Helper, May) = (helper, may);
            try { if (helper.Data.ReadGlobalData<CaiDatWiki>(KhoaLuu) is { } c) CaiDat = c; }
            catch (Exception e) { may.Log("Không đọc được cài đặt wiki, dùng mặc định: " + e.Message, LogLevel.Trace); }
            CaiDat.VuaDoc ??= new();

            helper.Events.GameLoop.GameLaunched += (_, _) => Task.Run(NapKho);
            helper.Events.Input.ButtonPressed += (_, e) =>
            {
                bool can = e.Button == SButton.LeftStick && (TayCam.TayCam.DiThang || Game1.activeClickableMenu != null);
                if (e.Button != SButton.F3 && !can || TayCam.TayCam.Nghe) return;
                if (BatTat()) helper.Input.Suppress(e.Button);
            };
            helper.Events.GameLoop.UpdateTicked += (_, e) => { if (e.IsMultipleOf(6) && Context.IsWorldReady && Game1.activeClickableMenu != null) GoiY.Nghe(); };
            helper.Events.GameLoop.SaveLoaded += (_, _) => { GoiY.Quen(); HinhWiki.Quen(); GanNut(); };
            helper.Events.GameLoop.DayStarted += (_, _) => { GanNut(); ChiDan(); };
            helper.Events.GameLoop.ReturnedToTitle += (_, _) => { GoiY.Quen(); HinhWiki.Quen(); };
        }

        private static void NapKho()
        {
            string tep = Path.Combine(Helper.DirectoryPath, "wiki.zip");
            try
            {
                var k = new KhoWiki(tep);
                Kho = k;
                k.Nap();
                May.Log($"Wiki trong game: {k.Trang.Length} trang, cập nhật {k.Ban}.", LogLevel.Trace);
            }
            catch (Exception e)
            {
                Loi = File.Exists(tep) ? "Gói wiki bị hỏng. Hãy cài lại bản game mới nhất." : "Bản này chưa kèm gói wiki.";
                May.Log("Không mở được gói wiki: " + e, LogLevel.Warn);
            }
        }

        private static void Luu()
        {
            try { Helper.Data.WriteGlobalData(KhoaLuu, CaiDat); }
            catch (Exception e) { May.Log("Không lưu được cài đặt wiki: " + e.Message, LogLevel.Trace); }
        }

        public static void DaDoc(TrangWiki t)
        {
            if (CaiDat.VuaDoc.FirstOrDefault() == t.Khoa) return;
            CaiDat.VuaDoc.Remove(t.Khoa);
            CaiDat.VuaDoc.Insert(0, t.Khoa);
            if (CaiDat.VuaDoc.Count > 12) CaiDat.VuaDoc.RemoveRange(12, CaiDat.VuaDoc.Count - 12);
            Luu();
        }

        public static bool HienNut { get => CaiDat.HienNut; set { CaiDat.HienNut = value; Luu(); } }

        // ===== Mở =====

        /// <summary>Câu nhắc cách mở nhanh, đúng với máy đang chơi.</summary>
        public static string CachMo =>
#if ANDROID || IOS
            "Bấm nút sách cạnh đồng hồ để mở nhanh.";
#else
            Game1.options.gamepadControls ? NutMo is { } n ? $"Bấm {n} để mở nhanh." : "Gán nút mở nhanh ở thẻ Phím tay cầm." : "Bấm F3 để mở nhanh. Trỏ vào món đồ rồi bấm F3 để xem món đó.";
#endif

        /// <summary>Tên nút tay cầm đang mở wiki, null nếu người chơi đã bỏ.</summary>
        private static string? NutMo
        {
            get
            {
                TayCam.Gan g = TayCam.TayCam.Bang["wiki"];
                if (g.Trong) return null;
                string ten = g.Bam == TayCam.Nut.LS ? "xuống cần trái" : TayCam.HinhNutTayCam.Ten(g.Bam);
                return g.Giu == TayCam.Nut.Khong ? ten : TayCam.HinhNutTayCam.Ten(g.Giu) + " + " + ten;
            }
        }

        /// <summary>Phím tắt: đang mở wiki thì đóng, không thì mở. Trả về false nếu lúc này không mở được.</summary>
        private static bool BatTat()
        {
            IClickableMenu? m = Game1.activeClickableMenu;
            if (m is TitleMenu)
            {
                if (TitleMenu.subMenu is MenuWiki w) { w.Dong(); return true; }
                return false;       // màn hình chính có thẻ wiki trong nút MOD
            }
            while (m?.GetChildMenu() is { } con) m = con;
            if (m is MenuWiki dang) { dang.Dong(); return true; }
            if (!Context.IsWorldReady || Kho == null || Game1.textEntry != null || Game1.chatBox?.isActive() == true) return false;
            if (m == null) return MoKhiChoi();
            // chỉ mở chồng lên menu khi biết đang trỏ vào món gì, để F3 không chen ngang chỗ khác
            if (MonDangTro(m) is not { } mon || GoiY.CuaMon(Kho, mon) is not { } t) return false;
            Game1.playSound("bigSelect");
            m.SetChildMenu(new MenuWiki(null, t.Trang, t.Neo));
            return true;
        }

        private static bool MoKhiChoi()
        {
            if (Kho == null || Game1.activeClickableMenu != null || !Context.IsPlayerFree && !(Game1.CurrentEvent is { playerControlSequence: true } && Game1.player.CanMove)) return false;
            Game1.playSound("bigSelect");
            Mod.MoWiki();
            return true;
        }

        private static readonly string[] TenO = { "hoveredItem", "hoverItem", "lastCookingHover" };

        /// <summary>Món mà menu đang hiện chú thích. Mỗi menu để ở một trường riêng và bản Android để kín, nên phải dò theo tên.</summary>
        internal static Item? MonDangTro(IClickableMenu m)
        {
            if (m is GameMenu g) m = g.GetCurrentPage();
            for (Type? t = m.GetType(); t != null && t != typeof(IClickableMenu); t = t.BaseType)
                foreach (string ten in TenO)
                    if (t.GetField(ten, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)?.GetValue(m) is Item i) return i;
            return null;
        }

        /// <summary>Ô đất đang được trỏ chuột vào, null khi chơi bằng cảm ứng hay tay cầm.</summary>
        public static Vector2? OTro()
        {
#if ANDROID || IOS
            return null;
#else
            if (!Context.IsWorldReady || Game1.options.gamepadControls || NutSach.VuaBam) return null;
            return Game1.currentCursorTile;
#endif
        }

        /// <summary>Mở trang trên wiki thật. Trả về câu báo cho người chơi.</summary>
        public static string MoWeb(TrangWiki t)
        {
            string dia = KhoWiki.Nguon + "w/" + t.Khoa;
            try
            {
#if ANDROID
                var i = new global::Android.Content.Intent(global::Android.Content.Intent.ActionView, global::Android.Net.Uri.Parse(dia));
                i.AddFlags(global::Android.Content.ActivityFlags.NewTask);
                global::Android.App.Application.Context.StartActivity(i);
                return "Đã mở trang trong trình duyệt.";
#elif IOS
                CauIos.MoTrang(dia);
                return "Đã mở trang trong trình duyệt.";
#else
                if (typeof(Mod).Assembly.GetType("AowVN.KhoMod.MangSwitch") == null)     // Switch không có trình duyệt
                {
                    if (MoTrinhDuyet.Mo(dia, NhatKy)) return "Đã mở trang trong trình duyệt.";
                    if (MoTrinhDuyet.ChepLink(dia)) return "Đã chép link, dán vào trình duyệt để xem.";
                }
#endif
            }
            catch (Exception e) { NhatKy("Không mở được trình duyệt: " + e.Message); }
            return "Xem trên máy khác: " + dia;
        }

        // ===== Nút trên màn hình =====

        private static void GanNut()
        {
            IList ds = (IList)Game1.onScreenMenus;      // máy tính là IList, Android là List
            if (!ds.OfType<NutSach>().Any()) ds.Add(new NutSach());
        }

        /// <summary>Lần đầu vào ván: chỉ một lần cách mở.</summary>
        private static void ChiDan()
        {
            if (CaiDat.DaChiDan || Kho == null) return;
            CaiDat.DaChiDan = true;
            Luu();
            Game1.addHUDMessage(new HUDMessage("Có wiki trong game! " + CachMo.Split('.')[0] + ".", HUDMessage.newQuest_type) { timeLeft = 9000f });
        }

        /// <summary>Nút hình cuốn sách cạnh đồng hồ. Là một menu nổi của game nên tự ẩn khi có sự kiện, tự nhận chuột và chạm.</summary>
        internal sealed class NutSach : IClickableMenu
        {
            /// <summary>Wiki vừa được mở bằng nút này, nên con trỏ không trỏ vào vật nào.</summary>
            public static bool VuaBam { get; private set; }

            private static Rectangle Cho
            {
                get
                {
                    Rectangle q = Game1.dayTimeMoneyBox.questButton.bounds;
#if ANDROID
                    float to = Game1.DateTimeScale;
                    return new((int)((q.X - 76) * to), (int)(q.Y * to), (int)(64 * to), (int)(64 * to));
#else
                    return new(q.X - 64, q.Y - 2, 48, 48);
#endif
                }
            }

            private static bool Hien => HienNut && Kho != null && Game1.activeClickableMenu == null && !Game1.eventUp && Game1.farmEvent == null && Game1.displayHUD && Game1.currentMinigame == null;

            public override bool isWithinBounds(int x, int y) => Hien && Cho.Contains(x, y);

            public override void receiveLeftClick(int x, int y, bool playSound = true)
            {
                if (!this.isWithinBounds(x, y) || !Game1.player.CanMove) return;
                VuaBam = true;
                try { MoKhiChoi(); } finally { VuaBam = false; }
            }

            public override void draw(SpriteBatch b)
            {
                if (!Hien) return;
                Rectangle c = Cho;
                bool tren = c.Contains(Game1.getMouseX(), Game1.getMouseY());
                float to = c.Width / 16f * (tren ? 1.1f : 1f);
                var giua = new Vector2(c.Center.X, c.Center.Y);
                Rectangle o = Game1.getSourceRectForStandardTileSheet(Game1.objectSpriteSheet, MenuWiki.SachWiki, 16, 16);
                b.Draw(Game1.objectSpriteSheet, giua + new Vector2(-3, 3), o, Color.Black * 0.35f, 0f, new Vector2(8, 8), to, SpriteEffects.None, 0.98f);
                b.Draw(Game1.objectSpriteSheet, giua, o, Color.White, 0f, new Vector2(8, 8), to, SpriteEffects.None, 0.99f);
#if !ANDROID && !IOS
                if (tren) drawHoverText(b, "Tra cứu wiki (F3)", Game1.smallFont);
#endif
            }
        }
    }
}

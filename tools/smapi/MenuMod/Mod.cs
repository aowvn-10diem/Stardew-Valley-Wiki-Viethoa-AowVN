#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace AowVN.MenuMod
{
    /// <summary>Phần API của Generic Mod Config Menu mà mod này dùng (nếu người chơi có cài).</summary>
    public interface IGmcm { void OpenModMenu(IManifest mod); }

    internal sealed class MucMod
    {
        public string Ten = "", TacGia = "", BanSo = "", MaMod = "";
        public string ThuMuc = "";      // đường dẫn thật hiện tại
        public bool DangBat;            // theo tên thư mục hiện tại
        public bool MuonBat;            // sau khi người chơi bấm
        public IModInfo? DaTai;
        public string DuongDan = "";    // tính từ thư mục Mods, chỉ dùng trên Android
        public bool Khoa;               // chính menu này: tắt thì hết cách bật lại trong game
    }

    public sealed class Mod : StardewModdingAPI.Mod
    {
        /// <summary>Danh sách đổi tên thư mục, SMAPI Việt hóa thực hiện ở đầu lần mở game sau (lúc này DLL của mod chưa bị khóa).</summary>
        private static string TepCho => Path.Combine(Constants.GamePath, "smapi-internal", "aowvn-bat-tat-mod.txt");
        private static readonly Color MauChu = Game1.textColor;
        internal static IGmcm? Gmcm;

        private static Mod Toi = null!;

#if ANDROID
        // màn cảm ứng: nút to hơn, lùi khỏi phần khuyết màn hình
        private Rectangle Nut => new(Math.Max(20, Game1.xEdge + 8), 24, 168, 100);
#else
        private Rectangle Nut => new(20, 76, 132, 76);
#endif

        public override void Entry(IModHelper helper)
        {
            Toi = this;
            helper.Events.GameLoop.GameLaunched += (_, _) => Gmcm = helper.ModRegistry.GetApi<IGmcm>("spacechase0.GenericModConfigMenu");
            helper.Events.Display.RenderedActiveMenu += (_, e) =>
            {
                if (!this.OManHinhChinh())
                    return;
                Rectangle n = this.Nut;
                bool tren = n.Contains(Game1.getMouseX(true), Game1.getMouseY(true));
                IClickableMenu.drawTextureBox(e.SpriteBatch, Game1.menuTexture, new Rectangle(0, 256, 60, 60), n.X, n.Y, n.Width, n.Height, tren ? Color.Wheat : Color.White);
                Vector2 co = Game1.dialogueFont.MeasureString("MOD");
                Utility.drawTextWithShadow(e.SpriteBatch, "MOD", Game1.dialogueFont, new Vector2(n.Center.X - co.X / 2, n.Center.Y - co.Y / 2 + 4), MauChu);
                Game1.activeClickableMenu!.drawMouse(e.SpriteBatch);
            };
#if ANDROID
            CauAndroid.GhiNhoLucMo();
            // chạm màn hình không sinh SButton ổn định, nên bắt ngay ở hàm nhận chạm của màn hình chính (SMAPI Android cũng làm vậy với nút nhật ký)
            var harmony = new HarmonyLib.Harmony(this.ModManifest.UniqueID);
            harmony.Patch(HarmonyLib.AccessTools.Method(typeof(TitleMenu), nameof(TitleMenu.receiveLeftClick)), prefix: new HarmonyLib.HarmonyMethod(typeof(Mod), nameof(TruocKhiCham)));
#else
            helper.Events.Input.ButtonPressed += (_, e) =>
            {
                if (e.Button is SButton.MouseLeft or SButton.ControllerA && this.OManHinhChinh() && this.Nut.Contains(Game1.getMouseX(true), Game1.getMouseY(true)))
                {
                    helper.Input.Suppress(e.Button);
                    Game1.playSound("bigSelect");
                    TitleMenu.subMenu = this.TaoMenu();
                }
            };
#endif
            helper.Events.Display.MenuChanged += (_, e) =>
            {
                if (e.NewMenu is GameMenu g && g.pages.OfType<OptionsPage>().FirstOrDefault() is { } trang)
                    helper.Reflection.GetField<List<OptionsElement>>(trang, "options").GetValue().Insert(0, new OptionsButton("Danh sách mod", () => Game1.activeClickableMenu = this.TaoMenu()));
            };
        }

#if ANDROID
        private static bool TruocKhiCham(int x, int y)
        {
            if (!Toi.OManHinhChinh() || !Toi.Nut.Contains(x, y))
                return true;
            Game1.playSound("bigSelect");
            TitleMenu.subMenu = Toi.TaoMenu();
            return false;
        }
#endif

        private bool OManHinhChinh() => Game1.activeClickableMenu is TitleMenu t && TitleMenu.subMenu == null && !t.isTransitioningButtons && t.buttonsToShow > 0 && t.titleInPosition;

        internal static MenuMod MenuMoi() => Toi.TaoMenu();

        private MenuMod TaoMenu() => new(this.TimMod(), this.LuuThayDoi);

        private List<MucMod> TimMod()
        {
            var ds = new List<MucMod>();
            // đường dẫn đích -> trạng thái đang chờ
            var cho = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            if (File.Exists(TepCho))
                foreach (string d in File.ReadAllLines(TepCho))
                    if (d.Split('\t') is [var tu, var den])
                        cho[tu] = !Path.GetFileName(den).StartsWith('.');
            this.Quet(new DirectoryInfo(Path.GetDirectoryName(this.Helper.DirectoryPath)!), ds, cho, 0);
            return ds.OrderBy(m => m.Ten, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        private void Quet(DirectoryInfo thuMuc, List<MucMod> ds, Dictionary<string, bool> cho, int sau)
        {
            foreach (DirectoryInfo d in thuMuc.EnumerateDirectories())
            {
                string tep = Path.Combine(d.FullName, "manifest.json");
                if (!File.Exists(tep))
                {
                    if (sau < 3)
                        this.Quet(d, ds, cho, sau + 1);
                    continue;
                }
                var m = new MucMod { ThuMuc = d.FullName, Ten = d.Name.TrimStart('.'), DangBat = !d.Name.StartsWith('.') };
                try
                {
                    var k = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(tep));
                    string Lay(string ten) => k.GetValue(ten, StringComparison.OrdinalIgnoreCase)?.ToString() ?? "";
                    if (Lay("Name") != "") m.Ten = Lay("Name");
                    m.TacGia = Lay("Author"); m.BanSo = Lay("Version"); m.MaMod = Lay("UniqueID");
                }
                catch (Exception e)
                {
                    this.Monitor.Log($"Không đọc được {tep}: {e.Message}", LogLevel.Trace);
                }
#if ANDROID
                CauAndroid.DocTrangThai(m, Path.GetRelativePath(Path.GetDirectoryName(this.Helper.DirectoryPath)!, d.FullName));
#else
                m.MuonBat = cho.TryGetValue(d.FullName, out bool b) ? b : m.DangBat;
#endif
                m.DaTai = m.DangBat ? this.Helper.ModRegistry.Get(m.MaMod) : null;
                m.Khoa = m.MaMod == this.ModManifest.UniqueID;
                ds.Add(m);
            }
        }

        private void LuuThayDoi(List<MucMod> ds)
        {
#if ANDROID
            CauAndroid.Luu(ds);
#else
            string[] dong = ds.Where(m => m.MuonBat != m.DangBat)
                .Select(m => m.ThuMuc + "\t" + Path.Combine(Path.GetDirectoryName(m.ThuMuc)!, (m.MuonBat ? "" : ".") + Path.GetFileName(m.ThuMuc).TrimStart('.')))
                .ToArray();
            if (dong.Length > 0)
                File.WriteAllLines(TepCho, dong);
            else
                File.Delete(TepCho);
#endif
        }
    }

    internal sealed class MenuMod : IClickableMenu
    {
        private const int CaoDong = 84;
#if ANDROID
        private const int Le = 260, CoMui = 88; // chừa chỗ cho nút cuộn to, dễ chạm
#else
        private const int Le = 160, CoMui = 44;
#endif
        private readonly List<MucMod> Ds;
        private readonly Action<List<MucMod>> Luu;
        private int Dau;
        private string Nhac = "";
        private readonly int SoDong;
        private readonly ClickableTextureComponent Len, Xuong;

        public MenuMod(List<MucMod> ds, Action<List<MucMod>> luu)
            : base(0, 0, 0, 0, showUpperRightCloseButton: false)
        {
            this.Ds = ds;
            this.Luu = luu;
            this.width = Math.Min(1000, Game1.uiViewport.Width - Le);
            this.height = Math.Min(700, Game1.uiViewport.Height - 64);
            this.xPositionOnScreen = (Game1.uiViewport.Width - this.width) / 2;
            this.yPositionOnScreen = (Game1.uiViewport.Height - this.height) / 2;
            this.SoDong = Math.Max(1, (this.height - 190) / CaoDong);
            int x = this.xPositionOnScreen + this.width + 8;
            float co = CoMui / 11f;
            this.upperRightCloseButton = new ClickableTextureComponent(new Rectangle(x - 36, this.yPositionOnScreen - 16, (int)(12 * co), (int)(12 * co)), Game1.mouseCursors, new Rectangle(337, 494, 12, 12), co);
            this.Len = new ClickableTextureComponent(new Rectangle(x, this.yPositionOnScreen + 100, CoMui, (int)(12 * co)), Game1.mouseCursors, new Rectangle(421, 459, 11, 12), co);
            this.Xuong = new ClickableTextureComponent(new Rectangle(x, this.yPositionOnScreen + this.height - 14 * CoMui / 11 - 54, CoMui, (int)(12 * co)), Game1.mouseCursors, new Rectangle(421, 472, 11, 12), co);
        }

        private Rectangle Dong(int i) => new(this.xPositionOnScreen + 32, this.yPositionOnScreen + 104 + i * CaoDong, this.width - 64, CaoDong - 8);
        private static Rectangle Chinh(Rectangle r) => new(r.Right - 170, r.Y + 8, 156, r.Height - 16);
        private static bool ChinhDuoc(MucMod m) => Mod.Gmcm != null && m.DaTai != null;

        private void Cuon(int n)
        {
            int moi = Math.Clamp(this.Dau + n, 0, Math.Max(0, this.Ds.Count - this.SoDong));
            if (moi != this.Dau)
            {
                this.Dau = moi;
                Game1.playSound("shiny4");
            }
        }

        public override void receiveScrollWheelAction(int direction) => this.Cuon(direction > 0 ? -1 : 1);

        public override void receiveLeftClick(int x, int y, bool playSound = true)
        {
            if (this.upperRightCloseButton.containsPoint(x, y)) { this.Dong(); return; }
            if (this.Len.containsPoint(x, y)) { this.Cuon(-1); return; }
            if (this.Xuong.containsPoint(x, y)) { this.Cuon(1); return; }
#if ANDROID
            if (OManChinh && this.NutThem.Contains(x, y)) { Game1.playSound("bigSelect"); if (!CauAndroid.Goi("MoQuanLy")) this.Nhac = "Không mở được. Hãy giữ biểu tượng game, chọn Quản lý mod."; return; }
            if (OManChinh && this.NutMoLai.Contains(x, y)) { Game1.playSound("bigSelect"); if (!CauAndroid.Goi("MoLaiGame")) this.Nhac = "Không tự mở lại được. Hãy tắt hẳn game rồi mở lại."; return; }
#endif
            for (int i = 0; i < this.SoDong && this.Dau + i < this.Ds.Count; i++)
            {
                Rectangle r = this.Dong(i);
                if (!r.Contains(x, y))
                    continue;
                MucMod m = this.Ds[this.Dau + i];
                if (ChinhDuoc(m) && Chinh(r).Contains(x, y))
                {
                    try { Mod.Gmcm!.OpenModMenu(m.DaTai!.Manifest); }
                    catch { Game1.playSound("cancel"); this.Nhac = m.Ten + " không có phần cấu hình trong game."; }
                    return;
                }
                if (m.Khoa) { Game1.playSound("cancel"); return; }
                this.Nhac = "";
                m.MuonBat = !m.MuonBat;
                this.Luu(this.Ds);
                Game1.playSound("drumkit6");
            }
        }

        public override void receiveKeyPress(Microsoft.Xna.Framework.Input.Keys key)
        {
            if (key == Microsoft.Xna.Framework.Input.Keys.Escape || Game1.options.doesInputListContain(Game1.options.menuButton, key))
                this.Dong();
        }

#if ANDROID
        /// <summary>Hai nút thoát game chỉ hiện ở màn hình chính, để không làm mất phần chơi chưa lưu trong ngày.</summary>
        private static bool OManChinh => Game1.activeClickableMenu is TitleMenu;
        private Rectangle NutMoLai => new(this.xPositionOnScreen + this.width - 32 - 210, this.yPositionOnScreen + this.height - 88, 210, 64);
        private Rectangle NutThem => new(this.NutMoLai.X - 12 - 190, this.NutMoLai.Y, 190, 64);

        private static void VeNut(SpriteBatch b, Rectangle c, string chu)
        {
            drawTextureBox(b, Game1.mouseCursors, new Rectangle(432, 439, 9, 9), c.X, c.Y, c.Width, c.Height, Color.White, 4f, false);
            Vector2 co = Game1.smallFont.MeasureString(chu);
            b.DrawString(Game1.smallFont, chu, new Vector2(c.Center.X - co.X / 2, c.Center.Y - co.Y / 2 + 2), Game1.textColor);
        }
#endif

        private void Dong()
        {
            Game1.playSound("bigDeSelect");
            if (Game1.activeClickableMenu is TitleMenu) TitleMenu.subMenu = null;
            else Game1.exitActiveMenu();
        }

        public override void draw(SpriteBatch b)
        {
            b.Draw(Game1.fadeToBlackRect, new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height), Color.Black * 0.5f);
            drawTextureBox(b, this.xPositionOnScreen, this.yPositionOnScreen, this.width, this.height, Color.White);
            Utility.drawTextWithShadow(b, "Danh sách mod", Game1.dialogueFont, new Vector2(this.xPositionOnScreen + 40, this.yPositionOnScreen + 32), Game1.textColor);
            string so = $"SMAPI {Constants.ApiVersion}, bật {this.Ds.Count(m => m.MuonBat)}/{this.Ds.Count}";
            Utility.drawTextWithShadow(b, so, Game1.smallFont, new Vector2(this.xPositionOnScreen + this.width - 60 - Game1.smallFont.MeasureString(so).X, this.yPositionOnScreen + 44), Game1.textColor);

            for (int i = 0; i < this.SoDong && this.Dau + i < this.Ds.Count; i++)
            {
                MucMod m = this.Ds[this.Dau + i];
                Rectangle r = this.Dong(i);
                if (r.Contains(Game1.getMouseX(), Game1.getMouseY()))
                    b.Draw(Game1.staminaRect, r, Color.Wheat * 0.6f);
                b.Draw(Game1.mouseCursors, new Vector2(r.X + 12, r.Y + 20), new Rectangle(m.MuonBat ? 236 : 227, 425, 9, 9), Color.White * (m.Khoa ? 0.5f : 1f), 0f, Vector2.Zero, 4f, SpriteEffects.None, 1f);
                float mo = m.MuonBat ? 1f : 0.55f;
                b.DrawString(Game1.smallFont, Cat($"{m.Ten} {m.BanSo}", r.Width - 260), new Vector2(r.X + 68, r.Y + 8), Game1.textColor * mo);
                string phu = m.MuonBat != m.DangBat ? (m.MuonBat ? "Sẽ bật khi mở lại game" : "Sẽ tắt khi mở lại game")
                    : !m.DangBat ? "Đang tắt"
                    : m.DaTai == null ? "Không tải được, xem cửa sổ SMAPI để biết lý do"
                    : "Đang chạy" + (m.TacGia == "" ? "" : ", tác giả " + m.TacGia);
                Color mau = m.MuonBat != m.DangBat ? Color.DarkGreen : m.DangBat && m.DaTai == null ? Color.DarkRed : Game1.textColor * 0.7f;
                b.DrawString(Game1.smallFont, Cat(phu, r.Width - 260), new Vector2(r.X + 68, r.Y + 40), mau);
                if (ChinhDuoc(m))
                {
                    Rectangle c = Chinh(r);
                    drawTextureBox(b, Game1.mouseCursors, new Rectangle(432, 439, 9, 9), c.X, c.Y, c.Width, c.Height, Color.White, 4f, false);
                    Vector2 co = Game1.smallFont.MeasureString("Cấu hình");
                    b.DrawString(Game1.smallFont, "Cấu hình", new Vector2(c.Center.X - co.X / 2, c.Center.Y - co.Y / 2 + 2), Game1.textColor);
                }
            }

            bool doi = this.Ds.Any(m => m.MuonBat != m.DangBat);
            string nhac = this.Nhac != "" ? this.Nhac : doi ? "Đã ghi nhận. Đóng rồi mở lại game để áp dụng." : "Bấm vào mod để bật hoặc tắt.";
#if ANDROID
            if (OManChinh)
            {
                VeNut(b, this.NutThem, "Thêm mod");
                VeNut(b, this.NutMoLai, "Mở lại game");
                nhac = Cat(this.Nhac != "" ? this.Nhac : doi ? "Mở lại game để áp dụng." : "Chạm vào mod để bật, tắt.", this.NutThem.X - this.xPositionOnScreen - 56);
            }
#endif
            b.DrawString(Game1.smallFont, nhac, new Vector2(this.xPositionOnScreen + 40, this.yPositionOnScreen + this.height - 68), doi ? Color.DarkGreen : Game1.textColor);
            if (this.Dau > 0) this.Len.draw(b);
            if (this.Dau + this.SoDong < this.Ds.Count) this.Xuong.draw(b);
            this.upperRightCloseButton.draw(b);
            this.drawMouse(b);
        }

        private static string Cat(string s, int rong)
        {
            if (Game1.smallFont.MeasureString(s).X <= rong)
                return s;
            while (s.Length > 1 && Game1.smallFont.MeasureString(s + "...").X > rong)
                s = s[..^1];
            return s + "...";
        }
    }
}

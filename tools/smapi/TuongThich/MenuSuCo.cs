#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace AowVN.TuongThich
{
    /// <summary>Báo cho người chơi biết mod nào có chuyện: dải chữ ở màn hình chính, lời nhắc ở góc màn hình lúc chơi, mục trong Tùy chọn.</summary>
    internal static class BaoSuCo
    {
        private static IMonitor NhatKy = null!;
        private static bool AnDai;
        private static int DotDaXem, DotDaNhac, Cho;
        private static Rectangle Dai, NutAn;

        public static void Noi(IModHelper giup, IMonitor nhatKy, Func<string, bool> daNhan)
        {
            NhatKy = nhatKy;
            DauVang.Tep = Path.Combine(giup.DirectoryPath, "lan-choi-truoc.txt");
            try { DauVang.DocLanTruoc(); } catch (Exception e) { nhatKy.Log("Không đọc được dấu lần chơi trước: " + e.Message, LogLevel.Trace); }
            giup.Events.GameLoop.GameLaunched += (_, _) =>
            {
                DanhSachMod.LamMoi();
                try { DanhSachMod.BaoBiBo(daNhan); } catch (Exception e) { nhatKy.Log("Không đọc được mod bị bỏ: " + e, LogLevel.Trace); }
            };
            giup.Events.GameLoop.SaveLoaded += (_, _) => { DotDaNhac = Kho.Dot; Cho = 600; DauVang.Ghi(false); };
            giup.Events.GameLoop.DayStarted += (_, _) => { DauVang.Ghi(false); if (Game1.player != null) MaCu.ChiSo.Dat(Game1.player); };
            giup.Events.GameLoop.UpdateTicked += (_, _) => { MaCu.HinhDong.Chuyen(); MaCu.Game1Cu.Den(); };
            giup.Events.GameLoop.ReturnedToTitle += (_, _) => { DauVang.Xoa(); AnDai = false; MaCu.ChiSo.Quen(); };
            AppDomain.CurrentDomain.ProcessExit += (_, _) => { if (!Vang) DauVang.Xoa(); };
            giup.Events.GameLoop.OneSecondUpdateTicked += (_, _) => Nhac();
            giup.Events.Display.RenderedActiveMenu += (_, e) => VeDai(e.SpriteBatch);
            giup.Events.Input.ButtonPressed += (_, e) =>
            {
                if (e.Button is not (SButton.MouseLeft or SButton.ControllerA) || !HienDai) return;
                var p = new Point(Game1.getMouseX(true), Game1.getMouseY(true));
                if (NutAn.Contains(p)) { AnDai = true; DotDaXem = Kho.Dot; Game1.playSound("bigDeSelect"); }
                else if (Dai.Contains(p)) { Game1.playSound("bigSelect"); Mo(); }
                else return;
                giup.Input.Suppress(e.Button);
            };
            giup.Events.Display.MenuChanged += (_, e) =>
            {
                if (e.NewMenu is GameMenu g && Kho.Dot > 0 && g.pages.OfType<OptionsPage>().FirstOrDefault() is { } trang)
                    try { giup.Reflection.GetField<List<OptionsElement>>(trang, "options").GetValue().Insert(0, new OptionsButton($"Mod cần xem lại ({Kho.TheoMod().Length})", Mo)); }
                    catch (Exception loi) { nhatKy.LogOnce("Không thêm được mục trong Tùy chọn: " + loi.Message, LogLevel.Trace); }
            };
            try
            {
                // chạm trên điện thoại không sinh SButton ổn định, nên nghe thẳng hàm nhận chạm của màn hình chính
                if (Constants.TargetPlatform.ToString() == "Android")
                    new Harmony("AowVN.TuongThich.Bao").Patch(AccessTools.Method(typeof(TitleMenu), nameof(TitleMenu.receiveLeftClick)), prefix: new HarmonyMethod(typeof(BaoSuCo), nameof(TruocCham)) { priority = Priority.First });
            }
            catch (Exception e) { nhatKy.Log("Không nghe được chạm: " + e.Message, LogLevel.Trace); }
        }

        /// <summary>SMAPI vừa đóng game vì lỗi: giữ dấu lại cho lần sau.</summary>
        public static bool Vang;

        private static bool TruocCham(int x, int y)
        {
            if (!HienDai) return true;
            if (NutAn.Contains(x, y)) { AnDai = true; DotDaXem = Kho.Dot; Game1.playSound("bigDeSelect"); return false; }
            if (!Dai.Contains(x, y)) return true;
            Game1.playSound("bigSelect");
            Mo();
            return false;
        }

        private static void Nhac()
        {
            if (!Context.IsWorldReady || Kho.Dot == DotDaNhac || Cho > 0 && (Cho -= 60) > 0) return;
            SuCo[] ds = Kho.TatCa().Skip(Math.Max(0, DotDaNhac)).ToArray();
            DotDaNhac = Kho.Dot;
            Cho = 60 * 120;     // tối đa hai phút một lời nhắc
            if (ds.LastOrDefault() is not { } s) return;
            Game1.addHUDMessage(new HUDMessage($"{Chu.Loc(Game1.smallFont, s.TenMod)}: {DocLoi.ChuyenGi(s).ToLowerInvariant()}. Xem ở Tùy chọn, mục Mod cần xem lại.", HUDMessage.error_type) { timeLeft = 7000f });
        }

        private static bool HienDai => !(AnDai && DotDaXem == Kho.Dot) && Kho.Dot > 0 && Game1.activeClickableMenu is TitleMenu t && TitleMenu.subMenu == null && !t.isTransitioningButtons && t.buttonsToShow > 0 && t.titleInPosition;

        private static void VeDai(SpriteBatch b)
        {
            if (!HienDai) return;
            var mod = Kho.TheoMod();
            int nang = mod.Count(m => m.Ds.Any(s => s.Nang)), rongMan = Game1.uiViewport.Width;
            string s = (nang > 0 ? $"{nang} mod chưa chạy được" : $"{mod.Length} mod có chỗ cần xem") + (rongMan > 700 ? ". Bấm để xem cách sửa." : ". Xem cách sửa.");
            s = Chu.Cat(Game1.smallFont, s, rongMan - 180);
            Vector2 co = Game1.smallFont.MeasureString(s);
            int rong = (int)co.X + 48 + 44 + 56, x = (rongMan - rong) / 2;
            Dai = new Rectangle(x, 12, rong, 68);
            NutAn = new Rectangle(Dai.Right - 60, Dai.Y, 60, 68);
            bool tren = Dai.Contains(Game1.getMouseX(true), Game1.getMouseY(true));
            IClickableMenu.drawTextureBox(b, Game1.mouseCursors, new Rectangle(384, 396, 15, 15), Dai.X, Dai.Y, Dai.Width, Dai.Height, tren ? Color.Wheat : Color.White, 4f, false);
            b.Draw(Game1.mouseCursors, new Vector2(Dai.X + 26, Dai.Y + 14), new Rectangle(403, 496, 5, 14), Color.White, 0f, Vector2.Zero, 3f, SpriteEffects.None, 1f);
            Utility.drawTextWithShadow(b, s, Game1.smallFont, new Vector2(Dai.X + 56, Dai.Center.Y - co.Y / 2 + 2), Game1.textColor);
            b.Draw(Game1.mouseCursors, new Vector2(NutAn.X + 12, NutAn.Y + 18), new Rectangle(337, 494, 12, 12), Color.White, 0f, Vector2.Zero, 2.6f, SpriteEffects.None, 1f);
            Game1.activeClickableMenu.drawMouse(b);
        }

        public static void Mo()
        {
            DotDaXem = DotDaNhac = Kho.Dot;
            AnDai = true;
            Dat(new MenuSuCo(NhatKy));
        }

        internal static void Dat(IClickableMenu m) { if (Game1.activeClickableMenu is TitleMenu) TitleMenu.subMenu = m; else Game1.activeClickableMenu = m; }

        /// <summary>Hàm mở màn hình của mod Menu MOD, nếu bản đang cài có.</summary>
        public static Action? CuaMenuMod(string ham)
        {
            try
            {
                Type? t = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "AowVN.MenuMod")?.GetType("AowVN.MenuMod.Mod");
                MethodInfo? m = t?.GetMethod(ham, BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, Type.EmptyTypes, null);
                object? toi = m is { IsStatic: false } ? t!.GetField("Toi", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null) : null;
                return m == null || !m.IsStatic && toi == null ? null : () => m.Invoke(toi, null);
            }
            catch { return null; }
        }
    }

    internal static class Chu
    {
        /// <summary>Bỏ ký tự phông không có: tên mod trên mạng có đủ loại, đo hay vẽ đều văng.</summary>
        public static string Loc(SpriteFont f, string s) => string.Concat(s.Replace('\t', ' ').Where(c => c == '\n' || f.Characters.Contains(c)));

        public static string Cat(SpriteFont f, string s, int rong)
        {
            s = Loc(f, s).Replace('\n', ' ');
            if (f.MeasureString(s).X <= rong) return s;
            while (s.Length > 1 && f.MeasureString(s + "...").X > rong) s = s[..^1];
            return s.TrimEnd() + "...";
        }

        /// <summary>Xuống dòng, từ nào dài hơn cả hàng (đường dẫn, tên lớp) thì bẻ ngang.</summary>
        public static IEnumerable<string> Xuong(SpriteFont f, string s, int rong)
        {
            foreach (string doan in Loc(f, s).Split('\n'))
            {
                string d = "";
                foreach (string tu0 in doan.Split(' '))
                {
                    string tu = tu0;
                    while (f.MeasureString(tu).X > rong)
                    {
                        if (d != "") { yield return d; d = ""; }
                        int n = tu.Length - 1;
                        while (n > 1 && f.MeasureString(tu[..n]).X > rong) n--;
                        yield return tu[..n];
                        tu = tu[n..];
                    }
                    string t = d == "" ? tu : d + " " + tu;
                    if (f.MeasureString(t).X > rong) { yield return d; d = tu; }
                    else d = t;
                }
                yield return d;
            }
        }
    }

    /// <summary>Danh sách mod có chuyện và cách sửa từng mod. Màn rộng thì hai bên, màn hẹp thì chọn rồi mới sang trang chi tiết.</summary>
    internal sealed class MenuSuCo : IClickableMenu
    {
        private readonly IMonitor NhatKy;
        private (string Ma, string Ten, SuCo[] Ds)[] Mod;
        private int Dot, Chon, DauDs, DauChu;
        private bool XemChiTiet;
        private string Bao = "Chọn một mod để xem cách sửa.";
        private List<(string S, Color M)> Dong = new();
        private Task<(string Bao, string Tep)>? DangGoi;
        private readonly Action? MoTui = BaoSuCo.CuaMenuMod("MoTui") ?? null, MoTai = BaoSuCo.CuaMenuMod("MoMenuTai");
        private int KeoTu = -1, KeoDau;
        private const int CaoHang = 84, Le = 28;

        public MenuSuCo(IMonitor nhatKy)
        {
            this.NhatKy = nhatKy;
            this.Mod = Kho.TheoMod();
            this.Dot = Kho.Dot;
            this.XepCho();
        }

        // ---- chỗ đặt ----

        private bool Rong => this.width >= 940;
        private int CaoDong => Game1.smallFont.LineSpacing;
        private Rectangle Than => new(this.xPositionOnScreen + Le, this.yPositionOnScreen + 92, this.width - 2 * Le, this.height - 92 - 142);
        private Rectangle VungDs => this.Rong ? new(this.Than.X, this.Than.Y, this.Than.Width * 38 / 100, this.Than.Height) : this.Than;
        private Rectangle VungChu => this.Rong ? new(this.VungDs.Right + 12, this.Than.Y, this.Than.Right - this.VungDs.Right - 12, this.Than.Height) : this.Than;
        private int SoHang => Math.Max(1, this.VungDs.Height / CaoHang);
        private int SoDong => Math.Max(1, (this.VungChu.Height - 40) / this.CaoDong);
        private bool HienDs => this.Rong || !this.XemChiTiet;
        private bool HienChu => this.Rong || this.XemChiTiet;
        private int YNut => this.yPositionOnScreen + this.height - 84;
        private Rectangle NutDong => new(this.xPositionOnScreen + this.width - 76, this.yPositionOnScreen + 16, 56, 56);

        private void XepCho()
        {
            int vw = Game1.uiViewport.Width, vh = Game1.uiViewport.Height;
            this.width = Math.Min(1240, vw - 32);
            this.height = Math.Min(vh > vw ? 1200 : 820, vh - 32);
            this.xPositionOnScreen = (vw - this.width) / 2;
            this.yPositionOnScreen = (vh - this.height) / 2;
            this.DungChu();
            this.DungDiem();
        }

        public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds) => this.XepCho();

        private List<(string Chu, Rectangle O, Action Lam)> Nut()
        {
            var ra = new List<(string, Rectangle, Action)>();
            var ds = new List<(string Chu, Action Lam)>();
            if (this.HienChu && this.Mod.Length > 0) ds.Add(("Gói cho AI", () => this.Goi(new[] { this.Mod[this.Chon].Ma }, this.Mod[this.Chon].Ten)));
            if (this.Mod.Length > 1 && this.HienDs) ds.Add(("Gói tất cả", () => this.Goi(this.Mod.Select(m => m.Ma).ToArray(), "tat-ca")));
            if (this.MoTai != null && this.HienChu) ds.Add(("Tải mod", this.MoTai));
            if (this.MoTui != null) ds.Add(("Túi mod", this.MoTui));
            if (!this.HienDs) ds.Add(("Quay lại", () => { this.XemChiTiet = false; this.DungDiem(); }));
            int cho = this.width - 2 * Le, x = this.xPositionOnScreen + this.width - Le;
            int moi = Math.Min(200, ds.Count == 0 ? 200 : (cho - 10 * (ds.Count - 1)) / ds.Count);
            foreach (var (chu, lam) in ds)
            {
                x -= moi;
                ra.Add((chu, new Rectangle(x, this.YNut, moi, 60), lam));
                x -= 10;
            }
            return ra;
        }

        private void DungDiem()
        {
            this.allClickableComponents = new List<ClickableComponent>();
            void Them(Rectangle r) => this.allClickableComponents.Add(new ClickableComponent(r, "o") { myID = 700 + this.allClickableComponents.Count, upNeighborID = -99998, downNeighborID = -99998, leftNeighborID = -99998, rightNeighborID = -99998 });
            if (this.HienDs) for (int i = 0; i < Math.Min(this.SoHang, this.Mod.Length - this.DauDs); i++) Them(this.Hang(i));
            foreach (var n in this.Nut()) Them(n.O);
            Them(this.NutDong);
            if (Game1.options.gamepadControls && this.currentlySnappedComponent == null) this.snapToDefaultClickableComponent();
        }

        public override void snapToDefaultClickableComponent()
        {
            this.currentlySnappedComponent = this.allClickableComponents.FirstOrDefault();
            this.snapCursorToCurrentSnappedComponent();
        }

        private Rectangle Hang(int i) => new(this.VungDs.X, this.VungDs.Y + i * CaoHang, this.VungDs.Width, CaoHang - 4);

        // ---- nội dung ----

        private void DungChu()
        {
            this.Dong = new();
            if (this.Mod.Length == 0) return;
            this.Chon = Math.Clamp(this.Chon, 0, this.Mod.Length - 1);
            int rong = this.VungChu.Width - 48;
            void Them(string s, Color m, string dau = "") { foreach (string d in Chu.Xuong(Game1.smallFont, dau + s, rong)) this.Dong.Add((d, m)); }
            var mod = this.Mod[this.Chon];
            Them(mod.Ten, Game1.textColor);
            foreach (SuCo s in mod.Ds)
            {
                this.Dong.Add(("", Color.White));
                Them(DocLoi.ChuyenGi(s) + (s.Lan > 1 ? $" ({s.Lan} lần)" : "") + ".", s.Nang ? Color.DarkRed : new Color(150, 80, 0));
                if (s.DaDo != "") Them(s.DaDo, Color.DarkGreen);
                int i = 1;
                foreach (string c in DocLoi.CachSua(s)) Them(c, Game1.textColor, $"{i++}. ");
                if (s.Loi != "") Them("Lời báo gốc: " + (s.Loi.Length > 260 ? s.Loi[..260] + "..." : s.Loi), Game1.textColor * 0.65f);
            }
            this.DauChu = Math.Clamp(this.DauChu, 0, Math.Max(0, this.Dong.Count - this.SoDong));
        }

        private void Goi(string[] ma, string ten)
        {
            if (this.DangGoi != null) return;
            this.Bao = "Đang gói, chờ chút...";
            this.DangGoi = Task.Run(() => GoiAi.Luu(GoiAi.Tao(ma), ten));
        }

        public override void update(GameTime time)
        {
            base.update(time);
            if (this.DangGoi is { IsCompleted: true } t)
            {
                this.DangGoi = null;
                if (t.IsCompletedSuccessfully) { this.Bao = t.Result.Bao; Game1.playSound("newArtifact"); GoiAi.MoThuMuc(t.Result.Tep); this.NhatKy.Log("Đã gói lỗi mod: " + t.Result.Tep, LogLevel.Info); }
                else { this.Bao = "Không gói được, xem nhật ký SMAPI."; Game1.playSound("cancel"); this.NhatKy.Log("Không gói được lỗi mod: " + t.Exception, LogLevel.Warn); }
            }
            if (Kho.Dot == this.Dot) return;
            string? dang = this.Mod.Length > 0 ? this.Mod[this.Chon].Ma : null;
            this.Dot = Kho.Dot;
            this.Mod = Kho.TheoMod();
            this.Chon = Math.Max(0, Array.FindIndex(this.Mod, m => m.Ma == dang));
            this.DungChu();
            this.DungDiem();
        }

        // ---- bấm ----

        public override void receiveLeftClick(int x, int y, bool playSound = true)
        {
            if (this.NutDong.Contains(x, y)) { this.Dong_(); return; }
            foreach (var n in this.Nut())
                if (n.O.Contains(x, y)) { Game1.playSound("bigSelect"); n.Lam(); return; }
            if (this.HienDs)
                for (int i = 0; i < this.SoHang && this.DauDs + i < this.Mod.Length; i++)
                    if (this.Hang(i).Contains(x, y))
                    {
                        this.Chon = this.DauDs + i;
                        this.DauChu = 0;
                        this.XemChiTiet = true;
                        this.DungChu();
                        this.DungDiem();
                        Game1.playSound("smallSelect");
                        return;
                    }
            if (this.HienChu && this.VungChu.Contains(x, y)) (this.KeoTu, this.KeoDau) = (y, this.DauChu);
        }

        public override void leftClickHeld(int x, int y)
        {
            if (this.KeoTu >= 0) this.DauChu = Math.Clamp(this.KeoDau + (this.KeoTu - y) / this.CaoDong, 0, Math.Max(0, this.Dong.Count - this.SoDong));
        }

        public override void releaseLeftClick(int x, int y) => this.KeoTu = -1;

        public override void receiveScrollWheelAction(int direction)
        {
            int n = direction > 0 ? -1 : 1;
            bool ds = this.HienDs && (!this.HienChu || this.VungDs.Contains(Game1.getMouseX(), Game1.getMouseY()));
            if (ds) { this.DauDs = Math.Clamp(this.DauDs + n, 0, Math.Max(0, this.Mod.Length - this.SoHang)); this.DungDiem(); }
            else this.DauChu = Math.Clamp(this.DauChu + 3 * n, 0, Math.Max(0, this.Dong.Count - this.SoDong));
        }

        public override void receiveGamePadButton(Buttons button)
        {
            if (button is Buttons.RightTrigger or Buttons.LeftTrigger or Buttons.RightShoulder or Buttons.LeftShoulder) this.receiveScrollWheelAction(button is Buttons.RightTrigger or Buttons.RightShoulder ? -1 : 1);
            else if (button == Buttons.B) this.Dong_();
            else base.receiveGamePadButton(button);
        }

        public override void receiveKeyPress(Keys key)
        {
            if (key == Keys.Escape || Game1.options.doesInputListContain(Game1.options.menuButton, key)) this.Dong_();
            else if (Game1.options.gamepadControls) base.receiveKeyPress(key);
        }

        /// <summary>Trả false để màn hình chính không vẽ nút QUAY LẠI đè lên hàng nút: màn này có nút đóng riêng, phím Esc và nút B vẫn đóng.</summary>
        public override bool readyToClose() => Game1.activeClickableMenu is not TitleMenu;

        private void Dong_()
        {
            Game1.playSound("bigDeSelect");
            if (!this.Rong && this.XemChiTiet) { this.XemChiTiet = false; this.DungDiem(); return; }
            if (Game1.activeClickableMenu is TitleMenu) TitleMenu.subMenu = null;
            else Game1.exitActiveMenu();
        }

        // ---- vẽ ----

        public override void draw(SpriteBatch b)
        {
            b.Draw(Game1.fadeToBlackRect, new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height), Color.Black * 0.6f);
            drawTextureBox(b, Game1.mouseCursors, new Rectangle(384, 373, 18, 18), this.xPositionOnScreen, this.yPositionOnScreen, this.width, this.height, Color.White, 4f);
            Utility.drawTextWithShadow(b, "Mod cần xem lại", Game1.dialogueFont, new Vector2(this.xPositionOnScreen + Le + 8, this.yPositionOnScreen + 30), Game1.textColor);
            b.Draw(Game1.mouseCursors, new Vector2(this.NutDong.X + 4, this.NutDong.Y + 4), new Rectangle(337, 494, 12, 12), Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, 1f);
            if (this.HienDs)
                for (int i = 0; i < this.SoHang && this.DauDs + i < this.Mod.Length; i++)
                {
                    Rectangle r = this.Hang(i);
                    var m = this.Mod[this.DauDs + i];
                    bool tren = r.Contains(Game1.getMouseX(), Game1.getMouseY()) || this.Rong && this.DauDs + i == this.Chon;
                    drawTextureBox(b, Game1.mouseCursors, new Rectangle(384, 396, 15, 15), r.X, r.Y, r.Width, r.Height, tren ? Color.Wheat : Color.White, 4f, false);
                    Utility.drawTextWithShadow(b, Chu.Cat(Game1.smallFont, m.Ten, r.Width - 40), Game1.smallFont, new Vector2(r.X + 20, r.Y + 11), Game1.textColor);
                    Utility.drawTextWithShadow(b, Chu.Cat(Game1.smallFont, DocLoi.ChuyenGi(m.Ds[0]), r.Width - 40), Game1.smallFont, new Vector2(r.X + 20, r.Y + 11 + this.CaoDong - 4), m.Ds[0].Nang ? Color.DarkRed : new Color(150, 80, 0));
                }
            if (this.HienChu)
            {
                Rectangle r = this.VungChu;
                drawTextureBox(b, Game1.mouseCursors, new Rectangle(384, 396, 15, 15), r.X, r.Y, r.Width, r.Height, Color.White, 4f, false);
                for (int i = 0; i < this.SoDong && this.DauChu + i < this.Dong.Count; i++)
                    Utility.drawTextWithShadow(b, this.Dong[this.DauChu + i].S, Game1.smallFont, new Vector2(r.X + 24, r.Y + 22 + i * this.CaoDong), this.Dong[this.DauChu + i].M);
                if (this.Dong.Count > this.SoDong)
                {
                    int cao = r.Height - 32, thanh = Math.Max(40, cao * this.SoDong / this.Dong.Count);
                    b.Draw(Game1.staminaRect, new Rectangle(r.Right - 18, r.Y + 16 + (cao - thanh) * this.DauChu / (this.Dong.Count - this.SoDong), 6, thanh), new Color(150, 90, 40) * 0.8f);
                }
            }
            int y = this.YNut - 50;
            Utility.drawTextWithShadow(b, Chu.Cat(Game1.smallFont, this.Bao, this.width - 2 * Le - 8), Game1.smallFont, new Vector2(this.xPositionOnScreen + Le + 4, y + 6), Game1.textColor);
            foreach (var n in this.Nut())
            {
                bool tren = n.O.Contains(Game1.getMouseX(), Game1.getMouseY());
                drawTextureBox(b, Game1.mouseCursors, new Rectangle(432, 439, 9, 9), n.O.X, n.O.Y, n.O.Width, n.O.Height, tren ? Color.Wheat : Color.White, 4f, false);
                string s = Chu.Cat(Game1.smallFont, n.Chu, n.O.Width - 12);
                Vector2 co = Game1.smallFont.MeasureString(s);
                Utility.drawTextWithShadow(b, s, Game1.smallFont, new Vector2(n.O.Center.X - co.X / 2, n.O.Center.Y - co.Y / 2 + 2), Game1.textColor);
            }
            this.drawMouse(b);
        }
    }
}

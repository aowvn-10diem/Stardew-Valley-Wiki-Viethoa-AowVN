#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AowVN.KhoMod;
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
        public bool MoiCai;             // cài sau khi mở game, SMAPI chưa tải
        public bool ModCu;              // SMAPI đã nạp tới DLL nhưng chặn, thường vì viết cho bản game cũ
        public bool Thu;                // người chơi đã cho chạy thử ở lần mở sau
        public bool DangThu;            // lần mở này đang chạy thử
        public bool TungVang;           // lần chạy thử trước làm game văng
        public bool Khoa;               // chính menu này: tắt thì hết cách bật lại trong game
    }

    public sealed class Mod : StardewModdingAPI.Mod
    {
        /// <summary>Danh sách đổi tên thư mục, SMAPI Việt hóa thực hiện ở đầu lần mở game sau (lúc này DLL của mod chưa bị khóa).</summary>
        private static string TepCho => Path.Combine(Constants.GamePath, "smapi-internal", "aowvn-bat-tat-mod.txt");
        private static readonly Color MauChu = Game1.textColor;
        internal static IGmcm? Gmcm;

        private static Mod Toi = null!;
        private Kho Kho = null!;
        private string ThuMucMods => Path.GetDirectoryName(this.Helper.DirectoryPath)!;
        /// <summary>Thư mục mod đã có lúc mở game. Mod không nằm trong này là mới cài, chờ mở lại game.</summary>
        internal static readonly HashSet<string> LucMo = new(StringComparer.OrdinalIgnoreCase);

#if ANDROID
        // màn cảm ứng: nút to hơn, lùi khỏi phần khuyết màn hình
        private Rectangle Nut => new(Math.Max(20, Game1.xEdge + 8), 24, 168, 100);
#elif IOS
        private Rectangle Nut => new(Game1.uiViewport.Width * 8 / 100, 24, 168, 100);
#else
        private Rectangle Nut => new(20, 76, 132, 76);
#endif

        public override void Entry(IModHelper helper)
        {
            Toi = this;
#if ANDROID
            const bool android = true;
            LamBai? bai = ChungThucAndroid.Lam;
#else
            const bool android = false;
            LamBai? bai = Ve.KhoaPc(typeof(Mod).Assembly);
#endif
            this.Kho = new Kho(Path.Combine(helper.DirectoryPath, "kho"), android, bai: bai);
            try
            {
                LucMo.UnionWith(CaiDat.Quet(this.ThuMucMods).Values.Select(m => m.ThuMuc));
                string tam = Path.Combine(this.ThuMucMods, CaiDat.ThuMucMoi);   // bản mới đã vào chỗ thì chỉ còn thư mục rỗng
                if (Directory.Exists(tam) && !File.Exists(TepCho)) Directory.Delete(tam, true);
            }
            catch (Exception e) { this.Monitor.Log("Không dọn được thư mục tạm: " + e.Message, LogLevel.Trace); }
            this.TheoDoiChayThu(helper);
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

        /// <summary>Các đoạn hay làm game văng: mở game tới màn hình chính, và vào ván tới lúc ngày đầu chạy ổn. Xem ChayThu.</summary>
        private void TheoDoiChayThu(IModHelper helper)
        {
            string[] thu = LucMo.Where(d => ChayThu.LanNay(d) != null || File.Exists(Path.Combine(d, ChayThu.Phep))).ToArray();
            if (thu.Length == 0)
                return;
            int cho = -1;
            void Danh(bool qua)
            {
                try { ChayThu.QuaDoanKho(LucMo, qua); }
                catch (Exception e) { this.Monitor.Log("Không ghi được dấu chạy thử: " + e.Message, LogLevel.Trace); }
            }
            bool chinh = false;
            helper.Events.GameLoop.UpdateTicked += (_, _) =>
            {
                if (!chinh && this.OManHinhChinh()) { chinh = true; cho = 120; }
                if (cho > 0 && --cho == 0) Danh(true);
            };
            helper.Events.Specialized.LoadStageChanged += (_, e) =>
            {
                if (e.NewStage is StardewModdingAPI.Enums.LoadStage.CreatedBasicInfo or StardewModdingAPI.Enums.LoadStage.SaveParsed) { cho = -1; Danh(false); }
                else if (e.NewStage == StardewModdingAPI.Enums.LoadStage.Ready) cho = 300;
            };
        }

        private static string KhoSaoLuu => Path.Combine(Constants.DataPath, SaoLuu.ThuMuc);

        /// <summary>Bật hay tắt chạy thử. Luôn sao lưu ván trước khi bật, sao lưu hỏng thì không bật. Trả về câu báo cho người chơi.</summary>
        internal static string DoiChayThu(MucMod m)
        {
            try
            {
                if (m.Thu)
                {
                    ChayThu.Dat(m.ThuMuc, false);
                    m.Thu = false;
                    return "Đã thôi chạy thử " + m.Ten + ".";
                }
                string? zip = SaoLuu.Tao(Constants.SavesPath, KhoSaoLuu, DateTime.Now);
                Toi.Monitor.Log(zip == null ? "Chạy thử mod cũ: chưa có ván nào để sao lưu." : "Đã sao lưu ván vào " + zip, LogLevel.Info);
                ChayThu.Dat(m.ThuMuc, true);
                m.Thu = true;
                m.TungVang = false;
                return zip == null ? "Chưa có ván nào để sao lưu. Mở lại game để chạy thử." : "Đã sao lưu ván. Mở lại game để chạy thử.";
            }
            catch (Exception e)
            {
                Toi.Monitor.Log("Không bật được chạy thử: " + e, LogLevel.Warn);
                return "Không sao lưu được ván nên chưa bật mod này.";
            }
        }

        internal static string? BanSaoLuu() { try { return SaoLuu.MoiNhat(KhoSaoLuu); } catch { return null; } }

        internal static string KhoiPhucVan(string zip)
        {
            try { return $"Đã khôi phục {SaoLuu.KhoiPhuc(zip, Constants.SavesPath, KhoSaoLuu, DateTime.Now)} ván. Bản vừa thay cũng được sao lưu."; }
            catch (Exception e)
            {
                Toi.Monitor.Log("Không khôi phục được ván: " + e, LogLevel.Warn);
                return "Không khôi phục được, xem nhật ký SMAPI.";
            }
        }

        private bool OManHinhChinh() => Game1.activeClickableMenu is TitleMenu t && TitleMenu.subMenu == null && !t.isTransitioningButtons && t.buttonsToShow > 0 && t.titleInPosition;

        internal static MenuMod MenuMoi() => Toi.TaoMenu();

        private MenuMod TaoMenu() => new(this.TimMod(), this.LuuThayDoi, this.MoMenuTai);

        private void MoMenuTai()
        {
            void Dat(IClickableMenu m) { if (Game1.activeClickableMenu is TitleMenu) TitleMenu.subMenu = m; else Game1.activeClickableMenu = m; }
            Dat(new MenuTai(new MoiTruongTai
            {
                Kho = this.Kho, Mods = this.ThuMucMods, Tam = Path.Combine(this.Helper.DirectoryPath, "kho", "tam"), Smapi = Constants.ApiVersion.ToString(),
                Quet = () => { List<MucMod> ds = this.TimMod(); return CaiDat.Quet(this.ThuMucMods, m => ds.Any(x => x.ThuMuc == m.ThuMuc && !x.MuonBat)); },
                BatLai = m =>
                {
                    List<MucMod> ds = this.TimMod();
                    foreach (MucMod x in ds.Where(x => x.ThuMuc == m.ThuMuc)) x.MuonBat = true;
                    this.LuuThayDoi(ds);
                },
                GhiCho = cho => File.AppendAllLines(TepCho, cho.Select(x => x.Tu + "\t" + x.Den)),
                NhatKy = s => this.Monitor.Log(s, LogLevel.Trace),
            }, () => Dat(this.TaoMenu())));
        }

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
                if (d.Name is CaiDat.ThuMucMoi or CaiDat.ThuMucCu)
                    continue;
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
#elif IOS
                CauIos.DocTrangThai(m);
#else
                m.MuonBat = cho.TryGetValue(d.FullName, out bool b) ? b : m.DangBat;
#endif
                m.DaTai = m.DangBat ? this.Helper.ModRegistry.Get(m.MaMod) : null;
#if !IOS
                m.MoiCai = m.DangBat && !LucMo.Contains(d.FullName);
#endif
                string? nap = ChayThu.LanNay(d.FullName);
                m.ModCu = m.DangBat && m.DaTai == null && nap != null;
                m.DangThu = nap == "2";
                m.TungVang = ChayThu.TungVang(d.FullName);
                m.Thu = ChayThu.CoPhep(d.FullName);
                m.Khoa = m.MaMod == this.ModManifest.UniqueID;
#if IOS
                m.Khoa |= m.MaMod is "GardenLauncher.MobileControls" or "com.deadakj.sdviostouchcontrols";     // tắt thì mất điều khiển cảm ứng, hết cách bấm
                m.Khoa |= m.MaMod == "AowVN.TuongThich";     // nằm trong BundledGame/Mods, tắt rồi launcher cũng chép lại ở lần mở sau
#endif
                ds.Add(m);
            }
        }

        private void LuuThayDoi(List<MucMod> ds)
        {
#if ANDROID
            CauAndroid.Luu(ds);
#elif IOS
            CauIos.Luu(ds);
#else
            string[] dong = ds.Where(m => m.MuonBat != m.DangBat)
                .Select(m => m.ThuMuc + "\t" + Path.Combine(Path.GetDirectoryName(m.ThuMuc)!, (m.MuonBat ? "" : ".") + Path.GetFileName(m.ThuMuc).TrimStart('.')))
                // giữ các dòng thay bản mới do màn Tải mod ghi
                .Concat(File.Exists(TepCho) ? File.ReadAllLines(TepCho).Where(d => d.Contains(CaiDat.ThuMucMoi) || d.Contains(CaiDat.ThuMucCu)) : Array.Empty<string>())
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
#if IOS
        private const string XemLoi = "Không tải được, lý do ở ErrorLogs/SMAPI-latest.txt";
#else
        private const string XemLoi = "Không tải được, xem cửa sổ SMAPI để biết lý do";
#endif
        private readonly List<MucMod> Ds;
        private List<MucMod> Loc;       // các mod khớp ô tìm
        private readonly OTimMod OTim;
        private string DaTim = "";
        private readonly Action<List<MucMod>> Luu;
        private readonly Action MoTai;
        private int Dau;
        private string Nhac = "";
        private readonly int SoDong;
        private readonly ClickableTextureComponent Len, Xuong;

        public MenuMod(List<MucMod> ds, Action<List<MucMod>> luu, Action moTai)
            : base(0, 0, 0, 0, showUpperRightCloseButton: false)
        {
            this.Ds = this.Loc = ds;
            this.Luu = luu;
            this.MoTai = moTai;
            this.width = Math.Min(1000, Game1.uiViewport.Width - Le);
            this.height = Math.Min(700, Game1.uiViewport.Height - 64);
            this.xPositionOnScreen = (Game1.uiViewport.Width - this.width) / 2;
            this.yPositionOnScreen = (Game1.uiViewport.Height - this.height) / 2;
            this.SoDong = Math.Max(1, (this.height - 190) / CaoDong);
            this.OTim = new OTimMod($"Tìm trong {ds.Count} mod đã cài") { X = this.xPositionOnScreen + 400, Y = this.yPositionOnScreen + 32, Width = this.width - 440 };
#if !ANDROID && !IOS
            this.OTim.Chon();
#endif
            int x = this.xPositionOnScreen + this.width + 8;
            float co = CoMui / 11f;
            this.upperRightCloseButton = new ClickableTextureComponent(new Rectangle(x - 36, this.yPositionOnScreen - 16, (int)(12 * co), (int)(12 * co)), Game1.mouseCursors, new Rectangle(337, 494, 12, 12), co);
            this.Len = new ClickableTextureComponent(new Rectangle(x, this.yPositionOnScreen + 100, CoMui, (int)(12 * co)), Game1.mouseCursors, new Rectangle(421, 459, 11, 12), co);
            this.Xuong = new ClickableTextureComponent(new Rectangle(x, MenuTai.YXuong(this, CoMui), CoMui, (int)(12 * co)), Game1.mouseCursors, new Rectangle(421, 472, 11, 12), co);
        }

        private Rectangle Dong(int i) => new(this.xPositionOnScreen + 32, this.yPositionOnScreen + 104 + i * CaoDong, this.width - 64, CaoDong - 8);
        private static Rectangle Chinh(Rectangle r) => new(r.Right - 170, r.Y + 8, 156, r.Height - 16);
        private static bool ThuDuoc(MucMod m) => (m.ModCu || m.Thu || m.DangThu) && m.MuonBat;
        private static bool ChinhDuoc(MucMod m) => Mod.Gmcm != null && m.DaTai != null && !ThuDuoc(m);

        /// <summary>Hàng khôi phục ván ở cuối danh sách, chỉ có ở màn hình chính để không đè lên ván đang chơi.</summary>
        private readonly string? BanSao = Game1.activeClickableMenu is TitleMenu ? Mod.BanSaoLuu() : null;
        private bool HoiKhoiPhuc;
        private int SoHang => this.Loc.Count + (this.BanSao != null && this.DaTim == "" ? 1 : 0);

        private void Cuon(int n)
        {
            int moi = Math.Clamp(this.Dau + n, 0, Math.Max(0, this.SoHang - this.SoDong));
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
            if (this.NutTai.Contains(x, y)) { Game1.playSound("bigSelect"); this.OTim.Bo(); this.MoTai(); return; }
            if (this.OTim.Khung.Contains(x, y)) { this.OTim.Cham(); return; }
#if ANDROID
            if (OManChinh && this.NutThem.Contains(x, y)) { Game1.playSound("bigSelect"); if (!CauAndroid.Goi("MoQuanLy")) this.Nhac = "Không mở được. Hãy giữ biểu tượng game, chọn Quản lý mod."; return; }
            if (OManChinh && this.NutMoLai.Contains(x, y)) { Game1.playSound("bigSelect"); if (!CauAndroid.Goi("MoLaiGame")) this.Nhac = "Không tự mở lại được. Hãy tắt hẳn game rồi mở lại."; return; }
#endif
            for (int i = 0; i < this.SoDong && this.Dau + i < this.SoHang; i++)
            {
                Rectangle r = this.Dong(i);
                if (!r.Contains(x, y))
                    continue;
                if (this.Dau + i == this.Loc.Count)
                {
                    if (Chinh(r).Contains(x, y))
                    {
                        this.Nhac = this.HoiKhoiPhuc ? Mod.KhoiPhucVan(this.BanSao!) : "Ván sẽ về như lúc sao lưu. Bấm lần nữa để làm.";
                        this.HoiKhoiPhuc = !this.HoiKhoiPhuc;
                        Game1.playSound("bigSelect");
                    }
                    return;
                }
                this.HoiKhoiPhuc = false;
                MucMod m = this.Loc[this.Dau + i];
                if (ChinhDuoc(m) && Chinh(r).Contains(x, y))
                {
                    this.OTim.Bo();
                    try { Mod.Gmcm!.OpenModMenu(m.DaTai!.Manifest); }
                    catch { Game1.playSound("cancel"); this.Nhac = m.Ten + " không có phần cấu hình trong game."; }
                    return;
                }
                if (ThuDuoc(m) && Chinh(r).Contains(x, y))
                {
                    this.Nhac = Mod.DoiChayThu(m);
                    Game1.playSound(m.Thu ? "bigSelect" : "bigDeSelect");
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
            // đang gõ chữ thì phím tắt đóng menu (E) là chữ
            if (key == Microsoft.Xna.Framework.Input.Keys.Escape || (!this.OTim.Selected && Game1.options.doesInputListContain(Game1.options.menuButton, key)))
                this.Dong();
        }

#if ANDROID
        /// <summary>Hai nút thoát game chỉ hiện ở màn hình chính, để không làm mất phần chơi chưa lưu trong ngày.</summary>
        private static bool OManChinh => Game1.activeClickableMenu is TitleMenu;
        private Rectangle NutMoLai => new(this.xPositionOnScreen + this.width - 32 - 210, this.yPositionOnScreen + this.height - 88, 210, 64);
        private Rectangle NutThem => new(this.NutMoLai.X - 12 - 190, this.NutMoLai.Y, 190, 64);
        private Rectangle NutTai => new((OManChinh ? this.NutThem.X - 12 : this.xPositionOnScreen + this.width - 32) - 170, this.NutMoLai.Y, 170, 64);
#else
        private Rectangle NutTai => new(MenuTai.PhaiNut(this) - 190, this.yPositionOnScreen + this.height - 88, 190, 64);
#endif

        public override void update(GameTime time)
        {
            base.update(time);
            if (this.OTim.Text == this.DaTim) return;
            this.DaTim = this.OTim.Text;
            this.Dau = 0;
            string tim = Kho.BoDau(this.DaTim);
            this.Loc = this.Ds.Where(m => Kho.Khop(tim, Kho.BoDau($"{m.Ten} {m.TacGia} {m.MaMod}"))).ToList();
        }

        private void Dong()
        {
            this.OTim.Bo();
            Game1.playSound("bigDeSelect");
            if (Game1.activeClickableMenu is TitleMenu) TitleMenu.subMenu = null;
            else Game1.exitActiveMenu();
        }

        public override void draw(SpriteBatch b)
        {
            b.Draw(Game1.fadeToBlackRect, new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height), Color.Black * 0.5f);
            drawTextureBox(b, this.xPositionOnScreen, this.yPositionOnScreen, this.width, this.height, Color.White);
            Utility.drawTextWithShadow(b, "Danh sách mod", Game1.dialogueFont, new Vector2(this.xPositionOnScreen + 40, this.yPositionOnScreen + 32), Game1.textColor);
            this.OTim.Draw(b, false);

            for (int i = 0; i < this.SoDong && this.Dau + i < this.SoHang; i++)
            {
                Rectangle r = this.Dong(i);
                if (this.Dau + i == this.Loc.Count)
                {
                    string luc = Path.GetFileNameWithoutExtension(this.BanSao!);
                    luc = DateTime.TryParseExact(luc[..Math.Min(19, luc.Length)], "yyyy-MM-dd_HH-mm-ss", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime t) ? t.ToString("HH:mm 'ngày' dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture) : luc;
                    b.DrawString(Game1.smallFont, "Ván đã sao lưu", new Vector2(r.X + 68, r.Y + 8), Game1.textColor);
                    b.DrawString(Game1.smallFont, Cat("Lúc " + luc, r.Width - 260), new Vector2(r.X + 68, r.Y + 40), Game1.textColor * 0.7f);
                    MenuTai.VeNut(b, Chinh(r), "Khôi phục");
                    continue;
                }
                MucMod m = this.Loc[this.Dau + i];
                if (r.Contains(Game1.getMouseX(), Game1.getMouseY()))
                    b.Draw(Game1.staminaRect, r, Color.Wheat * 0.6f);
                b.Draw(Game1.mouseCursors, new Vector2(r.X + 12, r.Y + 20), new Rectangle(m.MuonBat ? 236 : 227, 425, 9, 9), Color.White * (m.Khoa ? 0.5f : 1f), 0f, Vector2.Zero, 4f, SpriteEffects.None, 1f);
                float mo = m.MuonBat ? 1f : 0.55f;
                b.DrawString(Game1.smallFont, Cat($"{m.Ten} {m.BanSo}", r.Width - 260), new Vector2(r.X + 68, r.Y + 8), Game1.textColor * mo);
                string phu = m.MuonBat != m.DangBat ? (m.MuonBat ? "Sẽ bật khi mở lại game" : "Sẽ tắt khi mở lại game")
                    : !m.DangBat ? "Đang tắt"
                    : m.MoiCai ? "Mới cài, mở lại game để dùng"
                    : m.DangThu && !m.Thu ? "Sẽ thôi chạy thử khi mở lại game"
                    : m.DangThu ? (m.DaTai == null ? "Đã chạy thử nhưng vẫn không tải được" : "Đang chạy thử, mod cũ nên có thể lỗi")
                    : m.Thu ? "Sẽ chạy thử khi mở lại game"
                    : m.TungVang ? "Tự tắt: lần chạy thử trước làm game văng"
                    : m.ModCu ? "Không chạy được, thường vì viết cho bản game cũ"
                    : m.DaTai == null ? XemLoi
                    : (m.MaMod == "AowVN.MenuMod" ? $"Đang chạy trên SMAPI {Constants.ApiVersion}" : "Đang chạy") + (m.TacGia == "" ? "" : ", tác giả " + m.TacGia);
                Color mau = m.MuonBat != m.DangBat || (m.Thu && !m.DangThu && m.ModCu) ? Color.DarkGreen : m.DangBat && m.DaTai == null && !m.MoiCai ? Color.DarkRed : Game1.textColor * 0.7f;
                b.DrawString(Game1.smallFont, Cat(phu, r.Width - 260), new Vector2(r.X + 68, r.Y + 40), mau);
                if (ChinhDuoc(m))
                {
                    Rectangle c = Chinh(r);
                    MenuTai.VeNut(b, c, "Cấu hình");
                }
                else if (ThuDuoc(m))
                    MenuTai.VeNut(b, Chinh(r), m.Thu ? "Thôi thử" : "Chạy thử");
            }

            bool doi = this.Ds.Any(m => m.MuonBat != m.DangBat || m.Thu != m.DangThu);
            string nhac = this.Nhac != "" ? this.Nhac : this.Loc.Count == 0 ? "Không có mod nào khớp." : doi ? "Đã ghi nhận. Đóng rồi mở lại game để áp dụng." : $"Đang bật {this.Ds.Count(m => m.MuonBat)}/{this.Ds.Count}. Bấm vào mod để bật, tắt.";
#if ANDROID
            if (OManChinh)
            {
                MenuTai.VeNut(b, this.NutThem, "Thêm mod");
                MenuTai.VeNut(b, this.NutMoLai, "Mở lại game");
                nhac = this.Nhac != "" ? this.Nhac : this.Loc.Count == 0 ? "Không có mod nào khớp." : doi ? "Mở lại game để áp dụng." : "Chạm vào mod để bật, tắt.";
            }
#endif
            MenuTai.VeNut(b, this.NutTai, "Tải mod");
            nhac = MenuTai.Cat(nhac, this.NutTai.X - this.xPositionOnScreen - 56);
            b.DrawString(Game1.smallFont, nhac, new Vector2(this.xPositionOnScreen + 40, this.yPositionOnScreen + this.height - 68), doi ? Color.DarkGreen : Game1.textColor);
            if (this.Dau > 0) this.Len.draw(b);
            if (this.Dau + this.SoDong < this.SoHang) this.Xuong.draw(b);
            this.upperRightCloseButton.draw(b);
            this.drawMouse(b);
        }

        private static string Cat(string s, int rong) => MenuTai.Cat(s, rong);
    }
}

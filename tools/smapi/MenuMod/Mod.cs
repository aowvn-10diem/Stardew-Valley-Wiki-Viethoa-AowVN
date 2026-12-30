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

    internal sealed class MucMod : IMuc
    {
        public string Ten = "", TacGia = "", BanSo = "", MaMod = "";
        public string MoTa = "";
        public int Mon = MonCuaMod.MacDinh;     // món đồ đại diện trong túi
        public string ThuMuc { get; set; } = "";      // đường dẫn thật hiện tại
        public bool DangBat;            // theo tên thư mục hiện tại
        public bool MuonBat { get; set; }            // sau khi người chơi bấm
        public CanMod[] Can { get; set; } = Array.Empty<CanMod>();     // các mod nền bắt buộc
        public int Trung;               // số bản cùng mã đang bật, từ 2 là SMAPI không nạp bản nào
        public string LyDo = "";        // vì sao không chạy, nếu là do mod nền
        string IMuc.Ma => this.MaMod;
        string IMuc.Ban => this.BanSo;
        public IModInfo? DaTai;
        public string DuongDan = "";    // tính từ thư mục Mods, chỉ dùng trên Android
        public bool CoDll;              // mod có mã riêng, không phải gói nội dung
        public bool MoiCai;             // cài sau khi mở game, SMAPI chưa tải
        public bool ModCu;              // SMAPI đã nạp tới DLL nhưng chặn, thường vì viết cho bản game cũ
        public bool Thu;                // người chơi đã cho chạy thử ở lần mở sau
        public bool DangThu;            // lần mở này đang chạy thử
        public bool TungVang;           // lần chạy thử trước làm game văng
        public string Android = "";     // nhãn của NhanAndroid, chỉ dùng trên Android
        public bool Khoa;               // chính menu này: tắt thì hết cách bật lại trong game
    }

    public sealed class Mod : StardewModdingAPI.Mod
    {
        /// <summary>Danh sách đổi tên thư mục, SMAPI Việt hóa thực hiện ở đầu lần mở game sau (lúc này DLL của mod chưa bị khóa).</summary>
        private static string TepCho => Path.Combine(Constants.GamePath, "smapi-internal", "aowvn-bat-tat-mod.txt");
        internal static IGmcm? Gmcm;

        private static Mod Toi = null!;
        private Kho Kho = null!;
        private TrinhNhan Trinh = null!;
        private string ThuMucMods => Path.GetDirectoryName(this.Helper.DirectoryPath)!;
        /// <summary>Thư mục mod đã có lúc mở game. Mod không nằm trong này là mới cài, chờ mở lại game.</summary>
        internal static readonly HashSet<string> LucMo = new(StringComparer.OrdinalIgnoreCase);

#if ANDROID
        // màn cảm ứng: biển to hơn, lùi khỏi phần khuyết màn hình, chừa chỗ cho chú Junimo đứng trên
        private static Rectangle Nut => new(Math.Max(20, Game1.xEdge + 8), 72, 27 * 5, 25 * 5);
#elif IOS
        private static Rectangle Nut => new(Game1.uiViewport.Width * 8 / 100, 72, 27 * 5, 25 * 5);
#else
        /// <summary>Xếp ngay trên nút ngôn ngữ, thẳng hàng và cùng cỡ với nó.</summary>
        private static Rectangle Nut
        {
            get
            {
                if (Game1.activeClickableMenu is not TitleMenu { languageButton: { } n }) return Rectangle.Empty;
                int to = Math.Max(1, n.bounds.Width / 27);
                return new(n.bounds.X, n.bounds.Y - 33 * to, 27 * to, 25 * to);
            }
        }
#endif

        /// <summary>
        /// Soát thay phần soát của SMAPI (đọc cả game mỗi lần mở). Bản đóng gói sẵn có bảng tep-game.txt và nơi lấy bản gốc;
        /// SMAPI cài vào game mua ở Steam, GOG thì dùng bảng MD5 của chính game, hỏng thì chỉ báo được.
        /// </summary>
        private void SoatTepGame()
        {
            try
            {
                string content = Constants.ContentPath, bang = Path.Combine(this.Helper.DirectoryPath, "tep-game.txt"), bangGame;
                var goc = new List<NguonGoc>();
                Func<IEnumerable<NguonGoc>>? gocXa = null;
#if ANDROID
                content = Path.Combine(Path.GetDirectoryName(Constants.GamePath)!, "Stardew Assets", "Content");    // vỏ app để dữ liệu ở đây
                goc.Add(new NguonGoc.Zip(global::Android.App.Application.Context.ApplicationInfo!.PublicSourceDir!));
#elif IOS
                try { goc.Add(new NguonGoc.ThuMuc(CauIos.ContentGoc())); }
                catch (Exception e) { this.Monitor.Log("Không thấy bản gốc của dữ liệu game: " + e.Message, LogLevel.Warn); }
#else
                goc.Add(new NguonGoc.Zip(Path.Combine(this.Helper.DirectoryPath, "du-phong.zip")));
                gocXa = GoiGame;
#endif
                bangGame = Path.Combine(content, "ContentHashes.json");
                bool coBang = File.Exists(bang);
                IEnumerable<SoatTep.Muc> muc;
                if (coBang)
                    muc = SoatTep.DocBang(bang);
                else if (File.Exists(bangGame))
                    muc = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(bangGame))!
                        .Select(p => new SoatTep.Muc(p.Key.Replace('\\', '/'), -1, p.Value.ToUpperInvariant()));
                else
                    return;
                var s = new SoatTep(content, muc, Path.Combine(this.Helper.DirectoryPath, "kho", "tep-da-soat.txt"), goc, gocXa);
                var luong = new System.Threading.Thread(() => this.SoatNen(s, coBang)) { IsBackground = true };
                luong.Start();
                // có tệp hỏng thì sửa xong mới cho game tải tiếp; lành thì máy có thẻ nhớ chậm cũng không phải chờ quá 0,3 giây
                for (int i = 0; !this.XemXong.Wait(i == 0 ? 300 : 100) && s.DangSua; i++) { }
            }
            catch (Exception e) { this.Monitor.Log("Không soát được tệp game: " + e, LogLevel.Warn); }
        }

        private readonly System.Threading.ManualResetEventSlim XemXong = new();

        private void SoatNen(SoatTep s, bool coBang)
        {
            try
            {
                var dongHo = System.Diagnostics.Stopwatch.StartNew();
                s.XemDanhSach();
                this.Monitor.Log($"Soát tệp game: {dongHo.ElapsedMilliseconds} ms, còn {s.ConLai} tệp chờ đọc nội dung.", LogLevel.Trace);
                this.BaoTepHong(s, 0, 0, 0, coBang);
                this.XemXong.Set();
                if (s.ConLai == 0)
                    return;
                System.Threading.Thread.CurrentThread.Priority = System.Threading.ThreadPriority.Lowest;
                System.Threading.Thread.Sleep(30_000);  // nhường lúc game đang tải
                var (sua, hong, doi) = (s.DaSua.Count, s.Hong.Count, s.BiDoi.Count);
                s.DocNoiDung(24L << 20);
                this.BaoTepHong(s, sua, hong, doi, coBang);
            }
            catch (Exception e) { this.Monitor.Log("Không soát được tệp game: " + e, LogLevel.Warn); }
            finally
            {
                this.XemXong.Set();
                s.Dispose();
            }
        }

#if !ANDROID && !IOS
        /// <summary>Gói game người chơi đã tải, còn nằm trong Tải về hoặc cạnh thư mục game. Hai tệp nhạc (498 MB) không có trong bản dự phòng nên lấy từ đây.</summary>
        private static IEnumerable<NguonGoc> GoiGame()
        {
            var ra = new List<NguonGoc>();
            foreach (string d in ThuMucTai.Tim().Append(Constants.GamePath).Append(Path.GetDirectoryName(Constants.GamePath) ?? "").Where(Directory.Exists).Distinct())
                try
                {
                    ra.AddRange(new DirectoryInfo(d).EnumerateFiles("*.zip").Where(f => f.Length > 200L << 20).OrderByDescending(f => f.LastWriteTimeUtc).Take(10).Select(f => new NguonGoc.Zip(f.FullName)));
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            return ra;
        }
#endif

        private void BaoTepHong(SoatTep s, int sua, int hong, int doi, bool coBang)
        {
            static string Ke(IEnumerable<string> ds) => string.Join(", ", ds.Take(20)) + (ds.Count() > 20 ? "..." : "");
            if (s.BiDoi.Count > doi)
                this.Monitor.Log("Tệp game khác bản gốc (có người thay), giữ nguyên: " + Ke(s.BiDoi.Skip(doi)), coBang ? LogLevel.Info : LogLevel.Trace);     // bộ cài Việt hóa thay nhiều tệp, không cần kể
            if (s.DaSua.Count > sua)
            {
                this.Monitor.Log("Đã chép lại tệp game bị hỏng hoặc thiếu: " + Ke(s.DaSua.Skip(sua)), LogLevel.Warn);
                BaoCai.Dat($"Đã tự sửa {s.DaSua.Count - sua} tệp game bị hỏng." + (s.DaSua.Skip(sua).Any(t => t.StartsWith("XACT/")) ? " Mở lại game để có âm thanh." : ""));
            }
            if (s.Hong.Count > hong)
            {
                this.Monitor.Log("Tệp game bị hỏng hoặc thiếu, không tự sửa được: " + Ke(s.Hong.Skip(hong)), LogLevel.Error);
                #if ANDROID || IOS
                const string cach = "Hãy dọn bớt bộ nhớ máy rồi mở lại game.";
#else
                string cach = coBang ? "Hãy để tệp zip của gói game vào thư mục Tải về rồi mở lại game, game sẽ tự sửa."
                    : "Hãy dùng Steam hoặc GOG kiểm tra lại tệp game.";
#endif
                BaoCai.Dat($"{s.Hong.Count - hong} tệp game bị hỏng. {cach}");
            }
        }

        protected override void Dispose(bool disposing)
        {
            GuiLoi.BaoLoi.Thoat();
            base.Dispose(disposing);
        }

        public override void Entry(IModHelper helper)
        {
            Toi = this;
            GuiLoi.BaoLoi.Noi(helper, this.Monitor, this.ModManifest.Version.ToString());     // trước mọi việc khác, để việc sau có lỗi thì nhật ký đã được chép
            GoiNenKhac.ThuMucMod = helper.DirectoryPath;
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
                if (!File.Exists(TepCho)) BatTat.DonXoa(this.ThuMucMods);
                LucMo.UnionWith(CaiDat.TatCa(this.ThuMucMods).Select(m => m.ThuMuc));
                string tam = Path.Combine(this.ThuMucMods, CaiDat.ThuMucMoi);   // bản mới đã vào chỗ thì chỉ còn thư mục rỗng
                if (Directory.Exists(tam) && !File.Exists(TepCho)) Directory.Delete(tam, true);
            }
            catch (Exception e) { this.Monitor.Log("Không dọn được thư mục tạm: " + e.Message, LogLevel.Trace); }
            this.SoatTepGame();
            this.TheoDoiChayThu(helper);
#if IOS
            try { if (CamUngCua.DoiMacDinh()) this.Monitor.Log("Đã bật chạm để đi kèm cần điều khiển và nút bấm.", LogLevel.Info); }
            catch (Exception e) { this.Monitor.Log("Không đổi được kiểu điều khiển cảm ứng: " + e.Message, LogLevel.Warn); }
#endif
            this.Trinh = new TrinhNhan(Path.Combine(helper.DirectoryPath, "kho", "dang-cho.json"),
                () => new KeHoach(this.Kho.Tra, this.QuetDaCai, Constants.ApiVersion.ToString()), this.TaoTho, this.GhiNhatKy) { DaCaiXong = BaoCai.Dat };
            helper.Events.GameLoop.GameLaunched += (_, _) => System.Threading.Tasks.Task.Run(() => this.Trinh.NapLai());
#if IOS
            helper.Events.GameLoop.UpdateTicked += (_, _) => CamUng.BaoCamUng.Nhip();
            helper.Events.GameLoop.UpdateTicked += (_, _) => CamUng.VeNut.BoBangChuot();
            helper.Events.GameLoop.GameLaunched += (_, _) =>
            {
                try { CamUng.VeNut.Noi(this.Monitor); }
                catch (Exception e) { this.Monitor.Log("Không đổi được hình nút cảm ứng: " + e.Message, LogLevel.Warn); }
            };
#endif
            helper.Events.GameLoop.UpdateTicked += (_, _) => BaoCai.Nhip();
            helper.Events.Display.Rendered += (_, e) => BaoCai.Ve(e.SpriteBatch);
            TayCam.TayCam.Noi(helper, this.Monitor, this.ModManifest.UniqueID);
            Wiki.WikiTrongGame.Noi(helper, this.Monitor);
            helper.Events.GameLoop.GameLaunched += (_, _) => Gmcm = helper.ModRegistry.GetApi<IGmcm>("spacechase0.GenericModConfigMenu");
            helper.Events.Display.RenderedActiveMenu += (_, e) =>
            {
                if (!this.OManHinhChinh())
                    return;
                Rectangle n = Nut;
                bool tren = n.Contains(Game1.getMouseX(true), Game1.getMouseY(true));
                GiaoDien.GhiCong(e.SpriteBatch);
                GiaoDien.Bien(e.SpriteBatch, ((TitleMenu)Game1.activeClickableMenu!).titleButtonsTexture, n, tren);
                Game1.activeClickableMenu!.drawMouse(e.SpriteBatch);
            };
#if ANDROID
            helper.Events.Content.AssetRequested += (_, e) =>
            {
                if (e.NameWithoutLocale.IsEquivalentTo("Strings/credits"))
                    e.Edit(a => a.ReplaceWith(ThemGhiCong(a.GetData<List<string>>())));
            };
            CauAndroid.GhiNhoLucMo();
            // chạm màn hình không sinh SButton ổn định, nên bắt ngay ở hàm nhận chạm của màn hình chính (SMAPI Android cũng làm vậy với nút nhật ký)
            var harmony = new HarmonyLib.Harmony(this.ModManifest.UniqueID);
            harmony.Patch(HarmonyLib.AccessTools.Method(typeof(TitleMenu), nameof(TitleMenu.receiveLeftClick)), prefix: new HarmonyLib.HarmonyMethod(typeof(Mod), nameof(TruocKhiCham)));
            CoGian.TuCoGian.Ghi = s => this.Monitor.Log(s, LogLevel.Trace);
            CoGian.TuCoGian.Noi(harmony);
            helper.Events.GameLoop.UpdateTicked += (_, _) => CoGian.TuCoGian.Nhip();
#else
            helper.Events.GameLoop.UpdateTicked += (_, _) => { if (Game1.options?.gamepadControls == true && this.OManHinhChinh()) NoiNutChoTayCam((TitleMenu)Game1.activeClickableMenu!); };
            helper.Events.Input.ButtonPressed += (_, e) =>
            {
                if (e.Button is SButton.MouseLeft or SButton.ControllerA && this.OManHinhChinh() && Nut.Contains(Game1.getMouseX(true), Game1.getMouseY(true)))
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
                    helper.Reflection.GetField<List<OptionsElement>>(trang, "options").GetValue().InsertRange(0, new OptionsElement[]
                    {
                        new OptionsButton("Danh sách mod", () => Game1.activeClickableMenu = this.TaoMenu()),
#if IOS
                        new OptionsButton("Điều khiển cảm ứng", MoCamUng),
#endif
                        new OptionsButton("Phím tay cầm", MoTayCam),
                        new OptionsButton("Tra cứu wiki", MoWiki),
                    }.Concat(GuiLoi.BaoLoi.Co ? new OptionsElement[] { new OptionsButton("Gửi log lỗi", MoGuiLoi) } : Array.Empty<OptionsElement>()));
            };
        }

#if !ANDROID
        /// <summary>Cho nút hướng của tay cầm đi tới được biển MOD: nằm giữa nút cửa sổ ở trên và nút ngôn ngữ ở dưới. Game lập lại danh sách khi đổi cỡ nên phải thêm lại.</summary>
        private static void NoiNutChoTayCam(TitleMenu t)
        {
            const int ma = 81190;
            if (t.allClickableComponents is not { } ds || t.languageButton is not { } ngonNgu) return;
            ClickableComponent? c = ds.Find(x => x.myID == ma);
            if (c == null) ds.Add(c = new ClickableComponent(Nut, "AowVN.Mod") { myID = ma, upNeighborID = TitleMenu.region_windowedButton, downNeighborID = ngonNgu.myID, leftNeighborID = ngonNgu.leftNeighborID });
            c.bounds = Nut;
            ngonNgu.upNeighborID = ma;
        }
#endif

        /// <summary>Thêm dự án SMAPI Android vào trang ghi công của game, ngay trên phần liên kết. Bản PC và iOS dùng SMAPI chính thức nên không có mục này.</summary>
        internal static List<string> ThemGhiCong(List<string> goc)
        {
            int lienKet = goc.FindIndex(s => s.StartsWith("[link]", StringComparison.Ordinal));
            int i = lienKet < 0 ? -1 : goc.FindLastIndex(lienKet, s => s == "");
            var moi = new List<string>(goc);
            moi.InsertRange(i < 0 ? moi.Count : i + 1, new[]
            {
                "[3]Chơi mod trên Android:",
                "NRTnarathip (SMAPI Android)",
                "[link] https://github.com/NRTnarathip/SMAPI-Android Trang dự án SMAPI Android",
                "Jesse Plamondon-Willard \"Pathoschild\" (SMAPI gốc)",
                "",
            });
            return moi;
        }

#if ANDROID
        private static bool TruocKhiCham(int x, int y)
        {
            if (!Toi.OManHinhChinh() || !Nut.Contains(x, y))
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

        private MenuMod TaoMenu() => new(this.TimMod(), this.LuuThayDoi, this.XoaMod, this.MoMenuTai);

        private static void Dat(IClickableMenu m) { if (Game1.activeClickableMenu is TitleMenu) TitleMenu.subMenu = m; else Game1.activeClickableMenu = m; }

        internal static void MoTayCam() => Dat(new TayCam.MenuTayCam(DoiThe));
#if IOS
        private static CamUng.CaiCamUng CamUngCua => new(CauIos.TaiLieu);
        internal static void MoCamUng() => Dat(new CamUng.MenuCamUng(CamUngCua, DoiThe));
#endif
        internal static void MoWiki() => Dat(new Wiki.MenuWiki(DoiThe));
        internal static void MoGuiLoi() => Dat(new GuiLoi.MenuGuiLoi(MoTui, DoiThe));
        private static void DoiThe(int i)
        {
            if (i == 1) Toi.MoMenuTai();
            else if (i == 2) MoTayCam();
            else if (i == 3) MoWiki();
#if IOS
            else if (i == 4) MoCamUng();
#endif
            else Dat(Toi.TaoMenu());
        }

        private MoiTruongTai Moi() => new()
        {
            Kho = this.Kho, Trinh = this.Trinh, Mods = this.ThuMucMods, Smapi = Constants.ApiVersion.ToString(), Quet = this.QuetDaCai, NhatKy = this.GhiNhatKy,
            Cai = (nguon, viet) =>
            {
                KetQuaCai kq = CaiDat.Cai(nguon, this.ThuMucMods, Constants.ApiVersion.ToString(), DoiNgay, GoiNenKhac.Mo, viet);
                if (kq.Cho.Length > 0) GhiCho(kq.Cho);
                return kq;
            },
        };

        private MenuTai TaoMenuTai() => new(this.Moi(), () => Dat(this.TaoMenu()));
        private void MoMenuTai() => Dat(this.TaoMenuTai());
        internal static void MoTui() => Dat(Toi.TaoMenu());
        internal static void MoQuet() => Dat(new MenuQuet(Toi.Moi(), Toi.MoMenuTai, (ma, bo) => Dat(Toi.TaoMenuTai().MoBo(ma, bo))));

        private void GhiNhatKy(string s) => this.Monitor.Log(s, LogLevel.Trace);

        private Dictionary<string, DaCai> QuetDaCai()
        {
            List<MucMod> ds = this.TimMod();
            return CaiDat.Quet(this.ThuMucMods, m => ds.Any(x => x.ThuMuc == m.ThuMuc && !x.MuonBat));
        }

#if ANDROID || IOS
        private const bool DoiNgay = true;
#else
        private const bool DoiNgay = false;     // Windows khóa DLL đang chạy, thay bản cũ phải chờ mở lại game
#endif
        private static void GhiCho((string Tu, string Den)[] cho) => File.AppendAllLines(TepCho, cho.Select(x => x.Tu + "\t" + x.Den));

        private ThoTai TaoTho(KeHoach k, DateTime tuLuc)
        {
            return new ThoTai(this.Kho, k, this.ThuMucMods, Path.Combine(this.Helper.DirectoryPath, "kho", "tam"), ThuMucTai.Tim, Constants.ApiVersion.ToString(), DoiNgay, GoiNenKhac.Mo, tuLuc)
            {
                Quet = this.QuetDaCai, NhatKy = this.GhiNhatKy,
                BatLai = m =>
                {
                    List<MucMod> ds = this.TimMod();
                    foreach (MucMod x in ds.Where(x => x.ThuMuc == m.ThuMuc)) x.MuonBat = true;
                    this.LuuThayDoi(ds);
                },
                GhiCho = GhiCho,
            };
        }

        private List<MucMod> TimMod()
        {
            var ds = new List<MucMod>();
            // đường dẫn đích -> trạng thái đang chờ
            var cho = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            var xoa = new HashSet<string>(StringComparer.OrdinalIgnoreCase);     // chờ xóa ở lần mở sau, coi như không còn
            if (File.Exists(TepCho))
                foreach (string d in File.ReadAllLines(TepCho))
                    if (d.Split('\t') is [var tu, var den])
                    {
                        if (den.Contains(BatTat.ThuMucXoa)) xoa.Add(tu);
                        else cho[tu] = !Path.GetFileName(den).StartsWith('.');
                    }
            this.Quet(new DirectoryInfo(Path.GetDirectoryName(this.Helper.DirectoryPath)!), ds, cho, 0);
            ds.RemoveAll(m => xoa.Contains(m.ThuMuc));
            foreach (var g in ds.Where(m => m.DangBat && !m.MoiCai && m.MaMod != "").GroupBy(m => m.MaMod, StringComparer.OrdinalIgnoreCase))
                foreach (MucMod m in g) m.Trung = g.Count();
            foreach (MucMod m in ds.Where(m => m.DangBat && m.DaTai == null)) m.LyDo = ThieuNen(m, ds);
            return ds.OrderBy(m => m.Ten, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        /// <summary>Mod nền làm mod này không chạy. Máy không có cửa sổ SMAPI (Switch, điện thoại) thì chỉ còn chỗ này cho người chơi biết.</summary>
        private static string ThieuNen(MucMod m, List<MucMod> ds)
        {
            foreach (CanMod c in m.Can)
            {
                MucMod[] nen = ds.Where(x => x.MaMod.Equals(c.Ma, StringComparison.OrdinalIgnoreCase)).ToArray();
                if (nen.Any(x => x.DaTai != null)) continue;
                return nen.Length == 0 ? "Chưa có mod nền " + c.Ma : (nen.Any(x => x.DangBat) ? "Mod nền không chạy được: " : "Mod nền đang tắt: ") + nen[0].Ten;
            }
            return "";
        }

        /// <summary>Xóa hẳn một mod. Mod đang chạy trên máy tính, Switch thì chờ lần mở sau vì tệp đang bị khóa. Trả về câu báo; Xong = false là chưa xóa.</summary>
        private (bool Xong, string Chu) XoaMod(MucMod m)
        {
            try
            {
                BatTat.KiemTrong(m.ThuMuc, this.ThuMucMods);
                bool dangChay = m.DangBat && m.DaTai != null;
#if ANDROID || IOS
                if (dangChay && Context.IsWorldReady) return (false, "Mod này đang chạy. Hãy ra màn hình chính rồi xóa.");
                BatTat.Xoa(m.ThuMuc, this.ThuMucMods);
#if ANDROID
                CauAndroid.Quen(m, this.TimMod());
#endif
#else
                if (dangChay) return this.HenXoa(m);
                try { BatTat.Xoa(m.ThuMuc, this.ThuMucMods); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return this.HenXoa(m); }
#endif
                this.Monitor.Log("Đã xóa mod " + m.ThuMuc, LogLevel.Info);
                return (true, $"Đã xóa {m.Ten}." + (dangChay ? " Mở lại game để áp dụng." : ""));
            }
            catch (Exception e)
            {
                this.Monitor.Log($"Không xóa được {m.ThuMuc}: {e}", LogLevel.Warn);
                return (false, "Không xóa được, xem nhật ký SMAPI.");
            }
        }

#if !ANDROID && !IOS
        private (bool, string) HenXoa(MucMod m)
        {
            GhiCho(new[] { (m.ThuMuc, BatTat.ChoXoa(this.ThuMucMods)) });
            this.Monitor.Log("Sẽ xóa mod ở lần mở sau: " + m.ThuMuc, LogLevel.Info);
            return (true, $"{m.Ten} sẽ được xóa khi mở lại game.");
        }
#endif

        private void Quet(DirectoryInfo thuMuc, List<MucMod> ds, Dictionary<string, bool> cho, int sau)
        {
            foreach (DirectoryInfo d in thuMuc.EnumerateDirectories())
            {
                if (d.Name is CaiDat.ThuMucMoi or CaiDat.ThuMucCu or BatTat.ThuMucXoa)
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
                    string noiDung = File.ReadAllText(tep);
                    var k = Newtonsoft.Json.Linq.JObject.Parse(noiDung);
                    string Lay(string ten) => k.GetValue(ten, StringComparison.OrdinalIgnoreCase)?.ToString() ?? "";
                    if (Lay("Name") != "") m.Ten = Lay("Name");
                    m.TacGia = Lay("Author"); m.BanSo = Lay("Version"); m.MaMod = Lay("UniqueID");
                    m.MoTa = Lay("Description");
                    m.CoDll = Lay("EntryDll") != "";
                    m.Can = DaCai.DocManifest(noiDung)?.Can ?? m.Can;
                }
                catch (Exception e)
                {
                    this.Monitor.Log($"Không đọc được {tep}: {e.Message}", LogLevel.Trace);
                }
                m.Mon = MonCuaMod.Chon(m.Ten, m.MaMod, m.MoTa);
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
#if ANDROID
                m.Android = NhanAndroid.Cua(m.MaMod, m.BanSo, m.CoDll, m.DaTai != null);
#endif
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
            string[] dong = BatTat.DoiTen(ds.Select(m => (m.ThuMuc, m.MuonBat))).Select(x => x.Tu + "\t" + x.Den)
                // giữ các dòng thay bản mới do màn Tải mod ghi, và các mod chờ xóa
                .Concat(File.Exists(TepCho) ? File.ReadAllLines(TepCho).Where(d => d.Contains(CaiDat.ThuMucMoi) || d.Contains(CaiDat.ThuMucCu) || d.Contains(BatTat.ThuMucXoa)) : Array.Empty<string>())
                .ToArray();
            if (dong.Length > 0)
                File.WriteAllLines(TepCho, dong);
            else
                File.Delete(TepCho);
#endif
        }
    }
}

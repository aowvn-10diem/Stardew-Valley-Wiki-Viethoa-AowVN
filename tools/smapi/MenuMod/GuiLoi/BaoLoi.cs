#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace AowVN.GuiLoi
{
    /// <summary>
    /// Nối phần gom nhật ký vào game: chép song song nhật ký SMAPI, gom ngay khi văng, và gom lần mở trước nếu nó bị treo hay bị tắt ngang.
    /// Mọi lỗi ở đây chỉ ghi nhật ký.
    /// </summary>
    internal static class BaoLoi
    {
        private static IMonitor Mon = null!;
        private static GhiPhien? Phien;
        private static CheLog Che = null!;
        private static string Goc = "";
        private static bool DaVang, DaNhac;
        private static volatile bool GomXong;
        private static volatile string[] Cho = Array.Empty<string>();

        /// <summary>Còn log lỗi chưa gửi: nút Gửi log lỗi chỉ hiện lúc này.</summary>
        public static bool Co => Cho.Length > 0;
        public static string? MoiNhat => Cho.FirstOrDefault();
        public static readonly bool LaSwitch = typeof(BaoLoi).Assembly.GetType("AowVN.KhoMod.MangSwitch") != null;
        private static bool MayTinh => !LaSwitch && !OperatingSystem.IsAndroid() && !OperatingSystem.IsIOS();
        public static GuiMay May { get; private set; } = null!;

        public static void Noi(IModHelper giup, IMonitor nhatKy, string banMenu)
        {
            Mon = nhatKy;
            try
            {
                May = new GuiMay();
                Goc = ThuMucLoi();
                Che = new CheLog(new[]
                {
                    (Constants.GamePath, "<thu-muc-game>"), (Constants.DataPath, "<du-lieu-game>"), (Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "<thu-muc-nguoi-dung>"),
                }, ThuLay(() => Environment.UserName), ThuLay(() => Environment.MachineName));
                string[] truoc = GhiPhien.ConLai(Goc);
                Phien = new GhiPhien(Goc, new[]
                {
                    ("he_may", LaSwitch ? "Switch" : OperatingSystem.IsAndroid() ? "Android" : OperatingSystem.IsIOS() ? "iOS" : Constants.TargetPlatform.ToString()),
                    ("game", Game1.version), ("smapi", Constants.ApiVersion.ToString()), ("menu", banMenu), ("dotnet", Environment.Version.ToString()), ("may", ThuLay(TenDoiMay)),
                }, LaSwitch, DateTime.Now);
                ChepNhatKySmapi();
                if (LaSwitch) Phien.TheoTep(Path.Combine(Constants.GamePath, "smapi-nx-boot.txt"), "smapi-nx-boot");
                NoiSuKien(giup);
                new System.Threading.Thread(() => GomLanTruoc(truoc)) { IsBackground = true }.Start();     // thẻ nhớ chậm, không bắt game chờ
            }
            catch (Exception e) { nhatKy.Log("Không bật được phần gom log lỗi: " + e, LogLevel.Trace); }
        }

        private static string ThuLay(Func<string> f) { try { return f() ?? ""; } catch { return ""; } }

        /// <summary>Đời máy, bản hệ điều hành. Không lấy tên máy vì người ta hay đặt theo tên mình.</summary>
        private static string TenDoiMay()
        {
#if ANDROID
            return $"{(global::Android.OS.Build.Manufacturer)} {(global::Android.OS.Build.Model)}, Android {(global::Android.OS.Build.VERSION.Release)}";     // thiếu ngoặc thì C# hiểu dấu :: là định dạng
#else
            return $"{System.Runtime.InteropServices.RuntimeInformation.OSDescription}, {System.Runtime.InteropServices.RuntimeInformation.OSArchitecture}";
#endif
        }

        /// <summary>Chỗ người chơi mở ra được để lấy tệp gửi tay.</summary>
        private static string ThuMucLoi() =>
            LaSwitch ? Path.Combine(Path.GetDirectoryName(Constants.GamePath.TrimEnd('/'))!, "log-loi")         // switch/smapi-nx/log-loi trên thẻ nhớ
            : OperatingSystem.IsIOS() ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal), "AowVN-log-loi")    // thấy được trong app Tệp
            : Path.Combine(Constants.DataPath, "AowVN-log-loi");

        // ---- chép nhật ký ----

        /// <summary>
        /// Thay luồng ghi bên trong LogFileManager bằng một luồng ghi cả hai nơi. Không vá hàm WriteLine: hàm đó quá ngắn nên .NET có thể dịch thẳng nó vào chỗ gọi, lúc đó bản vá không chạy.
        /// </summary>
        private static void ChepNhatKySmapi()
        {
            const BindingFlags kin = BindingFlags.Instance | BindingFlags.NonPublic;
            object? quanLy = Mon.GetType().GetField("LogFile", kin)?.GetValue(Mon);
            FieldInfo? o = quanLy?.GetType().GetField("Stream", kin);
            if (o?.GetValue(quanLy) is not StreamWriter goc) throw new MissingFieldException("LogFileManager.Stream");
            string dau = "";
            foreach (string f in new[] { quanLy!.GetType().GetProperty("Path")?.GetValue(quanLy) as string ?? Path.Combine(Constants.LogDir, "SMAPI-latest.txt"), Path.Combine(Constants.GamePath, "smapi-nx-console.txt") })
                try { if ((dau = TepXoay.DocChu(f)) != "") break; }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }     // Switch không cho đọc tệp đang ghi
            Phien!.Ghi(dau);
            o.SetValue(quanLy, new HaiNoi(goc));
        }

        private sealed class HaiNoi : StreamWriter
        {
            private readonly StreamWriter Truoc;
            public HaiNoi(StreamWriter truoc) : base(Stream.Null) => this.Truoc = truoc;
            public override void Write(string? s) { this.Truoc.Write(s); if (s != null) Phien?.Ghi(s); }
            public override void Write(char c) { this.Truoc.Write(c); Phien?.Ghi(c.ToString()); }
            public override void Flush() => this.Truoc?.Flush();
            protected override void Dispose(bool tay) { if (tay) this.Truoc?.Dispose(); base.Dispose(tay); }
        }

        // ---- sự kiện ----

        private static void NoiSuKien(IModHelper giup)
        {
            GhiPhien p = Phien!;
            giup.Events.GameLoop.UpdateTicked += (_, _) => p.Nhip();
            giup.Events.Player.Warped += (_, e) => { if (e.IsLocalPlayer) p.GhiDong("Tới " + e.NewLocation?.NameOrUniqueName + Luc()); };
            giup.Events.GameLoop.DayStarted += (_, _) => p.GhiDong("Sang ngày mới" + Luc());
            giup.Events.GameLoop.Saving += (_, _) => p.GhiDong("Đang lưu ván");
            giup.Events.GameLoop.ReturnedToTitle += (_, _) => p.GhiDong("Về màn hình chính");
            giup.Events.Display.MenuChanged += (_, e) => p.GhiDong(e.NewMenu == null ? "Đóng menu" : "Mở menu " + e.NewMenu.GetType().FullName);
            giup.Events.GameLoop.OneSecondUpdateTicked += (_, _) => Nhac();
            bool noi = false;
            void NoiNen()
            {
                if (noi || GameRunner.instance is not { } g) return;
                noi = true;
                g.Deactivated += (_, _) => p.DatTrangThai(TrangThai.Nen);
                g.Activated += (_, _) => p.DatTrangThai(TrangThai.Chay);
            }
            NoiNen();
            giup.Events.GameLoop.GameLaunched += (_, _) => NoiNen();
            AppDomain.CurrentDomain.UnhandledException += (_, e) => { p.GhiDong("Lỗi không ai bắt: " + e.ExceptionObject, true); Vang(); };
            AppDomain.CurrentDomain.ProcessExit += (_, _) => p.ThoatEm();
            try
            {
                Type t = typeof(IMod).Assembly.GetType("StardewModdingAPI.Framework.Logging.LogManager", true)!;
                foreach (string h in new[] { "WriteCrashLog", "LogFatalLaunchError" })       // văng khi đang chạy, và không mở lên được
                    new Harmony("AowVN.GuiLoi").Patch(AccessTools.Method(t, h), postfix: new HarmonyMethod(typeof(BaoLoi), nameof(Vang)));
            }
            catch (Exception e) { Mon.Log("Không bắt được lúc SMAPI đóng game, log sẽ được gom ở lần mở sau: " + e.Message, LogLevel.Trace); }
        }

        private static string Luc() => Context.IsWorldReady ? $", ngày {Game1.dayOfMonth} {Game1.currentSeason}, năm {Game1.year}, {Game1.timeOfDay / 100}:{Game1.timeOfDay % 100:00}" : "";

        /// <summary>Game sắp đóng vì lỗi: gom ngay để người chơi có tệp gửi liền, kể cả khi không mở lại được game.</summary>
        private static void Vang()
        {
            if (DaVang || Phien is not { } p) return;
            DaVang = true;
            try
            {
                p.DatTrangThai(TrangThai.Vang);
                p.XaHet();
                string f = GomLoi.Gom(p.ThuMuc, Goc, Che, TrangThai.Vang);
                Mon.Log("Đã gom log lỗi vào " + f, LogLevel.Info);
            }
            catch (Exception e) { Mon.Log("Chưa gom được log lúc văng, sẽ gom ở lần mở sau: " + e.Message, LogLevel.Trace); }
        }

        /// <summary>SMAPI dọn mod khi game thoát đàng hoàng. Không chỉ trông vào ProcessExit, vì bộ chạy .NET của Switch chưa chắc báo.</summary>
        public static void Thoat() => Phien?.ThoatEm();

        private static void GomLanTruoc(string[] phien)
        {
            foreach (string d in phien.SkipLast(8))      // không gom nổi nhiều lần liền thì bỏ bản cũ, khỏi chất đống
                try { Directory.Delete(d, true); } catch { }
            phien = phien.TakeLast(8).ToArray();
            foreach (string d in phien)
                try
                {
                    string tt = GomLoi.DocTrangThai(d);
                    if (!DateTime.TryParseExact(Path.GetFileName(d).Split('-') is [var ngay, var gio, ..] ? ngay + gio : "", "yyyyMMddHHmmss", null, System.Globalization.DateTimeStyles.None, out DateTime tu)) tu = Directory.GetLastWriteTime(d);
                    var them = new List<(string, string)>();
                    int? lyDo = null;
#if ANDROID
                    if (LyDoAndroid.Lay(tu) is { } x) { lyDo = x.LyDo; them.Add(("ANDROID BÁO LÝ DO GAME DỪNG", x.Chu)); }
#endif
                    if (LaSwitch) them.AddRange(LogMaySwitch(tu));
                    bool vangMay = them.Any(t => t.Item1.StartsWith("ATMOSPHERE", StringComparison.Ordinal));
                    if (vangMay || TrangThai.LaLoi(tt, lyDo, MayTinh))
                        GomLoi.Gom(d, Goc, Che, tt == TrangThai.Vang || vangMay || lyDo is 4 or 5 ? TrangThai.Vang : tt == TrangThai.Treo || lyDo == 6 ? TrangThai.Treo : "tat-ngang", them);
                    Directory.Delete(d, true);
                }
                catch (Exception e) { Mon.Log($"Không gom được log của lần mở {Path.GetFileName(d)}: {e}", LogLevel.Trace); }
            try { GomLoi.Don(Goc); } catch (Exception e) { Mon.Log("Không dọn được log cũ: " + e.Message, LogLevel.Trace); }
            Quet();
            GomXong = true;
        }

        /// <summary>Atmosphère ghi báo cáo văng vào thẻ nhớ. SMAPI-NX chạy dưới tên của game nào mở kèm phím R nên không lọc theo mã game, chỉ theo giờ.</summary>
        private static IEnumerable<(string, string)> LogMaySwitch(DateTime tu)
        {
            string the = Path.GetFullPath(Path.Combine(Constants.GamePath, "..", "..", ".."));      // <thẻ>/switch/smapi-nx/game
            var ra = new List<(string, string)>();
            string d = Path.Combine(the, "atmosphere", "crash_reports");
            try
            {
                if (Directory.Exists(d) && new DirectoryInfo(d).GetFiles("*.log").Where(f => f.LastWriteTime >= tu).OrderByDescending(f => f.LastWriteTime).FirstOrDefault() is { } f)
                    ra.Add(("ATMOSPHERE " + f.Name, DocNhatKy.Ngan(File.ReadAllText(f.FullName), 40_000)));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            try { ra.Add(("native-log.txt", DocNhatKy.Cuoi(TepXoay.DocChu(Path.Combine(the, "switch", "smapi-nx", "native-log.txt"), 60_000), 30_000))); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { ra.Add(("native-log.txt", "Máy không cho đọc tệp này khi game đang mở.")); }
            return ra;
        }

        // ---- cho giao diện ----

        public static void Quet() { try { Cho = GomLoi.ChuaGui(Goc); } catch { Cho = Array.Empty<string>(); } }

        /// <summary>Nhắc một lần ở màn hình chính, khi người chơi đọc được.</summary>
        private static void Nhac()
        {
            if (DaNhac || !GomXong || Game1.activeClickableMenu is not TitleMenu { titleInPosition: true } || TitleMenu.subMenu != null) return;
            DaNhac = true;
            if (Co) MenuMod.BaoCai.Dat("Lần trước game bị dừng đột ngột. Bấm MOD, chọn Gửi log lỗi để đội AowVN sửa.");
        }

        /// <summary>Đưa tệp ra chỗ người chơi lấy được, trả về câu báo.</summary>
        public static string LuuRaNgoai(string tep)
        {
            string ten = Path.GetFileName(tep);
#if ANDROID
            try
            {
                var r = global::Android.App.Application.Context.ContentResolver!;
                var v = new global::Android.Content.ContentValues();
                v.Put("_display_name", ten);
                v.Put("mime_type", "text/plain");
                v.Put("relative_path", "Download/");
                using Stream s = r.OpenOutputStream(r.Insert(global::Android.Provider.MediaStore.Downloads.ExternalContentUri, v)!)!;
                using FileStream f = File.OpenRead(tep);
                f.CopyTo(s);
                return $"Đã lưu {ten} vào thư mục Tải về (Download).";
            }
            catch (Exception e) { Mon.Log("Không lưu được ra Download: " + e.Message, LogLevel.Trace); return "Không lưu được. Tệp nằm ở " + tep; }
#else
            if (LaSwitch) return "Tệp ở switch/smapi-nx/log-loi trên thẻ nhớ: " + ten;
            if (OperatingSystem.IsIOS()) return "Mở app Tệp, vào thư mục game, AowVN-log-loi: " + ten;
            try
            {
                if (OperatingSystem.IsWindows()) System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{tep}\"");
                else System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(OperatingSystem.IsMacOS() ? "open" : "xdg-open", $"\"{Path.GetDirectoryName(tep)}\"") { UseShellExecute = false });
                return "Đã mở thư mục có tệp " + ten;
            }
            catch (Exception e) { Mon.Log("Không mở được thư mục: " + e.Message, LogLevel.Trace); return "Tệp nằm ở " + tep; }
#endif
        }

        public static void GhiNhatKy(string s) => Mon.Log(s, LogLevel.Trace);
    }
}

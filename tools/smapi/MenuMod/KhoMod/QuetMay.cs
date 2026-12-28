#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

namespace AowVN.KhoMod
{
    /// <summary>Một thứ nhập được: thư mục của một mod, hoặc một tệp nén có mod bên trong.</summary>
    public sealed class TimThay
    {
        public string Nguon = "";
        public bool LaTep;
        public DaCai[] Mod = Array.Empty<DaCai>();
        public string DaCo = "";            // bản đang có trong game, "" nếu chưa có
        public string Loi = "";             // lý do không nhập được
        public bool Chon, Xong;
        public string Ten => this.Mod.Length == 1 ? this.Mod[0].Ten : $"{this.Mod[0].Ten} và {this.Mod.Length - 1} mod nữa";
        public string Ban => this.Mod.Length == 1 ? this.Mod[0].Ban : "";
    }

    /// <summary>
    /// Tìm mod SMAPI nằm ngoài thư mục Mods của game: bản game khác, trình quản lý mod, tệp nén tải từ trước. Chỉ đọc, không sửa hay xóa gì.
    /// Chỗ có tên gợi tới Stardew, mod, tải về được xem trước và xem sâu; phần còn lại của máy xem nông hơn, có giới hạn giờ.
    /// </summary>
    public sealed class QuetMay
    {
        private static readonly string[] Duoi = { ".zip", ".rar", ".7z" };
        private static readonly string[] GoiY = { "stardew", "smapi", "mods", "steam", "gog", "nexus", "vortex", "download", "tải", "game" };
        private static readonly HashSet<string> Bo = new(StringComparer.OrdinalIgnoreCase)
        {
            "Windows", "$Recycle.Bin", "System Volume Information", "ProgramData", "WindowsApps", "Recovery", "PerfLogs", "AppData", "node_modules", "__pycache__", "Temp",
            "proc", "sys", "dev", "snap", "lost+found", "Library", "Content",       // Content: dữ liệu game, rất nhiều tệp và không có mod
            "DCIM", "Pictures", "Movies", "Music", "Podcasts", "Ringtones", "Alarms", "Notifications",
            "Nintendo", "emuMMC", "atmosphere", "bootloader", "ErrorLogs", "Saves",
        };
        private const int SauGoiY = 12, SauThuong = 5;
        private const long TepToNhat = 2L << 30;

        private readonly string[] Goc;
        private readonly string Mods, Smapi;
        private readonly MoTepNen? Khac;
        private readonly Func<Dictionary<string, DaCai>> DaCai;
        private readonly HashSet<string> DaNhap;
        private readonly List<TimThay> Tho = new();

        /// <summary>Bản chụp để giao diện đọc từ luồng khác.</summary>
        public TimThay[] Ds { get; private set; } = Array.Empty<TimThay>();
        public int SoThuMuc { get; private set; }
        /// <summary>Số mod tìm thấy mà game đã có đủ bản.</summary>
        public int SoDaCo { get; private set; }
        public bool HetGio { get; private set; }
        public bool Xong { get; private set; }

        /// <param name="goc">Nơi bắt đầu tìm, chỗ hay có mod đứng trước.</param>
        /// <param name="mods">Thư mục Mods của chính game, không quét vào đây.</param>
        /// <param name="daNhap">Nguồn đã nhập trong lần chạy game này, khỏi hiện lại.</param>
        public QuetMay(string[] goc, string mods, string smapi, Func<Dictionary<string, DaCai>> daCai, MoTepNen? khac = null, HashSet<string>? daNhap = null)
            => (this.Goc, this.Mods, this.Smapi, this.DaCai, this.Khac, this.DaNhap) = (goc, ChuanHoa(mods), smapi, daCai, khac, daNhap ?? new());

        private static string ChuanHoa(string p) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(p));
        private static bool CoGoiY(string ten) => GoiY.Any(g => ten.Contains(g, StringComparison.OrdinalIgnoreCase));

        public void Chay(TimeSpan han, CancellationToken dung)
        {
            var gio = Stopwatch.StartNew();
            Dictionary<string, DaCai> co = this.DaCai();
            var daXem = new HashSet<string>(OperatingSystem.IsLinux() || OperatingSystem.IsAndroid() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase) { this.Mods };
            Queue<(string, int, bool)> gan = new(), xa = new();
            foreach (string g in this.Goc) (CoGoiY(Path.GetFileName(ChuanHoa(g))) ? gan : xa).Enqueue((ChuanHoa(g), 0, CoGoiY(Path.GetFileName(ChuanHoa(g)))));
            long lanCuoi = 0;
            try
            {
                while (gan.Count + xa.Count > 0 && !dung.IsCancellationRequested)
                {
                    if (gio.Elapsed > han) { this.HetGio = true; break; }
                    (string d, int sau, bool goiY) = gan.Count > 0 ? gan.Dequeue() : xa.Dequeue();
                    if (!daXem.Add(d)) continue;
                    this.SoThuMuc++;
                    int truoc = this.Tho.Count;
                    this.XemThuMuc(d, sau, goiY, gan, xa);
                    if (this.Tho.Count > truoc && gio.ElapsedMilliseconds - lanCuoi > 300)
                    {
                        this.Loc(co);
                        lanCuoi = gio.ElapsedMilliseconds;
                    }
                }
            }
            finally
            {
                this.Loc(co);
                this.Xong = true;
            }
        }

        private void XemThuMuc(string d, int sau, bool goiY, Queue<(string, int, bool)> gan, Queue<(string, int, bool)> xa)
        {
            try
            {
                string mf = Path.Combine(d, "manifest.json");
                if (File.Exists(mf) && this.DocMod(mf) is { } m)
                {
                    m.ThuMuc = d;
                    if (!DiKem(m)) this.Tho.Add(new TimThay { Nguon = d, Mod = new[] { m } });
                    return;     // manifest nằm sâu bên trong là dữ liệu của mod này
                }
                foreach (FileInfo f in new DirectoryInfo(d).EnumerateFiles())
                    if (Duoi.Contains(f.Extension.ToLowerInvariant()) && !f.Name.StartsWith('.') && f.Length < TepToNhat)
                        this.XemTep(f.FullName);
                if (sau >= (goiY ? SauGoiY : SauThuong)) return;
                foreach (DirectoryInfo c in new DirectoryInfo(d).EnumerateDirectories())
                {
                    // thư mục có dấu chấm: mod đang tắt, thùng rác, dữ liệu của chương trình; lối tắt có thể vòng lại chính nó
                    if (c.Name.StartsWith('.') || Bo.Contains(c.Name) || c.LinkTarget != null) continue;
                    bool g = goiY || CoGoiY(c.Name);
                    (g ? gan : xa).Enqueue((c.FullName, goiY || !g ? sau + 1 : 0, g));
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException) { /* chỗ hệ máy không cho đọc */ }
        }

        private DaCai? DocMod(string mf)
        {
            try { return new FileInfo(mf).Length < 1 << 20 ? AowVN.KhoMod.DaCai.DocManifest(File.ReadAllText(mf)) : null; }
            catch (Exception e) when (e is not OutOfMemoryException) { return null; }
        }

        private void XemTep(string tep)
        {
            try
            {
                DaCai[] m = CaiDat.ModNgoaiCung(CaiDat.XemTep(tep, this.Khac)).Where(m => !DiKem(m)).ToArray();
                if (m.Length > 0) this.Tho.Add(new TimThay { Nguon = tep, LaTep = true, Mod = m });
            }
            catch (Exception e) when (e is not OutOfMemoryException) { /* tệp hỏng, có mật khẩu, tải dở */ }
        }

        /// <summary>Mod đi kèm SMAPI và mod của AowVN: bản nào cũng có sẵn đúng bản của nó.</summary>
        private static bool DiKem(DaCai m) => m.Ma.StartsWith("AowVN.", StringComparison.OrdinalIgnoreCase) || m.Ma.StartsWith("SMAPI.", StringComparison.OrdinalIgnoreCase);

        /// <summary>Bỏ thứ game đã có, mỗi mod chỉ giữ bản mới nhất. Cùng bản thì thư mục hơn tệp nén, vì còn giữ cấu hình người chơi đã chỉnh.</summary>
        private void Loc(Dictionary<string, DaCai> co)
        {
            var cu = this.Ds.ToDictionary(t => t.Nguon);
            var ra = new List<TimThay>();
            var tot = new Dictionary<string, DaCai>(StringComparer.OrdinalIgnoreCase);      // mod -> bản cao nhất đã nhận vào danh sách
            var daCo = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool HonDangCo(DaCai m) => !co.TryGetValue(m.Ma, out DaCai? c) || SoBan.So(m.Ban, c.Ban) > 0;
            // gói nhiều mod xét sau: các mod lẻ đã đủ thì khỏi cần gói
            foreach (TimThay t in this.Tho.OrderBy(t => t.Mod.Length > 1).ThenBy(t => t, Comparer<TimThay>.Create((a, b) => SoBan.So(b.Mod[0].Ban, a.Mod[0].Ban))).ThenBy(t => t.LaTep))
            {
                foreach (DaCai m in t.Mod.Where(m => !HonDangCo(m))) daCo.Add(m.Ma);
                if (this.DaNhap.Contains(t.Nguon) || !t.Mod.Any(m => HonDangCo(m) && (!tot.TryGetValue(m.Ma, out DaCai? x) || SoBan.So(m.Ban, x.Ban) > 0))) continue;
                foreach (DaCai m in t.Mod)
                    if (!tot.TryGetValue(m.Ma, out DaCai? x) || SoBan.So(m.Ban, x.Ban) > 0) tot[m.Ma] = m;
                if (!cu.TryGetValue(t.Nguon, out TimThay? giu))
                {
                    giu = t;
                    t.DaCo = t.Mod.Length == 1 && co.TryGetValue(t.Mod[0].Ma, out DaCai? c) ? c.Ban : "";
                    if (t.Mod.FirstOrDefault(m => SoBan.So(m.Smapi, this.Smapi) > 0) is { } moi) t.Loi = $"Cần SMAPI {moi.Smapi}, game đang có {this.Smapi}.";
                    else if (t.Mod.GroupBy(m => m.Ma, StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1)) t.Loi = "Tệp có nhiều phiên bản để chọn, hãy giải nén rồi quét lại.";
                    // gói có mod cũ hơn bản đang dùng thì để người chơi tự quyết, nhập là lùi bản
                    t.Chon = t.Loi == "" && t.Mod.All(m => !co.TryGetValue(m.Ma, out DaCai? c) || SoBan.So(m.Ban, c.Ban) >= 0);
                }
                ra.Add(giu);
            }
            this.SoDaCo = daCo.Count;
            this.Ds = ra.OrderBy(t => t.Loi != "").ThenBy(t => t.Ten, StringComparer.CurrentCultureIgnoreCase).ToArray();
        }

        /// <summary>Các mod mà mod vừa nhập cần nhưng game chưa có hoặc đang có bản quá cũ.</summary>
        public static string[] Thieu(IEnumerable<DaCai> vuaNhap, Dictionary<string, DaCai> co)
        {
            DaCai[] moi = vuaNhap.ToArray();
            return moi.SelectMany(m => m.Can)
                .Where(c => !moi.Any(m => m.Ma.Equals(c.Ma, StringComparison.OrdinalIgnoreCase) && SoBan.So(m.Ban, c.ToiThieu) >= 0)
                    && !(co.TryGetValue(c.Ma, out DaCai? x) && x.Bat && SoBan.So(x.Ban, c.ToiThieu) >= 0))
                .Select(c => c.Ma).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }

        /// <summary>Nơi bắt đầu tìm trên từng hệ máy.</summary>
        /// <param name="taiVe">Các thư mục Tải về của máy.</param>
        /// <param name="game">Thư mục game, dùng để biết gốc thẻ nhớ trên Switch.</param>
        public static string[] NoiTim(string[] taiVe, string game, bool laSwitch)
        {
            var ra = new List<string>(taiVe);
            string Rieng(Environment.SpecialFolder f, params string[] con) => Environment.GetFolderPath(f) is { Length: > 0 } g ? Path.Combine(con.Prepend(g).ToArray()) : "";
            if (laSwitch)
            {
                ra.Add(Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(game)) ?? "");
                ra.Add(game.Contains(":/") ? game[..(game.IndexOf(":/", StringComparison.Ordinal) + 2)] : "/");
            }
            else if (NoiTaiVe.LaDienThoai)
            {
                ra.Add(NoiTaiVe.BoNhoAndroid);
                try { ra.AddRange(Directory.EnumerateDirectories("/storage").Where(d => Path.GetFileName(d).Contains('-'))); } catch { }     // thẻ nhớ
            }
            else
            {
                string nha = Rieng(Environment.SpecialFolder.UserProfile);
                ra.AddRange(new[]
                {
                    Rieng(Environment.SpecialFolder.ApplicationData, "Vortex", "stardewvalley"), Rieng(Environment.SpecialFolder.ApplicationData, "Stardrop"), Rieng(Environment.SpecialFolder.LocalApplicationData, "ModOrganizer"),
                    Rieng(Environment.SpecialFolder.ProgramFilesX86, "Steam", "steamapps", "common"), Rieng(Environment.SpecialFolder.ProgramFilesX86, "GOG Galaxy", "Games"),
                    Rieng(Environment.SpecialFolder.DesktopDirectory), Rieng(Environment.SpecialFolder.MyDocuments), nha,
                });
                if (!OperatingSystem.IsWindows() && nha != "")
                    ra.AddRange(new[] { ".local/share/Steam/steamapps/common", ".steam/steam/steamapps/common", "Library/Application Support/Steam/steamapps/common", ".config/Stardrop" }.Select(x => Path.Combine(nha, x)));
                try
                {
                    ra.AddRange(OperatingSystem.IsWindows()
                        ? DriveInfo.GetDrives().Where(o => o.DriveType is DriveType.Fixed or DriveType.Removable && o.IsReady).Select(o => o.RootDirectory.FullName)
                        : new[] { "/Volumes", "/run/media", "/media", "/mnt" });
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            }
            return ra.Where(d => d != "" && Directory.Exists(d)).Distinct().ToArray();
        }
    }
}

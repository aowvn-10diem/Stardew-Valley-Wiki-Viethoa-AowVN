#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace AowVN.KhoMod
{
    /// <summary>Một thư mục mod, nhìn từ việc bật tắt. Hai thư mục cùng mã là cài trùng.</summary>
    public interface IMuc
    {
        string Ma { get; }
        string ThuMuc { get; }
        string Ban { get; }
        bool MuonBat { get; set; }
        CanMod[] Can { get; }
    }

    /// <summary>
    /// Luật bật, tắt, xóa mod. SMAPI không nạp mod thiếu mod nền, và không nạp bản nào khi có hai bản cùng mã đang bật,
    /// nên bật một mod phải bật cả mod nền của nó và tắt bản trùng.
    /// </summary>
    public static class BatTat
    {
        /// <summary>Nơi để mod chờ xóa. Bắt đầu bằng dấu chấm nên SMAPI bỏ qua.</summary>
        public const string ThuMucXoa = ".aowvn-xoa";

        private static bool Cung(string a, string b) => a != "" && a.Equals(b, StringComparison.OrdinalIgnoreCase);

        /// <summary>Bật một mod. Trả về các mod nền được bật theo, các bản trùng bị tắt, và mã mod nền chưa cài.</summary>
        public static (T[] Theo, T[] Trung, string[] Thieu) Bat<T>(T mod, IReadOnlyCollection<T> ds) where T : class, IMuc
        {
            List<T> theo = new(), trung = new();
            var thieu = new List<string>();
            var hang = new Queue<T>();
            void Mo(T m)
            {
                m.MuonBat = true;
                foreach (T x in ds.Where(x => x != m && x.MuonBat && Cung(x.Ma, m.Ma))) { x.MuonBat = false; trung.Add(x); }
                hang.Enqueue(m);
            }
            Mo(mod);
            var daXem = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { mod.Ma };
            while (hang.Count > 0)
                foreach (CanMod c in hang.Dequeue().Can)
                {
                    if (!daXem.Add(c.Ma)) continue;
                    T[] co = ds.Where(x => Cung(x.Ma, c.Ma)).ToArray();
                    if (co.FirstOrDefault(x => x.MuonBat) is { } dang) { hang.Enqueue(dang); continue; }     // mod nền của nó có thể đang tắt
                    if (co.Length == 0) { thieu.Add(c.Ma); continue; }
                    T nen = co.Aggregate((a, b) => SoBan.So(b.Ban, a.Ban) > 0 ? b : a);
                    theo.Add(nen);
                    Mo(nen);
                }
            return (theo.ToArray(), trung.ToArray(), thieu.ToArray());
        }

        /// <summary>Các mod đang bật sẽ không chạy được nếu bỏ mod này. Còn bản trùng thì không ai bị ảnh hưởng.</summary>
        public static T[] DangCan<T>(T mod, IReadOnlyCollection<T> ds) where T : class, IMuc =>
            ds.Any(x => x != mod && Cung(x.Ma, mod.Ma)) ? Array.Empty<T>() : ds.Where(x => x != mod && x.MuonBat && x.Can.Any(c => Cung(c.Ma, mod.Ma))).ToArray();

        /// <summary>
        /// Các lần đổi tên thư mục để đúng trạng thái muốn có (dấu chấm ở đầu là tắt). Tắt trước rồi mới bật, để bản trùng nhường tên.
        /// Tên đích đã có thư mục khác thì thêm số: nếu không việc đổi tên bị bỏ qua và mod không bao giờ bật được.
        /// </summary>
        public static (string Tu, string Den)[] DoiTen(IEnumerable<(string ThuMuc, bool Bat)> ds)
        {
            var ra = new List<(string, string)>();
            HashSet<string> nhuong = new(StringComparer.OrdinalIgnoreCase), lay = new(StringComparer.OrdinalIgnoreCase);
            foreach ((string d, bool bat) in ds.OrderBy(x => x.Bat))
            {
                string ten = Path.GetFileName(d);
                if (bat != ten.StartsWith('.')) continue;
                string goc = Path.Combine(Path.GetDirectoryName(d)!, (bat ? "" : ".") + ten.TrimStart('.')), den = goc;
                for (int i = 2; lay.Contains(den) || (Directory.Exists(den) && !nhuong.Contains(den)); i++)
                    den = $"{goc} ({i})";
                nhuong.Add(d);
                lay.Add(den);
                ra.Add((d, den));
            }
            return ra.ToArray();
        }

        /// <summary>Chỗ chờ xóa cho một mod, thư mục cha đã được tạo.</summary>
        public static string ChoXoa(string mods)
        {
            string d = Path.Combine(mods, ThuMucXoa);
            Directory.CreateDirectory(d);
            return Path.Combine(d, Guid.NewGuid().ToString("N")[..12]);
        }

        /// <summary>Xóa ngay một mod. Đưa ra chỗ chờ trước, để lỗi giữa chừng không để lại mod thiếu tệp trong Mods.</summary>
        public static void Xoa(string thuMuc, string mods)
        {
            KiemTrong(thuMuc, mods);
            string cho = ChoXoa(mods);
            Directory.Move(thuMuc, cho);
            Don(cho, mods);     // giữ lại .aowvn-xoa: mod khác có thể đang hẹn chuyển vào đó ở lần mở sau
        }

        /// <summary>Chỉ được xóa thư mục nằm bên trong Mods.</summary>
        public static void KiemTrong(string thuMuc, string mods)
        {
            string g = Path.TrimEndingDirectorySeparator(Path.GetFullPath(mods)) + Path.DirectorySeparatorChar, d = Path.GetFullPath(thuMuc);
            if (!d.StartsWith(g, StringComparison.OrdinalIgnoreCase) || d.Length == g.Length) throw new InvalidOperationException("Không xóa ngoài thư mục Mods: " + thuMuc);
        }

        /// <summary>Dọn chỗ chờ xóa, gọi lúc mở game. Tệp nào còn bị khóa thì để lần mở sau.</summary>
        public static void DonXoa(string mods) => Don(Path.Combine(mods, ThuMucXoa), mods);

        private static void Don(string d, string mods)
        {
            if (!Directory.Exists(d)) return;
            try
            {
                foreach (FileInfo f in new DirectoryInfo(d).EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint }))
                    if (f.IsReadOnly) f.IsReadOnly = false;     // Windows không xóa tệp chỉ đọc
                Directory.Delete(d, true);
                foreach (DirectoryInfo c in new DirectoryInfo(mods).EnumerateDirectories())
                    if (c.Name != ThuMucXoa) DonRong(c, 0);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }

        /// <summary>Gói nhiều mod đã xóa hết thì bỏ luôn thư mục gói, không thì SMAPI báo thư mục trống. Không đụng vào bên trong mod.</summary>
        private static void DonRong(DirectoryInfo d, int sau)
        {
            if (sau > 3 || d.LinkTarget != null || File.Exists(Path.Combine(d.FullName, "manifest.json"))) return;
            foreach (DirectoryInfo c in d.EnumerateDirectories()) DonRong(c, sau + 1);
            if (!d.EnumerateFileSystemInfos().Any()) d.Delete();
        }
    }
}

#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace AowVN.KhoMod
{
    /// <summary>
    /// Chạy thử mod viết cho bản game cũ mà SMAPI chặn. Người chơi cho phép từng mod bằng tệp Phep trong thư mục mod.
    /// SMAPI đã vá (VaSmapi/Program.cs) đổi Phep thành DangMo ngay trước khi nạp mod, qua được màn hình chính thì menu đổi lại.
    /// Game văng giữa chừng thì tệp vẫn là DangMo, nên lần mở sau mod đó tự bị chặn và game mở lại được.
    /// </summary>
    internal static class ChayThu
    {
        public const string Phep = "aowvn-chay-thu", DangMo = Phep + "-dang-mo", DaNap = "AowVN.DaNap:";

        /// <summary>null: SMAPI chưa nạp tới DLL của mod này. "1": đã nạp theo cách thường. "2": đã cho chạy thử.</summary>
        public static string? LanNay(string thuMuc) => AppDomain.CurrentDomain.GetData(DaNap + thuMuc) as string;

        public static bool CoPhep(string thuMuc) => File.Exists(Path.Combine(thuMuc, Phep));
        public static bool TungVang(string thuMuc) => LanNay(thuMuc) != "2" && File.Exists(Path.Combine(thuMuc, DangMo));

        public static void Dat(string thuMuc, bool cho)
        {
            File.Delete(Path.Combine(thuMuc, DangMo));
            if (cho) File.WriteAllText(Path.Combine(thuMuc, Phep), "Mod này viết cho bản game cũ, đang được chạy thử. Xóa tệp này để thôi.");
            else File.Delete(Path.Combine(thuMuc, Phep));
        }

        /// <summary>Đánh dấu sắp qua đoạn dễ văng (cho = false), hoặc đã qua (cho = true), cho các mod đang chạy thử ở lần mở game này.</summary>
        public static void QuaDoanKho(IEnumerable<string> thuMuc, bool qua)
        {
            foreach (string d in thuMuc.Where(d => LanNay(d) == "2"))
            {
                string tu = Path.Combine(d, qua ? DangMo : Phep), den = Path.Combine(d, qua ? Phep : DangMo);
                if (File.Exists(tu))
                    File.Move(tu, den, true);
            }
        }
    }

    /// <summary>Sao lưu toàn bộ thư mục Saves ra zip, và khôi phục lại.</summary>
    internal static class SaoLuu
    {
        public const string ThuMuc = "aowvn-sao-luu-van";
        private const int Giu = 10;

        public static string? MoiNhat(string kho) => !Directory.Exists(kho) ? null
            : Directory.GetFiles(kho, "*.zip").OrderByDescending(Path.GetFileName, StringComparer.Ordinal).FirstOrDefault();

        /// <summary>Trả về đường dẫn zip, null nếu chưa có ván nào. Zip hỏng hay thiếu tệp thì báo lỗi, bên gọi không được bật mod.</summary>
        public static string? Tao(string saves, string kho, DateTime luc)
        {
            string[] tep = Directory.Exists(saves) ? Directory.GetFiles(saves, "*", SearchOption.AllDirectories) : Array.Empty<string>();
            if (tep.Length == 0)
                return null;
            Directory.CreateDirectory(kho);
            string ten = luc.ToString("yyyy-MM-dd_HH-mm-ss", System.Globalization.CultureInfo.InvariantCulture), ra = Path.Combine(kho, ten + ".zip");
            for (int i = 2; File.Exists(ra); i++)
                ra = Path.Combine(kho, $"{ten}_{i}.zip");
            string tam = ra + ".tam";
            try
            {
                using (var z = new ZipArchive(File.Create(tam), ZipArchiveMode.Create))
                    foreach (string t in tep)
                    {
                        using Stream v = File.OpenRead(t), r = z.CreateEntry(Path.GetRelativePath(saves, t).Replace('\\', '/'), CompressionLevel.Fastest).Open();
                        v.CopyTo(r);
                    }
                // đọc lại từng tệp cho chắc là bản sao dùng được
                using (var z = new ZipArchive(File.OpenRead(tam), ZipArchiveMode.Read))
                    foreach (string t in tep)
                    {
                        ZipArchiveEntry? m = z.GetEntry(Path.GetRelativePath(saves, t).Replace('\\', '/'));
                        using Stream a = File.OpenRead(t), b = m?.Open() ?? throw new InvalidDataException("Bản sao lưu thiếu " + t);
                        if (!Giong(a, b))
                            throw new InvalidDataException("Bản sao lưu không khớp " + t);
                    }
                File.Move(tam, ra);
            }
            finally { File.Delete(tam); }
            foreach (string cu in Directory.GetFiles(kho, "*.zip").OrderByDescending(Path.GetFileName, StringComparer.Ordinal).Skip(Giu))
                File.Delete(cu);
            return ra;
        }

        /// <summary>Đưa các ván trong zip về như lúc sao lưu. Ván hiện tại được sao lưu trước. Ván tạo sau lần sao lưu thì giữ nguyên.</summary>
        public static int KhoiPhuc(string zip, string saves, string kho, DateTime luc)
        {
            string goc = Path.GetFullPath(saves) + Path.DirectorySeparatorChar, tam = Path.Combine(kho, "khoi-phuc");
            if (Directory.Exists(tam)) Directory.Delete(tam, true);
            try
            {
                ZipFile.ExtractToDirectory(zip, tam);   // giải nén xong hết mới đụng tới ván đang có
                Tao(saves, kho, luc);
                string[] van = Directory.GetDirectories(tam);
                foreach (string v in van)
                {
                    string den = Path.Combine(goc, Path.GetFileName(v));
                    Directory.CreateDirectory(den);
                    foreach (string t in Directory.GetFiles(v, "*", SearchOption.AllDirectories))
                    {
                        string d = Path.Combine(den, Path.GetRelativePath(v, t));
                        Directory.CreateDirectory(Path.GetDirectoryName(d)!);
                        File.Copy(t, d, true);
                    }
                }
                return van.Length;
            }
            finally { if (Directory.Exists(tam)) Directory.Delete(tam, true); }
        }

        private static bool Giong(Stream a, Stream b)
        {
            byte[] x = new byte[1 << 16], y = new byte[1 << 16];
            while (true)
            {
                int n = Day(a, x), m = Day(b, y);
                if (n != m || !x.AsSpan(0, n).SequenceEqual(y.AsSpan(0, m))) return false;
                if (n == 0) return true;
            }
        }

        private static int Day(Stream s, byte[] o)
        {
            int c = 0, n;
            while (c < o.Length && (n = s.Read(o, c, o.Length - c)) > 0) c += n;
            return c;
        }
    }
}

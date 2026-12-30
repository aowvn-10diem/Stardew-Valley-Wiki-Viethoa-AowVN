#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace AowVN.KhoMod
{
    /// <summary>Một mod đang nằm trong thư mục Mods.</summary>
    public sealed class DaCai
    {
        public string Ma = "", Ten = "", Ban = "", Smapi = "", ThuMuc = "";
        public string VietHoa = "";     // mã băm bản việt hóa AowVN đang ghép trong mod
        public bool Bat;
        public CanMod[] Can = Array.Empty<CanMod>();

        public static DaCai? DocManifest(string noiDung)
        {
            // JObject.Parse bỏ qua chú thích và dấu phẩy thừa giống SMAPI
            JObject k = JObject.Parse(noiDung.TrimStart('\ufeff'));
            string Chu(JObject o, string ten) => (o.GetValue(ten, StringComparison.OrdinalIgnoreCase) as JValue)?.ToString() ?? "";
            string ma = Chu(k, "UniqueID").Trim();
            if (ma == "")
                return null;
            var can = new List<CanMod>();
            if (k.GetValue("ContentPackFor", StringComparison.OrdinalIgnoreCase) is JObject g)
                can.Add(new CanMod(Chu(g, "UniqueID").Trim(), Chu(g, "MinimumVersion").Trim()));
            if (k.GetValue("Dependencies", StringComparison.OrdinalIgnoreCase) is JArray ds)
                can.AddRange(ds.OfType<JObject>().Where(d => !Chu(d, "IsRequired").Equals("false", StringComparison.OrdinalIgnoreCase))
                    .Select(d => new CanMod(Chu(d, "UniqueID").Trim(), Chu(d, "MinimumVersion").Trim())));
            return new DaCai
            {
                Ma = ma, Ten = Chu(k, "Name") is { Length: > 0 } t ? t : ma, Ban = Chu(k, "Version"), Smapi = Chu(k, "MinimumApiVersion"),
                Can = can.Where(c => c.Ma != "" && !CoSan.Contains(c.Ma)).ToArray(),
            };
        }

        private static readonly HashSet<string> CoSan = new(StringComparer.OrdinalIgnoreCase) { "SMAPI", "SMAPI.ConsoleCommands", "SMAPI.SaveBackup", "AowVN.MenuMod", "AowVN.TuongThich" };
    }

    /// <summary>Kết quả cài một tệp: các mod trong tệp, và những lần đổi tên phải chờ tới lúc mở lại game.</summary>
    public sealed record KetQuaCai(DaCai[] Mod, (string Tu, string Den)[] Cho);

    /// <summary>Lỗi có câu giải thích để hiện thẳng cho người chơi.</summary>
    public sealed class LoiCai : Exception { public LoiCai(string s) : base(s) { } }

    /// <summary>Mở tệp nén chưa có trong .NET (.rar, .7z). Trả về (đường dẫn trong tệp, cỡ, hàm mở để đọc).</summary>
    public delegate IDisposable MoTepNen(string tep, out IEnumerable<(string Ten, long Co, Func<Stream> Mo)> muc);

    public static class CaiDat
    {
        /// <summary>Thư mục tạm và thư mục bản cũ. Bắt đầu bằng dấu chấm nên SMAPI bỏ qua.</summary>
        public const string ThuMucMoi = ".aowvn-moi", ThuMucCu = ".aowvn-cu";
        /// <summary>Nằm trong mod đã việt hóa: tệp tiếng Anh gốc và mã băm bản dịch đang ghép.</summary>
        public const string ThuMucViet = "aowvn-viet-hoa";
        private const long ToiDaTong = 4L << 30;
        private const int ToiDaMuc = 60000;

        /// <summary>Đọc mọi mod trong thư mục Mods, kể cả mod đang tắt (thư mục có dấu chấm ở đầu). Cài trùng thì lấy một bản, ưu tiên bản đang bật.</summary>
        public static Dictionary<string, DaCai> Quet(string mods, Func<DaCai, bool>? dangTat = null)
        {
            var ra = new Dictionary<string, DaCai>(StringComparer.OrdinalIgnoreCase);
            foreach (DaCai m in TatCa(mods, dangTat))
                if (!ra.TryGetValue(m.Ma, out DaCai? cu) || (m.Bat && !cu.Bat))
                    ra[m.Ma] = m;
            return ra;
        }

        /// <summary>Như Quet nhưng giữ đủ các bản cài trùng.</summary>
        public static List<DaCai> TatCa(string mods, Func<DaCai, bool>? dangTat = null)
        {
            var ra = new List<DaCai>();
            void Vao(DirectoryInfo t, bool bat, int sau)
            {
                foreach (DirectoryInfo d in t.EnumerateDirectories())
                {
                    if (d.Name is ThuMucMoi or ThuMucCu or BatTat.ThuMucXoa)
                        continue;
                    bool b = bat && !d.Name.StartsWith('.');
                    string tep = Path.Combine(d.FullName, "manifest.json");
                    if (!File.Exists(tep))
                    {
                        if (sau < 4) Vao(d, b, sau + 1);
                        continue;
                    }
                    try
                    {
                        if (DaCai.DocManifest(File.ReadAllText(tep)) is not { } m)
                            continue;
                        m.ThuMuc = d.FullName;
                        string dau = Path.Combine(d.FullName, ThuMucViet, "ban.txt");
                        if (File.Exists(dau)) m.VietHoa = File.ReadAllText(dau).Trim();
                        m.Bat = b && dangTat?.Invoke(m) != true;
                        ra.Add(m);
                    }
                    catch { /* manifest hỏng: SMAPI cũng bỏ qua mod này */ }
                }
            }
            if (Directory.Exists(mods))
                Vao(new DirectoryInfo(mods), true, 0);
            return ra;
        }

        /// <summary>Đọc các mod bên trong tệp nén mà không giải nén. Tệp đang tải dở thì ném InvalidDataException.</summary>
        public static DaCai[] XemTep(string tep, MoTepNen? khac = null)
        {
            using IDisposable _ = Mo(tep, khac, out var muc);
            return muc.Where(LaManifest).Select(Doc).OfType<DaCai>().ToArray();
        }

        /// <summary>Bỏ các manifest nằm bên trong một mod khác, đó là dữ liệu của mod kia.</summary>
        public static DaCai[] ModNgoaiCung(DaCai[] trong) =>
            trong.Where(m => !trong.Any(x => x != m && (x.ThuMuc == "" || m.ThuMuc.StartsWith(x.ThuMuc + "/", StringComparison.Ordinal)))).ToArray();

        private static bool LaManifest((string Ten, long Co, Func<Stream> Mo) m) => m.Co < 1 << 20 && m.Ten.Split('/')[^1].Equals("manifest.json", StringComparison.OrdinalIgnoreCase);

        private static DaCai? Doc((string Ten, long Co, Func<Stream> Mo) m)
        {
            try
            {
                using var r = new StreamReader(m.Mo());
                DaCai? d = DaCai.DocManifest(r.ReadToEnd());
                if (d != null)
                    d.ThuMuc = m.Ten.Contains('/') ? m.Ten[..m.Ten.LastIndexOf('/')] : "";
                return d;
            }
            catch (Newtonsoft.Json.JsonException) { return null; }
        }

        private static IDisposable Mo(string tep, MoTepNen? khac, out List<(string Ten, long Co, Func<Stream> Mo)> muc)
        {
            IDisposable z;
            IEnumerable<(string Ten, long Co, Func<Stream> Mo)> ds;
            if (Directory.Exists(tep))      // nhập từ thư mục mod có sẵn trên máy
            {
                z = new MemoryStream();
                ds = new DirectoryInfo(tep).EnumerateFiles("*", SearchOption.AllDirectories).Select(f => (Path.GetRelativePath(tep, f.FullName), f.Length, (Func<Stream>)f.OpenRead));
            }
            else if (Path.GetExtension(tep).Equals(".zip", StringComparison.OrdinalIgnoreCase))
            {
                ZipArchive a = ZipFile.OpenRead(tep);
                z = a;
                ds = a.Entries.Where(e => !e.FullName.EndsWith('/') && !e.FullName.EndsWith('\\')).Select(e => (e.FullName, e.Length, (Func<Stream>)e.Open));
            }
            else if (khac != null)
                z = khac(tep, out ds);
            else
                throw new LoiCai("Game chưa mở được loại tệp này. Hãy giải nén rồi chép vào thư mục Mods.");
            muc = ds.Select(m => (m.Ten.Replace('\\', '/'), m.Co, m.Mo)).ToList();
            return z;
        }

        /// <summary>
        /// Cài mọi mod trong tệp nén, hoặc chép một thư mục mod, vào Mods. Mod chưa có thì vào thẳng. Mod đã có thì bản mới nằm ở thư mục tạm,
        /// bản cũ được giữ trong .aowvn-cu; <paramref name="doiNgay"/> = false thì việc đổi chỗ chờ tới lúc mở lại game (Windows khóa DLL đang chạy).
        /// </summary>
        public static KetQuaCai Cai(string tep, string mods, string smapi, bool doiNgay, MoTepNen? khac = null,
            IReadOnlyDictionary<string, (VietHoa Ban, JObject Cau)>? viet = null)
        {
            using IDisposable _ = Mo(tep, khac, out var muc);
            if (muc.Count > ToiDaMuc || muc.Sum(m => m.Co) > ToiDaTong)
                throw new LoiCai("Tệp nén lớn bất thường, game không cài.");
            // chỉ lấy thư mục mod ngoài cùng: manifest.json nằm sâu bên trong một mod khác là dữ liệu của mod đó
            DaCai[] trong = muc.Where(LaManifest).Select(Doc).OfType<DaCai>().ToArray();
            DaCai[] ds = ModNgoaiCung(trong);
            bool laThuMuc = Directory.Exists(tep);
            if (ds.Length == 0)
                throw new LoiCai("Trong tệp không có mod SMAPI nào.");
            if (ds.GroupBy(m => m.Ma, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1) is { } trung)
                throw new LoiCai($"Tệp có {trung.Count()} phiên bản của {trung.First().Ten} để chọn. Hãy giải nén rồi chép bản muốn dùng vào Mods.");
            if (ds.FirstOrDefault(m => SoBan.So(m.Smapi, smapi) > 0) is { } moi)
                throw new LoiCai($"{moi.Ten} {moi.Ban} cần SMAPI {moi.Smapi}, bản này đang có {smapi}.");

            string tam = Path.Combine(mods, ThuMucMoi, Guid.NewGuid().ToString("N")[..12]);
            Dictionary<string, DaCai> daCo = Quet(mods);
            var cho = new List<(string, string)>();
            var vao = new List<(string Tu, string Den)>();
            try
            {
                string goiChung = ds.Length > 1 ? TenSach(ds[0].ThuMuc.Contains('/') ? ds[0].ThuMuc.Split('/')[0] : Path.GetFileNameWithoutExtension(tep)) : "";
                foreach (DaCai m in ds)
                {
                    string ten = TenSach(m.ThuMuc == "" ? laThuMuc ? Path.GetFileName(Path.TrimEndingDirectorySeparator(tep)) : m.Ten : m.ThuMuc.Split('/')[^1]);
                    string dich = Path.Combine(tam, TenSach(m.Ma));
                    GiaiNen(muc.Where(x => m.ThuMuc == "" || x.Ten.StartsWith(m.ThuMuc + "/", StringComparison.Ordinal)), m.ThuMuc == "" ? 0 : m.ThuMuc.Length + 1, dich);
                    if (viet != null && viet.TryGetValue(m.Ma, out var v))
                        GhepVietHoa(dich, v.Ban, v.Cau);
                    if (daCo.TryGetValue(m.Ma, out DaCai? cu))
                    {
                        // giữ cấu hình người chơi đã chỉnh
                        string c = Path.Combine(cu.ThuMuc, "config.json");
                        if (File.Exists(c) && (laThuMuc || !File.Exists(Path.Combine(dich, "config.json"))))
                            File.Copy(c, Path.Combine(dich, "config.json"), true);
                        string giu = Path.Combine(mods, ThuMucCu);
                        Directory.CreateDirectory(giu);
                        cho.Add((cu.ThuMuc, ChuaCo(Path.Combine(giu, $"{TenSach(m.Ma)}-{TenSach(cu.Ban)}"))));
                        cho.Add((dich, Path.Combine(Path.GetDirectoryName(cu.ThuMuc)!, Path.GetFileName(cu.ThuMuc).TrimStart('.'))));
                    }
                    else
                        vao.Add((dich, goiChung == "" ? Path.Combine(mods, ten) : Path.Combine(mods, goiChung, ten)));
                }
                foreach ((string tu, string den) in vao)
                {
                    string d = ChuaCo(den);
                    Directory.CreateDirectory(Path.GetDirectoryName(d)!);
                    Directory.Move(tu, d);
                }
                if (doiNgay)
                {
                    foreach ((string tu, string den) in cho)
                        Directory.Move(tu, den);
                    cho.Clear();
                }
                if (cho.Count == 0)
                    Directory.Delete(tam, true);
            }
            catch
            {
                if (Directory.Exists(tam)) Directory.Delete(tam, true);
                throw;
            }
            return new KetQuaCai(ds, cho.ToArray());
        }

        /// <summary>
        /// Ghép bản việt hóa vào i18n của mod. Lấy bản gốc làm nền nên câu chưa dịch vẫn còn tiếng Anh, câu tác giả đã bỏ thì bỏ theo.
        /// Bản gốc được giữ lại để lần sau ghép bản dịch mới không chồng lên bản dịch cũ.
        /// </summary>
        public static bool GhepVietHoa(string thuMuc, VietHoa ban, JObject cau)
        {
            string ten = Path.GetFileName(ban.Vao);
            string tep = Path.Combine(thuMuc, "i18n", ten), giu = Path.Combine(thuMuc, ThuMucViet), goc = Path.Combine(giu, "goc-" + ten);
            string macDinh = Path.Combine(thuMuc, "i18n", "default.json");
            if (!File.Exists(macDinh))
                return false;     // mod không dùng i18n: chưa có cách ghép
            Directory.CreateDirectory(giu);
            if (!File.Exists(goc))
                File.Copy(File.Exists(tep) ? tep : macDinh, goc);
            JObject nen = JObject.Parse(File.ReadAllText(goc));
            foreach (JProperty p in nen.Properties().ToList())
                if (cau.GetValue(p.Name, StringComparison.OrdinalIgnoreCase) is { } v)
                    p.Value = v;
            File.WriteAllText(tep, nen.ToString());
            File.WriteAllText(Path.Combine(giu, "ban.txt"), ban.Sha256);
            return true;
        }

        private static void GiaiNen(IEnumerable<(string Ten, long Co, Func<Stream> Mo)> muc, int boDau, string dich)
        {
            string goc = Path.GetFullPath(dich) + Path.DirectorySeparatorChar;
            byte[] o = new byte[1 << 16];
            long tong = 0;
            foreach ((string ten, long _, Func<Stream> mo) in muc)
            {
                string den = Path.GetFullPath(Path.Combine(goc, ten[boDau..]));
                if (!den.StartsWith(goc, StringComparison.Ordinal) || ten.Split('/').Any(x => x == ".." || x.Contains(':')))
                    throw new LoiCai("Tệp nén có đường dẫn trỏ ra ngoài thư mục mod, game không cài.");
                Directory.CreateDirectory(Path.GetDirectoryName(den)!);
                using Stream v = mo();
                using FileStream r = File.Create(den);
                int n;
                while ((n = v.Read(o, 0, o.Length)) > 0)
                {
                    if ((tong += n) > ToiDaTong)   // cỡ ghi trong tệp nén có thể là số giả
                        throw new LoiCai("Tệp nén lớn bất thường, game không cài.");
                    r.Write(o, 0, n);
                }
            }
        }

        private static string TenSach(string s)
        {
            s = string.Concat(s.Select(c => c < 32 || "<>:\"/\\|?*".Contains(c) ? '_' : c)).Trim(' ', '.');
            return s == "" ? "mod" : s.Length > 80 ? s[..80].TrimEnd(' ', '.') : s;
        }

        private static string ChuaCo(string p)
        {
            string r = p;
            for (int i = 2; Directory.Exists(r); i++)
                r = $"{p} ({i})";
            return r;
        }
    }
}

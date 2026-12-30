#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using AowVN.KhoMod;

namespace AowVN.MenuMod.Wiki
{
    /// <summary>Một trang trong gói wiki.</summary>
    /// <param name="So">Thứ tự trong gói, cũng là số của tệp bài.</param>
    /// <param name="Khoa">Tên trang trong đường dẫn của wiki.</param>
    public sealed record TrangWiki(int So, string Khoa, string Ten, string En, string Tom)
    {
        public readonly string TenTim = Kho.BoDau(Ten), EnTim = Kho.BoDau(En);
    }

    /// <summary>Một kết quả tìm. Doan là các từ nằm trong bài chứ không nằm ở tên, để mở bài đúng đoạn đó.</summary>
    public sealed record KetQuaWiki(TrangWiki Trang, string Doan);

    /// <summary>
    /// Đọc gói wiki do tools/smapi/wiki_goi.py đóng: tìm trang và lấy nội dung, không cần mạng.
    /// Không gọi gì của game nên thử được riêng (tools/smapi/KiemWiki).
    /// </summary>
    public sealed class KhoWiki
    {
        public const string Nguon = "https://sv.aow.vn/";
        public readonly TrangWiki[] Trang;
        /// <summary>Giờ cập nhật của wiki lúc đóng gói.</summary>
        public readonly string Ban;
        private readonly string Tep;
        private readonly Dictionary<string, TrangWiki> TheoKhoa, TheoTenEn = new(), TheoTenViet = new();
        private readonly HashSet<string> TenRieng = new();
        private byte[]? Chu;            // chữ không dấu của mọi bài, mỗi bài một dòng
        private int[] Dau = Array.Empty<int>();
        private readonly object KhoaNap = new();

        public KhoWiki(string tep)
        {
            this.Tep = tep;
            using ZipArchive z = ZipFile.OpenRead(tep);
            this.Ban = Doc(z, "ban.txt").Trim();
            this.Trang = Doc(z, "muc-luc.tsv").Split('\n', StringSplitOptions.RemoveEmptyEntries).Select((d, i) =>
            {
                string[] o = d.Split('\t');
                return new TrangWiki(i, o[0], o[1], o[2] == "" ? o[1] : o[2], o.Length > 3 ? o[3] : "");
            }).ToArray();
            this.TheoKhoa = this.Trang.ToDictionary(t => t.Khoa);
            foreach (TrangWiki t in this.Trang)
            {
                this.TheoTenEn.TryAdd(Gon(t.En), t);
                this.TheoTenViet.TryAdd(Thuong(t.Ten), t);
                if (Gon(t.Ten) == Gon(t.En)) this.TenRieng.Add(Thuong(t.Ten));
            }
        }

        private static string Doc(ZipArchive z, string ten)
        {
            using var d = new StreamReader((z.GetEntry(ten) ?? throw new InvalidDataException("Gói wiki thiếu " + ten)).Open(), Encoding.UTF8);
            return d.ReadToEnd();
        }

        private static string Gon(string s) => string.Concat(s.Where(char.IsLetterOrDigit)).ToLowerInvariant();
        private static string Thuong(string s) => string.Join(' ', TachTu(s).Select(t => s.Substring(t.Dau, t.Dai))).ToLowerInvariant();

        public TrangWiki? Theo(string khoa) => this.TheoKhoa.GetValueOrDefault(khoa);
        /// <summary>Theo tên tiếng Anh, là tên món đồ và nhân vật trong dữ liệu game. Không phân biệt hoa thường, dấu câu.</summary>
        public TrangWiki? TheoEn(string? ten) => string.IsNullOrEmpty(ten) ? null : this.TheoTenEn.GetValueOrDefault(Gon(ten));

        /// <summary>Các dòng của một bài, ký tự đầu dòng cho biết loại (xem wiki_goi.py).</summary>
        public string[] NoiDung(TrangWiki t)
        {
            using ZipArchive z = ZipFile.OpenRead(this.Tep);
            return Doc(z, $"bai/{t.So}.txt").Split('\n', StringSplitOptions.RemoveEmptyEntries);
        }

        /// <summary>Nạp chữ của mọi bài để tìm, khoảng 5 MB. Gọi trước ở luồng khác cho khỏi khựng.</summary>
        public void Nap()
        {
            lock (this.KhoaNap)
            {
                if (this.Chu != null) return;
                using ZipArchive z = ZipFile.OpenRead(this.Tep);
                ZipArchiveEntry e = z.GetEntry("tim.txt") ?? throw new InvalidDataException("Gói wiki thiếu tim.txt");
                var b = new byte[e.Length];
                using (Stream s = e.Open())
                    for (int doc = 0, n; doc < b.Length && (n = s.Read(b, doc, b.Length - doc)) > 0; doc += n) { }
                var dau = new List<int> { 0 };
                for (int i = 0; i < b.Length; i++) if (b[i] == '\n') dau.Add(i + 1);
                if (dau.Count <= this.Trang.Length) dau.Add(b.Length + 1);
                this.Dau = dau.ToArray();
                this.Chu = b;
            }
        }

        // ===== Tìm =====

        /// <summary>
        /// Gõ có dấu hay không dấu, tiếng Việt hay tiếng Anh đều được. Trang có tên khớp đứng trước, rồi tới trang nhắc tới đủ các từ trong bài.
        /// Không có gì thì thử coi như gõ sai một hai chữ.
        /// </summary>
        public List<KetQuaWiki> Tim(string go, int nhieuNhat = 60)
        {
            string q = Kho.BoDau(go);
            if (q == "") return new();
            this.Nap();
            string[] tu = q.Split(' ').Distinct().ToArray();
            string coDau = Thuong(go);
            var ds = new List<(TrangWiki T, double Diem, string Doan)>();
            foreach (TrangWiki t in this.Trang)
            {
                double d = Math.Max(DiemTen(t.TenTim, q, tu), DiemTen(t.EnTim, q, tu) - 5);
                if (d > 0)
                {
                    if (coDau != q && Thuong(t.Ten).Contains(coDau)) d += 60;       // gõ có dấu thì trang đúng dấu lên trước
                    ds.Add((t, d - t.TenTim.Length * 0.1, ""));
                    continue;
                }
                // từ nào không nằm ở tên thì phải nằm trong bài
                int oTen = 0, dem = 0;
                bool du = true;
                var con = new List<string>();
                foreach (string s in tu)
                {
                    if (DauTu(t.TenTim, s) || DauTu(t.EnTim, s)) { oTen++; continue; }
                    int n = this.Dem(t.So, s);
                    if (n == 0) { du = false; break; }
                    dem += n;
                    con.Add(s);
                }
                if (!du) continue;
                double diem = 100 + 120.0 * oTen / tu.Length + Math.Min(40, 8 * Math.Log2(1 + dem));
                string cum = string.Join(' ', con);
                if (con.Count > 1) { if (this.Dem(t.So, cum) > 0) diem += 60; else cum = string.Join('|', con); }
                ds.Add((t, diem, cum));
            }
            if (ds.Count == 0 && q.Length >= 4) return this.GanDung(q);
            return ds.OrderByDescending(x => x.Diem).ThenBy(x => x.T.Ten.Length).Take(nhieuNhat).Select(x => new KetQuaWiki(x.T, x.Doan)).ToList();
        }

        private static double DiemTen(string ten, string q, string[] tu) =>
            ten == q ? 1000
            : ten.StartsWith(q, StringComparison.Ordinal) ? (ten.Length == q.Length || ten[q.Length] == ' ' ? 850 : 800)
            : DauTu(ten, q) ? 700
            : tu.All(s => DauTu(ten, s)) ? 600
            : q.Length >= 3 && ten.Contains(q, StringComparison.Ordinal) ? 400 : 0;

        /// <summary>Có một từ trong s bắt đầu bằng chữ này.</summary>
        private static bool DauTu(string s, string tu)
        {
            for (int i = s.IndexOf(tu, StringComparison.Ordinal); i >= 0; i = s.IndexOf(tu, i + 1, StringComparison.Ordinal))
                if (i == 0 || s[i - 1] == ' ') return true;
            return false;
        }

        /// <summary>Số lần trong bài có từ bắt đầu bằng chữ này, đếm tới 32 là thôi.</summary>
        private int Dem(int so, string tu)
        {
            ReadOnlySpan<byte> bai = this.Chu.AsSpan(this.Dau[so], this.Dau[so + 1] - 1 - this.Dau[so]);
            Span<byte> tim = stackalloc byte[Math.Min(tu.Length, 128)];
            for (int i = 0; i < tim.Length; i++) tim[i] = tu[i] < 128 ? (byte)tu[i] : (byte)' ';
            int dem = 0;
            for (int o = 0; dem < 32;)
            {
                int i = bai[o..].IndexOf(tim);
                if (i < 0) break;
                i += o;
                if (i == 0 || !LaChu(bai[i - 1])) dem++;
                o = i + 1;
            }
            return dem;
        }

        private static bool LaChu(byte c) => c is >= (byte)'a' and <= (byte)'z' or >= (byte)'0' and <= (byte)'9';

        private List<KetQuaWiki> GanDung(string q)
        {
            int cho = q.Length >= 8 ? 2 : 1;
            return this.Trang.Select(t => (T: t, D: Math.Min(Lech(t.TenTim, q, cho), Lech(t.EnTim, q, cho))))
                .Where(x => x.D <= cho).OrderBy(x => x.D).ThenBy(x => x.T.Ten.Length).Take(20).Select(x => new KetQuaWiki(x.T, "")).ToList();
        }

        /// <summary>Số chữ phải sửa để q thành một đoạn trọn từ của ten, quá mức cho phép thì trả về số lớn.</summary>
        private static int Lech(string ten, string q, int cho)
        {
            string[] a = ten.Split(' ');
            int n = q.Count(c => c == ' ') + 1, tot = 99;
            for (int i = 0; i + n <= a.Length; i++)
            {
                string s = string.Join(' ', a, i, n);
                if (Math.Abs(s.Length - q.Length) <= cho) tot = Math.Min(tot, Sua(s, q) + (n < a.Length ? 1 : 0));
            }
            return tot;
        }

        private static int Sua(string a, string b)
        {
            int[] truoc = Enumerable.Range(0, b.Length + 1).ToArray(), truocNua = truoc;
            for (int i = 1; i <= a.Length; i++)
            {
                var nay = new int[b.Length + 1];
                nay[0] = i;
                for (int j = 1; j <= b.Length; j++)
                {
                    nay[j] = Math.Min(Math.Min(truoc[j], nay[j - 1]) + 1, truoc[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
                    if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1]) nay[j] = Math.Min(nay[j], truocNua[j - 2] + 1);      // gõ ngược hai chữ
                }
                (truocNua, truoc) = (truoc, nay);
            }
            return truoc[b.Length];
        }

        // ===== Trang được nhắc trong lời thoại =====

        private static IEnumerable<(int Dau, int Dai)> TachTu(string s)
        {
            for (int i = 0; i < s.Length;)
            {
                if (!char.IsLetterOrDigit(s[i])) { i++; continue; }
                int d = i;
                while (i < s.Length && char.IsLetterOrDigit(s[i])) i++;
                yield return (d, i - d);
            }
        }

        /// <summary>
        /// Trang có tên nằm trong câu, theo thứ tự xuất hiện. Lấy cụm dài nhất. Tên chỉ một từ thì phải viết hoa giữa câu,
        /// không thì chữ thường như "đá", "gỗ" đầu câu cũng bị tính; tên riêng thì ở đâu cũng được.
        /// </summary>
        public List<TrangWiki> Nhac(string cau)
        {
            var ra = new List<TrangWiki>();
            cau = cau.Normalize(NormalizationForm.FormC);
            (int Dau, int Dai)[] tu = TachTu(cau).ToArray();
            for (int i = 0; i < tu.Length;)
            {
                int an = 1;
                for (int n = Math.Min(7, tu.Length - i); n > 0; n--)
                {
                    string cum = string.Join(' ', tu.Skip(i).Take(n).Select(t => cau.Substring(t.Dau, t.Dai)));
                    string thuong = cum.ToLowerInvariant();
                    if (!this.TheoTenViet.TryGetValue(thuong, out TrangWiki? t) && !(n > 1 || cum.Length > 3 && char.IsUpper(cum[0]) ? this.TheoTenEn.TryGetValue(Gon(cum), out t) : false)) continue;
                    if (thuong.Any(char.IsDigit) || QuaChung.Contains(t.En)) continue;
                    if (n == 1 && !(char.IsUpper(cum[0]) && (this.TenRieng.Contains(thuong) || !DauCau(cau, tu[i].Dau)))) continue;
                    if (!ra.Contains(t)) ra.Add(t);
                    an = n;
                    break;
                }
                i += an;
            }
            return ra;
        }

        /// <summary>Tên trang trùng với chữ nói hằng ngày, nhắc tới không có nghĩa là đang nói về trang đó.</summary>
        private static readonly HashSet<string> QuaChung = new() { "Stardew Valley", "Stardew Valley Wiki", "Player", "Multiplayer", "Options", "Controls", "Version History", "Modding", "The Farm", "Perfection", "Events", "Luck", "Telephone", "Collections", "Henchman", "Crafting" };

        private static bool DauCau(string s, int i)
        {
            for (i--; i >= 0 && (char.IsWhiteSpace(s[i]) || s[i] is '"' or '“' or '\'' or '(' or '*' or '-'); i--) { }
            return i < 0 || s[i] is '.' or '!' or '?' or ':' or '…' or '\n' or '^' or '#';
        }
    }
}

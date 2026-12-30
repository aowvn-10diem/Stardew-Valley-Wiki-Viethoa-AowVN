#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace AowVN.MenuMod
{
    /// <summary>
    /// Tìm tệp game hỏng mà không đọc cả 560 MB như SMAPI:
    /// - Mỗi lần mở chỉ xem danh sách tệp: thiếu, hay sai cỡ so với bảng làm lúc đóng gói (tep-game.txt). Chép dở, đầy máy đều lộ ra ở đây.
    /// - Đọc nội dung thì chỉ với tệp chưa soát hoặc đã đổi (cỡ, giờ sửa), mỗi lần mở một ít, chạy nền. Soát xong hết thì không đọc nữa.
    /// - Tệp chắc chắn hỏng thì chép lại từ bản gốc (NguonGoc). Tệp nguyên vẹn nhưng khác bản gốc là người chơi tự thay: giữ nguyên.
    /// </summary>
    internal sealed class SoatTep : IDisposable
    {
        /// <param name="Co">-1 nếu bảng không ghi cỡ (ContentHashes.json của game).</param>
        public sealed record Muc(string Ten, long Co, string Md5);

        private readonly string Content, TepNho;
        private readonly List<NguonGoc> Goc;
        private Func<IEnumerable<NguonGoc>>? GocXa;
        private readonly List<Muc> Bang;
        private readonly Dictionary<string, string> Nho = new(StringComparer.Ordinal);
        private readonly List<Muc> CanDoc = new();

        public readonly List<string> DaSua = new(), Hong = new(), BiDoi = new();
        public int ConLai => this.CanDoc.Count;

        /// <summary>Đã gặp tệp hỏng và đang chép lại.</summary>
        public bool DangSua => this.DangSua_;
        private volatile bool DangSua_;

        /// <param name="goc">Các nơi có sẵn bản gốc, nơi nào tiện nhất để trước.</param>
        /// <param name="gocXa">Các nơi phải đi tìm (gói game trong Tải về...). Chỉ gọi khi có tệp hỏng mà <paramref name="goc"/> không có.</param>
        public SoatTep(string content, IEnumerable<Muc> bang, string tepNho, IEnumerable<NguonGoc> goc, Func<IEnumerable<NguonGoc>>? gocXa = null)
        {
            this.Content = content;
            this.TepNho = tepNho;
            this.Goc = goc.ToList();
            this.GocXa = gocXa;
            this.Bang = bang.ToList();
            if (File.Exists(tepNho))
                foreach (string d in File.ReadLines(tepNho))
                    if (d.Split('\t') is [var ten, var dau])
                        this.Nho[ten] = dau;
        }

        /// <summary>Đọc bảng tep-game.txt: mỗi dòng là cỡ, MD5, đường dẫn, cách nhau bằng tab.</summary>
        public static IEnumerable<Muc> DocBang(string tep)
            => from d in File.ReadLines(tep) let o = d.Split('\t') where o.Length == 3 select new Muc(o[2], long.Parse(o[0]), o[1]);

        public void Dispose()
        {
            foreach (NguonGoc g in this.Goc)
                g.Dispose();
        }

        /// <summary>Phần nhanh, không mở tệp nào trừ tệp có vấn đề.</summary>
        public void XemDanhSach()
        {
            var co = new Dictionary<string, FileInfo>(StringComparer.Ordinal);
            var thuMuc = new DirectoryInfo(this.Content);
            int bo = thuMuc.FullName.TrimEnd('/', '\\').Length + 1;
            if (thuMuc.Exists)
                foreach (FileInfo f in thuMuc.EnumerateFiles("*", SearchOption.AllDirectories))
                    co[f.FullName[bo..].Replace('\\', '/')] = f;
            var daDoi = new List<Muc>();
            var chuaSoat = new List<Muc>();
            foreach (Muc m in this.Bang)
            {
                co.TryGetValue(m.Ten, out FileInfo? f);
                bool sai = f != null && m.Co >= 0 && f.Length != m.Co;
                if (f == null || (sai && this.HongThat(m, f)))
                    this.Sua(m);
                else if (sai)
                    this.BiDoi.Add(m.Ten);
                else if (!this.Nho.TryGetValue(m.Ten, out string? dau))
                    chuaSoat.Add(m);
                else if (dau == Dau(f) + "!")
                    this.BiDoi.Add(m.Ten);
                else if (dau != Dau(f))
                    daDoi.Add(m);
            }
            this.CanDoc.AddRange(daDoi);
            this.CanDoc.AddRange(chuaSoat.OrderBy(m => co[m.Ten].Length));     // hai tệp nhạc lớn để cuối
        }

        /// <summary>Đọc và so MD5 vài tệp cần soát, dừng khi đã đọc đủ <paramref name="toiDa"/> byte.</summary>
        public void DocNoiDung(long toiDa)
        {
            int so = 0;
            foreach (Muc m in this.CanDoc)
            {
                if (toiDa <= 0)
                    break;
                so++;
                var f = new FileInfo(this.Duong(m));
                try
                {
                    toiDa -= f.Length;
                    if (Md5(f.FullName) == m.Md5)
                        this.Nho[m.Ten] = Dau(f);
                    else if (this.GiuGioGoc(m, f) || this.HongThat(m, f) || DuoiRong(m, f))
                        this.Sua(m);
                    else
                    {
                        this.BiDoi.Add(m.Ten);
                        this.Nho[m.Ten] = Dau(f) + "!";
                    }
                }
                catch (Exception e) when (LoiTep(e)) { this.Sua(m); }     // đọc không nổi
            }
            this.CanDoc.RemoveRange(0, so);
            if (so > 0)
                this.Ghi();
        }

        private string Duong(Muc m) => Path.Combine(this.Content, m.Ten);
        private static string Dau(FileInfo f) => f.Length + "." + f.LastWriteTimeUtc.Ticks;

        private static string Md5(string tep)
        {
            using var h = MD5.Create();
            using FileStream s = File.OpenRead(tep);
            return Convert.ToHexString(h.ComputeHash(s));
        }

        /// <summary>Mở bản gốc ở nơi đầu tiên có tệp này. Các nơi có sẵn không có thì mới đi tìm nơi khác, một lần.</summary>
        private IEnumerable<Stream> MoGoc(string ten)
        {
            for (int i = 0; ; i++)
            {
                if (i == this.Goc.Count)
                {
                    if (this.GocXa == null)
                        yield break;
                    this.Goc.AddRange(this.GocXa());
                    this.GocXa = null;
                    if (i == this.Goc.Count)
                        yield break;
                }
                Stream? s = null;
                try { s = this.Goc[i].Mo(ten); }
                catch (Exception e) when (LoiTep(e)) { }
                if (s != null)
                    using (s)
                        yield return s;
            }
        }

        private static bool LoiTep(Exception e) => e is IOException or UnauthorizedAccessException or InvalidDataException;

        /// <summary>Giờ sửa còn y như bản gốc mà nội dung lại khác: không ai sửa tệp, là bộ nhớ hỏng.</summary>
        private bool GiuGioGoc(Muc m, FileInfo f)
            => this.Goc.Any(g => g.Gio(m.Ten) is { } t && (Gan(t, f.LastWriteTime) || Gan(t, f.LastWriteTimeUtc)));

        private static bool Gan(DateTime a, DateTime b) => Math.Abs((a - b).TotalSeconds) < 3;     // zip và thẻ nhớ chỉ ghi tới 2 giây

        /// <summary>Đủ cỡ nhưng phần cuối toàn số 0: máy tắt ngang lúc đang ghi. Tệp XNB không nén thì cuối ảnh có thể trống thật, nên bỏ qua.</summary>
        private static bool DuoiRong(Muc m, FileInfo f)
        {
            if (f.Length < 8192)
                return false;
            using FileStream s = f.OpenRead();
            var b = new byte[4096];
            if (m.Ten.EndsWith(".xnb", StringComparison.OrdinalIgnoreCase) && (s.Read(b, 0, 6) < 6 || (b[5] & 0xC0) == 0))
                return false;
            s.Seek(-b.Length, SeekOrigin.End);
            int n = 0;
            for (int k; n < b.Length && (k = s.Read(b, n, b.Length - n)) > 0; n += k) { }
            return n == b.Length && Array.TrueForAll(b, x => x == 0);
        }

        /// <summary>Phân biệt tệp hỏng với tệp người chơi tự thay.</summary>
        private bool HongThat(Muc m, FileInfo f)
        {
            if (f.Length == 0)
                return true;
            using FileStream s = f.OpenRead();
            if (m.Ten.EndsWith(".xnb", StringComparison.OrdinalIgnoreCase))
            {
                var dau = new byte[10];     // XNB tự ghi cỡ của mình ở byte 6 tới 9
                return s.Read(dau, 0, 10) < 10 || dau[0] != 'X' || dau[1] != 'N' || dau[2] != 'B' || BitConverter.ToUInt32(dau, 6) != f.Length;
            }
            if (f.Length >= m.Co)
                return false;
            bool coGoc = false;
            foreach (Stream g in this.MoGoc(m.Ten))     // chép dở: giống hệt phần đầu của bản gốc
            {
                coGoc = true;
                s.Position = 0;
                try { if (LaPhanDau(s, g)) return true; }
                catch (InvalidDataException) { }
            }
            return !coGoc;
        }

        private static bool LaPhanDau(Stream s, Stream g)
        {
            byte[] a = new byte[1 << 16], b = new byte[1 << 16];
            for (int n; (n = s.Read(a, 0, a.Length)) > 0;)
            {
                for (int co = 0, k; co < n; co += k)
                    if ((k = g.Read(b, co, n - co)) == 0)
                        return false;
                if (!a.AsSpan(0, n).SequenceEqual(b.AsSpan(0, n)))
                    return false;
            }
            return true;
        }

        private void Sua(Muc m)
        {
            this.DangSua_ = true;
            string dich = this.Duong(m), tam = dich + ".aowvn-tam";
            foreach (Stream g in this.MoGoc(m.Ten))
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(dich)!);
                    using (FileStream o = File.Create(tam))
                        g.CopyTo(o, 1 << 20);
                    if (Md5(tam) != m.Md5)
                        continue;                   // bản gốc ở nơi này cũng khác, thử nơi sau
                    File.Move(tam, dich, true);     // thay một lần: tắt ngang cũng không để lại tệp dở
                    this.Nho[m.Ten] = Dau(new FileInfo(dich));
                    this.DaSua.Add(m.Ten);
                    this.Ghi();
                    return;
                }
                catch (Exception e) when (LoiTep(e)) { }
            this.Hong.Add(m.Ten);
            try { File.Delete(tam); } catch (Exception e) when (LoiTep(e)) { }
        }

        private void Ghi()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(this.TepNho)!);
                File.WriteAllLines(this.TepNho + ".tam", this.Nho.Select(p => p.Key + "\t" + p.Value));
                File.Move(this.TepNho + ".tam", this.TepNho, true);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }     // không nhớ được thì lần sau soát lại
        }
    }
}

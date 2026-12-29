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
    /// - Tệp chắc chắn hỏng thì chép lại từ bản gốc trong app. Tệp nguyên vẹn nhưng khác bản gốc là người chơi tự thay: giữ nguyên.
    /// </summary>
    internal sealed class SoatTep
    {
        private sealed record Muc(string Ten, long Co, string Md5);

        private readonly string Content, TepNho;
        private readonly string? Goc;
        private readonly List<Muc> Bang = new();
        private readonly Dictionary<string, string> Nho = new(StringComparer.Ordinal);
        private readonly List<Muc> CanDoc = new();

        public readonly List<string> DaSua = new(), Hong = new(), BiDoi = new();
        public int ConLai => this.CanDoc.Count;

        /// <param name="goc">Thư mục Content nguyên bản nằm trong app, null nếu máy này không có.</param>
        public SoatTep(string content, string bang, string tepNho, string? goc)
        {
            this.Content = content;
            this.TepNho = tepNho;
            this.Goc = goc != null && Directory.Exists(goc) ? goc : null;
            foreach (string d in File.ReadLines(bang))
                if (d.Split('\t') is [var co, var md5, var ten])
                    this.Bang.Add(new(ten, long.Parse(co), md5));
            if (File.Exists(tepNho))
                foreach (string d in File.ReadLines(tepNho))
                    if (d.Split('\t') is [var ten, var dau])
                        this.Nho[ten] = dau;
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
                if (f == null || (f.Length != m.Co && this.HongThat(m, f)))
                    this.Sua(m);
                else if (f.Length != m.Co)
                    this.BiDoi.Add(m.Ten);
                else if (!this.Nho.TryGetValue(m.Ten, out string? dau))
                    chuaSoat.Add(m);
                else if (dau == Dau(f) + "!")
                    this.BiDoi.Add(m.Ten);
                else if (dau != Dau(f))
                    daDoi.Add(m);
            }
            this.CanDoc.AddRange(daDoi);
            this.CanDoc.AddRange(chuaSoat);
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
                toiDa -= m.Co;
                var f = new FileInfo(this.Duong(m));
                try
                {
                    if (Md5(f.FullName) == m.Md5)
                        this.Nho[m.Ten] = Dau(f);
                    else if (this.GiuGioGoc(m, f) || this.HongThat(m, f))
                        this.Sua(m);
                    else
                    {
                        this.BiDoi.Add(m.Ten);
                        this.Nho[m.Ten] = Dau(f) + "!";
                    }
                }
                catch (IOException) { this.Sua(m); }     // đọc không nổi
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

        /// <summary>Giờ sửa còn y như bản trong app mà nội dung lại khác: không ai sửa tệp, là bộ nhớ hỏng.</summary>
        private bool GiuGioGoc(Muc m, FileInfo f)
            => this.Goc != null && new FileInfo(Path.Combine(this.Goc, m.Ten)) is { Exists: true } g && Math.Abs((g.LastWriteTimeUtc - f.LastWriteTimeUtc).TotalSeconds) < 2;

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
            if (this.Goc == null)
                return f.Length < m.Co;
            string goc = Path.Combine(this.Goc, m.Ten);
            if (f.Length >= m.Co || !File.Exists(goc))
                return false;
            using FileStream g = File.OpenRead(goc);    // chép dở: giống hệt phần đầu của bản gốc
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
            string dich = this.Duong(m), tam = dich + ".aowvn-tam";
            try
            {
                if (this.Goc == null)
                    throw new FileNotFoundException();
                string goc = Path.Combine(this.Goc, m.Ten);
                Directory.CreateDirectory(Path.GetDirectoryName(dich)!);
                File.Copy(goc, tam, true);
                if (Md5(tam) != m.Md5)
                    throw new IOException("bản gốc trong app cũng khác");
                File.Move(tam, dich, true);     // thay một lần: tắt ngang cũng không để lại tệp dở
                this.Nho[m.Ten] = Dau(new FileInfo(dich));
                this.DaSua.Add(m.Ten);
                this.Ghi();
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                this.Hong.Add(m.Ten);
                try { File.Delete(tam); } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { }
            }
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

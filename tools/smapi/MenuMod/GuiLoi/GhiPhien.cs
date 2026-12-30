#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

// Phần này không dùng gì của game hay SMAPI để kiểm thử được riêng (tools/smapi/KiemGuiLoi).
namespace AowVN.GuiLoi
{
    /// <summary>
    /// Tệp chỉ giữ đoạn đầu và đoạn cuối, để mod báo lỗi liên tục cả buổi cũng không làm đầy máy. Đoạn đầu có danh sách mod, đoạn cuối có lúc văng.
    /// Ba tệp: ten-dau.txt, ten-cu.txt, ten.txt.
    /// </summary>
    internal sealed class TepXoay : IDisposable
    {
        private readonly string Goc;
        private readonly bool DongMoiLan;
        private readonly long Dau, Duoi;
        private long CoDau, CoDuoi;
        private FileStream? Mo;
        private bool MoLaDau;

        /// <param name="dongMoiLan">Switch: tệp đang mở để ghi thì không ai đọc được, và máy treo thì mất luôn phần chưa đóng.</param>
        public TepXoay(string thuMuc, string ten, bool dongMoiLan, long dau = 256 << 10, long duoi = 1 << 20) =>
            (this.Goc, this.DongMoiLan, this.Dau, this.Duoi) = (Path.Combine(thuMuc, ten), dongMoiLan, dau, duoi);

        public void Ghi(byte[] b)
        {
            bool vaoDau = this.CoDau < this.Dau;
            if (!vaoDau && this.CoDuoi > 0 && this.CoDuoi + b.Length > this.Duoi)
            {
                this.Dong();
                File.Move(this.Goc + ".txt", this.Goc + "-cu.txt", true);
                this.CoDuoi = 0;
            }
            if (this.Mo == null || this.MoLaDau != vaoDau)
            {
                this.Dong();
                this.Mo = new FileStream(this.Goc + (vaoDau ? "-dau.txt" : ".txt"), FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
                this.MoLaDau = vaoDau;
            }
            this.Mo.Write(b, 0, b.Length);
            this.Mo.Flush();
            if (vaoDau) this.CoDau += b.Length; else this.CoDuoi += b.Length;
            if (this.DongMoiLan) this.Dong();
        }

        private void Dong() { this.Mo?.Dispose(); this.Mo = null; }
        public void Dispose() => this.Dong();

        public static string Doc(string thuMuc, string ten)
        {
            string g = Path.Combine(thuMuc, ten);
            string dau = DocChu(g + "-dau.txt"), cu = DocChu(g + "-cu.txt"), duoi = DocChu(g + ".txt");
            return dau + (cu != "" ? "\n... (nhật ký quá dài, bỏ một đoạn ở giữa) ...\n" : "") + cu + duoi;
        }

        /// <summary>Đọc được cả khi tệp đang có chỗ khác ghi. Không có tệp thì trả chuỗi rỗng.</summary>
        internal static string DocChu(string tep, long toiDa = 8 << 20)
        {
            if (!File.Exists(tep)) return "";
            using var f = new FileStream(tep, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            if (f.Length > toiDa) f.Position = f.Length - toiDa;
            using var r = new StreamReader(f, Encoding.UTF8);
            return r.ReadToEnd();
        }
    }

    /// <summary>Lần mở game kết thúc ra sao, hoặc đang ở đâu.</summary>
    public static class TrangThai
    {
        public const string Chay = "chay", Nen = "nen", Treo = "treo", Vang = "vang";

        /// <summary>Lần mở trước dừng mà không thoát đàng hoàng: có phải lỗi không?</summary>
        /// <param name="lyDo">Android báo lý do tắt (ApplicationExitInfo), null nếu máy không báo.</param>
        /// <param name="mayTinh">Máy tính không tự tắt game chạy nền; điện thoại và Switch thì có, và người chơi cũng hay vuốt bỏ game.</param>
        public static bool LaLoi(string trangThai, int? lyDo, bool mayTinh)
        {
            if (trangThai is Vang or Treo) return true;
            return lyDo switch
            {
                4 or 5 or 6 or 7 => true,           // văng, văng ở mã máy, không phản hồi, không khởi động được
                2 or 3 or 9 => trangThai == Chay,   // bị hệ thống tắt vì thiếu bộ nhớ hay dùng quá nhiều: chỉ đáng nói khi đang chơi
                int => false,                       // người chơi tự tắt, cập nhật app...
                null => trangThai != Nen || mayTinh,
            };
        }
    }

    /// <summary>
    /// Chép song song nhật ký của lần mở game này vào thư mục riêng. SMAPI xóa SMAPI-latest.txt ngay khi mở lại, trước khi mod nào kịp đọc,
    /// nên lần nào game treo hoặc bị hệ điều hành tắt thì chỉ còn bản chép này. Thoát đàng hoàng thì thư mục bị xóa.
    /// </summary>
    public sealed class GhiPhien : IDisposable
    {
        internal const string NhatKy = "nhat-ky", TepTrangThai = "trang-thai.txt", TepThongTin = "thong-tin.txt", TepKhoa = "khoa";
        public string ThuMuc { get; }
        private readonly object Khoa = new();
        private readonly TepXoay Chinh;
        private readonly bool Cham;
        private readonly StringBuilder Cho = new();
        private readonly List<(string Nguon, TepXoay Ra, long[] Toi)> Theo = new();
        private readonly Thread Luong;
        private readonly FileStream? GiuKhoa;
        private volatile bool Dung;
        private long NhipCuoi = Environment.TickCount64;
        private string Nay = TrangThai.Chay;
        private readonly int GiayTreo;

        /// <param name="goc">Thư mục chung của phần báo lỗi.</param>
        /// <param name="thongTin">Hệ máy, bản game... ghi sẵn từ đầu, vì lúc gom có thể là lần mở sau với bản khác.</param>
        /// <param name="cham">Thẻ nhớ của Switch: gộp lời ghi mỗi giây một lần, dòng lỗi thì ghi ngay.</param>
        public GhiPhien(string goc, IEnumerable<(string Khoa, string GiaTri)> thongTin, bool cham, DateTime luc, int giayTreo = 30)
        {
            this.Cham = cham;
            this.GiayTreo = giayTreo;
            this.ThuMuc = Path.Combine(goc, "phien", $"{luc:yyyyMMdd-HHmmss}-{Environment.ProcessId % 100000}");
            Directory.CreateDirectory(this.ThuMuc);
            // hai cửa sổ game mở cùng lúc trên máy tính: tệp khóa cho biết thư mục nào còn người dùng
            try { this.GiuKhoa = new FileStream(Path.Combine(this.ThuMuc, TepKhoa), FileMode.Create, FileAccess.ReadWrite, FileShare.None); } catch (IOException) { }
            File.WriteAllLines(Path.Combine(this.ThuMuc, TepThongTin), thongTin.Append(("bat_dau", luc.ToString("yyyy-MM-dd HH:mm:ss"))).Select(t => $"{t.Item1}: {CheLog.Sach(t.Item2).Replace('\n', ' ')}"));
            this.Chinh = new TepXoay(this.ThuMuc, NhatKy, cham);
            this.GhiTrangThai();
            this.Luong = new Thread(this.Chay) { IsBackground = true, Name = "AowVN nhat ky" };
            this.Luong.Start();
        }

        /// <summary>Một hay nhiều dòng nhật ký, kèm xuống dòng. Không bao giờ ném lỗi: hỏng chỗ này không được làm hỏng game.</summary>
        public void Ghi(string s)
        {
            if (this.Dung) return;
            try
            {
                lock (this.Khoa)
                {
                    this.Cho.Append(s);
                    if (!this.Cham || Gap(s) || this.Cho.Length > 64 << 10) this.Xa();
                }
            }
            catch { }
        }

        /// <summary>Dòng SMAPI ở mức ERROR, ALERT: có thể là dòng cuối trước khi văng.</summary>
        private static bool Gap(string s) => s.Length > 20 && s[0] == '[' && (s.IndexOf(" ERROR", 0, 24 > s.Length ? s.Length : 24, StringComparison.Ordinal) > 0 || s.IndexOf(" ALERT", 0, 24 > s.Length ? s.Length : 24, StringComparison.Ordinal) > 0);

        private void Xa()
        {
            if (this.Cho.Length == 0) return;
            byte[] b = Encoding.UTF8.GetBytes(this.Cho.ToString());
            this.Cho.Clear();
            this.Chinh.Ghi(b);
        }

        /// <summary>Ghi một dòng của AowVN cùng kiểu với dòng của SMAPI.</summary>
        public void GhiDong(string s, bool loi = false) => this.Ghi($"[{DateTime.Now:HH:mm:ss} {(loi ? "ERROR" : "TRACE")} AowVN] {s}\n");

        /// <summary>Theo một tệp nhật ký khác mà lần mở sau sẽ bị xóa, chép phần mới thêm mỗi giây.</summary>
        public void TheoTep(string nguon, string ten) { lock (this.Khoa) this.Theo.Add((nguon, new TepXoay(this.ThuMuc, "kem-" + ten, this.Cham, 32 << 10, 128 << 10), new long[1])); }

        /// <summary>Gọi mỗi nhịp game.</summary>
        public void Nhip() => Interlocked.Exchange(ref this.NhipCuoi, Environment.TickCount64);

        public void DatTrangThai(string t)
        {
            lock (this.Khoa)
            {
                if (this.Nay == t || this.Nay == TrangThai.Vang) return;
                this.Nay = t;
                if (t == TrangThai.Chay) this.Nhip();
                this.GhiTrangThai();
            }
        }

        private void GhiTrangThai() { try { File.WriteAllText(Path.Combine(this.ThuMuc, TepTrangThai), $"{this.Nay}\n{DateTime.Now:yyyy-MM-dd HH:mm:ss}\n"); } catch { } }

        private void Chay()
        {
            while (!this.Dung)
            {
                Thread.Sleep(1000);
                try { this.MotVong(); } catch { }
            }
        }

        internal void MotVong()
        {
            string? doi = null;
            lock (this.Khoa)
            {
                if (this.Dung) return;
                this.Xa();
                this.ChepTheo();
                double dung = (Environment.TickCount64 - Interlocked.Read(ref this.NhipCuoi)) / 1000.0;
                if (this.Nay == TrangThai.Chay && dung >= this.GiayTreo) doi = TrangThai.Treo;
                else if (this.Nay == TrangThai.Treo && dung < 2) doi = TrangThai.Chay;
            }
            if (doi == null) return;
            this.GhiDong(doi == TrangThai.Treo ? $"Game đứng yên {this.GiayTreo} giây, có thể đang treo hoặc đang tải rất lâu." : "Game chạy tiếp.");
            this.DatTrangThai(doi);
        }

        private void ChepTheo()
        {
            foreach (var (nguon, ra, toi) in this.Theo)
                try
                {
                    if (!File.Exists(nguon)) continue;
                    using var f = new FileStream(nguon, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                    if (f.Length < toi[0]) toi[0] = 0;
                    if (f.Length == toi[0]) continue;
                    if (f.Length - toi[0] > 128 << 10) toi[0] = f.Length - (128 << 10);
                    f.Position = toi[0];
                    var b = new byte[f.Length - toi[0]];
                    int n = 0, k;
                    while (n < b.Length && (k = f.Read(b, n, b.Length - n)) > 0) n += k;
                    ra.Ghi(n == b.Length ? b : b[..n]);
                    toi[0] += n;
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
        }

        /// <summary>Đẩy hết phần đang chờ ra tệp, gọi ngay trước khi gom lúc văng.</summary>
        public void XaHet() { try { lock (this.Khoa) { this.Xa(); this.ChepTheo(); } } catch { } }

        /// <summary>Ngừng ghi, giữ thư mục.</summary>
        public void Dispose()
        {
            lock (this.Khoa)
            {
                if (this.Dung) return;
                try { this.Xa(); } catch { }
                this.Dung = true;
                this.Chinh.Dispose();
                foreach (var t in this.Theo) t.Ra.Dispose();
                this.GiuKhoa?.Dispose();
            }
        }

        /// <summary>Game thoát đàng hoàng: không còn gì để gom. Đã văng thì giữ lại.</summary>
        public void ThoatEm()
        {
            this.Dispose();
            if (this.Nay == TrangThai.Vang) return;
            try { Directory.Delete(this.ThuMuc, true); } catch { }
        }

        /// <summary>Các lần mở trước còn để lại thư mục, cũ nhất đứng trước. Cửa sổ game khác đang chạy thì bỏ qua.</summary>
        public static string[] ConLai(string goc)
        {
            string d = Path.Combine(goc, "phien");
            return !Directory.Exists(d) ? Array.Empty<string>() : Directory.GetDirectories(d).Where(x => !DangDung(x)).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        }

        private static bool DangDung(string d)
        {
            string k = Path.Combine(d, TepKhoa);
            if (!File.Exists(k)) return false;
            try { using var f = new FileStream(k, FileMode.Open, FileAccess.ReadWrite, FileShare.None); return false; }
            catch (IOException) { return true; }
            catch (UnauthorizedAccessException) { return false; }
        }
    }
}

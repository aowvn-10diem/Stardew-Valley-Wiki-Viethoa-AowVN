#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace AowVN.KhoMod
{
    /// <summary>
    /// Giữ các bộ mod đang tải hoặc đang chờ người chơi tải tệp ở ngoài. Chạy nền: đóng menu vẫn nhận tệp, tắt game mở lại vẫn nhớ
    /// (điện thoại hay tắt game khi người chơi sang trình duyệt). Mọi bộ chạy lần lượt trong một luồng nên không cài chồng lên nhau.
    /// </summary>
    public sealed class TrinhNhan
    {
        /// <summary>Quá hạn này thì thôi chờ.</summary>
        public static readonly TimeSpan Han = TimeSpan.FromDays(7);

        private sealed record Bo(string Ma, string Ten, DateTime Luc, KeHoach KeHoach, ThoTai Tho) { public int Hong; }

        private readonly string Tep;
        private readonly Func<KeHoach> TaoKeHoach;
        private readonly Func<KeHoach, DateTime, ThoTai> TaoTho;
        private readonly Action<string> NhatKy;
        private readonly int Nghi;
        private readonly List<Bo> Ds = new();
        private List<(string Ma, string Ten, DateTime Luc)> ChuaTinh = new();     // nhớ từ lần mở trước, chưa hỏi lại được kho
        private bool DangChay;

        /// <summary>Vừa cài xong một tệp. Gọi từ luồng nền.</summary>
        public Action<DaCai[]> DaCaiXong = _ => { };

        public TrinhNhan(string tep, Func<KeHoach> taoKeHoach, Func<KeHoach, DateTime, ThoTai> taoTho, Action<string> nhatKy, int nghi = 1000)
            => (this.Tep, this.TaoKeHoach, this.TaoTho, this.NhatKy, this.Nghi) = (tep, taoKeHoach, taoTho, nhatKy, nghi);

        /// <summary>Kế hoạch đang chạy của mod này, null nếu chưa bắt đầu hoặc đã xong.</summary>
        public KeHoach? Dang(string ma) { lock (this.Ds) return this.Ds.FirstOrDefault(b => b.Ma.Equals(ma, StringComparison.OrdinalIgnoreCase))?.KeHoach; }

        /// <summary>Tên các bộ còn chờ người chơi tải tệp.</summary>
        public string[] DangCho { get { lock (this.Ds) return this.Ds.Where(b => b.KeHoach.Buoc.Any(x => x.Cach == CachTai.BamTay && x.TrangThai == TrangThai.Cho)).Select(b => b.Ten).ToArray(); } }

        public void Them(string ma, string ten, KeHoach k) => this.Them(ma, ten, k, DateTime.UtcNow);

        private void Them(string ma, string ten, KeHoach k, DateTime luc)
        {
            ThoTai tho = this.TaoTho(k, luc);
            tho.DaCaiXong = mod =>
            {
                lock (this.Ds)
                    foreach (Bo b in this.Ds) b.KeHoach.DanhDau(mod);      // bộ khác cũng đang đợi mod này
                this.DaCaiXong(mod);
            };
            lock (this.Ds)
            {
                if (this.Ds.Any(b => b.Ma.Equals(ma, StringComparison.OrdinalIgnoreCase))) return;
                this.Ds.Add(new Bo(ma, ten, luc, k, tho));
                this.Ghi();
                if (this.DangChay) return;
                this.DangChay = true;
            }
            Task.Run(this.Chay);
        }

        private async Task Chay()
        {
            while (true)
            {
                Bo[] ds;
                lock (this.Ds)
                {
                    if (this.Ds.Count == 0) { this.DangChay = false; return; }
                    ds = this.Ds.ToArray();
                }
                bool ngay = false;
                foreach (Bo b in ds)
                {
                    bool bo;
                    try
                    {
                        KetLuot k = await b.Tho.MotLuot(CancellationToken.None).ConfigureAwait(false);
                        bo = k == KetLuot.Het || DateTime.UtcNow - b.Luc > Han;
                        ngay |= k == KetLuot.LamTiep;
                        b.Hong = 0;
                    }
                    catch (Exception e)
                    {
                        this.NhatKy($"Lỗi khi tải bộ {b.Ten}: {e}");
                        bo = ++b.Hong >= 5;     // lỗi mãi thì thôi, khỏi ghi nhật ký suốt ván chơi
                    }
                    if (bo)
                        lock (this.Ds) { this.Ds.Remove(b); this.Ghi(); }
                }
                if (!ngay) await Task.Delay(this.Nghi).ConfigureAwait(false);
            }
        }

        private void Ghi()
        {
            try
            {
                var ds = this.Ds.Select(b => (b.Ma, b.Ten, b.Luc)).Concat(this.ChuaTinh).ToArray();
                if (ds.Length == 0) { File.Delete(this.Tep); return; }
                Directory.CreateDirectory(Path.GetDirectoryName(this.Tep)!);
                File.WriteAllText(this.Tep, new JArray(ds.Select(b => new JObject { ["ma"] = b.Ma, ["ten"] = b.Ten, ["luc"] = b.Luc.Ticks })).ToString());
            }
            catch (Exception e) { this.NhatKy("Không ghi được danh sách mod đang chờ: " + e.Message); }
        }

        /// <summary>Mở lại game: tính lại các bộ còn dở rồi chờ tiếp. Tệp tải xong trong lúc game tắt cũng được nhận.</summary>
        public async Task NapLai(int thu = 5, int cach = 60000)
        {
            if (!File.Exists(this.Tep))
                return;
            List<(string Ma, string Ten, DateTime Luc)> con;
            try { con = JArray.Parse(File.ReadAllText(this.Tep)).Select(x => ((string)x["ma"]!, (string)x["ten"]!, new DateTime((long)x["luc"]!, DateTimeKind.Utc))).ToList(); }
            catch (Exception e)
            {
                this.NhatKy("Danh sách mod đang chờ bị hỏng, bỏ qua: " + e.Message);
                File.Delete(this.Tep);
                return;
            }
            con.RemoveAll(x => DateTime.UtcNow - x.Luc > Han);
            lock (this.Ds) this.ChuaTinh = con.ToList();
            for (int i = 0; con.Count > 0 && i < thu; i++)
            {
                if (i > 0) await Task.Delay(cach).ConfigureAwait(false);     // chưa có mạng, lát nữa thử lại
                foreach (var x in con.ToArray())
                    try
                    {
                        KeHoach k = this.TaoKeHoach();
                        foreach (string ma in x.Ma.Split('|')) await k.Chon(ma).ConfigureAwait(false);     // một bộ có thể gồm nhiều mod gốc
                        con.Remove(x);
                        lock (this.Ds) this.ChuaTinh.Remove(x);
                        if (k.Buoc.Any(b => b.TrangThai == TrangThai.Cho)) this.Them(x.Ma, x.Ten, k, x.Luc);
                    }
                    catch (Exception e) { this.NhatKy($"Chưa tính lại được bộ {x.Ten}: {e.Message}"); }
            }
            lock (this.Ds) this.Ghi();      // bộ chưa tính được vẫn nằm trong tệp cho lần mở sau
        }
    }
}

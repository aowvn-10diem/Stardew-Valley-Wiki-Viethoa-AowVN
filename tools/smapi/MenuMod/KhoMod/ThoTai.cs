#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace AowVN.KhoMod
{
    /// <summary>Kết quả một lượt: hết việc, còn việc làm ngay được, hay phải chờ người chơi.</summary>
    public enum KetLuot { Het, LamTiep, Cho }

    /// <summary>
    /// Làm từng việc trong kế hoạch ở luồng nền: tự tải được thì tải, không thì chờ tệp người chơi bấm tải rơi vào thư mục Tải về, rồi cài.
    /// Giao diện chỉ đọc trạng thái của từng bước.
    /// </summary>
    public sealed class ThoTai
    {
        private static readonly string[] DuoiTep = { ".zip", ".rar", ".7z" };
        private readonly Kho Kho;
        private readonly KeHoach KeHoach;
        private readonly string Mods, Smapi, Tam;
        private readonly Func<string[]> TaiVe;
        private readonly bool DoiNgay;
        private readonly MoTepNen? Khac;
        private readonly Dictionary<string, (DateTime, long, DaCai[])> DaXem = new();
        private readonly HashSet<string> DaHong = new();
        private readonly DateTime TuLuc;

        /// <summary>Bật lại một mod đang tắt.</summary>
        public Action<DaCai> BatLai = _ => { };
        /// <summary>Ghi các lần đổi tên thư mục phải chờ mở lại game.</summary>
        public Action<(string Tu, string Den)[]> GhiCho = _ => { };
        /// <summary>Danh sách mod đang có trong Mods, giống cái mà kế hoạch dùng.</summary>
        public Func<Dictionary<string, DaCai>> Quet;
        public Action<string> NhatKy = _ => { };
        /// <summary>Vừa cài xong một tệp.</summary>
        public Action<DaCai[]> DaCaiXong = _ => { };

        /// <param name="taiVe">Các thư mục Tải về của máy, hỏi lại ở mỗi lượt. Rỗng nếu game không được đọc.</param>
        /// <param name="tuLuc">Lúc người chơi bắt đầu tải bộ này. Tệp mới hơn mốc này đều được xem.</param>
        public ThoTai(Kho kho, KeHoach keHoach, string mods, string tam, Func<string[]> taiVe, string smapi, bool doiNgay, MoTepNen? khac = null, DateTime? tuLuc = null)
        {
            (this.Kho, this.KeHoach, this.Mods, this.Tam, this.TaiVe, this.Smapi, this.DoiNgay, this.Khac) = (kho, keHoach, mods, tam, taiVe, smapi, doiNgay, khac);
            this.Quet = () => CaiDat.Quet(mods);
            this.TuLuc = (tuLuc ?? DateTime.UtcNow).AddMinutes(-2);
        }

        /// <summary>Chạy tới khi mọi bước xong, không còn bước nào làm tiếp được, hoặc bị dừng.</summary>
        public async Task Chay(CancellationToken dung, int nghi = 1000)
        {
            while (!dung.IsCancellationRequested)
                switch (await this.MotLuot(dung).ConfigureAwait(false))
                {
                    case KetLuot.Het: return;
                    case KetLuot.Cho:
                        try { await Task.Delay(nghi, dung).ConfigureAwait(false); } catch (OperationCanceledException) { }
                        break;
                }
        }

        /// <summary>Làm hết những gì làm được ngay, rồi xem thư mục Tải về một lần.</summary>
        public async Task<KetLuot> MotLuot(CancellationToken dung)
        {
            foreach (BuocTai b in this.KeHoach.Buoc)
            {
                if (b.TrangThai != TrangThai.Cho || dung.IsCancellationRequested)
                    continue;
                if (b.Cach == CachTai.BatLai)
                {
                    this.BatLai(b.CoSan!);
                    b.TrangThai = TrangThai.Xong;
                }
                else if (b.Cach == CachTai.VietHoa)
                    await this.GhepVao(b).ConfigureAwait(false);
                else if (b.Cach == CachTai.TuDong)
                    await this.TuTai(b, dung).ConfigureAwait(false);
            }
            await this.NhanTep().ConfigureAwait(false);
            BuocTai[] ds = this.KeHoach.Buoc;
            return ds.All(b => b.TrangThai is TrangThai.Xong or TrangThai.Loi) ? KetLuot.Het
                : ds.Any(b => b.TrangThai == TrangThai.Cho && b.Cach != CachTai.BamTay) ? KetLuot.LamTiep     // vừa thêm bước mới
                : KetLuot.Cho;
        }

        private async Task TuTai(BuocTai b, CancellationToken dung)
        {
            b.TrangThai = TrangThai.DangLam;
            string? tep = null;
            try
            {
                tep = await this.Kho.TaiVe(b.Tep!, this.Tam, x => b.TienDo = x, dung).ConfigureAwait(false);
                await this.CaiTep(tep, b).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (dung.IsCancellationRequested) { b.TrangThai = TrangThai.Cho; }
            catch (Exception e)
            {
                this.NhatKy($"Không tự tải được {b.Ten}: {e}");
                if (!KeHoach.ChuyenSangBamTay(b))
                    b.TrangThai = TrangThai.Loi;
                b.Loi = e is LoiCai or InvalidDataException ? e.Message : "Không tự tải được, hãy bấm Mở trang để tải.";
            }
            finally
            {
                if (tep != null) File.Delete(tep);
            }
        }

        private async Task GhepVao(BuocTai b)
        {
            b.TrangThai = TrangThai.DangLam;
            try
            {
                VietHoa v = b.Muc!.VietHoa!;
                if (!CaiDat.GhepVietHoa(b.CoSan!.ThuMuc, v, await this.Kho.TaiVietHoa(v).ConfigureAwait(false)))
                    throw new InvalidDataException("Mod không có i18n/default.json.");
                b.TrangThai = TrangThai.Xong;
            }
            catch (Exception e)
            {
                this.NhatKy($"Không ghép được bản việt hóa {b.Ten}: {e}");
                b.Loi = "Không ghép được bản việt hóa, mod vẫn chạy bằng tiếng Anh.";
                b.TrangThai = TrangThai.Loi;
            }
        }

        /// <summary>Bản việt hóa của AowVN cho các mod trong tệp. Lấy không được thì vẫn cài mod bình thường.</summary>
        public static async Task<Dictionary<string, (VietHoa, Newtonsoft.Json.Linq.JObject)>> LayVietHoa(Kho kho, DaCai[] mod, Action<string> nhatKy)
        {
            var ra = new Dictionary<string, (VietHoa, Newtonsoft.Json.Linq.JObject)>(StringComparer.OrdinalIgnoreCase);
            foreach (DaCai m in mod)
                try
                {
                    if ((await kho.Tra(m.Ma).ConfigureAwait(false))?.VietHoa is { } v)
                        ra[m.Ma] = (v, await kho.TaiVietHoa(v).ConfigureAwait(false));
                }
                catch (Exception e) { nhatKy($"Không lấy được bản việt hóa của {m.Ten}: {e.Message}"); }
            return ra;
        }

        private async Task CaiTep(string tep, BuocTai b)
        {
            KetQuaCai kq = CaiDat.Cai(tep, this.Mods, this.Smapi, this.DoiNgay, this.Khac, await LayVietHoa(this.Kho, CaiDat.XemTep(tep, this.Khac), this.NhatKy).ConfigureAwait(false));
            if (kq.Cho.Length > 0)
                this.GhiCho(kq.Cho);
            this.NhatKy($"Đã cài {string.Join(", ", kq.Mod.Select(m => m.Ten + " " + m.Ban))}{(kq.Cho.Length > 0 ? ", thay bản cũ khi mở lại game" : "")}");
            this.KeHoach.DanhDau(kq.Mod);
            this.DaCaiXong(kq.Mod);
            // tin manifest thật hơn dữ liệu kho: tệp mới có thể đòi thêm mod
            string[] trong = kq.Mod.Select(m => m.Ma).ToArray();
            await this.KeHoach.Them(kq.Mod.SelectMany(m => m.Can).Where(c => !trong.Contains(c.Ma, StringComparer.OrdinalIgnoreCase)), b.Ten).ConfigureAwait(false);
        }

        private static FileInfo[] TepTrong(string thuMuc)
        {
            try { return Directory.Exists(thuMuc) ? new DirectoryInfo(thuMuc).GetFiles() : Array.Empty<FileInfo>(); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return Array.Empty<FileInfo>(); }
        }

        /// <summary>Nexus đặt tên tệp là "tên-SỐ MOD-bản-giờ đăng.zip".</summary>
        public static bool LaTepNexus(string ten, string trang) =>
            Regex.Match(trang, @"nexusmods\.com/.*?mods/(\d+)") is { Success: true } m && Regex.IsMatch(ten, $@"-{m.Groups[1].Value}-\d");

        /// <summary>Tìm trong thư mục Tải về tệp chứa đúng mod đang chờ. Không xóa, không di chuyển tệp của người chơi.</summary>
        private async Task NhanTep()
        {
            BuocTai[] cho = this.KeHoach.Buoc.Where(b => b.Cach == CachTai.BamTay && b.TrangThai == TrangThai.Cho).ToArray();
            if (cho.Length == 0)
                return;
            // người chơi tự chép vào Mods, hoặc thêm bằng trình quản lý mod trên Android
            Dictionary<string, DaCai> co = this.Quet();
            foreach (BuocTai b in cho)
                if (co.TryGetValue(b.Ma, out DaCai? m) && m.Bat && SoBan.So(m.Ban, b.ToiThieu) >= 0)
                {
                    b.TrangThai = TrangThai.Xong;
                    await this.KeHoach.Them(m.Can, b.Ten).ConfigureAwait(false);
                }
            foreach (FileInfo f in this.TaiVe().SelectMany(TepTrong).Where(f => DuoiTep.Contains(f.Extension.ToLowerInvariant()) && !f.Name.StartsWith('.')).OrderByDescending(f => f.LastWriteTimeUtc).ToArray())
            {
                bool moi = f.LastWriteTimeUtc >= this.TuLuc || f.CreationTimeUtc >= this.TuLuc;
                // tệp tải từ trước chỉ dùng lại khi đúng tên và cỡ của tệp cần, hoặc tên mang số mod Nexus đang chờ
                if (!moi && !cho.Any(b => b.Tep!.Co == f.Length && b.Tep.Ten.Equals(f.Name, StringComparison.OrdinalIgnoreCase) || LaTepNexus(f.Name, b.TrangTai)))
                    continue;
                if (!this.DaXem.TryGetValue(f.FullName, out var x) || x.Item1 != f.LastWriteTimeUtc || x.Item2 != f.Length)
                {
                    try { x = (f.LastWriteTimeUtc, f.Length, CaiDat.XemTep(f.FullName, this.Khac)); }
                    catch { continue; }     // đang tải dở hoặc không mở được, lần sau xem lại
                    this.DaXem[f.FullName] = x;
                }
                string dau = f.FullName + "|" + f.Length + "|" + f.LastWriteTimeUtc.Ticks;
                if (this.DaHong.Contains(dau))
                    continue;
                foreach (BuocTai b in cho.Where(b => b.TrangThai == TrangThai.Cho))
                {
                    DaCai? m = x.Item3.FirstOrDefault(m => b.Nhan(m.Ma));
                    if (m == null)
                        continue;
                    if (SoBan.So(m.Ban, b.ToiThieu) < 0)
                    {
                        b.Loi = $"Tệp vừa tải là bản {m.Ban}, cần bản {b.ToiThieu} trở lên.";
                        continue;
                    }
                    b.TrangThai = TrangThai.DangLam;
                    try
                    {
                        await this.CaiTep(f.FullName, b).ConfigureAwait(false);
                        break;
                    }
                    catch (Exception e)
                    {
                        this.NhatKy($"Không cài được {f.Name}: {e}");
                        this.DaHong.Add(dau);
                        b.Loi = e is LoiCai ? e.Message : "Không cài được tệp vừa tải: " + e.Message;
                        b.TrangThai = TrangThai.Cho;
                        break;
                    }
                }
            }
        }
    }
}

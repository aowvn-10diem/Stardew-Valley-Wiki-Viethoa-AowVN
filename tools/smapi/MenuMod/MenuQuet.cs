#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AowVN.KhoMod;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace AowVN.MenuMod
{
    /// <summary>Quét mod có sẵn trên máy, cho chọn rồi chép vào game. Bản gốc ở chỗ cũ được giữ nguyên.</summary>
    internal sealed class MenuQuet : TrangMod
    {
        private static readonly HashSet<string> DaNhap = new();     // nguồn đã nhập trong lần chạy game này

        private readonly MoiTruongTai Mt;
        private readonly Action QuayLai;
        private readonly Action<string, KeHoach> MoBo;
        private QuetMay May = null!;
        private CancellationTokenSource Dung = new();
        private volatile bool DangNhap;
        private volatile Tuple<string, KeHoach>? BoThieu;       // mod nền còn thiếu sau khi nhập

        /// <param name="moBo">Mở màn cài với một kế hoạch đã tính sẵn.</param>
        public MenuQuet(MoiTruongTai mt, Action quayLai, Action<string, KeHoach> moBo)
        {
            (this.Mt, this.QuayLai, this.MoBo) = (mt, quayLai, moBo);
            this.Quet();
        }

        private static bool ThieuQuyen =>
#if ANDROID
            !QuyenAndroid.Co;
#else
            false;
#endif

        private void Quet()
        {
            this.Dung.Cancel();
            this.Dung = new CancellationTokenSource();
            (this.Dau, this.Nhac, this.BoThieu) = (0, "", null);
#if IOS
            string[] goc = { CauIos.TaiLieu };      // iOS chỉ cho thấy thư mục của chính app
#else
            string[] goc = QuetMay.NoiTim(ThuMucTai.Tim(), StardewModdingAPI.Constants.GamePath, typeof(QuetMay).Assembly.GetType("AowVN.KhoMod.MangSwitch") != null);
#endif
            var may = this.May = new QuetMay(ThieuQuyen ? Array.Empty<string>() : goc, this.Mt.Mods, this.Mt.Smapi, this.Mt.Quet, GoiNenKhac.Mo, DaNhap);
            CancellationToken dung = this.Dung.Token;
            Task.Run(() =>
            {
                try { may.Chay(TimeSpan.FromMinutes(2), dung); }
                catch (Exception e) { this.Mt.NhatKy("Quét mod trên máy dừng vì lỗi: " + e); this.Nhac = "Quét bị lỗi, xem nhật ký SMAPI."; }
                this.Mt.NhatKy($"Đã quét {may.SoThuMuc} thư mục, thấy {may.Ds.Length} mod có thể nhập, {may.SoDaCo} mod đã có đủ bản{(may.HetGio ? ", dừng vì hết giờ" : "")}.");
            });
        }

        protected override string TieuDe => "Quét mod trên máy";
        protected override int The => 1;
        protected override int SoMuc => this.May?.Ds.Length ?? 0;
        protected override string Trong =>
            ThieuQuyen ? "Game cần quyền truy cập tệp để tìm mod trên máy."
            : !this.May.Xong ? "Đang tìm mod trên máy..."
            : this.May.SoDaCo > 0 ? $"Không có gì mới. {this.May.SoDaCo} mod tìm thấy đều đã có trong game."
#if IOS
            : "Không thấy mod nào. iPhone chỉ cho game đọc thư mục của chính nó: hãy chép mod vào đó bằng app Tệp rồi quét lại.";
#else
            : "Không thấy mod nào khác trên máy.";
#endif

        private int SoChon => this.May.Ds.Count(t => t.Chon && !t.Xong);
        private Rectangle NutChinh => new(this.PhaiDuoi - 220, this.YDuoi, 220, 60);
        private Rectangle NutLui => new(this.NutChinh.X - 12 - 150 - this.ChoIcon, this.YDuoi, 150 + this.ChoIcon, 60);
        private Rectangle NutHet => new(this.xPositionOnScreen + this.width - 28 - 200, this.yPositionOnScreen + 20, 200, 60);
        protected override int RongNut => 220 + 12 + 150 + this.ChoIcon;

        /// <summary>Chữ trên nút chính, null thì không có nút.</summary>
        private string? ChuChinh =>
            this.DangNhap ? null
            : ThieuQuyen ? "Cho phép"
            : this.BoThieu != null ? "Tải mod nền"
            : this.SoChon > 0 ? $"Nhập {this.SoChon} mod"
            : this.May.Xong ? "Quét lại" : null;

        protected override void MoThe(int i)
        {
            this.Bo();
            if (i == 2) Mod.MoTayCam();
            else if (i == 3) Mod.MoWiki();
#if IOS
            else if (i == 4) Mod.MoCamUng();
#endif
            else Mod.MoTui();
        }

        protected override IEnumerable<Rectangle> Diem()
        {
            foreach (Rectangle r in base.Diem()) yield return r;
            if (this.May.Ds.Any(t => !t.Xong && t.Loi == "")) yield return this.NutHet;
            yield return this.NutLui;
            if (this.ChuChinh != null) yield return this.NutChinh;
        }
        protected override Rectangle DiemMuc(int i) { Rectangle r = this.Dong(i); return new(r.Right - 56, r.Y + 24, 40, 40); }

        protected override void Lui()
        {
            if (this.DangNhap) { Game1.playSound("cancel"); return; }
            Game1.playSound("bigDeSelect");
            this.Bo();
            this.QuayLai();
        }

        protected override void Bo() => this.Dung.Cancel();

        protected override void Bam(int x, int y)
        {
            if (this.NutLui.Contains(x, y)) { this.Lui(); return; }
            if (this.DangNhap) return;
            if (this.ChuChinh != null && this.NutChinh.Contains(x, y))
            {
                Game1.playSound("bigSelect");
#if ANDROID
                if (ThieuQuyen) { if (!QuyenAndroid.Xin(this.Mt.NhatKy, true)) this.Nhac = "Không mở được. Hãy vào Cài đặt của máy, bật quyền tệp cho game."; return; }
#endif
                if (this.BoThieu is { } bo) { this.Bo(); this.MoBo(bo.Item1, bo.Item2); }
                else if (this.SoChon > 0) this.Nhap();
                else this.Quet();
                return;
            }
            TimThay[] ds = this.May.Ds;
            if (this.NutHet.Contains(x, y))
            {
                TimThay[] duoc = ds.Where(t => !t.Xong && t.Loi == "").ToArray();
                bool co = duoc.Any(t => !t.Chon);
                foreach (TimThay t in duoc) t.Chon = co;
                Game1.playSound("drumkit6");
                return;
            }
            int i = this.MucTai(x, y);
            if (i < 0 || i >= ds.Length) return;
            if (ds[i].Xong || ds[i].Loi != "") { Game1.playSound("cancel"); return; }
            ds[i].Chon = !ds[i].Chon;
            this.BoThieu = null;
            Game1.playSound("drumkit6");
        }

#if ANDROID
        private bool CoQuyen = QuyenAndroid.Co;
        private int Dem;
        /// <summary>Người chơi vừa bật quyền rồi quay lại game thì quét luôn.</summary>
        public override void update(GameTime time)
        {
            base.update(time);
            if (this.CoQuyen || ++this.Dem % 30 != 0 || !QuyenAndroid.Co) return;
            this.CoQuyen = true;
            this.Quet();
        }
#endif

        private void Nhap()
        {
            this.Dung.Cancel();     // quét chưa xong thì thôi, tránh danh sách đổi trong lúc chép
            this.DangNhap = true;
            TimThay[] ds = this.May.Ds.Where(t => t.Chon && !t.Xong).ToArray();
            Task.Run(async () =>
            {
                var vao = new List<DaCai>();
                int hong = 0;
                try
                {
                    var viet = new Dictionary<string, (VietHoa, Newtonsoft.Json.Linq.JObject)>();
                    this.Nhac = "Đang hỏi kho xem mod nào có bản việt hóa...";
                    try { viet = await ThoTai.LayVietHoa(this.Mt.Kho, ds.SelectMany(t => t.Mod).ToArray(), this.Mt.NhatKy).WaitAsync(TimeSpan.FromSeconds(20)); }
                    catch (TimeoutException) { }        // mạng chậm hay không có mạng: vẫn nhập, bản việt hóa ghép sau ở màn Tải mod
                    for (int i = 0; i < ds.Length; i++)
                    {
                        this.Nhac = $"Đang nhập {i + 1}/{ds.Length}: {ds[i].Ten}";
                        try
                        {
                            vao.AddRange(this.Mt.Cai(ds[i].Nguon, viet).Mod);
                            ds[i].Xong = true;
                            lock (DaNhap) DaNhap.Add(ds[i].Nguon);
                        }
                        catch (Exception e)
                        {
                            hong++;
                            ds[i].Chon = false;
                            ds[i].Loi = e is LoiCai ? e.Message : "Không chép được: " + e.Message;
                            this.Mt.NhatKy($"Không nhập được {ds[i].Nguon}: {e}");
                        }
                    }
                    string[] thieu = QuetMay.Thieu(vao, this.Mt.Quet());
                    this.Nhac = $"Đã nhập {ds.Length - hong} mục" + (hong > 0 ? $", {hong} mục lỗi" : "") + (thieu.Length > 0 ? $". Còn thiếu {thieu.Length} mod nền." : ". Mở lại game để dùng.");
                    if (thieu.Length > 0)
                    {
                        var bo = new KeHoach(this.Mt.Kho.Tra, this.Mt.Quet, this.Mt.Smapi);
                        foreach (string ma in thieu) await bo.Chon(ma);
                        if (bo.Buoc.Length > 0) this.BoThieu = Tuple.Create(string.Join("|", thieu), bo);
                    }
                }
                catch (Exception e)
                {
                    this.Mt.NhatKy("Nhập mod dừng giữa chừng: " + e);
                    if (vao.Count == 0) this.Nhac = "Có lỗi khi nhập, xem nhật ký SMAPI.";
                }
                finally { this.DangNhap = false; }
            });
        }

        protected override void VeTren(SpriteBatch b)
        {
            string s = ThieuQuyen ? "Chưa quét" : (this.Dung.IsCancellationRequested ? "Đã dừng quét" : this.May.Xong ? (this.May.HetGio ? "Quét gần hết máy" : "Đã quét xong") : $"Đang quét, {this.May.SoThuMuc} thư mục")
                + (this.May.Ds.Count(t => t.Loi == "") is > 0 and var duoc ? $". Có {duoc} mod nhập được" : "") + (this.May.SoDaCo > 0 ? $", {this.May.SoDaCo} mod game đã có" : "") + ".";
            bool nut = this.May.Ds.Any(t => !t.Xong && t.Loi == "");
            GiaoDien.Chu(b, GiaoDien.Cat(s, (nut ? this.NutHet.X : this.xPositionOnScreen + this.width - 32) - this.xPositionOnScreen - 48), this.xPositionOnScreen + 32, this.yPositionOnScreen + 36);
            if (nut) GiaoDien.Nut(b, this.NutHet, this.May.Ds.Any(t => !t.Xong && t.Loi == "" && !t.Chon) ? "Chọn hết" : "Bỏ chọn hết");
        }

        private static string Nhan(TimThay t)
        {
#if ANDROID
            if (t.Mod.Any(m => NhanAndroid.Cua(m.Ma, m.Ban, true, false) == NhanAndroid.Khong)) return "Không chạy trên Android. ";
#endif
            return t.DaCo == "" ? "" : $"Mới hơn bản {t.DaCo} đang dùng. ";
        }

        private static string MoTa(TimThay t) => t.Loi != "" ? t.Loi : t.Xong ? "Đã nhập, mở lại game để dùng" : Nhan(t) + (t.LaTep ? "Tệp " + Path.GetFileName(t.Nguon) + " ở " + Path.GetDirectoryName(t.Nguon) : "Ở " + t.Nguon);

        protected override (string Ten, string Chu)? ChuThich(int i)
        {
            TimThay[] ds = this.May.Ds;
            return i < ds.Length ? (ds[i].Ten, (ds[i].Loi != "" ? ds[i].Loi + " " : "") + ds[i].Nguon + (ds[i].Mod.Length > 1 ? " gồm " + string.Join(", ", ds[i].Mod.Take(12).Select(m => m.Ten)) : "")) : null;
        }

        protected override void VeMuc(SpriteBatch b, int i, Rectangle r)
        {
            TimThay[] ds = this.May.Ds;
            if (i >= ds.Length) return;      // danh sách vừa được lọc lại ở luồng quét
            TimThay t = ds[i];
            GiaoDien.O(b, r.X + 12, r.Y + 8);
            GiaoDien.Do(b, MonCuaMod.Chon(t.Mod[0].Ten, t.Mod[0].Ma, ""), r.X + 16, r.Y + 12, t.Loi != "" ? 0.5f : 1f);
            if (t.Loi != "") GiaoDien.ChamThan(b, r.X + 72, r.Y + 6);
            int x = r.X + 104, rong = r.Right - 72 - x;
            GiaoDien.Chu(b, GiaoDien.Cat($"{t.Ten} {t.Ban}", rong), x, r.Y + 14);
            GiaoDien.Chu(b, GiaoDien.Cat(MoTa(t), rong), x, r.Y + 46, t.Loi != "" ? Color.DarkRed : t.Xong ? Color.DarkGreen : GiaoDien.ChuPhu);
            if (t.Loi == "") GiaoDien.Tich(b, r.Right - 52, r.Y + 26, t.Chon || t.Xong, t.Xong ? 0.5f : 1f);
        }

        protected override (string, Color, int) VeDuoi(SpriteBatch b)
        {
            GiaoDien.Nut(b, this.NutLui, "Quay lại", IconNut.QuayLai);
            if (this.ChuChinh is { } chu) GiaoDien.Nut(b, this.NutChinh, chu, this.BoThieu != null ? IconNut.Tai : this.SoChon > 0 ? IconNut.Them : IconNut.Tim);
            return (this.Nhac != "" ? this.Nhac : this.May.Ds.Length > 0 ? "Bấm vào mod để chọn. Mod ở chỗ cũ vẫn giữ nguyên." : "", Game1.textColor, this.NutLui.X);
        }
    }
}

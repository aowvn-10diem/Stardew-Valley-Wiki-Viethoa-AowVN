#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using AowVN.KhoMod;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace AowVN.MenuMod
{
    /// <summary>Danh sách mod đã cài: bật, tắt, cấu hình, chạy thử mod cũ, khôi phục ván.</summary>
    internal sealed class MenuMod : TrangMod
    {
#if IOS
        private const string XemLoi = "Không tải được, lý do ở ErrorLogs/SMAPI-latest.txt";
#else
        private const string XemLoi = "Không tải được, xem cửa sổ SMAPI để biết lý do";
#endif
        private readonly List<MucMod> Ds;
        private List<MucMod> Loc;       // các mod khớp ô tìm
        private readonly OTimMod OTim;
        private string DaTim = "";
        private readonly Action<List<MucMod>> Luu;
        private readonly Action MoTai;
        /// <summary>Hàng khôi phục ván ở cuối danh sách, chỉ có ở màn hình chính để không đè lên ván đang chơi.</summary>
        private string? BanSao = TimBanSao();
        private static string? TimBanSao() => Game1.activeClickableMenu is TitleMenu ? Mod.BanSaoLuu() : null;

        public MenuMod(List<MucMod> ds, Action<List<MucMod>> luu, Action moTai)
        {
            this.Ds = this.Loc = ds;
            this.Luu = luu;
            this.MoTai = moTai;
            this.OTim = new OTimMod($"Tìm trong {ds.Count} mod đã cài");
            this.XepCho();
#if !ANDROID && !IOS
            this.OTim.Chon();
#endif
        }

        protected override void XepCho()
        {
            base.XepCho();
            if (this.OTim == null) return;      // lớp cha gọi lần đầu khi ô tìm chưa có
            (this.OTim.X, this.OTim.Y, this.OTim.Width) = (this.xPositionOnScreen + 28, this.yPositionOnScreen + 26, this.width - 56 - 200);
        }

        protected override string TieuDe => "Danh sách mod";
        protected override int The => 0;
        protected override int SoMuc => this.Loc.Count + (this.CoHangVan ? 1 : 0);
        protected override string Trong => "Không có mod nào khớp.";
        private bool CoHangVan => this.BanSao != null && this.DaTim == "";
        private bool Doi => this.Ds.Any(m => m.MuonBat != m.DangBat || m.Thu != m.DangThu);

        private static bool ThuDuoc(MucMod m) => (m.ModCu || m.Thu || m.DangThu) && m.MuonBat;
        private static bool ChinhDuoc(MucMod m) => Mod.Gmcm != null && m.DaTai != null && !ThuDuoc(m);
        private static Rectangle Tich(Rectangle r) => new(r.Right - 16 - 36, r.Y + (r.Height - 36) / 2, 36, 36);
        private static Rectangle NutMuc(Rectangle r) => NutDong(new Rectangle(r.X, r.Y, r.Width - 52, r.Height));

        protected override void MoThe(int i) { this.OTim.Bo(); this.MoTai(); }
        protected override void Lui() => this.DongMenu();
        protected override void Bo() => this.OTim.Bo();
        /// <summary>Đang gõ chữ thì phím tắt đóng menu (E) là chữ.</summary>
        protected override bool PhimDong(Keys key) => !this.OTim.Selected && Game1.options.doesInputListContain(Game1.options.menuButton, key);

        protected override void Bam(int x, int y)
        {
            if (this.NutTai.Contains(x, y)) { Game1.playSound("bigSelect"); this.MoThe(1); return; }
            if (this.OTim.Khung.Contains(x, y)) { this.OTim.Cham(); return; }
#if ANDROID
            if (OManChinh && this.NutThem.Contains(x, y)) { Game1.playSound("bigSelect"); if (!CauAndroid.Goi("MoQuanLy")) this.Nhac = "Không mở được. Hãy giữ biểu tượng game, chọn Quản lý mod."; return; }
            if (OManChinh && this.NutMoLai.Contains(x, y)) { Game1.playSound("bigSelect"); if (!CauAndroid.Goi("MoLaiGame")) this.Nhac = "Không tự mở lại được. Hãy tắt hẳn game rồi mở lại."; return; }
#endif
            int i = this.MucTai(x, y);
            if (i < 0) return;
            Rectangle r = this.Dong(i - this.Dau);
            if (i == this.Loc.Count)
            {
                if (NutMuc(r).Contains(x, y))
                {
                    Game1.playSound("bigSelect");
                    this.OTim.Bo();     // không thì ô tìm nuốt mất phím Y, N
                    this.Hoi = new HopHoi($"Đưa ván về như lúc {this.LucSao}? Ván đang có sẽ được sao lưu trước khi thay.", () => this.Nhac = Mod.KhoiPhucVan(this.BanSao!));
                }
                return;
            }
            MucMod m = this.Loc[i];
            if (ChinhDuoc(m) && NutMuc(r).Contains(x, y))
            {
                this.OTim.Bo();
                try { Mod.Gmcm!.OpenModMenu(m.DaTai!.Manifest); }
                catch { Game1.playSound("cancel"); this.Nhac = m.Ten + " không có phần cấu hình trong game."; }
                return;
            }
            if (ThuDuoc(m) && NutMuc(r).Contains(x, y))
            {
                if (m.Thu)
                {
                    this.Nhac = Mod.DoiChayThu(m);
                    Game1.playSound("bigDeSelect");
                    return;
                }
                Game1.playSound("bigSelect");
                this.OTim.Bo();
                this.Hoi = new HopHoi((m.TungVang ? "Lần thử trước mod này làm văng game." : "Mod này viết cho bản game cũ nên có thể lỗi.") + " Game sẽ sao lưu mọi ván rồi chạy thử ở lần mở sau. Vẫn thử chứ?", () => { this.Nhac = Mod.DoiChayThu(m); this.BanSao = TimBanSao(); });
                return;
            }
            if (m.Khoa) { Game1.playSound("cancel"); this.Nhac = "Mod này phải luôn bật."; return; }
            this.Nhac = "";
            m.MuonBat = !m.MuonBat;
            this.Luu(this.Ds);
            Game1.playSound("drumkit6");
        }

#if ANDROID
        /// <summary>Hai nút thoát game chỉ hiện ở màn hình chính, để không làm mất phần chơi chưa lưu trong ngày.</summary>
        private static bool OManChinh => Game1.activeClickableMenu is TitleMenu;
        private Rectangle NutMoLai => new(this.PhaiDuoi - 190, this.YDuoi, 190, 60);
        private Rectangle NutThem => new(this.NutMoLai.X - 12 - 150, this.YDuoi, 150, 60);
        private Rectangle NutTai => new((OManChinh ? this.NutThem.X - 12 : this.PhaiDuoi) - 140, this.YDuoi, 140, 60);
        protected override int RongNut => OManChinh ? 140 + 12 + 150 + 12 + 190 : 140;
#else
        private Rectangle NutTai => new(this.PhaiDuoi - 190, this.YDuoi, 190, 60);
        protected override int RongNut => 190;
#endif

        public override void update(GameTime time)
        {
            base.update(time);
            if (this.OTim.Text == this.DaTim) return;
            this.DaTim = this.OTim.Text;
            this.Dau = 0;
            string tim = Kho.BoDau(this.DaTim);
            this.Loc = this.Ds.Where(m => Kho.Khop(tim, Kho.BoDau($"{m.Ten} {m.TacGia} {m.MaMod}"))).ToList();
        }

        private string LucSao
        {
            get
            {
                string luc = Path.GetFileNameWithoutExtension(this.BanSao!);
                return DateTime.TryParseExact(luc[..Math.Min(19, luc.Length)], "yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime t) ? t.ToString("HH:mm 'ngày' dd/MM/yyyy", CultureInfo.InvariantCulture) : luc;
            }
        }

        protected override void VeTren(SpriteBatch b)
        {
            this.OTim.Draw(b, false);
            string dem = $"Bật {this.Ds.Count(m => m.MuonBat)}/{this.Ds.Count}";
            GiaoDien.Chu(b, dem, this.xPositionOnScreen + this.width - 40 - (int)Game1.smallFont.MeasureString(dem).X, this.yPositionOnScreen + 38);
        }

        protected override void VeMuc(SpriteBatch b, int i, Rectangle r)
        {
            int x = r.X + 104, rong = NutMuc(r).X - x - 16;
            GiaoDien.O(b, r.X + 12, r.Y + 8);
            if (i == this.Loc.Count)
            {
                GiaoDien.Do(b, 166, r.X + 16, r.Y + 12);
                GiaoDien.Chu(b, "Ván đã sao lưu", x, r.Y + 14);
                GiaoDien.Chu(b, GiaoDien.Cat("Lúc " + this.LucSao, rong), x, r.Y + 46, GiaoDien.ChuPhu);
                GiaoDien.Nut(b, NutMuc(r), "Khôi phục");
                return;
            }
            MucMod m = this.Loc[i];
            bool nut = ChinhDuoc(m) || ThuDuoc(m), hong = m.DangBat && m.DaTai == null && !m.MoiCai, doi = m.MuonBat != m.DangBat || (m.Thu && !m.DangThu && m.ModCu);
            if (!nut) rong = Tich(r).X - x - 16;
            float mo = m.MuonBat ? 1f : 0.4f;
            if (m.MaMod.StartsWith("AowVN.", StringComparison.Ordinal)) GiaoDien.Ga(b, r.X + 16, r.Y + 12, mo);
            else GiaoDien.Do(b, m.LaGoi ? 102 : 787, r.X + 16, r.Y + 12, mo);
            if (hong && !doi) GiaoDien.ChamThan(b, r.X + 72, r.Y + 6);
            GiaoDien.Chu(b, GiaoDien.Cat($"{m.Ten} {m.BanSo}", rong), x, r.Y + 14, Game1.textColor * (m.MuonBat ? 1f : 0.6f));
            GiaoDien.Chu(b, GiaoDien.Cat(TrangThai(m), rong), x, r.Y + 46, doi ? Color.DarkGreen : hong ? Color.DarkRed : GiaoDien.ChuPhu);
            if (nut) GiaoDien.Nut(b, NutMuc(r), ChinhDuoc(m) ? "Cấu hình" : m.Thu ? "Thôi thử" : "Chạy thử");
            Rectangle t = Tich(r);
            GiaoDien.Tich(b, t.X, t.Y, m.MuonBat, m.Khoa ? 0.4f : 1f);
        }

        private static string TrangThai(MucMod m) =>
            m.MuonBat != m.DangBat ? (m.MuonBat ? "Sẽ bật khi mở lại game" : "Sẽ tắt khi mở lại game")
            : !m.DangBat ? "Đang tắt"
            : m.MoiCai ? "Mới cài, mở lại game để dùng"
            : m.DangThu && !m.Thu ? "Sẽ thôi chạy thử khi mở lại game"
            : m.DangThu ? (m.DaTai == null ? "Đã chạy thử nhưng vẫn không tải được" : "Đang chạy thử, mod cũ nên có thể lỗi")
            : m.Thu ? "Sẽ chạy thử khi mở lại game"
            : m.TungVang ? "Tự tắt: lần chạy thử trước làm game văng"
            : m.ModCu ? "Không chạy được, thường vì viết cho bản game cũ"
            : m.DaTai == null ? XemLoi
            : (m.MaMod == "AowVN.MenuMod" ? $"Đang chạy trên SMAPI {Constants.ApiVersion}" : "Đang chạy") + (m.TacGia == "" ? "" : ", tác giả " + m.TacGia);

        protected override (string, Color, int) VeDuoi(SpriteBatch b)
        {
            bool doi = this.Doi;
            string nhac = this.Nhac != "" ? this.Nhac : doi ? "Đã ghi nhận. Đóng rồi mở lại game để áp dụng." : "Bấm vào mod để bật, tắt.";
#if ANDROID
            if (OManChinh)
            {
                GiaoDien.Nut(b, this.NutThem, "Thêm mod");
                GiaoDien.Nut(b, this.NutMoLai, "Mở lại game");
                nhac = this.Nhac != "" ? this.Nhac : doi ? "Mở lại game để áp dụng." : "Chạm vào mod để bật, tắt.";
            }
#endif
            GiaoDien.Nut(b, this.NutTai, "Tải mod");
            return (nhac, doi ? Color.DarkGreen : Game1.textColor, this.NutTai.X);
        }
    }
}

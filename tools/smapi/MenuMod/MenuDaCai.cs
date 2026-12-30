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
    /// <summary>
    /// Túi mod: mỗi mod đã cài là một món đồ trong ô, chọn ô nào thì bảng giấy bên cạnh (màn dọc: bên dưới) tả mod đó,
    /// kèm ô tích bật tắt và nút cấu hình, chạy thử mod cũ, khôi phục ván. Mod đang tắt chỉ còn bóng đen, như món chưa tìm thấy ở trang Sưu tập.
    /// </summary>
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
        private bool CoLoi = GuiLoi.BaoLoi.Co;
        private int Chon;               // vị trí trong Loc của ô đang chọn
        private readonly Action<List<MucMod>> Luu;
        private readonly Func<MucMod, (bool Xong, string Chu)> Xoa;
        private readonly Action MoTai;
        /// <summary>Hàng khôi phục ván ở cuối danh sách, chỉ có ở màn hình chính để không đè lên ván đang chơi.</summary>
        private string? BanSao = TimBanSao();
        private static string? TimBanSao() => Game1.activeClickableMenu is TitleMenu ? Mod.BanSaoLuu() : null;

        public MenuMod(List<MucMod> ds, Action<List<MucMod>> luu, Func<MucMod, (bool Xong, string Chu)> xoa, Action moTai)
        {
            this.Ds = this.Loc = ds;
            this.Luu = luu;
            this.Xoa = xoa;
            this.MoTai = moTai;
            this.OTim = new OTimMod($"Tìm trong {ds.Count} mod đã cài");
            this.XepCho();
#if !ANDROID && !IOS
            if (!Game1.options.gamepadControls) this.OTim.Chon();
#endif
        }

        protected override void XepCho()
        {
            base.XepCho();
            if (this.OTim == null) return;      // lớp cha gọi lần đầu khi ô tìm chưa có
            (this.OTim.X, this.OTim.Y, this.OTim.Width) = (this.xPositionOnScreen + 28, this.yPositionOnScreen + 26, this.width - 56 - 200 - (this.NutLoi.Width > 0 ? this.NutLoi.Width + 16 : 0));
        }

        /// <summary>Nút Gửi log lỗi, chỉ có khi máy còn log lỗi chưa gửi. Màn hẹp thì chỉ còn dấu chấm than.</summary>
        private Rectangle NutLoi => !GuiLoi.BaoLoi.Co ? Rectangle.Empty : this.width >= 900 ? new(this.xPositionOnScreen + this.width - 240 - 210, this.yPositionOnScreen + 22, 210, 60) : new(this.xPositionOnScreen + this.width - 240 - 64, this.yPositionOnScreen + 22, 64, 60);

        // ===== Túi và bảng chi tiết =====

        private bool Doc => Game1.uiViewport.Height > Game1.uiViewport.Width;
        protected override int RongNhat => 1240;
        protected override int CaoO => 134;     // ô 64 điểm và hai dòng tên
        protected override int SoCot => Math.Max(3, this.VungDs.Width / 146);
        protected override Rectangle VungDs
        {
            get
            {
                Rectangle g = this.Giua(20);
                return this.Doc ? new(g.X, g.Y, g.Width, g.Height - CaoChiTiet - 8) : new(g.X, g.Y, g.Width * 60 / 100, g.Height);
            }
        }
        private const int CaoChiTiet = 372;     // màn dọc
        private Rectangle ChiTiet
        {
            get
            {
                Rectangle g = this.Giua(20), t = this.VungDs;
                return this.Doc ? new(g.X, t.Bottom + 8, g.Width, CaoChiTiet) : new(t.Right + 8, g.Y, g.Right - t.Right - 8, g.Height);
            }
        }
        /// <summary>Các ô chia đều cho kín túi.</summary>
        protected override Rectangle Dong(int i)
        {
            Rectangle v = this.VungDs;
            int rong = v.Width / this.SoCot, cao = v.Height / this.SoDong;
            return new(v.X + i % this.SoCot * rong, v.Y + i / this.SoCot * cao, rong, cao);
        }
        private static Point Hinh(Rectangle o) => new(o.Center.X - 32, o.Y + 2);

        private MucMod? DangChon => this.Chon < this.Loc.Count ? this.Loc[this.Chon] : null;
        private bool ChonVan => this.CoHangVan && this.Chon == this.Loc.Count;
        private Rectangle HangTich => new(this.ChiTiet.X + 16, this.NutChinh.Y, this.NutXoa.X - this.ChiTiet.X - 24, 60);
        private Rectangle NutXoa => new((this.DangChon is { } m && (ChinhDuoc(m) || ThuDuoc(m)) ? this.NutChinh.X - 8 : this.NutChinh.Right) - 60, this.NutChinh.Y, 60, 60);
        /// <summary>Hai mod của bản Việt hóa thì không cho xóa, trừ khi là bản trùng.</summary>
        private bool XoaDuoc(MucMod m) => !m.Khoa && (!m.MaMod.StartsWith("AowVN.", StringComparison.Ordinal) || this.Ds.Any(x => x != m && x.MaMod == m.MaMod));
        private Rectangle NutChinh => new(this.ChiTiet.Right - 24 - this.RongChinh, this.ChiTiet.Bottom - 24 - 60, this.RongChinh, 60);
        private int RongChinh => this.ChiTiet.Width < 440 ? 164 : 190;

        protected override string TieuDe => "Túi mod";
        protected override int The => 0;
        protected override int SoMuc => this.Loc.Count + (this.CoHangVan ? 1 : 0);
        protected override string Trong => "Không có mod nào khớp.";
        private bool CoHangVan => this.BanSao != null && this.DaTim == "";
        private bool Doi => this.DaXoa || this.Ds.Any(m => m.MuonBat != m.DangBat || m.Thu != m.DangThu);

        private static bool ThuDuoc(MucMod m) => (m.ModCu || m.Thu || m.DangThu) && m.MuonBat;
        private static bool ChinhDuoc(MucMod m) => Mod.Gmcm != null && m.DaTai != null && !ThuDuoc(m);

        protected override void MoThe(int i)
        {
            this.OTim.Bo();
            if (i == 2) Mod.MoTayCam();
            else if (i == 3) Mod.MoWiki();
#if IOS
            else if (i == 4) Mod.MoCamUng();
#endif
            else this.MoTai();
        }

        protected override IEnumerable<Rectangle> Diem()
        {
            foreach (Rectangle r in base.Diem()) yield return r;
            yield return this.OTim.Khung;
            yield return this.NutLoi;
            yield return this.NutTai;
            if (this.ChonVan || (this.DangChon is { } m && (ChinhDuoc(m) || ThuDuoc(m)))) yield return this.NutChinh;
            if (this.DangChon is { } c && this.XoaDuoc(c)) yield return this.NutXoa;
            if (this.DangChon != null) yield return this.HangTich;
#if ANDROID
            if (OManChinh) { yield return this.NutThem; yield return this.NutMoLai; }
#endif
        }
        protected override Rectangle DiemMuc(int i) { Point o = Hinh(this.Dong(i)); return new(o.X, o.Y, 64, 64); }
        protected override void Lui() => this.DongMenu();
        protected override void Bo() => this.OTim.Bo();
        /// <summary>Đang gõ chữ thì phím tắt đóng menu (E) là chữ.</summary>
        protected override bool PhimDong(Keys key) => !this.OTim.Selected && Game1.options.doesInputListContain(Game1.options.menuButton, key);

        protected override void Bam(int x, int y)
        {
            if (this.NutTai.Contains(x, y)) { Game1.playSound("bigSelect"); this.MoThe(1); return; }
            if (this.NutLoi.Contains(x, y)) { Game1.playSound("bigSelect"); this.OTim.Bo(); Mod.MoGuiLoi(); return; }
            if (this.OTim.Khung.Contains(x, y)) { this.OTim.Cham(); return; }
#if ANDROID
            if (OManChinh && this.NutThem.Contains(x, y)) { Game1.playSound("bigSelect"); if (!CauAndroid.Goi("MoQuanLy")) this.Nhac = "Không mở được. Hãy giữ biểu tượng game, chọn Quản lý mod."; return; }
            if (OManChinh && this.NutMoLai.Contains(x, y)) { Game1.playSound("bigSelect"); if (!CauAndroid.Goi("MoLaiGame")) this.Nhac = "Không tự mở lại được. Hãy tắt hẳn game rồi mở lại."; return; }
#endif
            int i = this.MucTai(x, y);
            if (i >= 0)
            {
                if (i != this.Chon) { this.Chon = i; this.Nhac = ""; Game1.playSound("smallSelect"); }
                return;
            }
            if (this.ChonVan)
            {
                if (!this.NutChinh.Contains(x, y)) return;
                Game1.playSound("bigSelect");
                this.OTim.Bo();     // không thì ô tìm nuốt mất phím Y, N
                this.Hoi = new HopHoi($"Đưa ván về như lúc {this.LucSao}? Ván đang có sẽ được sao lưu trước khi thay.", () => this.Nhac = Mod.KhoiPhucVan(this.BanSao!));
                return;
            }
            if (this.DangChon is not { } m) return;
            if (this.HangTich.Contains(x, y)) this.BatTat(m);
            else if (this.XoaDuoc(m) && this.NutXoa.Contains(x, y)) this.HoiXoa(m);
            else if (this.NutChinh.Contains(x, y)) this.BamNut(m);
        }

        /// <summary>Chuột phải vào ô là bật hoặc tắt luôn, đỡ phải chọn rồi mới tích.</summary>
        public override void receiveRightClick(int x, int y, bool playSound = true)
        {
            if (this.Hoi != null || this.MucTai(x, y) is not (>= 0 and var i) || i >= this.Loc.Count) return;
            this.Chon = i;
            this.BatTat(this.Loc[i]);
        }

        private void BamNut(MucMod m)
        {
            if (ChinhDuoc(m))
            {
                this.OTim.Bo();
                try { Mod.Gmcm!.OpenModMenu(m.DaTai!.Manifest); }
                catch { Game1.playSound("cancel"); this.Nhac = m.Ten + " không có phần cấu hình trong game."; }
            }
            else if (ThuDuoc(m))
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
            }
        }

        private void BatTat(MucMod m)
        {
            if (m.Khoa) { Game1.playSound("cancel"); this.Nhac = "Mod này phải luôn bật."; return; }
            this.Nhac = "";
            if (m.MuonBat) m.MuonBat = false;
            else
            {
                (MucMod[] theo, MucMod[] trung, string[] thieu) = KhoMod.BatTat.Bat(m, this.Ds);
                this.Nhac = string.Join(" ", new[]
                {
                    thieu.Length > 0 ? "Còn thiếu mod nền " + string.Join(", ", thieu) + ", hãy tìm ở Tải mod." : "",
                    theo.Length > 0 ? "Đã bật kèm mod nền " + string.Join(", ", theo.Select(x => x.Ten)) + "." : "",
                    trung.Length > 0 ? "Đã tắt bản trùng." : "",
                    "Mở lại game để áp dụng.",
                }.Where(s => s != "").DefaultIfEmpty()!);
                if (thieu.Length + theo.Length + trung.Length == 0) this.Nhac = "";      // câu mặc định đã đủ
            }
            this.Luu(this.Ds);
            Game1.playSound("drumkit6");
        }

        private void HoiXoa(MucMod m)
        {
            Game1.playSound("bigSelect");
            this.OTim.Bo();
            MucMod[] can = KhoMod.BatTat.DangCan(m, this.Ds);
            string them = can.Length == 0 ? "" : can.Length == 1 ? $" {can[0].Ten} cần mod này để chạy." : $" {can[0].Ten} và {can.Length - 1} mod nữa cần mod này để chạy.";
            this.Hoi = new HopHoi($"Xóa hẳn {m.Ten} {m.BanSo}? Cấu hình của mod cũng mất, không lấy lại được.{them}", () =>
            {
                (bool xong, this.Nhac) = this.Xoa(m);
                if (!xong) return;
                Game1.playSound("trashcan");
                this.DaXoa |= m.DangBat && m.DaTai != null;
                this.Ds.Remove(m);
                this.Loc.Remove(m);
                this.Chon = Math.Clamp(this.Chon, 0, Math.Max(0, this.Loc.Count - 1));
                foreach (MucMod x in this.Ds.Where(x => x.Trung > 1 && x.MaMod.Equals(m.MaMod, StringComparison.OrdinalIgnoreCase)))
                    if (--x.Trung == 1 && x.DaTai == null) { x.MoiCai = true; Mod.LucMo.Remove(x.ThuMuc); }     // hết trùng: lần mở sau chạy được
            });
        }
        private bool DaXoa;     // đã xóa mod đang chạy, phải mở lại game

#if ANDROID
        /// <summary>Hai nút thoát game chỉ hiện ở màn hình chính, để không làm mất phần chơi chưa lưu trong ngày.</summary>
        private static bool OManChinh => Game1.activeClickableMenu is TitleMenu;
        private Rectangle NutMoLai => new(this.PhaiDuoi - 190 - this.ChoIcon, this.YDuoi, 190 + this.ChoIcon, 60);
        private Rectangle NutThem => new(this.NutMoLai.X - 12 - 160 - this.ChoIcon, this.YDuoi, 160 + this.ChoIcon, 60);
        private Rectangle NutTai => new((OManChinh ? this.NutThem.X - 12 : this.PhaiDuoi) - 140 - this.ChoIcon, this.YDuoi, 140 + this.ChoIcon, 60);
        protected override int RongNut => OManChinh ? 140 + 12 + 160 + 12 + 190 + 3 * this.ChoIcon : 140 + this.ChoIcon;
#else
        private Rectangle NutTai => new(this.PhaiDuoi - 190, this.YDuoi, 190, 60);
        protected override int RongNut => 190;
#endif

        public override void update(GameTime time)
        {
            base.update(time);
            if (this.CoLoi != GuiLoi.BaoLoi.Co) { this.CoLoi = GuiLoi.BaoLoi.Co; this.XepCho(); }     // vừa quét xong log cũ: ô tìm phải nhường chỗ cho nút
            if (this.OTim.Text == this.DaTim) return;
            this.DaTim = this.OTim.Text;
            this.Dau = this.Chon = 0;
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

        protected override void VeBang(SpriteBatch b, Rectangle r) => GiaoDien.CuaSo(b, r);
        protected override void VeNenMuc(SpriteBatch b, Rectangle r, bool tren) { }

        protected override void VeTren(SpriteBatch b)
        {
            this.OTim.Draw(b, false);
            if (this.NutLoi is { Width: > 0 } n)
            {
                GiaoDien.Nut(b, n, n.Width > 100 ? "Gửi log lỗi" : "");
                if (n.Width < 100) GiaoDien.ChamThan(b, n.Center.X - 8, n.Center.Y - 20);
            }
            string dem = $"Bật {this.Ds.Count(m => m.MuonBat)}/{this.Ds.Count}";
            GiaoDien.Chu(b, dem, this.xPositionOnScreen + this.width - 40 - (int)Game1.smallFont.MeasureString(dem).X, this.yPositionOnScreen + 38);
            if (this.SoMuc == 0) return;        // để trống cho câu báo không có mod nào
            for (int i = 0; i < this.SoDong * this.SoCot; i++)
            {
                Point o = Hinh(this.Dong(i));
                GiaoDien.ODo(b, o.X, o.Y, this.Dau + i == this.Chon);
            }
            this.VeChiTiet(b);
        }

        private static bool Hong(MucMod m) => m.DangBat && m.DaTai == null && !m.MoiCai;
        private static bool SapDoi(MucMod m) => m.MuonBat != m.DangBat || (m.Thu && !m.DangThu && m.ModCu);
        private static Color MauTrangThai(MucMod m, Color thuong) => SapDoi(m) ? Color.DarkGreen : Hong(m) ? Color.DarkRed : thuong;

        private static void VeHinh(SpriteBatch b, MucMod m, int x, int y, bool bat)
        {
            float mo = bat ? 1f : 0.3f;
            if (m.MaMod.StartsWith("AowVN.", StringComparison.Ordinal)) GiaoDien.Ga(b, x, y, mo, !bat);
            else GiaoDien.Do(b, m.Mon, x, y, mo, bong: !bat);
        }

        protected override void VeMuc(SpriteBatch b, int i, Rectangle r)
        {
            Point o = Hinh(r);
            var ten = new Rectangle(r.X + 6, o.Y + 68, r.Width - 12, 2 * Game1.smallFont.LineSpacing);
            if (i == this.Loc.Count)
            {
                GiaoDien.Do(b, 166, o.X, o.Y);
                GiaoDien.ChuDai(b, Game1.smallFont, "Ván đã sao lưu", ten, Game1.textColor, true);
                return;
            }
            MucMod m = this.Loc[i];
            VeHinh(b, m, o.X, o.Y, m.MuonBat);
            if (Hong(m) && !SapDoi(m)) GiaoDien.ChamThan(b, o.X + 52, o.Y - 2);
            GiaoDien.ChuDai(b, Game1.smallFont, m.Ten, ten, MauTrangThai(m, Game1.textColor * (m.MuonBat ? 1f : 0.6f)), true);
        }

        private void VeChiTiet(SpriteBatch b)
        {
            Rectangle r = this.ChiTiet;
            GiaoDien.Hang(b, r, false);
            int x = r.X + 24, y = r.Y + 24, rong = r.Width - 48, day = this.NutChinh.Y - 8;
            GiaoDien.ODo(b, x, y, false);
            var ten = new Rectangle(x + 80, y, rong - 80, 2 * Game1.dialogueFont.LineSpacing);
            if (this.ChonVan)
            {
                GiaoDien.Do(b, 166, x, y);
                y += Math.Max(72, GiaoDien.ChuDai(b, Game1.dialogueFont, "Ván đã sao lưu", ten, Game1.textColor)) + 4;
                GiaoDien.ChuDai(b, Game1.smallFont, $"Lúc {this.LucSao}, trước khi chạy thử mod cũ. Mod thử làm hỏng ván thì khôi phục từ đây.", new Rectangle(x, y, rong, day - y), Game1.textColor);
                GiaoDien.Nut(b, this.NutChinh, "Khôi phục", IconNut.QuayLai);
                return;
            }
            if (this.DangChon is not { } m) return;
            VeHinh(b, m, x, y, true);
            y += Math.Max(72, GiaoDien.ChuDai(b, Game1.dialogueFont, m.Ten, ten, Game1.textColor)) + 4;
            y += GiaoDien.ChuDai(b, Game1.smallFont, "Bản " + m.BanSo + (m.TacGia == "" ? "" : " của " + m.TacGia), new Rectangle(x, y, rong, Game1.smallFont.LineSpacing), GiaoDien.ChuPhu);
            y += GiaoDien.ChuDai(b, Game1.smallFont, TrangThai(m), new Rectangle(x, y, rong, 2 * Game1.smallFont.LineSpacing), MauTrangThai(m, m.DangBat ? Color.DarkGreen : GiaoDien.ChuPhu)) + 8;
#if ANDROID
            // đang chạy tốt thì dòng trên đã đủ, mod AowVN đi kèm thì khỏi nói
            if (!m.MaMod.StartsWith("AowVN.", StringComparison.Ordinal) && (!m.ModCu || m.Android == NhanAndroid.Khong) && (m.DaTai == null || m.Android != NhanAndroid.Chay))
                y += GiaoDien.ChuDai(b, Game1.smallFont, NhanAndroid.Chu(m.Android), new Rectangle(x, y, rong, 2 * Game1.smallFont.LineSpacing),
                    m.Android switch { NhanAndroid.Chay => Color.DarkGreen, NhanAndroid.Khong or NhanAndroid.Cu => Color.DarkRed, _ => GiaoDien.ChuPhu }) + 8;
#endif
            if (m.MoTa != "" && day - y >= Game1.smallFont.LineSpacing)
                GiaoDien.ChuDai(b, Game1.smallFont, m.MoTa, new Rectangle(x, y, rong, day - y), Game1.textColor);

            Rectangle t = this.HangTich;
            GiaoDien.Tich(b, t.X + 8, t.Y + 12, m.MuonBat, m.Khoa ? 0.4f : 1f);
            GiaoDien.Chu(b, m.Khoa ? "Luôn bật" : t.Width < 100 ? "" : t.Width < 210 ? "Bật" : "Bật mod này", t.X + 56, t.Y + 14);
            if (this.XoaDuoc(m)) GiaoDien.Nut(b, this.NutXoa, "", IconNut.Xoa);
            if (ChinhDuoc(m) || ThuDuoc(m)) GiaoDien.Nut(b, this.NutChinh, ChinhDuoc(m) ? "Cấu hình" : m.Thu ? "Thôi thử" : "Chạy thử", ChinhDuoc(m) ? IconNut.ChinhSua : m.Thu ? IconNut.Thoi : IconNut.Chay);
        }

        /// <summary>Tên dài bị cắt trong ô thì rê chuột vào xem đủ, kèm tình trạng. Ô đang chọn thì bảng bên cạnh đã có đủ.</summary>
        protected override (string Ten, string Chu)? ChuThich(int i) => i < this.Loc.Count && i != this.Chon ? (this.Loc[i].Ten, TrangThai(this.Loc[i])) : null;

#if IOS
        private const string ChiDan = "Chạm vào một ô để xem mod.";
#else
        private const string ChiDan = "Chọn một mod để xem. Bấm chuột phải để bật, tắt nhanh.";
#endif

        private static string TrangThai(MucMod m) =>
            m.MuonBat != m.DangBat ? (m.MuonBat ? "Sẽ bật khi mở lại game" : "Sẽ tắt khi mở lại game")
            : !m.DangBat ? "Đang tắt"
            : m.MoiCai ? (m.Trung == 1 ? "Hết trùng, mở lại game để dùng" : "Mới cài, mở lại game để dùng")
            : m.DangThu && !m.Thu ? "Sẽ thôi chạy thử khi mở lại game"
            : m.DangThu ? (m.DaTai == null ? "Đã chạy thử nhưng vẫn không tải được" : "Đang chạy thử, mod cũ nên có thể lỗi")
            : m.Thu ? "Sẽ chạy thử khi mở lại game"
            : m.TungVang ? "Tự tắt: lần chạy thử trước làm game văng"
            : m.ModCu ? "Không chạy được, thường vì viết cho bản game cũ"
            : m.DaTai == null && m.Trung > 1 ? $"Cài trùng {m.Trung} bản nên không bản nào chạy. Hãy xóa bản thừa"
            : m.DaTai == null && m.LyDo != "" ? m.LyDo
            : m.DaTai == null ? XemLoi
            : (m.MaMod == "AowVN.MenuMod" ? $"Đang chạy trên SMAPI {Constants.ApiVersion}" : "Đang chạy");

        protected override (string, Color, int) VeDuoi(SpriteBatch b)
        {
            bool doi = this.Doi;
            string nhac = this.Nhac != "" ? this.Nhac : doi ? "Đã ghi nhận. Đóng rồi mở lại game để áp dụng." : GuiLoi.BaoLoi.Co ? "Còn log lỗi chưa gửi: bấm nút Gửi log lỗi ở trên." : ChiDan;
#if ANDROID
            if (OManChinh)
            {
                GiaoDien.Nut(b, this.NutThem, "Thêm mod", IconNut.Them);
                GiaoDien.Nut(b, this.NutMoLai, "Mở lại game", IconNut.QuayLai);
                nhac = this.Nhac != "" ? this.Nhac : doi ? "Mở lại game để áp dụng." : "Chạm một ô để xem.";
            }
#endif
            GiaoDien.Nut(b, this.NutTai, "Tải mod", IconNut.Tai);
            return (nhac, doi ? Color.DarkGreen : Game1.textColor, this.NutTai.X);
        }
    }
}

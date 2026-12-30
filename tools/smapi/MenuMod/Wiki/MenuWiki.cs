#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using AowVN.KhoMod;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;

namespace AowVN.MenuMod.Wiki
{
    /// <summary>
    /// Tra cứu wiki trong game: chưa gõ gì thì đề xuất theo nơi đang đứng, gõ thì tìm, bấm vào thì đọc ngay tại chỗ.
    /// Phần đọc trang ở MenuWiki.Doc.cs.
    /// </summary>
    internal sealed partial class MenuWiki : TrangMod
    {
        public const int SachWiki = 102;        // hình cuốn sách thất lạc
        private enum Che { Tim, Doc, MucLuc }
        private sealed record Hang(TrangWiki Trang, string Phu, bool LaLyDo, string Neo, string Doan);

        private readonly Action<int>? DoiThe;
        private readonly OTimMod OTim;
        private Che Dang = Che.Tim;
        private KhoWiki? Kho => WikiTrongGame.Kho;
        private List<Hang>? DeXuat, KetQua;     // null: chưa lập
        private string DaTim = "";
        private bool XemChuDe;
        private int DauTim;         // chỗ đang cuộn của danh sách, để quay lại đúng chỗ
        private readonly Vector2? Tro = WikiTrongGame.OTro();

        /// <param name="doiThe">Chuyển sang màn khác của menu MOD. Null khi mở chồng lên menu của game.</param>
        /// <param name="trang">Mở thẳng trang này.</param>
        public MenuWiki(Action<int>? doiThe, TrangWiki? trang = null, string neo = "")
        {
            this.DoiThe = doiThe;
            this.OTim = new OTimMod("Tìm món đồ, nhân vật, nơi chốn...");
            this.XepCho();
            if (trang != null) { this.MoThang = true; this.MoTrang(trang, neo); }
#if !ANDROID && !IOS
            else if (!Game1.options.gamepadControls) this.OTim.Chon();
#endif
        }

        protected override void XepCho()
        {
            base.XepCho();
            if (this.OTim == null) return;      // lớp cha gọi lần đầu khi ô tìm chưa có
            (this.OTim.X, this.OTim.Y, this.OTim.Width) = (this.xPositionOnScreen + 28, this.yPositionOnScreen + 26, this.width - 56);
            this.XepBai();
        }

        // ===== Khung =====

        protected override string TieuDe => this.Dang == Che.MucLuc ? "Mục lục" : "Tra cứu wiki";
        protected override int The => 3;
        protected override bool CoThe => this.DoiThe != null;
        protected override int RongNhat => 1240;
        protected override bool HangBamDuoc => this.Dang != Che.Doc;
        /// <summary>Màn thấp như điện thoại nằm ngang: mỗi hàng đều quý, câu nhắc nhường chỗ cho danh sách.</summary>
        private bool Thap => this.height < 460;
        protected override Rectangle VungDs
        {
            get
            {
                Rectangle v = this.Giua(this.Dang == Che.Doc ? 28 : 16);
                if (this.HaiHang && string.IsNullOrEmpty(this.Nhac) && (this.Dang == Che.Doc || this.Thap)) v.Height += 40;       // màn hẹp: hàng câu báo đang trống thì nhường cho chữ
                return v;
            }
        }
        protected override int CaoO => this.Dang switch { Che.Doc => Nac, Che.MucLuc => 52, _ => CaoDong };
        protected override int SoCot => this.Dang == Che.Tim && this.VungDs.Width >= 900 ? 2 : 1;
        protected override int BuocCuon => this.Dang == Che.Doc ? 6 : this.SoCot;
        protected override int SoMuc => this.Dang switch { Che.Doc => this.Bai?.Cao ?? 0, Che.MucLuc => this.Bai?.Muc.Count ?? 0, _ => this.Ds.Count };
        protected override string Trong =>
            WikiTrongGame.Loi != "" ? WikiTrongGame.Loi : this.Kho == null ? "Đang mở wiki..." : this.Dang != Che.Tim ? ""
            : "Không thấy trang nào. Thử gõ ngắn hơn, có dấu hay không dấu đều được, hoặc gõ tên tiếng Anh.";
        private IReadOnlyList<Hang> Ds => (this.DaTim != "" || this.XemChuDe ? this.KetQua : this.DeXuat) ?? (IReadOnlyList<Hang>)Array.Empty<Hang>();

        protected override Rectangle Dong(int i)
        {
            Rectangle v = this.VungDs;
            int rong = v.Width / this.SoCot;
            return new(v.X + i % this.SoCot * rong, v.Y + i / this.SoCot * this.CaoO, rong, this.CaoO);
        }

        protected override void MoThe(int i) { this.Bo(); this.DoiThe?.Invoke(i); }
        protected override void Bo() => this.OTim.Bo();
        protected override bool PhimDong(Keys key) => !this.OTim.Selected && Game1.options.doesInputListContain(Game1.options.menuButton, key);

        protected override void Lui()
        {
            if (this.Dang == Che.MucLuc) { Game1.playSound("smallSelect"); this.Sang(Che.Doc, this.DauDoc); return; }
            if (this.Dang == Che.Doc && this.TrangTruoc()) { Game1.playSound("smallSelect"); return; }
            this.DongMenu();
        }

        /// <summary>Đóng hẳn, kể cả khi đang đọc giữa chừng.</summary>
        public void Dong() => this.DongMenu();

        private void Sang(Che che, int dau)
        {
            this.Dang = che;
            this.Nhac = "";
            (this.Cham, this.DaKeo, this.Toc) = (false, false, 0);
            this.Dau = 0;
            base.XepCho();      // mỗi kiểu xem có chiều cao hàng riêng
            this.XepBai();
            this.DenDong(dau, tieng: false);
        }

        // ===== Danh sách =====

        private void LapDeXuat(KhoWiki kho)
        {
            var ds = GoiY.Lap(kho, StardewModdingAPI.Context.IsWorldReady, this.Tro, WikiTrongGame.NhatKy)
                .Select(d => new Hang(d.Trang, d.LyDo, true, d.Neo, "")).ToList();
            // trang vừa đọc nằm sau vài đề xuất đầu, để mở lại nhanh
            var vua = WikiTrongGame.VuaDoc.Select(kho.Theo).Where(t => t != null && ds.All(h => h.Trang != t)).Take(3).Select(t => new Hang(t!, "Bạn vừa đọc", true, "", ""));
            ds.InsertRange(Math.Min(6, ds.Count), vua);
            this.DeXuat = ds;
        }

        private void LapKetQua(KhoWiki kho) =>
            this.KetQua = this.DaTim != "" ? kho.Tim(this.DaTim).Select(k => new Hang(k.Trang, k.Doan == "" ? k.Trang.Tom : "Trong bài có nhắc tới", k.Doan != "", "", k.Doan)).ToList()
                : GoiY.ChuDe(kho).Select(d => new Hang(d.Trang, d.Trang.Tom, false, "", "")).ToList();

        public override void update(GameTime time)
        {
            if (this.DeXuat == null && this.Dang == Che.Tim && this.Kho is { } co) this.LapDeXuat(co);      // trước lớp cha, để tay cầm đặt con trỏ vào đề xuất đầu
            base.update(time);
            if (this.SoDong != Math.Max(1, this.VungDs.Height / this.CaoO)) base.XepCho();      // câu báo vừa hiện hay vừa tắt
            this.TroiTheoDa();
            if (this.Kho is not { } kho) return;
            if (this.OTim.Text.Trim() is var go && go != this.DaTim)
            {
                this.DaTim = go;
                this.XemChuDe = false;
                this.LapKetQua(kho);
                if (this.Dang == Che.Tim) this.Dau = 0; else { this.DauTim = 0; this.Sang(Che.Tim, 0); }
            }
#if ANDROID
            this.OTim.VuaDan = false;
#else
            if (this.OTim.VuaDan)       // Enter: mở kết quả đầu
            {
                this.OTim.VuaDan = false;
                if (this.Dang == Che.Tim && this.DaTim != "" && this.Ds.Count > 0 && !Game1.options.gamepadControls) this.MoHang(this.Ds[0]);
            }
#endif
        }

        private void MoHang(Hang h)
        {
            Game1.playSound("bigSelect");
            this.DauTim = this.Dau;
            this.MoTrang(h.Trang, h.Neo, h.Doan);
        }

        // ===== Nút dưới =====

        private int RongMot => Math.Min(200, (this.PhaiDuoi - this.xPositionOnScreen - 24 - 24) / 3);
        private Rectangle NutDuoi(int tuPhai) => new(this.PhaiDuoi - (tuPhai + 1) * this.RongMot - tuPhai * 12, this.YDuoi, this.RongMot, 60);
        private Rectangle NutLui => this.NutDuoi(0);
        private Rectangle NutMuc => this.NutDuoi(1);
        private Rectangle NutWeb => this.NutDuoi(2);
        private Rectangle NutChuDe => this.NutDuoi(0);
        private Rectangle NutHien => this.NutDuoi(1);
        protected override int RongNut => (this.Dang == Che.Doc ? 3 : this.Dang == Che.Tim ? 2 : 1) * (this.RongMot + 12) - 12;
        private bool CoMucLuc => this.Bai is { Muc.Count: > 1 };

        protected override (string, Color, int) VeDuoi(SpriteBatch b)
        {
            switch (this.Dang)
            {
                case Che.Doc:
                    GiaoDien.Nut(b, this.NutLui, "Quay lại", IconNut.QuayLai);
                    if (this.CoMucLuc) GiaoDien.Nut(b, this.NutMuc, "Mục lục", IconNut.Tim);
                    GiaoDien.Nut(b, this.NutWeb, "Mở web", IconNut.Toi);
                    return (this.Nhac, Game1.textColor, this.NutWeb.X);
                case Che.MucLuc:
                    GiaoDien.Nut(b, this.NutLui, "Quay lại", IconNut.QuayLai);
                    return (this.HaiHang && this.Thap ? "" : "Bấm vào mục để tới đó.", Game1.textColor, this.NutLui.X);
                default:
                    GiaoDien.Nut(b, this.NutChuDe, this.XemChuDe ? "Đề xuất" : "Chủ đề", this.XemChuDe ? IconNut.Sao : IconNut.Tim);
                    GiaoDien.Nut(b, this.NutHien, WikiTrongGame.HienNut ? "Ẩn nút sách" : "Hiện nút sách");
                    string chu = this.Nhac != "" ? this.Nhac : this.Kho == null || this.HaiHang && this.Thap ? "" : this.DaTim != "" ? $"{this.Ds.Count}{(this.Ds.Count >= 60 ? "+" : "")} trang khớp." : this.XemChuDe ? "Các chủ đề chính của wiki." : WikiTrongGame.CachMo;
                    return (chu, GiaoDien.ChuPhu, this.NutHien.X);
            }
        }

        protected override void VeTren(SpriteBatch b)
        {
            if (this.Dang == Che.Tim) this.OTim.Draw(b);
            else this.VeDauBai(b);
        }

        protected override void VeNenMuc(SpriteBatch b, Rectangle r, bool tren) { if (this.Dang != Che.Doc) base.VeNenMuc(b, r, tren); }

        protected override void VeMuc(SpriteBatch b, int i, Rectangle r)
        {
            if (this.Dang == Che.Doc) { this.VeNac(b, i); return; }
            if (this.Dang == Che.MucLuc)
            {
                MucDoc m = this.Bai!.Muc[i];
                int lui = 20 + (m.Bac - 1) * 32;
                GiaoDien.Chu(b, GiaoDien.Cat(m.Ten, r.Width - lui - 20), r.X + lui, r.Y + 12, m.Bac == 1 ? Game1.textColor : GiaoDien.ChuPhu);
                return;
            }
            Hang h = this.Ds[i];
            GiaoDien.O(b, r.X + 12, r.Y + 8);
            if (!HinhWiki.Ve(b, h.Trang.En, new Rectangle(r.X + 16, r.Y + 12, 64, 64))) GiaoDien.Do(b, SachWiki, r.X + 16, r.Y + 12);
            int x = r.X + 100, rong = r.Right - 16 - x;
            string ten = GiaoDien.Cat(h.Trang.Ten, rong);
            GiaoDien.Chu(b, ten, x, r.Y + 14);
            int con = rong - (int)Game1.smallFont.MeasureString(ten).X - 14;
            if (h.Trang.En != h.Trang.Ten && con > 60) GiaoDien.Chu(b, GiaoDien.Cat(h.Trang.En, con), r.Right - 16 - con, r.Y + 14, Game1.textColor * 0.45f);
            GiaoDien.Chu(b, GiaoDien.Cat(h.Phu, rong), x, r.Y + 46, h.LaLyDo ? new Color(30, 95, 30) : GiaoDien.ChuPhu);
        }

        private TrangWiki? TrangTro(int i) => this.Dang switch { Che.Tim => this.Ds[i].Trang, Che.Doc => this.LienTai(Game1.getMouseX(), Game1.getMouseY()) is { } l ? this.Kho!.Theo(l.Split('#')[0]) : null, _ => null };

        protected override (string Ten, string Chu)? ChuThich(int i) => this.TrangTro(i) is { Tom: not "" } t ? (t.Ten, t.Tom) : null;
        /// <summary>Trỏ vào một cây trồng hay hạt giống thì chú thích có hình hạt và cây lúc chín.</summary>
        protected override string[] HinhChuThich(int i) => this.TrangTro(i) is { } t && HinhWiki.HatVaCay(t.En) is { } c ? new[] { c.Hat, c.Cay } : Array.Empty<string>();

        // ===== Bấm, vuốt =====

        private bool Cham, DaKeo;           // đang nhấn trong vùng nội dung; đã kéo quá ngưỡng nên không phải bấm
        private Point ChoCham;
        private int DauCham, YTruoc;
        private float Toc, Du;              // tốc độ vuốt lúc thả tay, tính bằng điểm ảnh mỗi khung hình

        protected override void Bam(int x, int y)
        {
            this.Toc = 0;
            if (this.Dang == Che.Tim)
            {
                if (this.OTim.Khung.Contains(x, y)) { this.OTim.Cham(); return; }
#if !ANDROID && !IOS
                if (Game1.options.gamepadControls) this.OTim.Bo();
#else
                this.OTim.Bo();
#endif
                if (this.NutChuDe.Contains(x, y))
                {
                    if (this.Kho is not { } kho) return;
                    Game1.playSound("smallSelect");
                    this.XemChuDe = !this.XemChuDe;
                    this.OTim.Text = this.DaTim = "";
                    if (this.XemChuDe) this.LapKetQua(kho);
                    this.Dau = 0;
                    return;
                }
                if (this.NutHien.Contains(x, y))
                {
                    Game1.playSound("drumkit6");
                    WikiTrongGame.HienNut = !WikiTrongGame.HienNut;
                    this.Nhac = WikiTrongGame.HienNut ? "Nút sách hiện cạnh đồng hồ khi chơi." : "Đã ẩn nút sách. Vẫn mở được wiki ở trang Tùy chọn.";
                    return;
                }
            }
            else
            {
                if (this.NutLui.Contains(x, y)) { this.Lui(); return; }
                if (this.Dang == Che.Doc && this.CoMucLuc && this.NutMuc.Contains(x, y)) { Game1.playSound("smallSelect"); this.DauDoc = this.Dau; this.Sang(Che.MucLuc, 0); return; }
                if (this.Dang == Che.Doc && this.NutWeb.Contains(x, y)) { Game1.playSound("bigSelect"); this.Nhac = WikiTrongGame.MoWeb(this.TrangDang!); return; }
            }
            if (!this.VungDs.Contains(x, y)) return;
            if (Game1.options.SnappyMenus) { this.BamTrong(x, y); return; }        // tay cầm: bấm là mở ngay
            (this.Cham, this.DaKeo, this.ChoCham, this.DauCham, this.YTruoc) = (true, false, new Point(x, y), this.Dau, y);
        }

        public override void leftClickHeld(int x, int y)
        {
            base.leftClickHeld(x, y);
            if (!this.Cham) return;
            int di = y - this.ChoCham.Y;
            if (!this.DaKeo && Math.Abs(di) < 16) return;
            this.DaKeo = true;
            this.Toc = this.Toc * 0.6f + (y - this.YTruoc) * 0.4f;
            this.YTruoc = y;
            this.DenDong(this.DauCham - (int)Math.Round(di / (double)this.CaoO) * this.SoCot, tieng: false);
        }

        public override void releaseLeftClick(int x, int y)
        {
            base.releaseLeftClick(x, y);
            if (!this.Cham) return;
            this.Cham = false;
            if (this.DaKeo) { this.Du = 0; return; }
            this.Toc = 0;
            this.BamTrong(this.ChoCham.X, this.ChoCham.Y);
        }

        /// <summary>Vuốt rồi thả tay thì trang còn trôi thêm một đoạn. Màn hình chính của bản PC không báo lúc thả chuột nên tự xem ở đây.</summary>
        private void TroiTheoDa()
        {
#if !ANDROID
            if (this.Cham && Game1.input.GetMouseState().LeftButton == ButtonState.Released && !Game1.input.GetGamePadState().IsButtonDown(Buttons.A)) this.releaseLeftClick(Game1.getMouseX(), Game1.getMouseY());
#endif
            if (this.Cham || Math.Abs(this.Toc) < 1f) { if (!this.Cham) this.Toc = 0; return; }
            this.Du += this.Toc;
            this.Toc *= 0.94f;
            int n = (int)(this.Du / this.CaoO);
            if (n == 0) return;
            this.Du -= n * this.CaoO;
            int cu = this.Dau;
            this.DenDong(this.Dau - n * this.SoCot, tieng: false);
            if (this.Dau == cu) this.Toc = 0;
        }

        private void BamTrong(int x, int y)
        {
            if (this.Dang == Che.Doc)
            {
                if (this.LienTai(x, y) is not { } lien) return;
                Game1.playSound("smallSelect");
                this.MoLien(lien);
                return;
            }
            int i = this.MucTai(x, y);
            if (i < 0) return;
            if (this.Dang == Che.MucLuc) { Game1.playSound("smallSelect"); this.Sang(Che.Doc, this.Bai!.Muc[i].Y); }
            else this.MoHang(this.Ds[i]);
        }

        public override void receiveKeyPress(Keys key)
        {
            if (!this.OTim.Selected || this.Dang != Che.Tim)
            {
                int trang = Math.Max(1, this.SoDong - 2) * this.SoCot;
                int? den = key switch { Keys.PageUp => this.Dau - trang, Keys.PageDown => this.Dau + trang, Keys.Home => 0, Keys.End => int.MaxValue, Keys.Up when !Game1.options.SnappyMenus => this.Dau - this.BuocCuon, Keys.Down when !Game1.options.SnappyMenus => this.Dau + this.BuocCuon, _ => null };
                if (den is { } d) { this.DenDong(d); return; }
            }
            base.receiveKeyPress(key);
        }

        // ===== Tay cầm =====

        protected override IEnumerable<Rectangle> Diem()
        {
            int hang = Math.Min(this.SoDong * this.SoCot, this.SoMuc - this.Dau);
            foreach (Rectangle r in this.Dang == Che.Doc ? base.Diem().Skip(hang).Concat(this.OLien()) : base.Diem()) yield return r;
            if (this.Dang == Che.Tim) { yield return this.OTim.Khung; yield return this.NutHien; yield return this.NutChuDe; yield break; }
            yield return this.NutLui;
            if (this.Dang != Che.Doc) yield break;
            if (this.CoMucLuc) yield return this.NutMuc;
            yield return this.NutWeb;
        }

        /// <summary>Đang đọc: lên xuống đi qua các liên kết đang hiện, hết thì cuộn trang.</summary>
        protected override bool DayRieng(Point h, Point cho)
        {
            if (this.Dang != Che.Doc || h.Y == 0 || !this.VungDs.Contains(cho)) return false;
            Rectangle nay = this.OLien().Where(r => r.Contains(cho)).FirstOrDefault(new Rectangle(cho.X, cho.Y, 1, 1));
            // chỉ sang liên kết ở gần, để không nhảy cóc qua đoạn chữ chưa đọc
            if (Gan(this.OLien(), nay, h) is { } r && Math.Abs(r.Center.Y - nay.Center.Y) < 6 * Nac) { this.ToiDiem(r); Game1.playSound("shiny4"); return true; }
            int cu = this.Dau;
            this.DenDong(this.Dau + 4 * h.Y);
            return this.Dau != cu;
        }

        public override void receiveGamePadButton(Buttons button)
        {
            if (button is Buttons.LeftShoulder or Buttons.RightShoulder)
            {
                int trang = Math.Max(1, this.SoDong - 2) * this.SoCot;
                this.DenDong(this.Dau + (button == Buttons.LeftShoulder ? -trang : trang));
                return;
            }
            if (button == Buttons.Y && this.Dang == Che.Tim) { this.OTim.Cham(); return; }
            base.receiveGamePadButton(button);
        }
    }
}

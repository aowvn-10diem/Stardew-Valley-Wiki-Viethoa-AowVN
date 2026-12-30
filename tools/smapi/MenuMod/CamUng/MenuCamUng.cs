#if IOS
#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;

namespace AowVN.MenuMod.CamUng
{
    /// <summary>Màn chọn cách điều khiển bằng cảm ứng trên iPhone, iPad. Cột trái là kiểu điều khiển, cột phải là các tùy chọn.</summary>
    internal sealed class MenuCamUng : TrangMod
    {
        // tên kiểu dùng đúng chữ trong Cài đặt của bản Android (Strings/UI, control_method_*)
        private static readonly (int Kieu, string Ten, string Ta)[] CacKieu =
        {
            (CaiCamUng.ChamVaCan, "Chạm để di chuyển & Cần điều khiển & Nút bấm", "Chạm vào đâu đi tới đó, hoặc dùng cần bên trái và hai nút bên phải."),
            (CaiCamUng.CanHien, "Cần điều khiển & Nút bấm", "Đi bằng cần bên trái. Chạm vào đất không đi."),
            (CaiCamUng.Cham, "Chạm để di chuyển", "Không có cần và nút. Giữ ngón tay để đi theo."),
            (CaiCamUng.CanAn, "Cần điều khiển ẩn & 2 nút bấm", "Kéo ở nửa trái để đi, chạm mép phải để dùng đồ. Không hiện gì trên màn hình."),
            (CaiCamUng.DuNut, "Tay cầm ảo đủ nút", "Hiện đủ nút như tay cầm. Kiểu này không chụm để thu phóng được."),
        };
        private static readonly (string Ma, bool MacDinh, string Ten, string Ta)[] CacChon =
        {
            ("pinchzoom", true, "Chụm để thu phóng", "Đặt hai ngón lên màn hình, tách ra để phóng to, chụm lại để nhìn xa."),
            ("autotool2", false, "Tự chọn dụng cụ khi chạm", "Chạm cây thì cầm rìu, chạm đá thì cầm cuốc chim."),
            ("autoattack", false, "Tự động đánh", "Tự đánh quái ở gần."),
            ("lefthanded", false, "Đổi bên cho người thuận tay trái", "Cần sang phải, nút sang trái."),
        };
        private static readonly double[] CacCo = { 0.75, 0.9, 1, 1.15, 1.3, 1.45 };       // mod cảm ứng nhận từ 0,75 tới 1,45

        private readonly CaiCamUng Cai;
        private readonly Action<int> DoiThe;
        private int Kieu;
        private bool[] Chon = Array.Empty<bool>();
        private double Co = 1;

        public MenuCamUng(CaiCamUng cai, Action<int> doiThe)
        {
            this.Cai = cai;
            this.DoiThe = doiThe;
            this.DocLai();
        }

        private void DocLai()
        {
            this.Kieu = this.Cai.Kieu;
            this.Chon = CacChon.Select(c => this.Cai.Bat(c.Ma, c.MacDinh)).ToArray();
            this.Co = double.TryParse(this.Cai.Lay("buttonscale", "1"), NumberStyles.Float, CultureInfo.InvariantCulture, out double d) ? d : 1;
        }

        protected override string TieuDe => "Điều khiển cảm ứng";
        protected override int The => 4;
        protected override int RongNhat => 1240;
        protected override int CaoO => 80;
        protected override int SoCot => this.VungDs.Width >= 900 ? 2 : 1;
        protected override int SoMuc => CacKieu.Length + CacChon.Length + 1;
        protected override void MoThe(int i) => this.DoiThe(i);
        protected override void Lui() => this.DongMenu();
        protected override void Bo() { }
        protected override bool PhimDong(Keys key) => Game1.options.doesInputListContain(Game1.options.menuButton, key);

        protected override Rectangle Dong(int i)
        {
            Rectangle v = this.VungDs;
            int rong = v.Width / this.SoCot;
            return new(v.X + i % this.SoCot * rong, v.Y + i / this.SoCot * this.CaoO, rong, this.CaoO);
        }

        /// <summary>Hai cột thì xen kẽ để kiểu nằm hết bên trái, một cột thì kiểu ở trên. Trả về số thứ tự: kiểu trước, tùy chọn sau.</summary>
        private int Muc(int i) => this.SoCot == 1 ? i : i / 2 + (i % 2 == 0 ? 0 : CacKieu.Length);

        private Rectangle NutXep => new(this.PhaiDuoi - 210 - this.ChoIcon, this.YDuoi, 210 + this.ChoIcon, 60);
        protected override int RongNut => 210 + this.ChoIcon;

        protected override IEnumerable<Rectangle> Diem()
        {
            foreach (Rectangle r in base.Diem()) yield return r;
            yield return this.NutXep;
        }

        protected override void Bam(int x, int y)
        {
            try
            {
                if (this.NutXep.Contains(x, y))
                {
                    this.Cai.XinXepNut();
                    Game1.playSound("bigSelect");
                    if (Context.IsWorldReady) this.DongMenu();
                    else this.Nhac = "Vào ván là hiện màn kéo thả nút.";
                    return;
                }
                if (this.MucTai(x, y) is not (>= 0 and var i)) return;
                int m = this.Muc(i);
                if (m < CacKieu.Length)
                {
                    this.Cai.DatKieu(CacKieu[m].Kieu);
                    this.Nhac = CacKieu[m].Ta;
                }
                else if (m - CacKieu.Length is var c && c < CacChon.Length)
                {
                    this.Cai.Dat((CacChon[c].Ma, this.Chon[c] ? "0" : "1"));
                    this.Nhac = CacChon[c].Ta;
                }
                else
                {
                    double ke = CacCo.FirstOrDefault(v => v > this.Co + 0.01, CacCo[0]);
                    this.Cai.Dat(("buttonscale", ke.ToString("0.00", CultureInfo.InvariantCulture)));
                    this.Nhac = "Cỡ của cần và hai nút.";
                }
                Game1.playSound("drumkit6");
                this.DocLai();
            }
            catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
            {
                Game1.playSound("cancel");
                this.Nhac = "Không lưu được cài đặt.";
            }
        }

        protected override void VeTren(SpriteBatch b) =>
            GiaoDien.Chu(b, "Đổi là có tác dụng ngay.", this.xPositionOnScreen + 32, this.yPositionOnScreen + 38, GiaoDien.ChuPhu);

        protected override void VeMuc(SpriteBatch b, int i, Rectangle r)
        {
            int m = this.Muc(i), c = m - CacKieu.Length;
            string ten;
            if (c == CacChon.Length)
            {
                ten = "Cỡ cần và nút";
                string so = Math.Round(this.Co * 100) + "%";
                GiaoDien.Chu(b, so, r.Right - 24 - (int)Game1.smallFont.MeasureString(so).X, r.Center.Y - Game1.smallFont.LineSpacing / 2 + 2);
                r.Width -= 90;
            }
            else
            {
                ten = c < 0 ? CacKieu[m].Ten : CacChon[c].Ten;
                GiaoDien.Tich(b, r.X + 20, r.Center.Y - 18, c < 0 ? CacKieu[m].Kieu == this.Kieu : this.Chon[c]);
            }
            var cho = new Rectangle(r.X + 72, r.Y + 8, r.Width - 88, 2 * Game1.smallFont.LineSpacing);
            if (Game1.smallFont.MeasureString(ten).X <= cho.Width) cho.Y = r.Center.Y - Game1.smallFont.LineSpacing / 2 + 2;
            GiaoDien.ChuDai(b, Game1.smallFont, ten, cho, Game1.textColor);
        }

        protected override (string, Color, int) VeDuoi(SpriteBatch b)
        {
            GiaoDien.Nut(b, this.NutXep, "Kéo thả nút", IconNut.ChinhSua);
            return (this.Nhac != "" ? this.Nhac : "Chạm một dòng để chọn.", Game1.textColor, this.NutXep.X);
        }
    }
}
#endif

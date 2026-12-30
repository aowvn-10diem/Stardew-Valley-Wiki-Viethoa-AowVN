#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using StardewValley;

namespace AowVN.MenuMod
{
    /// <summary>
    /// Đi trong menu MOD bằng tay cầm: nút hướng và cần trái nhảy từ nút này sang nút kia như menu của game, hai cò đổi thẻ, B quay lại.
    /// Mỗi màn chỉ cần kể các nút của mình trong Diem().
    /// </summary>
    internal abstract partial class TrangMod
    {
        private bool DaDatCho;

        /// <summary>Các chỗ con trỏ dừng được. Màn con thêm nút của mình vào; đang mở hộp thì chỉ trả nút trong hộp.</summary>
        protected virtual IEnumerable<Rectangle> Diem()
        {
            for (int i = 0; i < this.SoDong * this.SoCot && this.Dau + i < this.SoMuc; i++) yield return this.DiemMuc(i);
            for (int i = 0; i < TenThe.Length && this.CoThe; i++) yield return this.NutThe(i);
            yield return this.upperRightCloseButton.bounds;
        }

        /// <summary>Chỗ dừng của một mục đang hiện, mặc định là cả hàng.</summary>
        protected virtual Rectangle DiemMuc(int i) => this.Dong(i);
        /// <summary>Đang có hộp nổi lên trên danh sách, không cuộn và không đổi thẻ.</summary>
        protected virtual bool CoHop => this.Hoi != null;
        private Rectangle[] DiemHienTai => (this.Hoi is { } h ? h.Diem : this.Diem()).Where(r => r.Width > 0).ToArray();

        protected void ToiDiem(Rectangle r) => Game1.setMousePosition(r.Center.X, r.Center.Y, ui_scale: true);

        /// <summary>Mở menu bằng tay cầm thì đặt con trỏ vào mục đầu, không thì nó nằm ở chỗ cũ ngoài bảng.</summary>
        private void DatChoDau()
        {
            if (!Game1.options.SnappyMenus) { this.DaDatCho = false; return; }
            if (this.DaDatCho) return;
            this.DaDatCho = true;
            if (this.DiemHienTai is { Length: > 0 } d) this.ToiDiem(d[0]);
        }

        /// <summary>Màn con có cách đi riêng cho hướng này, ví dụ trang chữ thì cuộn. Trả về true nếu đã xử lý xong.</summary>
        protected virtual bool DayRieng(Point huong, Point cho) => false;

        /// <summary>Trả về true nếu phím này là một lần đẩy hướng của tay cầm và đã xử lý xong.</summary>
        private bool DayHuong(Keys key)
        {
            if (!Game1.options.SnappyMenus) return false;
            Options o = Game1.options;
            Point? huong = o.doesInputListContain(o.moveUpButton, key) ? new(0, -1) : o.doesInputListContain(o.moveDownButton, key) ? new(0, 1)
                : o.doesInputListContain(o.moveLeftButton, key) ? new(-1, 0) : o.doesInputListContain(o.moveRightButton, key) ? new(1, 0) : null;
            if (huong is not { } h) return false;

            var cho = new Point(Game1.getMouseX(), Game1.getMouseY());
            if (!this.CoHop && this.DayRieng(h, cho)) return true;
            if (h.Y != 0 && !this.CoHop && this.MucTai(cho.X, cho.Y) is >= 0 and var muc)
            {
                int ke = muc + h.Y * this.SoCot;
                bool ngoai = ke < this.Dau || ke >= this.Dau + this.SoDong * this.SoCot;
                if (ngoai && ke >= 0 && (ke < this.SoMuc || muc / this.SoCot < (this.SoMuc - 1) / this.SoCot))
                {
                    this.DenDong(this.Dau + h.Y * this.SoCot);      // con trỏ đứng yên, danh sách trôi
                    if (this.MucTai(cho.X, cho.Y) < 0) this.ToiDiem(this.DiemMuc(this.SoMuc - 1 - this.Dau));
                    return true;
                }
            }
            Rectangle[] ds = this.DiemHienTai;
            Rectangle nay = ds.Where(r => r.Contains(cho)).OrderBy(r => r.Width * r.Height).FirstOrDefault(new Rectangle(cho.X, cho.Y, 1, 1));
            Rectangle? gan = Gan(ds, nay, h);
            // danh sách dài thì đẩy xuống chỉ cuộn, có khi mấy trăm hàng mới tới nút ở dưới: đẩy sang phải để nhảy thẳng tới đó
            if (h.X > 0 && !this.CoHop && this.SoCot == 1 && this.SoMuc > this.SoDong && this.MucTai(cho.X, cho.Y) >= 0 && !(gan is { } g && g.Center.Y >= nay.Top && g.Center.Y <= nay.Bottom)
                && ds.Where(r => r.Top >= this.YDuoi).OrderByDescending(r => r.Right).ToArray() is { Length: > 0 } duoi)
                gan = duoi[0];
            if (gan is { } toi)
            {
                this.ToiDiem(toi);
                Game1.playSound("shiny4");
            }
            return true;
        }

        /// <summary>Nút gần nhất theo hướng: ưu tiên nút nằm thẳng hàng, lệch bao nhiêu thì tính xa thêm bấy nhiêu.</summary>
        internal static Rectangle? Gan(IEnumerable<Rectangle> ds, Rectangle nay, Point h)
        {
            Rectangle? tot = null;
            int nho = int.MaxValue;
            foreach (Rectangle r in ds)
            {
                if (r == nay) continue;
                int di = h.X != 0 ? (r.Center.X - nay.Center.X) * h.X : (r.Center.Y - nay.Center.Y) * h.Y;
                if (di <= 8) continue;
                // chồng lên nhau theo hướng đang đẩy thì là nút của hàng khác, trừ ô nhỏ nằm trong chính hàng đó
                int khe = h.X > 0 ? r.Left - nay.Right : h.X < 0 ? nay.Left - r.Right : h.Y > 0 ? r.Top - nay.Bottom : nay.Top - r.Bottom;
                if (khe < -12 && !nay.Contains(r) && !r.Contains(nay)) continue;
                int lech = h.X != 0 ? Math.Max(0, Math.Max(r.Top - nay.Bottom, nay.Top - r.Bottom)) : Math.Max(0, Math.Max(r.Left - nay.Right, nay.Left - r.Right));
                if (lech > di * 2) continue;        // lệch quá xa, ví dụ từ hàng nút cuối bay lên dấu X
                int giua = h.X != 0 ? Math.Abs(r.Center.Y - nay.Center.Y) : Math.Abs(r.Center.X - nay.Center.X);
                int diem = di + lech * 4 + giua / 2;
                if (diem < nho) (tot, nho) = (r, diem);
            }
            return tot;
        }

        public override void receiveGamePadButton(Buttons button)
        {
            if (this.CoHop || !this.CoThe) return;
            int the = this.The + (button == Buttons.RightTrigger ? 1 : button == Buttons.LeftTrigger ? -1 : 0);
            if (the == this.The || the < 0 || the >= TenThe.Length) return;
            Game1.playSound("smallSelect");
            this.MoThe(the);
        }
    }
}

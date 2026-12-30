#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AowVN.MenuMod;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace AowVN.GuiLoi
{
    /// <summary>Màn Gửi log lỗi: cho xem đúng những chữ sẽ gửi, nói rõ là công khai, rồi mới gửi.</summary>
    internal sealed class MenuGuiLoi : TrangMod
    {
        private readonly Action QuayLai;
        private readonly Action<int> DoiThe;
        private volatile BanGui? Ban;
        private volatile MayNhan? Noi;
        private volatile string[] CacDong = Array.Empty<string>();
        private volatile bool DangGui, DaGui;
        private int RongDaXep = -1;

        public MenuGuiLoi(Action quayLai, Action<int> doiThe)
        {
            (this.QuayLai, this.DoiThe) = (quayLai, doiThe);
            this.Quet();
            Task.Run(async () => this.Noi = await BaoLoi.May.Hoi(BaoLoi.GhiNhatKy));
        }

        /// <summary>Lấy log mới nhất còn trên máy.</summary>
        private void Quet()
        {
            (this.Ban, this.CacDong, this.DaGui, this.Nhac, this.Dau, this.RongDaXep) = (null, Array.Empty<string>(), false, "", 0, -1);
            Task.Run(() =>
            {
                BaoLoi.Quet();
                try { this.Ban = BaoLoi.MoiNhat is { } f ? GomLoi.Doc(f) : new BanGui(); }
                catch (Exception e) { BaoLoi.GhiNhatKy("Không đọc được log lỗi: " + e); this.Ban = new BanGui(); this.Nhac = "Không đọc được log lỗi, xem nhật ký SMAPI."; }
            });
        }

        protected override string TieuDe => "Gửi log lỗi";
        protected override int The => 0;
        protected override int SoMuc => this.CacDong?.Length ?? 0;
        protected override string Trong => this.Ban == null || this.Ban.Tep != "" ? "Đang quét log..." : "Không có log lỗi nào chưa gửi.";
        protected override bool HangBamDuoc => false;
        protected override int CaoO => Game1.smallFont.LineSpacing;
        protected override int BuocCuon => 3;
        private const int CaoNhac = 72;
        protected override Rectangle VungDs { get { Rectangle g = this.Giua(28); return new(g.X, g.Y + CaoNhac, g.Width, g.Height - CaoNhac); } }
        protected override Rectangle Dong(int i) => new(this.VungDs.X, this.VungDs.Y + i * this.CaoO, this.VungDs.Width, this.CaoO);
        protected override void VeNenMuc(SpriteBatch b, Rectangle r, bool tren) { }
        protected override void MoThe(int i) => this.DoiThe(i);
        protected override void Bo() { }

        private bool CoBan => this.Ban is { Tep: not "" };
        private bool GuiDuoc => this.CoBan && !this.DaGui && !this.DangGui && this.Noi?.Dia != null;
        private bool ConNua => this.DaGui && BaoLoi.Co;

        private Rectangle NutGui => new(this.PhaiDuoi - 190, this.YDuoi, 190, 60);
        private Rectangle NutLuu => new(this.NutGui.X - 12 - 140, this.YDuoi, 140, 60);
        private Rectangle NutLui => new(this.NutLuu.X - 12 - 140, this.YDuoi, 140, 60);
        protected override int RongNut => 190 + 12 + 140 + 12 + 140;

        protected override IEnumerable<Rectangle> Diem()
        {
            foreach (Rectangle r in base.Diem()) yield return r;
            yield return this.NutLui;
            if (this.CoBan) yield return this.NutLuu;
            if (this.GuiDuoc || this.ConNua) yield return this.NutGui;
        }
        /// <summary>Trang chữ: đẩy lên xuống là cuộn, hết trang thì mới nhảy tới nút.</summary>
        protected override bool DayRieng(Point huong, Point cho)
        {
            if (huong.Y == 0 || this.MucTai(cho.X, cho.Y) < 0) return false;
            int truoc = this.Dau;
            this.DenDong(this.Dau + huong.Y * this.BuocCuon);
            return this.Dau != truoc;
        }

        protected override void Lui()
        {
            Game1.playSound("bigDeSelect");
            this.QuayLai();
        }

        protected override void Bam(int x, int y)
        {
            if (this.NutLui.Contains(x, y)) { this.Lui(); return; }
            if (this.CoBan && this.NutLuu.Contains(x, y)) { Game1.playSound("bigSelect"); this.Nhac = BaoLoi.LuuRaNgoai(this.Ban!.Tep); return; }
            if (!this.NutGui.Contains(x, y)) return;
            if (this.ConNua) { Game1.playSound("bigSelect"); this.Quet(); return; }
            if (!this.GuiDuoc) { Game1.playSound("cancel"); return; }
            Game1.playSound("bigSelect");
            this.Hoi = new HopHoi(this.Noi!.CongKhai ? "Log này sẽ hiện công khai trên GitHub, ai cũng đọc được và khó xóa sạch. Bạn đã xem và đồng ý gửi chứ?" : "Gửi log này cho đội AowVN?", this.Gui);
        }

        private void Gui()
        {
            if (this.Ban is not { } g || this.Noi is not { } n || this.DangGui) return;
            this.DangGui = true;
            this.Nhac = "Đang gửi...";
            Task.Run(async () =>
            {
                try
                {
                    KetQuaGui k = await BaoLoi.May.Gui(n, g, BaoLoi.GhiNhatKy);
                    if (k.Duoc)
                    {
                        try { g.Tep = GomLoi.DanhDauDaGui(g.Tep); } catch (Exception e) { BaoLoi.GhiNhatKy("Không cất được log đã gửi: " + e.Message); }
                        BaoLoi.Quet();
                        this.DaGui = true;
                        BaoLoi.GhiNhatKy($"{k.Bao} {k.Link}");
                    }
                    this.Nhac = k.Bao;
                }
                finally { this.DangGui = false; }
            });
        }

        // ---- chữ ----

        public override void update(GameTime time)
        {
            base.update(time);
            int rong = this.VungDs.Width;
            if (this.Ban is not { Tep: not "" } g || rong == this.RongDaXep) return;
            this.RongDaXep = rong;
            Task.Run(() => this.CacDong = Xep(g.NoiDung, rong));     // iPhone chạy mã chậm, xếp 50.000 chữ ở đây thì khựng hình
        }

        private static string[] Xep(string s, int rong)
        {
            SpriteFont f = Game1.smallFont;
            var kieu = f.GetGlyphs();
            float Do(char c) => kieu.TryGetValue(c, out SpriteFont.Glyph g) ? g.LeftSideBearing + g.Width + g.RightSideBearing + f.Spacing : 0;
            var ra = new List<string>();
            foreach (string d in s.Split('\n'))
            {
                string chu = string.Concat(d.Replace("\t", "    ").Select(c => c == '<' ? '[' : c == '>' ? ']' : kieu.ContainsKey(c) ? c : '?'));      // phông game vẽ < > thành trái tim, mũi tên; chữ phông không có vẫn phải lộ ra là có gửi
                int tu = 0;
                float dai = 0;
                for (int i = 0; i < chu.Length; i++)
                {
                    float w = Do(chu[i]);
                    if (dai + w > rong - 8 && i > tu) { ra.Add(chu[tu..i]); (tu, dai) = (i, 0); }
                    dai += w;
                }
                ra.Add(chu[tu..]);
            }
            return ra.ToArray();
        }

        protected override void VeTren(SpriteBatch b)
        {
            string s = this.Noi is { CongKhai: false }
                ? "Dưới đây là đúng nội dung sẽ gửi cho đội AowVN. Tên máy, đường dẫn riêng, IP, email đã được che."
                : "Nội dung dưới đây sẽ hiện CÔNG KHAI trên GitHub. Tên máy, đường dẫn riêng, IP, email đã được che. Hãy xem lại trước khi gửi.";
            GiaoDien.ChuDai(b, Game1.smallFont, s, new Rectangle(this.xPositionOnScreen + 32, this.yPositionOnScreen + 26, this.width - 64, this.VungDs.Y - this.yPositionOnScreen - 30), Color.DarkRed);
        }

        protected override void VeMuc(SpriteBatch b, int i, Rectangle r)
        {
            string[] d = this.CacDong;
            if (i < d.Length && d[i] != "") b.DrawString(Game1.smallFont, d[i], new Vector2(r.X, r.Y), d[i].StartsWith("##### ", StringComparison.Ordinal) ? Color.DarkGreen : Game1.textColor);
        }

        protected override (string, Color, int) VeDuoi(SpriteBatch b)
        {
            GiaoDien.Nut(b, this.NutLui, "Quay lại");
            if (this.CoBan) GiaoDien.Nut(b, this.NutLuu, "Lưu tệp");
            if (this.ConNua) GiaoDien.Nut(b, this.NutGui, "Log còn lại", IconNut.Toi);
            else if (this.GuiDuoc) GiaoDien.Nut(b, this.NutGui, "Gửi", IconNut.Toi);
            string nhac = this.Nhac != "" ? this.Nhac : !this.CoBan ? "" : this.Noi == null ? "Đang hỏi máy nhận log..." : this.Noi.Nhac;
            return (nhac, this.DaGui ? Color.DarkGreen : Game1.textColor, this.NutLui.X);
        }
    }
}

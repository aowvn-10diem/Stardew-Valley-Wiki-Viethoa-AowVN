#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;

namespace AowVN.MenuMod.TayCam
{
    /// <summary>Màn tự chọn nút tay cầm: mỗi dòng là một việc trong game, chọn dòng rồi bấm nút muốn dùng.</summary>
    internal sealed class MenuTayCam : TrangMod
    {
        private static readonly string[] TenNhom = { "Khi chơi", "Phím thêm", "Menu", "Tay cầm" };
        private static readonly Viec[][] ViecNhom =
        {
            BoDoiPhim.CacViec.Where(v => v.Lop == Lop.Choi && v.Ao != Nut.Khong).ToArray(),
            BoDoiPhim.CacViec.Where(v => v.Lop == Lop.Choi && v.Ao == Nut.Khong).ToArray(),
            BoDoiPhim.CacViec.Where(v => v.Lop == Lop.Menu).ToArray(),
            Array.Empty<Viec>(),
        };
        private const int NhomTayCam = 3;
        private static readonly int[] CacVungChet = { 0, 10, 15, 20, 25, 30, 40 };
        private static readonly string[] TenHinh = { "Tự nhận", "Xbox", "PlayStation", "Switch" };

        private readonly Action<int> DoiThe;
        private int Nhom;

        // đang chờ bấm nút
        private const int ChoMs = 8000;
        private Viec? DangGan;
        private bool DaThaHet;      // nút vừa bấm để mở hộp phải thả ra rồi mới bắt đầu nghe
        private Nut NutDau;
        private long HetCho;

        // đang chọn phím bàn phím cho mod
        private int ChonPhim = -1;

        public MenuTayCam(Action<int> doiThe)
        {
            this.DoiThe = doiThe;
            this.XepCho();
            if (!TayCam.ChayDuoc) this.Nhac = "Máy này chưa đổi được nút tay cầm.";
        }

        protected override string TieuDe => "Phím tay cầm";
        protected override int The => 2;
        protected override int RongNhat => 1240;
        protected override int CaoO => 68;
        protected override int SoCot => this.VungDs.Width >= 900 ? 2 : 1;
        protected override int SoMuc => this.Nhom == NhomTayCam ? 3 : ViecNhom[this.Nhom].Length;
        protected override void MoThe(int i) => this.DoiThe(i);
        protected override void Lui() => this.DongMenu();
        protected override void Bo() { if (this.DangGan != null) this.ThoiGan(); }
        protected override bool PhimDong(Keys key) => Game1.options.doesInputListContain(Game1.options.menuButton, key);

        protected override Rectangle Dong(int i)
        {
            Rectangle v = this.VungDs;
            int rong = v.Width / this.SoCot;
            return new(v.X + i % this.SoCot * rong, v.Y + i / this.SoCot * this.CaoO, rong, this.CaoO);
        }

        private Rectangle NutNhom(int i)
        {
            int rong = (this.width - 48) / TenNhom.Length;
            return new(this.xPositionOnScreen + 24 + i * rong, this.yPositionOnScreen + 20, rong - 8, 56);
        }
        private Rectangle NutVeGoc => new(this.PhaiDuoi - 190 - this.ChoIcon, this.YDuoi, 190 + this.ChoIcon, 60);
        private Rectangle NutNintendo => new(this.NutVeGoc.X - 12 - 210 - this.ChoIcon, this.YDuoi, 210 + this.ChoIcon, 60);
        protected override int RongNut => 190 + 12 + 210 + 2 * this.ChoIcon;

        /// <summary>Ô phím bàn phím ở các dòng "Phím của mod".</summary>
        private static Rectangle OPhim(Rectangle r) => new(r.Right - 16 - 116 - 100, r.Y + 10, 96, r.Height - 20);
        private static int SoMod(Viec v) => v.Phim.StartsWith("mod", StringComparison.Ordinal) ? v.Phim[3] - '1' : -1;

        // ===== Hộp nổi =====

        protected override bool CoHop => base.CoHop || this.DangGan != null || this.ChonPhim >= 0;
        public override bool readyToClose() => !this.CoHop;

        private Rectangle HopGan
        {
            get
            {
                int rong = Math.Min(820, Game1.uiViewport.Width - 64), cao = 300;
                return new((Game1.uiViewport.Width - rong) / 2, (Game1.uiViewport.Height - cao) / 2, rong, cao);
            }
        }

        private static readonly Keys[] BangPhim = Enumerable.Range('A', 26).Concat(Enumerable.Range('0', 10)).Select(c => (Keys)c)
            .Concat(Enumerable.Range(0, 12).Select(i => Keys.F1 + i))
            .Concat(new[] { Keys.Space, Keys.Tab, Keys.LeftShift, Keys.LeftControl, Keys.LeftAlt, Keys.OemTilde, Keys.Insert, Keys.Delete, Keys.Home, Keys.End, Keys.PageUp, Keys.PageDown }).ToArray();

        internal static string TenPhim(Keys k) => k switch
        {
            Keys.None => "...", >= Keys.D0 and <= Keys.D9 => ((char)k).ToString(), Keys.LeftShift => "Shift", Keys.OemTilde => "~", Keys.LeftControl => "Ctrl", Keys.LeftAlt => "Alt",
            Keys.Insert => "Ins", Keys.Delete => "Del", Keys.PageUp => "PgUp", Keys.PageDown => "PgDn", _ => k.ToString(),
        };

        private const int CaoPhim = 56;
        private static int CotPhim => Game1.uiViewport.Width >= 1100 ? 12 : Game1.uiViewport.Width >= 800 ? 9 : 6;
        private Rectangle HopPhim
        {
            get
            {
                int cot = CotPhim, o = Math.Min(88, (Game1.uiViewport.Width - 96) / cot), hang = (BangPhim.Length + cot - 1) / cot;
                int rong = cot * o + 48, cao = hang * CaoPhim + 48 + 56;
                return new((Game1.uiViewport.Width - rong) / 2, (Game1.uiViewport.Height - cao) / 2, rong, cao);
            }
        }
        private Rectangle ONhoPhim(int i)
        {
            Rectangle h = this.HopPhim;
            int cot = CotPhim, o = (h.Width - 48) / cot;
            return new(h.X + 24 + i % cot * o, h.Y + 24 + 56 + i / cot * CaoPhim, o, CaoPhim);
        }

        protected override IEnumerable<Rectangle> Diem()
        {
            if (this.ChonPhim >= 0) { for (int i = 0; i < BangPhim.Length; i++) yield return this.ONhoPhim(i); yield break; }
            if (this.DangGan != null) yield break;
            foreach (Rectangle r in base.Diem()) yield return r;
            for (int i = 0; i < TenNhom.Length; i++) yield return this.NutNhom(i);
            if (this.Nhom == 1)
                for (int i = 0; i < this.SoDong * this.SoCot && this.Dau + i < this.SoMuc; i++)
                    if (SoMod(ViecNhom[1][this.Dau + i]) >= 0) yield return OPhim(this.Dong(i));
            yield return this.NutNintendo;
            yield return this.NutVeGoc;
        }

        // ===== Bấm =====

        public override void receiveLeftClick(int x, int y, bool playSound = true)
        {
            if (this.DangGan != null) { this.ThoiGan(); Game1.playSound("bigDeSelect"); return; }
            if (this.ChonPhim >= 0)
            {
                for (int i = 0; i < BangPhim.Length; i++)
                    if (this.ONhoPhim(i).Contains(x, y)) { this.DatPhim(BangPhim[i]); return; }
                if (!this.HopPhim.Contains(x, y)) this.DongBangPhim();
                return;
            }
            base.receiveLeftClick(x, y, playSound);
        }

        private void DongBangPhim() { this.ChonPhim = -1; Game1.playSound("bigDeSelect"); }

        private void DatPhim(Keys k)
        {
            int so = this.ChonPhim;
            this.ChonPhim = -1;
            TayCam.CaiDat.PhimMod[so] = k;
            TayCam.Luu();
            Game1.playSound("smallSelect");
            Viec v = BoDoiPhim.Tim("mod" + (so + 1));
            this.Nhac = $"Phím của mod {so + 1} là {TenPhim(k)}.";
            if (TayCam.Bang[v.Ma].Trong && TayCam.CoTayCam) this.BatDauGan(v);      // chọn phím xong thì chọn luôn nút
            else if (Game1.options.SnappyMenus) this.ToiDongMod(so);
        }

        private void ToiDongMod(int so)
        {
            int i = Array.FindIndex(ViecNhom[1], v => SoMod(v) == so) - this.Dau;
            if (this.Nhom == 1 && i >= 0 && i < this.SoDong * this.SoCot) this.ToiDiem(this.DiemMuc(i));
        }

        protected override void Bam(int x, int y)
        {
            for (int i = 0; i < TenNhom.Length; i++)
                if (this.NutNhom(i).Contains(x, y))
                {
                    if (i != this.Nhom) { this.Nhom = i; this.Dau = 0; this.Nhac = ""; Game1.playSound("smallSelect"); }
                    return;
                }
            if (this.NutVeGoc.Contains(x, y))
            {
                Game1.playSound("bigSelect");
                this.Hoi = new HopHoi("Đưa mọi nút tay cầm về như game gốc?", () => { TayCam.VeGoc(); this.Nhac = "Đã về mặc định."; });
                return;
            }
            if (this.NutNintendo.Contains(x, y))
            {
                Game1.playSound("bigSelect");
                BoDoiPhim.KieuNintendo(TayCam.Bang);
                TayCam.Luu();
                this.Nhac = "Đã đổi chỗ A với B, X với Y. Bấm lần nữa để đổi lại.";
                return;
            }
            int m = this.MucTai(x, y);
            if (m < 0) return;
            if (this.Nhom == NhomTayCam) { this.BamTayCam(m); return; }
            Viec v = ViecNhom[this.Nhom][m];
            int mod = SoMod(v);
            if (mod >= 0 && (TayCam.CaiDat.PhimMod[mod] == Keys.None || OPhim(this.Dong(m - this.Dau)).Contains(x, y)))
            {
                Game1.playSound("bigSelect");
                this.ChonPhim = mod;
                if (Game1.options.SnappyMenus) this.ToiDiem(this.ONhoPhim(0));
                return;
            }
            this.BatDauGan(v);
        }

        private void BamTayCam(int m)
        {
            CaiDatTayCam c = TayCam.CaiDat;
            if (m == 0) c.VungChet = CacVungChet[(Array.IndexOf(CacVungChet, c.VungChet) + 1) % CacVungChet.Length];
            else if (m == 1) c.DoiCan = !c.DoiCan;
            else c.Hinh = (HinhNut)(((int)c.Hinh + 1) % TenHinh.Length);
            TayCam.Luu();
            Game1.playSound("drumkit6");
        }

        /// <summary>Chuột phải, hoặc nút X của tay cầm: bỏ nút của dòng đó.</summary>
        public override void receiveRightClick(int x, int y, bool playSound = true)
        {
            if (this.CoHop || this.Nhom == NhomTayCam || this.MucTai(x, y) is not (>= 0 and var m)) return;
            Viec v = ViecNhom[this.Nhom][m];
            if (!TayCam.Bang[v.Ma].Trong) this.Dat(v, default);
        }

        private void Dat(Viec v, Gan g)
        {
            var (duoc, bao) = BoDoiPhim.Dat(TayCam.Bang, v, g);
            this.Nhac = bao;
            Game1.playSound(!duoc ? "cancel" : g.Trong ? "trashcan" : "coin");
            if (duoc) TayCam.Luu();
        }

        private void BatDauGan(Viec v)
        {
            if (!TayCam.ChayDuoc) { Game1.playSound("cancel"); return; }
            if (!TayCam.CoTayCam) { Game1.playSound("cancel"); this.Nhac = "Chưa thấy tay cầm. Hãy cắm hoặc nối Bluetooth trước."; return; }
            Game1.playSound("bigSelect");
            (this.DangGan, this.DaThaHet, this.NutDau, this.HetCho, this.Nhac) = (v, false, Nut.Khong, Environment.TickCount64 + ChoMs, "");
            TayCam.GiuNghe();
        }

        private void ThoiGan()
        {
            this.DangGan = null;
            TayCam.ThoiNghe();
        }

        public override void update(GameTime time)
        {
            base.update(time);
            if (this.DangGan is not { } v) return;
            TayCam.GiuNghe();
            Nut that = TayCam.That;
            if (!TayCam.CoTayCam || Environment.TickCount64 > this.HetCho) { this.ThoiGan(); this.Nhac = "Chưa đổi nút nào."; return; }
            if (!this.DaThaHet) { this.DaThaHet = that == Nut.Khong; return; }
            if (this.NutDau == Nut.Khong)
            {
                this.NutDau = BoDoiPhim.TatCa.OrderBy(n => !BoDoiPhim.LamNutGiu(n)).FirstOrDefault(n => (that & n) != 0);
                // nút không ghép được, hoặc màn menu: nhận ngay, khỏi đợi thả
                if (this.NutDau != Nut.Khong && (v.Lop == Lop.Menu || !BoDoiPhim.LamNutGiu(this.NutDau))) this.Nhan(v, new Gan(this.NutDau));
                return;
            }
            Nut hai = BoDoiPhim.TatCa.FirstOrDefault(n => n != this.NutDau && (that & n) != 0);
            if (hai != Nut.Khong) this.Nhan(v, new Gan(hai, this.NutDau));
            else if ((that & this.NutDau) == 0) this.Nhan(v, new Gan(this.NutDau));
        }

        private void Nhan(Viec v, Gan g)
        {
            this.ThoiGan();
            this.Dat(v, g);
        }

        public override void receiveKeyPress(Keys key)
        {
            if (this.DangGan != null)
            {
                if (key == Keys.Escape) { this.ThoiGan(); Game1.playSound("bigDeSelect"); }
                return;
            }
            if (this.ChonPhim >= 0 && !(Game1.options.gamepadControls && Game1.options.doesInputListContain(Game1.options.menuButton, key)) && key != Keys.Escape)
            {
                // gõ thẳng phím trên bàn phím cũng được; phím do tay cầm giả ra thì chỉ để đi trong bảng
                if (!Game1.options.gamepadControls && BangPhim.Contains(key)) { this.DatPhim(key); return; }
                base.receiveKeyPress(key);
                return;
            }
            if (this.ChonPhim >= 0) { this.DongBangPhim(); return; }
            base.receiveKeyPress(key);
        }

        // ===== Vẽ =====

        protected override void VeBang(SpriteBatch b, Rectangle r) => GiaoDien.CuaSo(b, r);
        protected override void VeNenMuc(SpriteBatch b, Rectangle r, bool tren) => GiaoDien.Hang(b, new Rectangle(r.X, r.Y, r.Width - 4, r.Height - 2), tren && !this.CoHop);

        protected override void VeTren(SpriteBatch b)
        {
            for (int i = 0; i < TenNhom.Length; i++)
            {
                Rectangle r = this.NutNhom(i);
                GiaoDien.Nut(b, r, GiaoDien.Cat(TenNhom[i], r.Width - 16));
                if (i == this.Nhom) b.Draw(Game1.staminaRect, new Rectangle(r.X + 12, r.Bottom - 12, r.Width - 24, 4), new Color(220, 60, 60));
            }
        }

        protected override void VeMuc(SpriteBatch b, int i, Rectangle r)
        {
            int y = r.Y + (r.Height - 2 - Game1.smallFont.LineSpacing) / 2 + 2, x = r.X + 24;
            if (this.Nhom == NhomTayCam)
            {
                CaiDatTayCam c = TayCam.CaiDat;
                (string ten, string gia) = i switch
                {
                    0 => ("Bỏ qua cần bị trôi", c.VungChet == 0 ? "Tắt" : c.VungChet + "%"),
                    1 => ("Đổi cần trái với cần phải", ""),
                    _ => ("Hình nút", TenHinh[(int)c.Hinh]),
                };
                if (i == 1) GiaoDien.Tich(b, r.Right - 64, r.Y + 15, c.DoiCan);
                int phai = r.Right - 28 - (int)Game1.smallFont.MeasureString(gia).X;
                GiaoDien.Chu(b, gia, phai, y, Color.DarkGreen);
                GiaoDien.Chu(b, GiaoDien.Cat(ten, (i == 1 ? r.Right - 72 : phai) - x - 12), x, y);
                return;
            }
            Viec v = ViecNhom[this.Nhom][i];
            int mod = SoMod(v), het = r.Right - 16 - 116;
            if (mod >= 0)
            {
                GiaoDien.Nut(b, OPhim(r), TenPhim(TayCam.CaiDat.PhimMod[mod]));
                het = OPhim(r).X;
            }
            Gan g = TayCam.Bang[v.Ma];
            GiaoDien.Chu(b, GiaoDien.Cat(v.Ten, het - x - 8), x, y, g.Trong ? GiaoDien.ChuPhu : Game1.textColor);
            VeGan(b, g, r.Right - 20, r.Y + (r.Height - 2) / 2);
        }

        /// <summary>Vẽ nút, canh mép phải. Tổ hợp vẽ hai nút với dấu cộng.</summary>
        private static void VeGan(SpriteBatch b, Gan g, int phai, int giua)
        {
            if (g.Trong) { GiaoDien.Chu(b, "Chưa có", phai - (int)Game1.smallFont.MeasureString("Chưa có").X, giua - Game1.smallFont.LineSpacing / 2 + 2, GiaoDien.ChuPhu); return; }
            int x = phai - HinhNutTayCam.Rong(g.Bam);
            HinhNutTayCam.Ve(b, g.Bam, x, giua);
            if (g.Giu == Nut.Khong) return;
            x -= 22;
            GiaoDien.Chu(b, "+", x + 4, giua - Game1.smallFont.LineSpacing / 2 + 2);
            HinhNutTayCam.Ve(b, g.Giu, x - HinhNutTayCam.Rong(g.Giu) - 2, giua);
        }

        protected override (string, Color, int) VeDuoi(SpriteBatch b)
        {
            Rectangle n = this.NutNintendo;
            GiaoDien.Nut(b, n, this.ChoIcon >= 30 ? "" : "Kiểu Nintendo");
            if (this.ChoIcon >= 30)      // đủ chỗ thì vẽ nút A của tay cầm Switch, ảnh ở ControllerMaps nên không dùng IconNut được
            {
                int x = n.Center.X - (36 + (int)Game1.smallFont.MeasureString("Kiểu Nintendo").X) / 2;
                b.Draw(Game1.controllerMaps, new Vector2(x, n.Center.Y - 14), new Rectangle(513 + 2 * 28, 260 + 2 * 288, 28, 28), Color.White);
                GiaoDien.Chu(b, "Kiểu Nintendo", x + 36, n.Center.Y - Game1.smallFont.LineSpacing / 2 + 2);
            }
            GiaoDien.Nut(b, this.NutVeGoc, "Về mặc định", IconNut.QuayLai);
            string s = this.Nhac != "" ? this.Nhac
                : !TayCam.CoTayCam ? "Chưa thấy tay cầm."
                : this.Nhom == NhomTayCam ? $"Giữ {HinhNutTayCam.Ten(Nut.Back)} và {HinhNutTayCam.Ten(Nut.Start)} 3 giây: về mặc định."
                : Game1.options.gamepadControls && TayCam.Bang["m.phai"] is { Trong: false } bo ? $"Chọn dòng để đổi nút, bấm {HinhNutTayCam.Ten(bo.Bam)} để bỏ." : "Chọn dòng để đổi nút, chuột phải để bỏ.";
            return (s, Game1.textColor, this.NutNintendo.X);
        }

        public override void draw(SpriteBatch b)
        {
            base.draw(b);
            if (this.DangGan == null && this.ChonPhim < 0) return;
            b.Draw(Game1.fadeToBlackRect, new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height), Color.Black * 0.6f);
            if (this.DangGan is { } v) this.VeHopGan(b, v);
            else this.VeHopPhim(b);
            this.drawMouse(b);
        }

        private void VeHopGan(SpriteBatch b, Viec v)
        {
            Rectangle h = this.HopGan;
            GiaoDien.CuaSo(b, h);
            int y = h.Y + 32;
            y += GiaoDien.ChuDai(b, Game1.dialogueFont, $"Bấm nút cho \"{v.Ten}\"", new Rectangle(h.X + 32, y, h.Width - 64, 2 * Game1.dialogueFont.LineSpacing), Game1.textColor, true) + 16;
            if (this.NutDau != Nut.Khong)
            {
                int rong = HinhNutTayCam.Rong(this.NutDau);
                HinhNutTayCam.Ve(b, this.NutDau, h.Center.X - rong - 6, y + 20);
                GiaoDien.Chu(b, "+ ...", h.Center.X + 2, y + 6);
            }
            int con = (int)Math.Max(0, (this.HetCho - Environment.TickCount64 + 999) / 1000);
            string goi = v.Lop == Lop.Choi ? $"Giữ {string.Join(", ", new[] { Nut.LB, Nut.RB, Nut.LT, Nut.RT }.Select(HinhNutTayCam.Ten))} rồi bấm thêm một nút để ghép hai nút. " : "";
            GiaoDien.ChuDai(b, Game1.smallFont, goi + $"Tự hủy sau {con} giây.", new Rectangle(h.X + 32, h.Bottom - 32 - 2 * Game1.smallFont.LineSpacing, h.Width - 64, 2 * Game1.smallFont.LineSpacing), GiaoDien.ChuPhu, true);
        }

        private void VeHopPhim(SpriteBatch b)
        {
            Rectangle h = this.HopPhim;
            GiaoDien.CuaSo(b, h);
            GiaoDien.ChuDai(b, Game1.smallFont, "Mod đang dùng phím nào trên bàn phím?", new Rectangle(h.X + 24, h.Y + 30, h.Width - 48, Game1.smallFont.LineSpacing), Game1.textColor, true);
            for (int i = 0; i < BangPhim.Length; i++)
            {
                Rectangle o = this.ONhoPhim(i);
                GiaoDien.Nut(b, new Rectangle(o.X + 2, o.Y + 2, o.Width - 4, o.Height - 4), TenPhim(BangPhim[i]));
            }
        }
    }

    /// <summary>Hình nút tay cầm lấy từ LooseSprites/ControllerMaps của game. Nút vai, cò, cần gạt game không có hình riêng nên vẽ phím chữ cùng màu.</summary>
    internal static class HinhNutTayCam
    {
        private const int Co = 42;      // hình gốc 28 điểm, phóng 1.5 lần
        private static readonly Color Vien = new(20, 20, 20), Than = new(87, 87, 87), Sang = new(200, 200, 200);

        /// <summary>Tên nút để nhắc trong câu, theo đúng loại tay cầm đang vẽ.</summary>
        public static string Ten(Nut n) => (n, TayCam.HinhDangDung()) switch
        {
            (Nut.A, HinhNut.PlayStation) => "X", (Nut.B, HinhNut.PlayStation) => "Tròn", (Nut.X, HinhNut.PlayStation) => "Vuông", (Nut.Y, HinhNut.PlayStation) => "Tam giác",
            (Nut.Back, HinhNut.PlayStation) => "Share", (Nut.Start, HinhNut.PlayStation) => "Options", (Nut.Back, HinhNut.Switch) => "nút trừ", (Nut.Start, HinhNut.Switch) => "nút cộng",
            (Nut.Len, _) => "Lên", (Nut.Xuong, _) => "Xuống", (Nut.Trai, _) => "Trái", (Nut.Phai, _) => "Phải", _ => Chu(n),
        };

        private static string Chu(Nut n) => (n, TayCam.HinhDangDung()) switch
        {
            (Nut.LB, HinhNut.PlayStation) => "L1", (Nut.RB, HinhNut.PlayStation) => "R1", (Nut.LT, HinhNut.PlayStation) => "L2", (Nut.RT, HinhNut.PlayStation) => "R2",
            (Nut.LS, HinhNut.PlayStation) => "L3", (Nut.RS, HinhNut.PlayStation) => "R3",
            (Nut.LB, HinhNut.Switch) => "L", (Nut.RB, HinhNut.Switch) => "R", (Nut.LT, HinhNut.Switch) => "ZL", (Nut.RT, HinhNut.Switch) => "ZR",
            _ => n.ToString(),
        };

        /// <summary>Vị trí hình trong hàng nút to của game, -1 nếu game không có hình.</summary>
        private static int O(Nut n)
        {
            bool sw = TayCam.HinhDangDung() == HinhNut.Switch;     // hàng Switch xếp Y B A X
            return n switch { Nut.X => sw ? 3 : 0, Nut.A => sw ? 2 : 1, Nut.B => sw ? 1 : 2, Nut.Y => sw ? 0 : 3, Nut.Back => 4, Nut.Start => 5, _ => -1 };
        }

        private static bool Huong(Nut n) => n is Nut.Len or Nut.Xuong or Nut.Trai or Nut.Phai;

        public static int Rong(Nut n) => O(n) >= 0 || Huong(n) ? Co : Math.Max(Co, (int)Game1.smallFont.MeasureString(Chu(n)).X + 20);

        public static void Ve(SpriteBatch b, Nut n, int x, int giua)
        {
            int y = giua - Co / 2;
            if (O(n) is >= 0 and var o)
            {
                int hang = TayCam.HinhDangDung() switch { HinhNut.PlayStation => 1, HinhNut.Switch => 2, _ => 0 };
                b.Draw(Game1.controllerMaps, new Vector2(x, y), new Rectangle(513 + o * 28, 260 + hang * 288, 28, 28), Color.White, 0f, Vector2.Zero, Co / 28f, SpriteEffects.None, 1f);
                return;
            }
            int rong = Rong(n);
            void Khoi(int le, Color mau)
            {
                b.Draw(Game1.staminaRect, new Rectangle(x + le + 4, y + le, rong - 2 * le - 8, Co - 2 * le), mau);
                b.Draw(Game1.staminaRect, new Rectangle(x + le, y + le + 4, rong - 2 * le, Co - 2 * le - 8), mau);
            }
            Khoi(0, Vien);
            Khoi(3, Than);
            if (Huong(n))
            {
                Rectangle nguon = n switch { Nut.Len => new(421, 459, 11, 12), Nut.Xuong => new(421, 472, 11, 12), Nut.Trai => new(352, 495, 12, 11), _ => new(365, 495, 12, 11) };
                b.Draw(Game1.mouseCursors, new Vector2(x + Co / 2, giua), nguon, Color.White, 0f, new Vector2(nguon.Width / 2f, nguon.Height / 2f), 2f, SpriteEffects.None, 1f);
                return;
            }
            Vector2 c = Game1.smallFont.MeasureString(Chu(n));
            b.DrawString(Game1.smallFont, Chu(n), new Vector2(x + (rong - (int)c.X) / 2, giua - (int)c.Y / 2 + 2), Sang);
        }
    }
}

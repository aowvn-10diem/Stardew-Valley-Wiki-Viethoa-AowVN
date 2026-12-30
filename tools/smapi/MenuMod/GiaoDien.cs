#nullable enable
using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;

namespace AowVN.MenuMod
{
    /// <summary>
    /// Các mảnh giao diện lấy thẳng từ ảnh của game (LooseSprites/Cursors, TitleButtons), nên luôn cùng nét với cửa hàng, sổ nhiệm vụ và màn chọn ván,
    /// kể cả khi người chơi cài mod đổi giao diện. Không kèm ảnh nào của game trong mod.
    /// </summary>
    internal static class GiaoDien
    {
        public static readonly Color ChuPhu = Game1.textColor * 0.75f;

        /// <summary>Bảng gỗ to: nền của cửa hàng, sổ nhiệm vụ, màn chọn ván.</summary>
        public static void Bang(SpriteBatch b, Rectangle r) =>
            IClickableMenu.drawTextureBox(b, Game1.mouseCursors, new Rectangle(384, 373, 18, 18), r.X, r.Y, r.Width, r.Height, Color.White, 4f);

#if ANDROID
        private static readonly string[] DongGhiCong = { "SMAPI bởi NRTnarathip", "Tối ưu độc quyền AowVN" };
        private const int LeGhiCong = 24;
#else
        private static readonly string[] DongGhiCong = { "SMAPI tối ưu độc quyền AowVN" };
        private const int LeGhiCong = 72;       // chừa nút tắt nhạc, bản Android không có nút này
#endif

        /// <summary>Dòng ghi công ở màn hình chính, nằm góc trên bên trái: góc dưới thì chữ đè lên nút Chơi mới ở màn hẹp.</summary>
        public static void GhiCong(SpriteBatch b)
        {
            SpriteFont f = Game1.smallFont;
            for (int i = 0; i < DongGhiCong.Length; i++)
            {
                string s = Loc(f, DongGhiCong[i]);
                var cho = new Vector2(TrangMod.Khuyet + LeGhiCong, 16 + i * f.LineSpacing);
                foreach (Point p in new Point[] { new(-2, 0), new(2, 0), new(0, -2), new(0, 2) })
                    b.DrawString(f, s, cho + p.ToVector2(), new Color(68, 18, 28));
                b.DrawString(f, s, cho, i == DongGhiCong.Length - 1 ? new Color(255, 214, 90) : Color.White);
            }
        }

        /// <summary>Cửa sổ gỗ có mấu ở bốn góc, như túi đồ. Game vẽ khung này bằng drawDialogueBox nhưng chừa trống phía trên, nên ghép lại từ cùng tấm ảnh.</summary>
        public static void CuaSo(SpriteBatch b, Rectangle r)
        {
            Texture2D t = Game1.menuTexture;
            b.Draw(t, new Rectangle(r.X + 8, r.Y + 8, r.Width - 16, r.Height - 16), new Rectangle(64, 128, 64, 64), Color.White);
            int[] nguon = { 0, 128, 192 };
            for (int i = 0; i < 9; i++)
            {
                if (i == 4) continue;
                int c = i % 3, h = i / 3;       // mép ngoài của mỗi ô có 16 điểm trống
                b.Draw(t, new Rectangle(c == 0 ? r.X - 16 : c == 1 ? r.X + 48 : r.Right - 48, h == 0 ? r.Y - 16 : h == 1 ? r.Y + 48 : r.Bottom - 48, c == 1 ? r.Width - 96 : 64, h == 1 ? r.Height - 96 : 64),
                    new Rectangle(nguon[c], nguon[h], 64, 64), Color.White);
            }
        }

        /// <summary>Ô trong túi đồ, ô đang chọn có viền đỏ như thanh công cụ.</summary>
        public static void ODo(SpriteBatch b, int x, int y, bool chon)
        {
            b.Draw(Game1.menuTexture, new Vector2(x, y), new Rectangle(128, 128, 64, 64), Color.White);
            if (chon) b.Draw(Game1.menuTexture, new Vector2(x, y), new Rectangle(0, 896, 64, 64), Color.White);
        }

        /// <summary>Chữ xuống dòng theo bề ngang, quá số dòng thì cắt ở dòng cuối. Trả về chiều cao đã vẽ.</summary>
        public static int ChuDai(SpriteBatch b, SpriteFont f, string s, Rectangle r, Color mau, bool giua = false)
        {
            int cao = f.LineSpacing, dong = Math.Max(1, r.Height / cao);
            string[] cau = Game1.parseText(Loc(f, s), f, r.Width).Split('\n', dong);
            for (int i = 0; i < cau.Length; i++)
            {
                string d = Cat(f, cau[i].Trim(), r.Width + 8);
                Utility.drawTextWithShadow(b, d, f, new Vector2(giua ? r.X + (r.Width - (int)f.MeasureString(d).X) / 2 : r.X, r.Y + i * cao), mau);
            }
            return cau.Length * cao;
        }

        /// <summary>Một hàng, như hàng món đồ trong cửa hàng: rê chuột vào thì sáng lên.</summary>
        public static void Hang(SpriteBatch b, Rectangle r, bool tren) =>
            IClickableMenu.drawTextureBox(b, Game1.mouseCursors, new Rectangle(384, 396, 15, 15), r.X, r.Y, r.Width, r.Height, tren ? Color.Wheat : Color.White, 4f, false);

        /// <summary>Ô để hình món đồ.</summary>
        public static void O(SpriteBatch b, int x, int y) =>
            b.Draw(Game1.mouseCursors, new Vector2(x, y), new Rectangle(296, 363, 18, 18), Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, 1f);

        /// <summary>Hình món đồ trong game, theo số ở Maps/springobjects.</summary>
        public static void Do(SpriteBatch b, int so, int x, int y, float mo = 1f, float to = 4f, bool bong = false) =>
            b.Draw(Game1.objectSpriteSheet, new Vector2(x, y), Game1.getSourceRectForStandardTileSheet(Game1.objectSpriteSheet, so, 16, 16), (bong ? Color.Black : Color.White) * mo, 0f, Vector2.Zero, to, SpriteEffects.None, 1f);

        /// <summary>Gà trắng, logo của AowVN.</summary>
        public static void Ga(SpriteBatch b, int x, int y, float mo = 1f, bool bong = false) =>
            b.Draw(Game1.content.Load<Texture2D>("Animals\\White Chicken"), new Vector2(x, y), new Rectangle(0, 0, 16, 16), (bong ? Color.Black : Color.White) * mo, 0f, Vector2.Zero, 4f, SpriteEffects.None, 1f);

        public static void Sao(SpriteBatch b, int x, int y, bool tim) =>
            b.Draw(Game1.mouseCursors, new Vector2(x, y), tim ? new Rectangle(346, 392, 8, 8) : new Rectangle(346, 400, 8, 8), Color.White, 0f, Vector2.Zero, 3f, SpriteEffects.None, 1f);

        /// <summary>Dấu chấm than vàng, như lúc có nhiệm vụ mới.</summary>
        public static void ChamThan(SpriteBatch b, int x, int y) =>
            b.Draw(Game1.mouseCursors, new Vector2(x, y), new Rectangle(403, 496, 5, 14), Color.White, 0f, Vector2.Zero, 3f, SpriteEffects.None, 1f);

        public static void Tich(SpriteBatch b, int x, int y, bool co, float mo = 1f) =>
            b.Draw(Game1.mouseCursors, new Vector2(x, y), new Rectangle(co ? 236 : 227, 425, 9, 9), Color.White * mo, 0f, Vector2.Zero, 4f, SpriteEffects.None, 1f);

        /// <summary>Nút gỗ, icon của game đứng trước chữ. Nút hẹp quá thì icon nhỏ lại, vẫn không vừa thì chỉ còn chữ.</summary>
        public static void Nut(SpriteBatch b, Rectangle c, string chu, IconNut? icon = null)
        {
            bool tren = c.Contains(Game1.getMouseX(), Game1.getMouseY());
            IClickableMenu.drawTextureBox(b, Game1.mouseCursors, new Rectangle(432, 439, 9, 9), c.X, c.Y, c.Width, c.Height, tren ? Color.Wheat : Color.White, 4f, false);
            Vector2 co = Game1.smallFont.MeasureString(chu);
            int x = c.Center.X - (int)co.X / 2;
            if (icon is { } hinh)
            {
                int to = Math.Min(3, (c.Height - (chu == "" ? 8 : 16)) / hinh.O.Height);
                while (to > 1 && hinh.O.Width * to + 8 + (int)co.X > c.Width - 12) to--;
                if (to > 1)
                {
                    int rong = hinh.O.Width * to + 8;
                    x -= rong / 2;
                    b.Draw(hinh.Tam2 ? Game1.mouseCursors2 : Game1.mouseCursors, new Vector2(x, c.Center.Y - hinh.O.Height * to / 2), hinh.O, Color.White, 0f, Vector2.Zero, to, SpriteEffects.None, 1f);
                    x += rong;
                }
            }
            Chu(b, chu, x, c.Center.Y - (int)co.Y / 2 + 2);
        }

        public static void Chu(SpriteBatch b, string s, int x, int y, Color? mau = null) =>
            Utility.drawTextWithShadow(b, s, Game1.smallFont, new Vector2(x, y), mau ?? Game1.textColor);

        /// <summary>Tên màn trên cuộn giấy, như sổ nhiệm vụ. Tự vẽ thay vì gọi SpriteText, vì phông đậm trong SpriteText của bản Việt hóa không có chữ có dấu.</summary>
        public static void CuonGiay(SpriteBatch b, string s, int giua, int y)
        {
            int rong = (int)Game1.dialogueFont.MeasureString(s).X, x = giua - rong / 2;
            b.Draw(Game1.mouseCursors, new Vector2(x - 48, y - 12), new Rectangle(325, 318, 12, 18), Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, 0.87f);
            b.Draw(Game1.mouseCursors, new Vector2(x, y - 12), new Rectangle(337, 318, 1, 18), Color.White, 0f, Vector2.Zero, new Vector2(rong, 4f), SpriteEffects.None, 0.87f);
            b.Draw(Game1.mouseCursors, new Vector2(x + rong, y - 12), new Rectangle(338, 318, 12, 18), Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, 0.87f);
            Utility.drawTextWithShadow(b, s, Game1.dialogueFont, new Vector2(x, y), Game1.textColor);
        }

        /// <summary>Thanh tiến độ của sổ nhiệm vụ.</summary>
        public static void TienDo(SpriteBatch b, Rectangle r, double phan)
        {
            Texture2D t = Game1.mouseCursors2;
            b.Draw(t, new Rectangle(r.X, r.Y, 20, 48), new Rectangle(0, 224, 5, 12), Color.White);
            b.Draw(t, new Rectangle(r.X + 20, r.Y, r.Width - 40, 48), new Rectangle(5, 224, 37, 12), Color.White);
            b.Draw(t, new Rectangle(r.Right - 20, r.Y, 20, 48), new Rectangle(42, 224, 5, 12), Color.White);
            int rong = (int)((r.Width - 24) * Math.Clamp(phan, 0, 1)) / 4 * 4;
            if (rong < 8) return;
            b.Draw(Game1.staminaRect, new Rectangle(r.X + 12, r.Y + 12, rong - 4, 24), Color.LimeGreen);
            b.Draw(Game1.staminaRect, new Rectangle(r.X + 8 + rong, r.Y + 12, 4, 24), Color.Green);
        }

        private static readonly string[] ChuMod =
        {
            "X...X..XXX..XXXX.",
            "XX.XX.XXXXX.XXXXX",
            "XXXXX.XX.XX.XX.XX",
            "X.X.X.XX.XX.XX.XX",
            "X...X.XX.XX.XX.XX",
            "X...X.XXXXX.XXXXX",
            "X...X..XXX..XXXX.",
        };

        /// <summary>Biển gỗ MOD ở màn hình chính. Khung là khung nút ngôn ngữ của game, chữ kẻ cùng màu phấn đỏ, có chú Junimo đứng trên.</summary>
        /// <param name="r">Khung 27 x 25 điểm ảnh, phóng to số nguyên lần.</param>
        public static void Bien(SpriteBatch b, Texture2D nutChinh, Rectangle r, bool tren)
        {
            int to = r.Width / 27, lech = tren ? 27 : 0;
            void Diem(int x, int y, int w, int h, int nx, int ny) =>
                b.Draw(nutChinh, new Rectangle(r.X + x * to, r.Y + y * to, w * to, h * to), new Rectangle(nx + lech, ny, 1, 1), Color.White);
            int nhay = tren ? (int)Math.Abs(Math.Sin(Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 150) * 4) : 0;
            b.Draw(nutChinh, new Rectangle(r.X + 6 * to, r.Y - (13 + nhay) * to, 14 * to, 15 * to), new Rectangle(265, 465, 14, 15), Color.White);
            b.Draw(nutChinh, r, new Rectangle(52 + lech, 458, 27, 25), Color.White);
            Diem(6, 6, 14, 14, 60, 464);        // xóa bong bóng thoại trên nút gốc bằng màu nền của chính nó
            for (int y = 0; y < ChuMod.Length; y++)
                for (int x = 0; x < ChuMod[y].Length; x++)
                    if (ChuMod[y][x] == 'X')
                        b.Draw(nutChinh, new Rectangle(r.X + (5 + x) * to, r.Y + (9 + y) * to, to, to), new Rectangle(16, tren ? 263 : 204, 1, 1), Color.White);
        }

        /// <summary>Bỏ ký tự phông không có (tên mod trên mạng có đủ loại, đo hay vẽ đều văng) và cắt cho vừa.</summary>
        public static string Cat(string s, int rong) => Cat(Game1.smallFont, s, rong);

        public static string Cat(SpriteFont f, string s, int rong)
        {
            s = Loc(f, s);
            if (f.MeasureString(s).X <= rong)
                return s;
            while (s.Length > 1 && f.MeasureString(s + "...").X > rong)
                s = s[..^1];
            return s.TrimEnd() + "...";
        }

        public static string Loc(SpriteFont f, string s) => string.Concat(s.Replace('\n', ' ').Where(c => f.Characters.Contains(c)));
    }

    /// <summary>Icon có sẵn trong ảnh của game, dùng cho nút.</summary>
    /// <param name="O">Chỗ của icon trong LooseSprites/Cursors.</param>
    /// <param name="Tam2">Nằm ở Cursors2 thay vì Cursors.</param>
    internal readonly record struct IconNut(Rectangle O, bool Tam2 = false)
    {
        public static readonly IconNut
            Them = new(new(1, 412, 14, 12)),
            Tai = new(new(421, 472, 11, 12)),
            Toi = new(new(365, 495, 12, 11)),
            Tim = new(new(80, 0, 13, 13)),
            Sao = new(new(346, 400, 8, 8)),
            Dan = new(new(274, 284, 16, 16)),
            Chay = new(new(175, 379, 16, 15)),
            Thoi = new(new(269, 471, 14, 14)),
            Xoa = new(new(564, 102, 18, 26)),       // thùng rác trong túi đồ
            ChinhSua = new(new(48, 208, 16, 16), true),
            QuayLai = new(new(67, 243, 9, 10), true);
    }

    /// <summary>Hộp hỏi khung gỗ với nút OK và nút cấm, như lúc game hỏi có chắc không.</summary>
    internal sealed class HopHoi
    {
        private readonly string ChuGoc;
        private readonly Action LamDi;
        private string Chu = "";
        private Rectangle Khung, Co, Khong;
        public bool Xong { get; private set; }
        /// <summary>Hai nút cho tay cầm, nút Không trước để lỡ bấm liền cũng không sao.</summary>
        public Rectangle[] Diem => new[] { this.Khong, this.Co };

        public HopHoi(string chu, Action lamDi)
        {
            this.ChuGoc = GiaoDien.Loc(Game1.dialogueFont, chu);
            this.LamDi = lamDi;
            this.XepCho();
        }

        /// <summary>Tính chỗ theo cỡ màn hình hiện tại, gọi lại mỗi khi màn hình đổi cỡ.</summary>
        public void XepCho()
        {
            int rong = Math.Min(860, Game1.uiViewport.Width - 48);
            this.Chu = Game1.parseText(this.ChuGoc, Game1.dialogueFont, rong - 112);
            int cao = IClickableMenu.spaceToClearTopBorder + 24 + (int)Game1.dialogueFont.MeasureString(this.Chu).Y + 24 + 64 + 52;
            // drawDialogueBox chừa trống khoảng 64 điểm phía trên khung
            this.Khung = new Rectangle((Game1.uiViewport.Width - rong) / 2, (Game1.uiViewport.Height - cao) / 2 - 32, rong, cao);
            this.Khong = new Rectangle(this.Khung.Right - 56 - 64, this.Khung.Bottom - 48 - 64, 64, 64);
            this.Co = new Rectangle(this.Khong.X - 80, this.Khong.Y, 64, 64);
        }

        public void Bam(int x, int y)
        {
            if (this.Co.Contains(x, y)) this.Tra(true);
            else if (this.Khong.Contains(x, y)) this.Tra(false);
        }

        public void Phim(Keys k)
        {
            if (k is Keys.Y or Keys.Enter) this.Tra(true);
            else if (k is Keys.N or Keys.Escape) this.Tra(false);
        }

        private void Tra(bool co)
        {
            this.Xong = true;
            Game1.playSound(co ? "smallSelect" : "bigDeSelect");
            if (co) this.LamDi();
        }

        public void VeHop(SpriteBatch b)
        {
            b.Draw(Game1.fadeToBlackRect, new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height), Color.Black * 0.5f);
            Game1.drawDialogueBox(this.Khung.X, this.Khung.Y, this.Khung.Width, this.Khung.Height, false, true);
            Utility.drawTextWithShadow(b, this.Chu, Game1.dialogueFont, new Vector2(this.Khung.X + 56, this.Khung.Y + IClickableMenu.spaceToClearTopBorder + 24), Game1.textColor);
            NutTron(b, this.Co, 46);
            NutTron(b, this.Khong, 47);
        }

        private static void NutTron(SpriteBatch b, Rectangle r, int so)
        {
            float to = r.Contains(Game1.getMouseX(), Game1.getMouseY()) ? 1.1f : 1f;
            b.Draw(Game1.mouseCursors, new Vector2(r.Center.X, r.Center.Y), Game1.getSourceRectForStandardTileSheet(Game1.mouseCursors, so), Color.White, 0f, new Vector2(32, 32), to, SpriteEffects.None, 1f);
        }
    }

    /// <summary>
    /// Khung chung của các màn trong menu MOD: cuộn giấy tên màn, thẻ chuyển màn như sổ tay trong ván, danh sách kiểu cửa hàng, thanh cuộn kéo được, hộp hỏi.
    /// </summary>
    internal abstract partial class TrangMod : IClickableMenu
    {
        protected const int CaoDong = 88;
#if ANDROID
        private const int CoMui = 88;       // nút cuộn to, dễ chạm
        internal static int Khuyet => Game1.xEdge;       // phần màn hình bị khuyết hoặc bo góc, game tự đo
#elif IOS
        private const int CoMui = 44;
        internal static int Khuyet => Game1.uiViewport.Width > Game1.uiViewport.Height * 2 ? Game1.uiViewport.Width * 6 / 100 : 0;     // chỉ iPhone tai thỏ mới dài hơn 2:1
#else
        private const int CoMui = 44;
        internal const int Khuyet = 0;
#endif
        protected int Dau;
        protected string Nhac = "";
        protected int SoDong { get; private set; }
        /// <summary>Danh sách một cột, hay túi đồ nhiều cột.</summary>
        protected virtual int SoCot => 1;
        protected virtual int CaoO => CaoDong;
        protected virtual int RongNhat => 1080;
        /// <summary>Vùng của danh sách, nằm giữa ô tìm và các nút dưới.</summary>
        protected virtual Rectangle VungDs => this.Giua(16);
        protected Rectangle Giua(int le) => new(this.xPositionOnScreen + le, this.yPositionOnScreen + 84, this.width - 2 * le, this.height - 84 - 80 - (this.HaiHang ? 40 : 0));
        protected HopHoi? Hoi;
        private bool DangKeo;
        private int DongChuot = -1;
        private ClickableTextureComponent Len = null!, Xuong = null!;
        private Rectangle Ranh;         // đường chạy của thanh cuộn
        protected bool HaiHang;         // màn hẹp: câu báo nằm riêng một hàng trên các nút
        private Point Man;              // cỡ màn hình lúc xếp chỗ

        protected TrangMod() : base(0, 0, 0, 0, showUpperRightCloseButton: false) => this.XepCho();

        /// <summary>
        /// Tính chỗ cho mọi thứ theo cỡ màn hình hiện tại: điện thoại ngang, máy tính bảng, cửa sổ dọc. Gọi lại mỗi khi màn hình xoay hay đổi cỡ,
        /// chữ đang tìm, mod đang tải và hộp đang hỏi vẫn giữ nguyên.
        /// </summary>
        protected virtual void XepCho()
        {
            int man = Game1.uiViewport.Width, dung = Game1.uiViewport.Height;
            bool doc = dung > man, oManChinh = Game1.activeClickableMenu is TitleMenu;
            this.Man = new Point(man, dung);
            if (doc && oManChinh) dung -= 112;      // màn dọc còn thừa chiều cao: nhường hẳn hàng dưới cho nút QUAY LẠI
            int trai = 16 + Khuyet, phai = CoMui + 28 + Khuyet;     // bên phải còn thanh cuộn
            int cao = Math.Min(dung - 32, doc ? 1400 : 900);
            this.width = Math.Min(this.RongNhat, man - trai - phai);
            this.height = cao - 80;     // 80: cuộn giấy phía trên bảng
            this.xPositionOnScreen = Math.Min((man - this.width) / 2, man - phai - this.width);
            this.yPositionOnScreen = (dung - cao) / 2 + 80;
            this.HaiHang = this.PhaiDuoi - this.RongNut - this.xPositionOnScreen - 48 < 250;
            this.SoDong = Math.Max(1, this.VungDs.Height / this.CaoO);
            this.DangKeo = false;
            this.Hoi?.XepCho();

            int x = this.xPositionOnScreen + this.width + 8, cm = 12 * CoMui / 11;
            float co = CoMui / 11f;
            int duoi = this.yPositionOnScreen + this.height - cm - 8;
            if (oManChinh)      // tránh nút QUAY LẠI mà game luôn vẽ đè lên góc phải
                duoi = Math.Min(duoi, Game1.uiViewport.Height - 116 - cm);
            this.upperRightCloseButton = new ClickableTextureComponent(new Rectangle(x - 28, this.yPositionOnScreen - cm + 12, (int)(12 * co), (int)(12 * co)), Game1.mouseCursors, new Rectangle(337, 494, 12, 12), co);
            this.Len = new ClickableTextureComponent(new Rectangle(x, this.yPositionOnScreen + 84, CoMui, cm), Game1.mouseCursors, new Rectangle(421, 459, 11, 12), co);
            this.Xuong = new ClickableTextureComponent(new Rectangle(x, duoi, CoMui, cm), Game1.mouseCursors, new Rectangle(421, 472, 11, 12), co);
            this.Ranh = new Rectangle(x + (CoMui - 24) / 2, this.Len.bounds.Bottom + 4, 24, duoi - this.Len.bounds.Bottom - 8);
        }

        /// <summary>Game báo đổi cỡ. Không gọi bản gốc, vì bản gốc chỉ dời khung mà không tính lại.</summary>
        public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds) => this.XepLai();

        private void XepLai()
        {
            this.XepCho();
            this.Dau = Math.Clamp(this.Dau, 0, this.CuoiCung) / this.SoCot * this.SoCot;
        }

        public override void update(GameTime time)
        {
            base.update(time);
            this.DatChoDau();
            // đổi cỡ giao diện trong Cài đặt thì game không báo cho menu con
            if (this.Man != new Point(Game1.uiViewport.Width, Game1.uiViewport.Height)) this.XepLai();
        }

        protected abstract string TieuDe { get; }
        protected abstract int SoMuc { get; }
        /// <summary>Thẻ đang mở: 0 là mod đã cài, 1 là tải mod, 2 là phím tay cầm, 3 là tra cứu wiki.</summary>
        protected abstract int The { get; }
        protected abstract void MoThe(int i);
        /// <summary>Có các thẻ chuyển màn không. Mở chồng lên menu khác của game thì không, để khỏi làm mất menu đó.</summary>
        protected virtual bool CoThe => true;
        protected abstract void VeTren(SpriteBatch b);
        protected abstract void VeMuc(SpriteBatch b, int i, Rectangle r);
        protected virtual void VeBang(SpriteBatch b, Rectangle r) => GiaoDien.Bang(b, r);
        protected virtual void VeNenMuc(SpriteBatch b, Rectangle r, bool tren) => GiaoDien.Hang(b, r, tren);
        /// <summary>Vẽ các nút dưới, trả về câu báo và mép phải còn trống cho câu đó.</summary>
        protected abstract (string Chu, Color Mau, int Phai) VeDuoi(SpriteBatch b);
        /// <summary>Bề ngang của các nút dưới, để biết còn chỗ cho câu báo cùng hàng không.</summary>
        protected abstract int RongNut { get; }
        protected abstract void Bam(int x, int y);
        protected abstract void Lui();
        protected abstract void Bo();
        /// <summary>Chữ hiện khi danh sách trống.</summary>
        protected virtual string Trong => "";
        /// <summary>Ô chú thích khi rê chuột vào hàng, null thì thôi.</summary>
        protected virtual (string Ten, string Chu)? ChuThich(int i) => null;
        /// <summary>Tên các hình (HinhWiki) nằm bên trái ô chú thích, rỗng thì ô chỉ có chữ.</summary>
        protected virtual string[] HinhChuThich(int i) => Array.Empty<string>();

        private static void VeChuThichHinh(SpriteBatch b, string ten, string chu, string[] hinh, int cx, int cy)
        {
            int trai = 20 + hinh.Length * 60 + 8, rong = Math.Clamp(Game1.uiViewport.Width - trai - 60, 160, 480);
            ten = GiaoDien.Cat(Game1.dialogueFont, ten, rong);
            chu = Game1.parseText(GiaoDien.Loc(Game1.smallFont, chu), Game1.smallFont, rong);
            Vector2 a = Game1.dialogueFont.MeasureString(ten), c = Game1.smallFont.MeasureString(chu);
            int w = trai + (int)Math.Max(a.X, c.X) + 24, h = Math.Max(96, (int)(a.Y + c.Y)) + 36;
            int x = Math.Max(0, Math.Min(cx + 32, Game1.uiViewport.Width - w)), y = Math.Max(0, Math.Min(cy + 32, Game1.uiViewport.Height - h));
            drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), x, y, w, h, Color.White);
            for (int i = 0; i < hinh.Length; i++) Wiki.HinhWiki.Ve(b, hinh[i], new Rectangle(x + 20 + i * 60, y + (h - 96) / 2, 56, 96));
            Utility.drawTextWithShadow(b, ten, Game1.dialogueFont, new Vector2(x + trai, y + 18), Game1.textColor);
            Utility.drawTextWithShadow(b, chu, Game1.smallFont, new Vector2(x + trai, y + 18 + a.Y), Game1.textColor);
        }

        protected virtual Rectangle Dong(int i) => new(this.VungDs.X, this.VungDs.Y + i * CaoDong, this.VungDs.Width, CaoDong);
        /// <summary>Phần nới thêm của mỗi nút để có chỗ cho icon. Cửa sổ hẹp thì không nới, icon tự nhỏ lại.</summary>
        protected int ChoIcon => Math.Clamp((this.width - 700) / 4, 0, 36);

        protected static Rectangle NutDong(Rectangle r, int rong) => new(r.Right - 16 - rong, r.Y + 14, rong, r.Height - 28);
        protected int YDuoi => this.yPositionOnScreen + this.height - 76;
        /// <summary>Mép phải của hàng nút dưới. Ở màn hình chính phải chừa chỗ cho nút QUAY LẠI.</summary>
        protected int PhaiDuoi
        {
            get
            {
                int p = this.xPositionOnScreen + this.width - 24;
                return Game1.activeClickableMenu is TitleMenu && this.yPositionOnScreen + this.height > Game1.uiViewport.Height - 112 ? Math.Min(p, Game1.uiViewport.Width - 260) : p;
            }
        }
        /// <summary>Mỗi hàng là một thứ để bấm. Trang chữ thì không, rê chuột qua khỏi kêu.</summary>
        protected virtual bool HangBamDuoc => true;
        /// <summary>Hàng trong danh sách tại điểm này, -1 nếu không có.</summary>
        protected int MucTai(int x, int y)
        {
            for (int i = 0; i < this.SoDong * this.SoCot && this.Dau + i < this.SoMuc; i++)
                if (this.Dong(i).Contains(x, y)) return this.Dau + i;
            return -1;
        }

        private Rectangle NutThe(int i) => this.CoThe ? new(this.xPositionOnScreen + 24 + i * 68, this.yPositionOnScreen - 60 + (this.The == i ? 8 : 0), 64, 64) : Rectangle.Empty;
#if IOS
        private static readonly string[] TenThe = { "Mod đã cài", "Tải mod", "Phím tay cầm", "Tra cứu wiki", "Điều khiển cảm ứng" };
#else
        private static readonly string[] TenThe = { "Mod đã cài", "Tải mod", "Phím tay cầm", "Tra cứu wiki" };
#endif

        protected int CuoiCung => Math.Max(0, (this.SoMuc + this.SoCot - 1) / this.SoCot - this.SoDong) * this.SoCot;
        private Rectangle NutKeo => new(this.Ranh.X, this.Ranh.Y + (this.CuoiCung == 0 ? 0 : (this.Ranh.Height - 40) * Math.Min(this.Dau, this.CuoiCung) / this.CuoiCung), 24, 40);

        /// <summary>Số mục trôi qua mỗi lần lăn chuột hay bấm mũi tên.</summary>
        protected virtual int BuocCuon => this.SoCot;

        protected void DenDong(int n, bool tieng = true)
        {
            n = Math.Clamp(n, 0, this.CuoiCung) / this.SoCot * this.SoCot;
            if (n == this.Dau) return;
            this.Dau = n;
            if (tieng) Game1.playSound("shiny4");
        }

        public override void receiveScrollWheelAction(int direction)
        {
            if (this.Hoi == null) this.DenDong(this.Dau + (direction > 0 ? -this.BuocCuon : this.BuocCuon));
        }

        public override void leftClickHeld(int x, int y)
        {
            if (this.DangKeo)
                this.DenDong((int)Math.Round((y - this.Ranh.Y - 20) / (double)Math.Max(1, this.Ranh.Height - 40) * this.CuoiCung + this.SoCot / 2.0));
        }

        public override void releaseLeftClick(int x, int y) => this.DangKeo = false;

        public override void receiveLeftClick(int x, int y, bool playSound = true)
        {
            if (this.Hoi is { } h)
            {
                h.Bam(x, y);
                if (h.Xong && this.Hoi == h) this.Hoi = null;
                return;
            }
            if (this.upperRightCloseButton.containsPoint(x, y)) { this.DongMenu(); return; }
            if (this.Len.containsPoint(x, y)) { this.DenDong(this.Dau - this.BuocCuon); return; }
            if (this.Xuong.containsPoint(x, y)) { this.DenDong(this.Dau + this.BuocCuon); return; }
            if (this.CuoiCung > 0 && new Rectangle(this.Ranh.X - 10, this.Ranh.Y, 44, this.Ranh.Height).Contains(x, y)) { this.DangKeo = true; this.leftClickHeld(x, y); return; }
            for (int i = 0; i < TenThe.Length; i++)
                if (this.NutThe(i).Contains(x, y))
                {
                    if (i != this.The) { Game1.playSound("smallSelect"); this.MoThe(i); }
                    return;
                }
            this.Bam(x, y);
        }

        public override void receiveKeyPress(Keys key)
        {
            if (this.Hoi is { } h)
            {
                if (this.DayHuong(key)) return;
                h.Phim(Game1.options.gamepadControls && Game1.options.doesInputListContain(Game1.options.menuButton, key) ? Keys.Escape : key);     // nút B của tay cầm
                if (h.Xong && this.Hoi == h) this.Hoi = null;
                return;
            }
            if (this.DayHuong(key)) return;
            if (key == Keys.Escape || this.PhimDong(key)) this.Lui();
        }

        protected virtual bool PhimDong(Keys key) => false;

        /// <summary>Đang hỏi thì nút QUAY LẠI của màn hình chính chưa được đóng menu.</summary>
        public override bool readyToClose() => this.Hoi == null;

        protected void DongMenu()
        {
            this.Bo();
            Game1.playSound("bigDeSelect");
            if (this.GetParentMenu() is { } cha) cha.SetChildMenu(null);
            else if (Game1.activeClickableMenu is TitleMenu) TitleMenu.subMenu = null;
            else Game1.exitActiveMenu();
        }

        public override void performHoverAction(int x, int y)
        {
            this.upperRightCloseButton.tryHover(x, y, 0.5f);
            this.Len.tryHover(x, y);
            this.Xuong.tryHover(x, y);
            int d = this.Hoi == null ? this.MucTai(x, y) : -1;
            if (d != this.DongChuot && d >= 0 && this.HangBamDuoc) Game1.playSound("Cowboy_Footstep");
            this.DongChuot = d;
        }

        public override void draw(SpriteBatch b)
        {
            int cx = Game1.getMouseX(), cy = Game1.getMouseY();
            b.Draw(Game1.fadeToBlackRect, new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height), Color.Black * 0.5f);
            for (int i = 0; i < TenThe.Length && this.CoThe; i++)
            {
                Rectangle t = this.NutThe(i);
                b.Draw(Game1.mouseCursors, new Vector2(t.X, t.Y), new Rectangle(i == 0 ? 0 : i is 1 or 3 or 4 ? 16 : 96, 368, 16, 16), Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, 1f);
                if (i == 1) b.Draw(Game1.mouseCursors, new Vector2(t.X + 16, t.Y + 18), new Rectangle(421, 472, 11, 12), Color.White, 0f, Vector2.Zero, 3f, SpriteEffects.None, 1f);
                if (i == 4) b.Draw(Game1.mouseCursors, new Vector2(t.X + 14, t.Y + 16), new Rectangle(0, 16, 16, 16), Color.White, 0f, Vector2.Zero, 2.5f, SpriteEffects.None, 1f);      // bàn tay
                if (i == 3) GiaoDien.Do(b, Wiki.MenuWiki.SachWiki, t.X + 8, t.Y + 14, to: 3f);
            }
            this.VeBang(b, new Rectangle(this.xPositionOnScreen, this.yPositionOnScreen, this.width, this.height));
            // bảng hẹp thì cuộn giấy né sang phải các thẻ
            int nuaTen = (int)Game1.dialogueFont.MeasureString(this.TieuDe).X / 2 + 48;
            GiaoDien.CuonGiay(b, this.TieuDe, Math.Max(this.xPositionOnScreen + this.width / 2, this.CoThe ? this.NutThe(TenThe.Length - 1).Right + 8 + nuaTen : 0), this.yPositionOnScreen - 68);
            this.VeTren(b);

            for (int i = 0; i < this.SoDong * this.SoCot && this.Dau + i < this.SoMuc; i++)
            {
                Rectangle r = this.Dong(i);
                this.VeNenMuc(b, r, this.Hoi == null && r.Contains(cx, cy));
                this.VeMuc(b, this.Dau + i, r);
            }
            if (this.SoMuc == 0 && this.Trong != "")
            {
                string s = Game1.parseText(this.Trong, Game1.dialogueFont, this.width - 160);
                Vector2 co = Game1.dialogueFont.MeasureString(s);
                Utility.drawTextWithShadow(b, s, Game1.dialogueFont, new Vector2(this.xPositionOnScreen + (this.width - (int)co.X) / 2, this.yPositionOnScreen + (this.height - (int)co.Y) / 2), Game1.textColor);
            }

            (string chu, Color mau, int phai) = this.VeDuoi(b);
            int trai = this.xPositionOnScreen + 32;
            if (this.HaiHang) GiaoDien.Chu(b, GiaoDien.Cat(chu, this.width - 64), trai, this.YDuoi - 38, mau);
            else
            {
                // câu dài thì xuống dòng, hai dòng vừa bằng chiều cao nút
                string[] dong = Game1.parseText(GiaoDien.Loc(Game1.smallFont, chu), Game1.smallFont, phai - trai - 16).Split('\n', 2);
                bool hai = dong.Length > 1;
                GiaoDien.Chu(b, dong[0].Trim(), trai, this.YDuoi + (hai ? 2 : 16), mau);
                if (hai) GiaoDien.Chu(b, GiaoDien.Cat(dong[1], phai - trai - 16), trai, this.YDuoi + 32, mau);
            }

            if (this.CuoiCung > 0)
            {
                this.Len.draw(b);
                this.Xuong.draw(b);
                drawTextureBox(b, Game1.mouseCursors, new Rectangle(403, 383, 6, 6), this.Ranh.X, this.Ranh.Y, this.Ranh.Width, this.Ranh.Height, Color.White, 4f, false);
                b.Draw(Game1.mouseCursors, new Vector2(this.NutKeo.X, this.NutKeo.Y), new Rectangle(435, 463, 6, 10), Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, 1f);
            }
            this.upperRightCloseButton.draw(b);
            if (this.Hoi != null)
                this.Hoi.VeHop(b);
#if !ANDROID && !IOS
            else if (Enumerable.Range(0, TenThe.Length).FirstOrDefault(i => this.NutThe(i).Contains(cx, cy), -1) is >= 0 and var the)
                drawHoverText(b, TenThe[the], Game1.smallFont);
            else if (this.MucTai(cx, cy) is >= 0 and var muc && this.ChuThich(muc) is { } ct)
            {
                string[] hinh = this.HinhChuThich(muc);
                if (hinh.Length > 0) VeChuThichHinh(b, ct.Ten, ct.Chu, hinh, cx, cy);
                else drawHoverText(b, Game1.parseText(GiaoDien.Loc(Game1.smallFont, ct.Chu), Game1.smallFont, 640), Game1.smallFont, boldTitleText: GiaoDien.Cat(Game1.dialogueFont, ct.Ten, 640));
            }
#endif
            this.drawMouse(b);
        }
    }
}

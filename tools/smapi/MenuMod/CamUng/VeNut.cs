#if IOS
#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace AowVN.MenuMod.CamUng
{
    /// <summary>
    /// Vẽ lại cần điều khiển và nút của mod cảm ứng iOS bằng hình pixel tự vẽ (nut-cam-ung.txt). VaSmapi --cam-ung mở sẵn hai chỗ nối trong
    /// SDVMobileControls.PixelUi: AowVNNut (nút) và AowVNCan (cần). Hàm trả về false thì mod cảm ứng vẽ như cũ.
    /// </summary>
    internal static class VeNut
    {
        private const int Icon = 16, Tron = 36, De = 56, Num = 22;      // cỡ hình tính bằng điểm pixel
        // số của PixelRole trong mod cảm ứng
        private const int DangBat = 1, NutBan = 2, OChonPhim = 5, CanhBao = 6, PhimTuThem = 100;

        private static readonly Color Vien = new(74, 32, 16), Go = new(232, 128, 30), GoSang = new(255, 190, 92), GoToi = new(170, 78, 26),
            Giay = new(255, 220, 150), GiaySang = new(255, 240, 200), GiayToi = new(236, 180, 104), Vang = new(255, 203, 74), Do = new(240, 120, 92);

        private static readonly Dictionary<string, Rectangle> Hinh = new();
        private static readonly Dictionary<string, float> Dai = new();
        /// <summary>Nút không có hình riêng thì mượn hình của nút cùng nghĩa.</summary>
        private static readonly Dictionary<string, string> Muon = new() { ["Lưu!"] = "Lưu", ["X"] = "Thoát", ["Nhảy"] = "^", ["Dùng đồ"] = "Túi đồ" };
        /// <summary>Hình đã nói đủ, không cần chữ.</summary>
        private static readonly HashSet<string> KhongChu = new() { "<", ">", "^", "v", "X" };

        private static IMonitor? NhatKy;
        private static Texture2D? Anh;
        private static Func<int>? KieuNut, KieuPhim;
        private static Func<Color>? MauNut, MauPhim;
        private static readonly Color MauGoc = new(107, 68, 35);
        private static bool Hong;

        public static void Noi(IMonitor nhatKy)
        {
            NhatKy = nhatKy;
            Type? t = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "SDVMobileControls")?.GetType("SDVMobileControls.PixelUi");
            FieldInfo? nut = t?.GetField("AowVNNut"), can = t?.GetField("AowVNCan");
            if (nut is null || can is null)
            {
                nhatKy.Log("Không thấy chỗ nối trong mod cảm ứng, giữ kiểu nút cũ.", LogLevel.Info);
                return;
            }
            KieuNut = t!.GetProperty("HudStyle")?.GetMethod?.CreateDelegate<Func<int>>();
            MauNut = t.GetProperty("HudColor")?.GetMethod?.CreateDelegate<Func<Color>>();
            KieuPhim = t.GetProperty("PcKeyStyle")?.GetMethod?.CreateDelegate<Func<int>>();
            MauPhim = t.GetProperty("PcKeyColor")?.GetMethod?.CreateDelegate<Func<Color>>();
            nut.SetValue(null, new Func<SpriteBatch, Rectangle, string?, int, bool, float, bool, bool>(Nut));
            can.SetValue(null, new Func<SpriteBatch, Vector2, float, Vector2, bool, float, bool>(Can));
        }

        /// <summary>Game mới hiện bảng "Sử dụng: chuột, Menu: phím E". Chơi bằng tay chạm thì bảng này chỉ sai, lại che mất nút.</summary>
        public static void BoBangChuot()
        {
            if (Game1.options?.gamepadControls != false || Game1.onScreenMenus is not { } ds) return;
            for (int i = ds.Count - 1; i >= 0; i--)
                if (ds[i] is ButtonTutorialMenu) ds.RemoveAt(i);
        }

        /****
        ** Hai hàm mod cảm ứng gọi
        ****/
        private static bool Nut(SpriteBatch b, Rectangle r, string? chu, int vai, bool nhan, float ro, bool tron)
        {
            if (Hong || chu is null) return false;
            bool phim = vai is OChonPhim or >= PhimTuThem;
            // người chơi đã tự đổi màu hay kiểu nút trong Mod Garden thì theo họ
            if (!tron && (((phim ? KieuPhim : KieuNut)?.Invoke() ?? 0) != 0 || ((phim ? MauPhim : MauNut)?.Invoke() ?? MauGoc) != MauGoc)) return false;
            try
            {
                if (!SanSang(b)) return false;
                if (vai == PhimTuThem + 2)
                {
                    int c = Co(Math.Min(r.Width, r.Height), Tron);
                    Tam(b, nhan ? "tron2" : "tron", r.Center.ToVector2(), c, ro);
                    ChuTron(b, chu, r.Center.X, r.Center.Y, r.Height * 0.5f, r.Width * 0.62f, Vien * ro);
                }
                else if (!tron) NutVuong(b, r, chu, vai, nhan, ro);
                else if (chu == "Cần")
                {
                    var giua = r.Center.ToVector2();
                    VeCan(b, giua, r.Width / 2f, giua, nhan, ro);
                }
                else NutTron(b, r, chu, nhan || vai == DangBat, ro);
                return true;
            }
            catch (Exception e) { return Loi(e); }
        }

        private static bool Can(SpriteBatch b, Vector2 giua, float banKinh, Vector2 num, bool dang, float ro)
        {
            if (Hong) return false;
            try
            {
                if (!SanSang(b)) return false;
                VeCan(b, giua, banKinh, num, dang, ro);
                return true;
            }
            catch (Exception e) { return Loi(e); }
        }

        private static bool Loi(Exception e)
        {
            Hong = true;    // một lần là đủ, không để lỗi lặp lại mỗi khung hình
            NhatKy?.Log("Không vẽ được nút pixel, quay về kiểu nút cũ: " + e, LogLevel.Warn);
            return false;
        }

        /****
        ** Vẽ
        ****/
        private static void VeCan(SpriteBatch b, Vector2 giua, float banKinh, Vector2 num, bool dang, float ro)
        {
            int c = Co(banKinh * 2, De);
            float a = Math.Clamp(ro * (dang ? 1.1f : 1f), 0.2f, 1f);
            Tam(b, "de", giua, c, a);
            Vector2 lech = num - giua;
            // mũi tên theo hướng đang đẩy sáng lên, đẩy chéo thì hai mũi cùng sáng
            bool day = dang && lech.Length() > banKinh * 0.2f;
            float ngang = day ? lech.X / lech.Length() : 0, doc = day ? lech.Y / lech.Length() : 0;
            float xa = (De / 2 - 9) * c;
            MuiTen(b, giua + new Vector2(0, -xa), 0, doc < -0.38f, c, a);
            MuiTen(b, giua + new Vector2(xa, 0), 1, ngang > 0.38f, c, a);
            MuiTen(b, giua + new Vector2(0, xa), 2, doc > 0.38f, c, a);
            MuiTen(b, giua + new Vector2(-xa, 0), 3, ngang < -0.38f, c, a);
            Tam(b, "num", num, c, Math.Min(1f, a + 0.08f));
        }

        private static void MuiTen(SpriteBatch b, Vector2 giua, int huong, bool sang, int c, float a)
        {
            Rectangle n = Hinh["mui" + huong];
            b.Draw(Anh, new Rectangle((int)giua.X - n.Width * c / 2, (int)giua.Y - n.Height * c / 2, n.Width * c, n.Height * c), n, (sang ? Vang : Color.White) * (sang ? 1f : a));
        }

        private static void NutTron(SpriteBatch b, Rectangle r, string chu, bool nhan, float ro)
        {
            int c = Co(r.Width, Tron);
            var giua = new Vector2(r.Center.X, r.Center.Y + (nhan ? c : 0));
            Tam(b, nhan ? "tron2" : "tron", giua, c, ro);
            int o = Icon * c;
            var goc = new Vector2((int)giua.X - o / 2, (int)giua.Y - o / 2 - 2 * c);
            // nút Dùng hiện đúng món đang cầm, nên biết ngay bấm vào sẽ ra gì
            if (chu == "Dùng" && Game1.player?.CurrentItem is { } mon)
                mon.drawInMenu(b, goc + new Vector2(o - 64) / 2, o / 64f, ro, 0.9f, StackDrawType.Hide, Color.White, false);
            else if (LayHinh(chu) is { } h)
                b.Draw(Anh, new Rectangle((int)goc.X, (int)goc.Y, o, o), h, Color.White * ro);
            Chu(b, chu, (int)giua.X, (int)giua.Y + (Tron / 2 - 5) * c, r.Height * 0.27f, r.Width * 1.2f, ro);
        }

        private static void NutVuong(SpriteBatch b, Rectangle r, string chu, int vai, bool nhan, float ro)
        {
            int c = Math.Max(1, (int)Math.Round(Math.Min(r.Width, r.Height) / 26f));
            bool bat = nhan || vai == DangBat;
            bool phim = vai is OChonPhim or >= PhimTuThem;
            Color mat = vai == CanhBao ? (nhan ? Vang : Do) : bat ? Vang : Giay;
            void O(int x, int y, int rong, int cao, Color m) => b.Draw(Anh, new Rectangle(r.X + x, r.Y + y, rong, cao), Hinh["trang"], m * ro);
            int w = r.Width, h = r.Height;
            // khung: viền tối bo góc, nẹp gỗ, mặt giấy; các mảnh không chồng nhau để độ mờ đều
            O(2 * c, 0, w - 4 * c, c, Vien); O(2 * c, h - c, w - 4 * c, c, Vien);
            O(0, 2 * c, c, h - 4 * c, Vien); O(w - c, 2 * c, c, h - 4 * c, Vien);
            O(c, c, c, c, Vien); O(w - 2 * c, c, c, c, Vien); O(c, h - 2 * c, c, c, Vien); O(w - 2 * c, h - 2 * c, c, c, Vien);
            O(2 * c, c, w - 4 * c, c, bat ? GoToi : GoSang); O(2 * c, h - 2 * c, w - 4 * c, c, bat ? GoSang : GoToi);
            O(c, 2 * c, c, h - 4 * c, Go); O(w - 2 * c, 2 * c, c, h - 4 * c, Go);
            O(2 * c, 2 * c, w - 4 * c, h - 4 * c, mat);

            int trong = h - 4 * c, day = bat ? c / 2 : 0;
            // phím X, phím mũi tên người chơi tự thêm là tên phím, không phải nút đóng hay nút bắn
            if (phim || (chu == "X" && vai != 0) || LayHinh(chu) is not { } hinh)
            {
                ChuTron(b, chu, r.Center.X, r.Center.Y + day, Math.Min(trong * 0.62f, trong), w - 6 * c, Vien * ro);
                return;
            }
            if (vai == NutBan && (chu is "<" or ">"))
            {
                int cm = Math.Max(1, Math.Min(trong, w - 4 * c) / Icon);
                b.Draw(Anh, new Vector2(r.Center.X, r.Center.Y + day), Hinh["^"], Color.White * ro, chu == "<" ? -MathF.PI / 2 : MathF.PI / 2, new Vector2(Icon / 2f), cm, SpriteEffects.None, 0f);
                return;
            }
            bool coChu = !KhongChu.Contains(chu);
            if (coChu && w > h * 1.6f)      // nút dẹt: hình bên trái, chữ bên phải
            {
                int on = Icon * Math.Max(1, (int)(trong * 0.9f / Icon)), rongChu = w - 7 * c - on;
                float cao = trong * 0.72f, tyLe = TyLe(chu, cao, rongChu), dai = Dai[chu] * tyLe;
                int trai = r.Center.X - (int)(on + c + dai) / 2;
                b.Draw(Anh, new Rectangle(trai, r.Center.Y - on / 2 + day, on, on), hinh, Color.White * ro);
                ChuTron(b, chu, trai + on + c + (int)dai / 2, r.Center.Y + day, cao, rongChu, Vien * Math.Min(1f, ro + 0.1f));
                return;
            }
            int co = Math.Max(1, (int)Math.Min((coChu ? trong * 0.66f : trong) / Icon, (w - 4f * c) / Icon));
            int o = Icon * co, y = r.Y + day + (coChu ? 2 * c + Math.Max(0, (int)(trong * 0.64f - o) / 2) : (h - o) / 2);
            b.Draw(Anh, new Rectangle(r.Center.X - o / 2, y, o, o), hinh, Color.White * ro, 0f, Vector2.Zero, chu is ">" ? SpriteEffects.FlipHorizontally : chu is "v" ? SpriteEffects.FlipVertically : SpriteEffects.None, 0f);
            if (coChu) ChuTron(b, chu, r.Center.X, r.Bottom - 2 * c - (int)(trong * 0.21f) + day, trong * 0.4f, w - 5 * c, Vien * Math.Min(1f, ro + 0.1f));
        }

        private static void Tam(SpriteBatch b, string ten, Vector2 giua, int c, float a)
        {
            Rectangle n = Hinh[ten];
            b.Draw(Anh, new Rectangle((int)giua.X - n.Width * c / 2, (int)giua.Y - n.Height * c / 2, n.Width * c, n.Height * c), n, Color.White * a);
        }

        /// <summary>Phóng theo số nguyên để điểm pixel đều nhau, lấy cỡ gần nhất với cỡ nút người chơi đặt.</summary>
        private static int Co(float dai, int hinh) => Math.Max(1, (int)Math.Round(dai / hinh));

        private static Rectangle? LayHinh(string chu)
        {
            string ten = Muon.TryGetValue(chu, out string? m) ? m : chu is ">" ? "<" : chu is "v" ? "^" : chu;
            return Hinh.TryGetValue(ten, out Rectangle h) ? h : null;
        }

        private static float TyLe(string chu, float cao, float rong)
        {
            if (!Dai.TryGetValue(chu, out float dai)) Dai[chu] = dai = Math.Max(1f, Game1.smallFont.MeasureString(chu).X);
            return Math.Min(cao / Game1.smallFont.LineSpacing, rong / dai);
        }

        private static void ChuTron(SpriteBatch b, string chu, int x, int y, float cao, float rong, Color mau)
        {
            float t = TyLe(chu, cao, rong);
            b.DrawString(Game1.smallFont, chu, new Vector2((int)(x - Dai[chu] * t / 2), (int)(y - Game1.smallFont.LineSpacing * t / 2)), mau, 0f, Vector2.Zero, t, SpriteEffects.None, 0f);
        }

        /// <summary>Chữ sáng viền tối, đọc được trên mọi nền.</summary>
        private static void Chu(SpriteBatch b, string chu, int x, int y, float cao, float rong, float ro)
        {
            int d = Math.Max(1, (int)Math.Round(cao / 14));
            for (int i = 0; i < 9; i++)
                if (i != 4) ChuTron(b, chu, x + (i % 3 - 1) * d, y + (i / 3 - 1) * d, cao, rong, Vien * ro);
            ChuTron(b, chu, x, y, cao, rong, GiaySang * Math.Min(1f, ro + 0.1f));
        }

        /****
        ** Dựng tấm ảnh, một lần, mọi hình chung một tấm để đỡ tốn lượt vẽ
        ****/
        private static bool SanSang(SpriteBatch b)
        {
            if (Game1.smallFont is null) return false;
            if (Anh is { IsDisposed: false }) return true;
            const int W = 256, H = 192;
            var diem = new Color[W * H];
            Hinh.Clear();
            int x = 0, y = 0, hang = 0;
            Rectangle Cho(string ten, int rong, int cao)
            {
                if (x + rong > W) { x = 0; y += hang + 1; hang = 0; }
                var o = new Rectangle(x, y, rong, cao);
                x += rong + 1; hang = Math.Max(hang, cao);
                return Hinh[ten] = o;
            }
            void Ve(string ten, int rong, int cao, Func<int, int, Color> mau)
            {
                Rectangle o = Cho(ten, rong, cao);
                for (int j = 0; j < cao; j++)
                    for (int i = 0; i < rong; i++)
                        diem[(o.Y + j) * W + o.X + i] = mau(i, j);
            }

            Ve("de", De, De, (i, j) => Vong(i, j, De, new Color(48, 28, 18) * 0.5f, new Color(66, 40, 26) * 0.5f, 3));
            Ve("tron", Tron, Tron, (i, j) => Vong(i, j, Tron, Giay, GiaySang, 2));
            Ve("tron2", Tron, Tron, (i, j) => Vong(i, j, Tron, Vang, GiaySang, 2));
            Ve("num", Num, Num, (i, j) =>
            {
                float dx = i + 0.5f - Num / 2f, dy = j + 0.5f - Num / 2f, d = MathF.Sqrt(dx * dx + dy * dy), r = Num / 2f;
                if (d > r) return Color.Transparent;
                if (d > r - 1.2f) return Vien;
                if (MathF.Sqrt((dx + 3.5f) * (dx + 3.5f) + (dy + 4f) * (dy + 4f)) < 2.3f) return new Color(255, 206, 178);
                return dx + dy > 6.5f ? new Color(158, 36, 34) : dx + dy < -5.5f ? new Color(240, 92, 68) : new Color(216, 57, 43);
            });
            for (int h = 0; h < 4; h++)
            {
                int huong = h;
                Ve("mui" + h, 13, 13, (i, j) =>
                {
                    // tam giác trỏ lên cao 6 hàng, viền tối quanh
                    (int a, int c) = huong switch { 0 => (i, j), 1 => (j, 12 - i), 2 => (i, 12 - j), _ => (j, i) };
                    int n = c - 3, lech = Math.Abs(a - 6);
                    if (n is < 0 or > 6 || lech > Math.Min(n, 5)) return Color.Transparent;
                    return n is 0 or 6 || lech == n || lech == 5 ? Vien : Color.White;
                });
            }
            Ve("trang", 4, 4, (_, _) => Color.White);
            using (var tep = new StreamReader(typeof(VeNut).Assembly.GetManifestResourceStream("nut-cam-ung")!))
                foreach (var (ten, dong) in DocHinh.Doc(tep.ReadToEnd()))
                    Ve(ten, Icon, Icon, (i, j) => dong[j][i] is { A: > 0 } m ? new Color(m.R, m.G, m.B) : Color.Transparent);

            Hinh["trang"] = new Rectangle(Hinh["trang"].X + 1, Hinh["trang"].Y + 1, 2, 2);
            Anh?.Dispose();
            Anh = new Texture2D(b.GraphicsDevice, W, H);
            Anh.SetData(diem);
            return true;
        }

        /// <summary>Vành gỗ tròn: viền tối, nẹp sáng ở trên bên trái và tối ở dưới bên phải, viền tối trong, rồi mặt.</summary>
        private static Color Vong(int i, int j, int co, Color mat, Color matSang, int nep)
        {
            float dx = i + 0.5f - co / 2f, dy = j + 0.5f - co / 2f, d = MathF.Sqrt(dx * dx + dy * dy), r = co / 2f;
            if (d > r) return Color.Transparent;
            if (d > r - 1.2f) return Vien;
            if (d > r - 1.2f - nep) return (dx + dy) / d > 0.9f ? GoToi : (dx + dy) / d < -0.9f ? GoSang : Go;
            if (d > r - 2.2f - nep) return Vien;
            return d > r - 3.4f - nep && dx + dy < 0 ? matSang : mat;
        }
    }
}
#endif

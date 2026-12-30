#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using AowVN.KhoMod;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;

namespace AowVN.MenuMod
{
    /// <summary>Báo cho người chơi khi mod vừa được cài lúc menu không mở.</summary>
    internal static class BaoCai
    {
        private static readonly object Khoa = new();
        private static string Moi = "", Dang = "";
        private static DateTime Het;

        /// <summary>Gọi được từ luồng nền.</summary>
        public static void Dat(DaCai[] mod)
        {
            string ten = mod.Length == 1 ? mod[0].Ten : $"{mod[0].Ten} và {mod.Length - 1} mod nữa";
            lock (Khoa) Moi = $"Đã cài {ten}. Mở lại game để dùng.";
        }

        /// <summary>Gọi được từ luồng nền.</summary>
        public static void Dat(string loi) { lock (Khoa) Moi = loi; }

        /// <summary>Gọi mỗi nhịp game: đang chơi thì hiện ở góc màn hình như lời báo của game.</summary>
        public static void Nhip()
        {
            string s;
            lock (Khoa) (s, Moi) = (Moi, "");
            if (s == "") return;
            if (Context.IsWorldReady) Game1.addHUDMessage(new HUDMessage(s, HUDMessage.newQuest_type));
            else (Dang, Het) = (s, DateTime.UtcNow.AddSeconds(8));
        }

        /// <summary>Ở màn hình chính không có góc báo của game nên tự vẽ.</summary>
        public static void Ve(SpriteBatch b)
        {
            if (Dang == "" || DateTime.UtcNow > Het) return;
            string s = GiaoDien.Cat(Game1.smallFont, Dang, Game1.uiViewport.Width - 120);
            Vector2 co = Game1.smallFont.MeasureString(s);
            var r = new Rectangle((Game1.uiViewport.Width - (int)co.X - 64) / 2, 16, (int)co.X + 64, 76);
            GiaoDien.Bang(b, r);
            GiaoDien.Chu(b, s, r.X + 32, r.Y + (r.Height - (int)co.Y) / 2 + 2);
        }
    }

    internal static class ThuMucTai
    {
#if ANDROID
        public static string[] Tim() => NoiTaiVe.Tim(null, QuyenAndroid.Co ? NoiTaiVe.BoNhoAndroid : null);     // chưa có quyền thì nhận qua nút Thêm mod
#elif IOS
        public static string[] Tim() => NoiTaiVe.Tim(CauIos.TaiLieu, null);     // chỉ đọc được thư mục của chính game; cài bằng Mod Garden thì cũng nhận ra
#else
        private static readonly Lazy<string?> CuaMay = new(TimCuaMay);
        public static string[] Tim() => NoiTaiVe.Tim(CuaMay.Value, NoiTaiVe.LaDienThoai ? NoiTaiVe.BoNhoAndroid : null);

        private static string? TimCuaMay()
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                try
                {
                    // người chơi có thể đã dời thư mục Tải về sang ổ khác
                    SHGetKnownFolderPath(new Guid("374DE290-123F-4565-9164-39C4925E467B"), 0, IntPtr.Zero, out IntPtr p);
                    string? s = Marshal.PtrToStringUni(p);
                    Marshal.FreeCoTaskMem(p);
                    if (Directory.Exists(s)) return s;
                }
                catch { }
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        }

        [DllImport("shell32.dll")]
        private static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, uint co, IntPtr ai, out IntPtr duong);
#endif
    }
}

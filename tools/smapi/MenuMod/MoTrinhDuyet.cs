#if !ANDROID && !IOS
#nullable enable
using System;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using AowVN.KhoMod;
using StardewValley;

namespace AowVN.MenuMod
{
    /// <summary>Mở trang web từ bản PC. Khi bản PC chạy trên điện thoại thì không có lệnh mở trình duyệt của máy tính, phải đi qua Android.</summary>
    internal static class MoTrinhDuyet
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int MoUrl([MarshalAs(UnmanagedType.LPUTF8Str)] string dia);

        public static bool Mo(string dia, Action<string> nhatKy)
        {
            // trên Windows cách thường đã đủ; nơi khác thử SDL trước vì SDL biết gọi trình duyệt của từng hệ máy
            Func<string, bool>[] cach = OperatingSystem.IsWindows() ? new Func<string, bool>[] { Thuong, QuaSdl }
                : NoiTaiVe.LaDienThoai ? new Func<string, bool>[] { QuaAndroid, QuaSdl, Thuong }
                : new Func<string, bool>[] { Thuong, QuaSdl };
            foreach (Func<string, bool> c in cach)
                try { if (c(dia)) return true; }
                catch (Exception e) { nhatKy($"Mở trang bằng {c.Method.Name} không được: {(e is TargetInvocationException { InnerException: { } g } ? g : e).Message}"); }
            return false;
        }

        public static bool ChepLink(string dia)
        {
            try { return DesktopClipboard.SetText(dia); } catch { return false; }
        }

        private static bool Thuong(string dia)
        {
            Process.Start(new ProcessStartInfo(dia) { UseShellExecute = true })?.Dispose();
            return true;
        }

        /// <summary>Chỉ dùng thư viện SDL mà game đang chạy; nạp thêm một bản khác trên điện thoại có thể làm văng game.</summary>
        private static bool QuaSdl(string dia)
        {
            object? h = typeof(Microsoft.Xna.Framework.Game).Assembly.GetType("Sdl")?.GetField("NativeLibrary", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null);
            return h is IntPtr p && p != IntPtr.Zero && NativeLibrary.TryGetExport(p, "SDL_OpenURL", out IntPtr ham)
                && Marshal.GetDelegateForFunctionPointer<MoUrl>(ham)(dia) == 0;
        }

        /// <summary>Trình khởi chạy viết bằng .NET thì có sẵn Mono.Android trong tiến trình.</summary>
        private static bool QuaAndroid(string dia)
        {
            Assembly? m = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "Mono.Android");
            if (m == null) return false;
            Type uri = m.GetType("Android.Net.Uri", true)!, y = m.GetType("Android.Content.Intent", true)!, co = m.GetType("Android.Content.ActivityFlags", true)!;
            object u = uri.GetMethod("Parse", new[] { typeof(string) })!.Invoke(null, new object[] { dia })!;
            object i = Activator.CreateInstance(y, "android.intent.action.VIEW", u)!;
            y.GetMethod("AddFlags", new[] { co })!.Invoke(i, new[] { Enum.Parse(co, "NewTask") });
            object? c = m.GetType("Android.App.Application", true)!.GetProperty("Context", BindingFlags.Static | BindingFlags.Public)!.GetValue(null);
            if (c == null) return false;
            m.GetType("Android.Content.Context", true)!.GetMethod("StartActivity", new[] { y })!.Invoke(c, new[] { i });
            return true;
        }
    }
}
#endif

#nullable enable
#if ANDROID
using System;
using Android.OS;
using Android.Views;
using Microsoft.Xna.Framework;
using StardewValley;

namespace AowVN.MenuMod.CoGian
{
    /// <summary>Số đo màn hình lấy từ hệ điều hành.</summary>
    internal static class ManAndroid
    {
        /// <summary>Cỡ khung vẽ thật (chia đôi màn hình thì nhỏ hơn cả máy) và mật độ, lấy như game gốc.</summary>
        internal static (int W, int H, int MatDo) Do()
        {
            var khung = Game1.graphics.GraphicsDevice.DisplayMode;
            var d = (Game.Activity?.Resources ?? Android.App.Application.Context.Resources)?.DisplayMetrics;
            return d == null ? default : (khung.Width, khung.Height, Math.Max((int)d.DensityDpi, Math.Max((int)d.Xdpi, (int)d.Ydpi)));
        }

        /// <summary>Như MainActivity.SetPaddingForMenus của game, nhưng đọc lại được sau khi gập, mở máy.</summary>
        internal static int? Le(int w, int h)
        {
            if (Build.VERSION.SdkInt >= BuildVersionCodes.P && Game.Activity?.Window?.DecorView?.RootWindowInsets?.DisplayCutout is { } khuyet)
            {
                int le = Math.Max(khuyet.SafeInsetLeft, khuyet.SafeInsetRight);
                if (le > 0) return le;
            }
            return Math.Max(w, h) >= 1920 ? 20 : 0;
        }
    }
}
#endif

#nullable enable
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;

namespace AowVN.MenuMod
{
    /// <summary>
    /// Đổi zoom là game gọi GraphicsDeviceManager.ApplyChanges. SMAPI-NX luôn gán lại cỡ màn hình trước đó nên lần nào cửa sổ cũng được đặt lại dù cỡ không đổi,
    /// và mỗi lần đặt lại mất luôn bộ đệm hình cũ (khoảng 16 MB ở 1080p). Vài chục nấc zoom là hết bộ nhớ và game văng.
    /// Màn hình đang đúng cỡ, đúng kiểu rồi thì bỏ qua lần gọi đó.
    /// </summary>
    internal static class VaZoom
    {
        public static void Noi(string ma) =>
            new Harmony(ma + ".VaZoom").Patch(AccessTools.Method(typeof(GraphicsDeviceManager), nameof(GraphicsDeviceManager.ApplyChanges)),
                prefix: new HarmonyMethod(typeof(VaZoom), nameof(CanDatLai)) { priority = Priority.Last });     // sau khi SMAPI-NX gán cỡ muốn có

        private static bool CanDatLai(GraphicsDeviceManager __instance)
        {
            if (__instance.GraphicsDevice is not { IsDisposed: false } may || Game1.game1?.Window is not { } cuaSo) return true;
            PresentationParameters p = may.PresentationParameters;
            int w = __instance.PreferredBackBufferWidth, h = __instance.PreferredBackBufferHeight;
            return p.BackBufferWidth != w || p.BackBufferHeight != h || cuaSo.ClientBounds.Width != w || cuaSo.ClientBounds.Height != h
                || p.IsFullScreen != __instance.IsFullScreen || (p.PresentationInterval != PresentInterval.Immediate) != __instance.SynchronizeWithVerticalRetrace;
        }
    }
}

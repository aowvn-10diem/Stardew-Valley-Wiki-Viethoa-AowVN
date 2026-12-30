#nullable enable
using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.BellsAndWhistles;

namespace AowVN.TuongThich
{
    /// <summary>Ghép dấu tách rời ngay trước khi game đo và vẽ chữ, nên áp dụng cho mọi mod, mọi tệp dịch (xem <see cref="ChuDam.GhepDau"/>).</summary>
    internal static class VeChu
    {
        public static void Noi(Action<string> log)
        {
            var may = new Harmony("AowVN.TuongThich.VeChu");
            // Harmony khớp tham số theo tên: SpriteText gọi là s, còn lại gọi là text
            var ham = typeof(SpriteText).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).Where(m => m.Name != "positionOfNextSpace").Select(m => (m, "s", nameof(TruocS)))
                .Concat(typeof(SpriteBatch).GetMethods().Where(m => m.Name == "DrawString").Select(m => (m, "text", nameof(TruocText))))
                .Concat(typeof(SpriteFont).GetMethods().Where(m => m.Name == "MeasureString").Select(m => (m, "text", nameof(TruocText))))
                .Concat(typeof(Game1).GetMethods().Where(m => m.Name == "parseText").Select(m => (m, "text", nameof(TruocText))));
            foreach (var (m, ten, truoc) in ham)
            {
                if (!m.GetParameters().Any(p => p.Name == ten && p.ParameterType == typeof(string)))
                    continue;
                try { may.Patch(m, prefix: new HarmonyMethod(typeof(VeChu), truoc)); }
                catch (Exception e) { log($"Không ghép dấu được ở {m.DeclaringType?.Name}.{m.Name}: {e.Message}"); }
            }
        }

        private static void TruocS(ref string s) => s = ChuDam.GhepDau(s);

        private static void TruocText(ref string text) => text = ChuDam.GhepDau(text);
    }
}

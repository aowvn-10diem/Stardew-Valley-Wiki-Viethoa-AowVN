#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using xTile;
using xTile.Display;
using xTile.Tiles;

namespace AowVN.MenuMod
{
    /// <summary>
    /// Mod mở rộng lớn (Stardew Valley Expanded) làm Switch hết bộ nhớ ngay lúc vào ván: "Could not allocate 8192 bytes", máy chỉ có khoảng 1,8 GB.
    /// Lúc tạo ván, game nạp hình nền của mọi bản đồ dù người chơi chưa tới, và SMAPI nạp thêm một bản nữa chỉ để xem hình có tồn tại không.
    /// Riêng Stardew Valley Expanded là hơn 600 MB, một nửa là bản trùng. Ở đây:
    /// - SMAPI chỉ hỏi hình có tồn tại không, không nạp.
    /// - Hình của nơi nào thì vào nơi đó mới nạp. Hàm vẽ ô của game vốn tự nạp hình còn thiếu, nên sót chỗ nào vẫn vẽ đúng.
    /// - Sắp hết bộ nhớ thì bỏ hình của những nơi khác, quay lại thì nạp lại.
    /// </summary>
    internal static class VaBoNho
    {
        private const long MB = 1 << 20;
        /// <summary>Còn ít hơn chừng này thì bỏ hình của nơi khác. Nơi nặng nhất của Stardew Valley Expanded cần 77 MB.</summary>
        private const long CanDon = 350 * MB, NguyHiem = 120 * MB;

        private static readonly FieldInfo BangHinh = AccessTools.Field(typeof(XnaDisplayDevice), "m_tileSheetTextures"), KhoNap = AccessTools.Field(typeof(XnaDisplayDevice), "m_contentManager");
        private static readonly PropertyInfo DaNap = AccessTools.Property(typeof(ContentManager), "LoadedAssets");
        /// <summary>Hình do lớp này nạp đầu tiên, tức là chưa ai khác giữ. Chỉ bỏ những hình này.</summary>
        private static readonly HashSet<string> TuNap = new(StringComparer.OrdinalIgnoreCase);
        [ThreadStatic] private static int DoiMua;
        private static IMonitor? NhatKy;
        private static MethodInfo? HoiCo;
        private static bool DaBao;
        /// <summary>Bộ nhớ còn trống (byte), null nếu không phải Switch.</summary>
        internal static Func<long?> ConTrong = DocMay;

        public static void Noi(string ma, IMonitor nhatKy)
        {
            NhatKy = nhatKy;
            var may = new Harmony(ma + ".VaBoNho");
            HarmonyMethod Toi(string ten) => new(typeof(VaBoNho), ten);
            void Thu(string viec, Action lam)
            {
                try { lam(); }
                catch (Exception e) { nhatKy.Log($"Không bật được phần giảm bộ nhớ ({viec}): {e}", LogLevel.Warn); }
            }
            Thu("hình trùng", () => may.Patch(AccessTools.Method(typeof(IMod).Assembly.GetType("StardewModdingAPI.Framework.ContentManagers.ModContentManager", true), "TryGetTilesheetAssetName"), transpiler: Toi(nameof(DoiCachHoi))));
            Thu("nạp khi tới nơi", () =>
            {
                // gắn chỗ nạp trước, chỗ hoãn sau: hỏng giữa chừng thì game vẫn nạp như cũ
                may.Patch(AccessTools.Method(typeof(GameLocation), nameof(GameLocation.resetForPlayerEntry)), prefix: Toi(nameof(TruocKhiVao)));
                may.Patch(AccessTools.Method(typeof(GameLocation), nameof(GameLocation.updateSeasonalTileSheets)), prefix: Toi(nameof(VaoDoiMua)), finalizer: Toi(nameof(RaDoiMua)));
                may.Patch(AccessTools.Method(typeof(XnaDisplayDevice), nameof(XnaDisplayDevice.LoadTileSheet)), prefix: Toi(nameof(TruocNapMotHinh)), finalizer: Toi(nameof(SauNapMotHinh)));
                may.Patch(AccessTools.Method(typeof(Map), nameof(Map.LoadTileSheets)), prefix: Toi(nameof(TruocNapHinh)));
            });
        }

        // ---- SMAPI hỏi hình bằng cách nạp hình ----

        private static IEnumerable<CodeInstruction> DoiCachHoi(IEnumerable<CodeInstruction> ma)
        {
            int n = 0;
            foreach (CodeInstruction c in ma)
            {
                if (c.operand is MethodInfo { Name: "LoadLocalized" } m && m.GetParameters().Length == 3)
                {
                    HoiCo ??= m.DeclaringType!.GetMethod("DoesAssetExist")!.MakeGenericMethod(typeof(Texture2D));
                    NapThat ??= m;
                    c.opcode = OpCodes.Call;
                    c.operand = AccessTools.Method(typeof(VaBoNho), nameof(HoiHinh));
                    n++;
                }
                yield return c;
            }
            if (n != 1) throw new InvalidOperationException($"SMAPI đã đổi, thấy {n} chỗ nạp hình.");
        }
        private static MethodInfo? NapThat;

        /// <summary>Có hình thì thôi, không có thì để SMAPI nạp như cũ và tự báo lỗi. SMAPI không dùng kết quả trả về.</summary>
        private static Texture2D? HoiHinh(object kho, IAssetName ten, LocalizedContentManager.LanguageCode ngonNgu, bool nho)
        {
            if ((bool)HoiCo!.Invoke(kho, new object[] { ten })!) return null;
            try { return (Texture2D?)NapThat!.Invoke(kho, new object[] { ten, ngonNgu, nho }); }
            catch (TargetInvocationException e) when (e.InnerException != null) { throw e.InnerException; }
        }

        // ---- hoãn nạp hình ----

        private static bool DangO(Map ban) => Game1.game1?.instanceGameLocation?.map == ban;

        private static bool TruocNapHinh(Map __instance, IDisplayDevice displayDevice)
        {
            if (displayDevice is not XnaDisplayDevice man) return true;
            if (DangO(__instance)) NapBanDo(man, __instance);
            else __instance.DisposeTileSheets(man);     // hình cũ của bản đồ này có thể đã đổi mùa
            return false;
        }

        private static void VaoDoiMua() => DoiMua++;
        private static void RaDoiMua() => DoiMua--;

        /// <summary>Đổi mùa: game thử nạp hình của mùa mới, lỗi thì quay về hình cũ. Hỏi có hình không là đủ, không có thì cho nạp để game thấy lỗi.</summary>
        private static bool TruocNapMotHinh(XnaDisplayDevice __instance, TileSheet tileSheet)
        {
            if (DoiMua == 0 || KhoNap.GetValue(__instance) is not LocalizedContentManager kho) return true;
            try { return !kho.DoesAssetExist<Texture2D>(tileSheet.ImageSource); }
            catch { return true; }
        }

        /// <summary>Hình hỏng thì để trong suốt. Hàm vẽ nạp lại hình còn thiếu ở từng khung hình, cứ báo lỗi mãi thì SMAPI đóng game.</summary>
        private static Exception? SauNapMotHinh(XnaDisplayDevice __instance, TileSheet tileSheet, Exception? __exception)
        {
            if (__exception == null || DoiMua > 0) return __exception;
            NhatKy?.LogOnce($"Không nạp được hình bản đồ {tileSheet.ImageSource}, các ô dùng hình này để trống: {__exception}", LogLevel.Error);
            Bang(__instance)[tileSheet] = HinhTrong is { IsDisposed: false } t ? t : HinhTrong = new Texture2D(Game1.graphics.GraphicsDevice, 1, 1);
            return null;
        }
        private static Texture2D? HinhTrong;

        private static Dictionary<TileSheet, Texture2D> Bang(XnaDisplayDevice man) => (Dictionary<TileSheet, Texture2D>)BangHinh.GetValue(man)!;
        private static Dictionary<string, object> KhoDaNap(XnaDisplayDevice man) => (Dictionary<string, object>)DaNap.GetValue(KhoNap.GetValue(man))!;

        private static void TruocKhiVao(GameLocation __instance)
        {
            if (Game1.mapDisplayDevice is not XnaDisplayDevice man || __instance.map is not { } ban) return;
            try
            {
                if (ConTrong() < CanDon) Don(man, ban);
                NapBanDo(man, ban);
                if (ConTrong() is { } con && con < NguyHiem && !DaBao)
                {
                    DaBao = true;
                    NhatKy?.Log($"Chỉ còn {con / MB} MB bộ nhớ sau khi vào {__instance.NameOrUniqueName}.", LogLevel.Warn);
                    Game1.addHUDMessage(new HUDMessage("Máy sắp hết bộ nhớ vì mod quá nặng. Hãy lưu game rồi tắt bớt mod.", HUDMessage.error_type));
                }
            }
            catch (Exception e) { NhatKy?.LogOnce($"Không chuẩn bị được hình của {__instance.NameOrUniqueName}: {e}", LogLevel.Trace); }
        }

        /// <summary>Nạp đủ hình của một bản đồ.</summary>
        internal static void NapBanDo(XnaDisplayDevice man, Map ban)
        {
            Dictionary<string, object> daNap = KhoDaNap(man);
            foreach (TileSheet t in ban.TileSheets)
            {
                int truoc = daNap.Count;
                man.LoadTileSheet(t);
                if (daNap.Count > truoc && Bang(man).TryGetValue(t, out Texture2D? h) && daNap.FirstOrDefault(p => ReferenceEquals(p.Value, h)).Key is { } ten) TuNap.Add(ten);
            }
        }

        /// <summary>Bỏ hình của mọi bản đồ khác. Không hủy ngay mà để bộ dọn rác hủy, nên hình nào mod còn giữ thì vẫn dùng được.</summary>
        internal static void Don(XnaDisplayDevice man, Map giu)
        {
            long truoc = ConTrong() ?? 0;
            Dictionary<TileSheet, Texture2D> bang = Bang(man);
            Dictionary<string, object> daNap = KhoDaNap(man);
            foreach (TileSheet t in bang.Keys.Where(t => t.Map != giu).ToArray()) bang.Remove(t);
            var con = new HashSet<object>(bang.Values, ReferenceEqualityComparer.Instance);
            foreach (string ten in TuNap.ToArray())
                if (!daNap.TryGetValue(ten, out object? h) || !con.Contains(h)) { daNap.Remove(ten); TuNap.Remove(ten); }
            GC.Collect();
            GC.WaitForPendingFinalizers();
            NhatKy?.Log($"Bộ nhớ còn {truoc / MB} MB, đã bỏ hình của các nơi khác.", LogLevel.Trace);
        }

        private static MethodInfo? HeapInfo;
        private static bool DaTim;
        private static long? DocMay()
        {
            if (!DaTim)
            {
                DaTim = true;
                HeapInfo = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "SmapiNx.Runtime")?.GetType("SmapiNx.Runtime.InterpDetour")?.GetMethod("GetHeapInfo", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            }
            if (HeapInfo?.Invoke(null, null) is not System.Runtime.CompilerServices.ITuple { Length: >= 2 } t) return null;
            return Convert.ToInt64(t[1]) - Convert.ToInt64(t[0]);
        }
    }
}

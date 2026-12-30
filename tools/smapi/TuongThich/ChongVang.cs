#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using HarmonyLib;
using StardewModdingAPI;
using StardewValley;

namespace AowVN.TuongThich
{
    /// <summary>
    /// Giữ game chạy khi mod lỗi mà không tắt mod. Dựng ở hàm tạo của mod, tức là trước Entry của mọi mod:
    /// - Mod sửa một hàm không còn trong game: bỏ riêng chỗ sửa đó, phần còn lại của mod vẫn chạy (bình thường cả mod dừng ở đó).
    /// - Phần sửa game của mod báo lỗi lúc chơi: từ lần sau lỗi bị chặn ngay tại đó, hàm gốc của game vẫn chạy.
    /// - Một vật thể trong game báo lỗi liên tục lúc vẽ hay cập nhật: chặn riêng vật thể đó, không để SMAPI đóng game sau 60 lần.
    /// - Lời báo giống nhau lặp mỗi khung hình: ghi thưa ra, để game không khựng và nhật ký không phình.
    /// Chỉ can thiệp khi đã có lỗi, nên mod đang chạy tốt không bị đụng tới.
    /// </summary>
    internal static class ChongVang
    {
        private static readonly Harmony May = new("AowVN.TuongThich.ChongVang");
        private static readonly HashSet<MethodBase> DaBoc = new();
        private static readonly Dictionary<string, int> LanVatThe = new();
        [ThreadStatic] private static bool DangLam;
        [ThreadStatic] private static Exception? LoiVuaRoi;
        [ThreadStatic] private static bool DaLo;
        private static IMonitor? NhatKy;
        public static bool Chay { get; private set; }

        /// <summary>Có nhật ký thì ghi nốt những gì xảy ra lúc dựng.</summary>
        public static void CoNhatKy(IMonitor nhatKy)
        {
            NhatKy = nhatKy;
            foreach (string s in ChoGhi) nhatKy.Log(s, LogLevel.Trace);
            ChoGhi.Clear();
        }

        private static readonly List<string> ChoGhi = new();
        private static void Log(string s) { if (NhatKy != null) NhatKy.Log(s, LogLevel.Trace); else ChoGhi.Add(s); }

        /// <summary>Gọi ở hàm tạo của mod: lúc này SMAPI đang nạp DLL, chưa mod nào chạy Entry.</summary>
        public static void Dung()
        {
            Type Smapi(string t) => typeof(IMod).Assembly.GetType("StardewModdingAPI." + t, true)!;
            HarmonyMethod Toi(string ten) => new(typeof(ChongVang), ten);
            void Noi(string viec, Action lam)
            {
                try { lam(); Chay = true; }
                catch (Exception e) { Log($"Không bật được phần {viec}: {e}"); }
            }
            Noi("đọc mod bị bỏ", () => May.Patch(AccessTools.Method(Smapi("Framework.Logging.LogManager"), "LogModInfo"), postfix: Toi(nameof(SauLogModInfo))));
            Noi("bắt lỗi", () => May.Patch(AccessTools.Method(Smapi("Internal.ExceptionHelper"), "GetLogSummary"), prefix: Toi(nameof(TruocTomTat))));
            Noi("đọc nhật ký", () => May.Patch(AccessTools.Method(Smapi("Framework.Monitor"), "LogImpl"), prefix: Toi(nameof(TruocLog))));
            Noi("giữ PatchAll", () => May.Patch(AccessTools.Method(typeof(PatchClassProcessor), nameof(PatchClassProcessor.Patch)), finalizer: Toi(nameof(SauPatchLop))));
            Noi("giữ thuộc tính Harmony", () => May.Patch(AccessTools.Method(typeof(HarmonyMethodExtensions), nameof(HarmonyMethodExtensions.GetFromType)), finalizer: Toi(nameof(SauDocThuocTinh))));
            Noi("chọn hàm trùng tên", () =>
            {
                foreach (MethodInfo m in typeof(AccessTools).GetMethods().Where(m => m.Name is nameof(AccessTools.Method) or nameof(AccessTools.DeclaredMethod) && m.GetParameters() is { Length: 4 } p && p[0].ParameterType == typeof(Type)))
                    May.Patch(m, finalizer: Toi(nameof(SauTimHam)));
            });
            Noi("giữ Patch", () => May.Patch(AccessTools.Method(typeof(Harmony), nameof(Harmony.Patch)), finalizer: Toi(nameof(SauPatch))));
            Noi("đỡ mã cũ", () => VaMaCu.Dung(May, Log));
            Noi("ghi dấu văng", () => May.Patch(AccessTools.Method(Smapi("Framework.Logging.LogManager"), "WriteCrashLog"), prefix: Toi(nameof(TruocVang))));
        }

        // ---- mod SMAPI không nạp ----

        private static void SauLogModInfo(Array __3)
        {
            try { foreach (object m in __3) DanhSachMod.GhiBiBo(m); }
            catch (Exception e) { Log("Không đọc được danh sách mod bị bỏ: " + e); }
        }

        // ---- mod sửa hàm không còn ----

        /// <summary>Hàm xưa chỉ có một bản, nay có thêm bản cùng tên nên Harmony không biết chọn bản nào. Chọn bản ít tham số bắt buộc nhất vì nó giống bản cũ nhất.</summary>
        private static Exception? SauTimHam(Exception? __exception, ref MethodInfo? __result, object[] __args)
        {
            if (__exception is not AmbiguousMatchException || __args is not [Type lop, string ten, ..]) return __exception;
            __result = lop.GetMethods(AccessTools.all).Where(m => m.Name == ten && !m.IsGenericMethodDefinition).OrderBy(m => m.GetParameters().Count(p => !p.IsOptional)).ThenByDescending(m => m.GetParameters().Length).FirstOrDefault();
            if (__result == null) return __exception;
            Log($"{lop.Name}.{ten} có nhiều bản cùng tên, chọn {__result}");
            return null;
        }

        /// <summary>[HarmonyPatch(typeof(lớp không còn))]: đọc thuộc tính đã lỗi, khi đó PatchAll bỏ luôn mọi lớp phía sau. Bỏ đúng lớp này thôi.</summary>
        private static Exception? SauDocThuocTinh(Type type, Exception? __exception, ref List<HarmonyMethod> __result)
        {
            if (__exception is not TypeLoadException && __exception?.InnerException is not TypeLoadException) return __exception;
            __result = new List<HarmonyMethod>();
            GhiVa("", type, Goc(__exception), false);
            return null;
        }

        private static Exception? SauPatchLop(PatchClassProcessor __instance, Exception? __exception, ref List<MethodInfo>? __result, Harmony ___instance, Type ___containerType)
        {
            if (__exception == null || DangLam) return __exception;
            if (CoAiBat(new StackTrace(false))) return __exception;     // mod đã tự lo trường hợp này
            DangLam = true;
            try
            {
                Exception goc = Goc(__exception);
                bool con = false;
                // một lớp có nhiều chỗ sửa thì chỉ bỏ chỗ không còn hàm đích, rồi gắn lại các chỗ khác
                if (AccessTools.Field(typeof(PatchClassProcessor), "patchMethods")?.GetValue(__instance) is System.Collections.IList ds && ds.Count > 1)
                {
                    MethodInfo? tim = AccessTools.Method(typeof(Harmony).Assembly.GetType("HarmonyLib.PatchTools"), "GetOriginalMethod");
                    int truoc = ds.Count;
                    for (int i = ds.Count - 1; i >= 0 && tim != null; i--)
                        if (AccessTools.Field(ds[i]!.GetType(), "info")?.GetValue(ds[i]) is HarmonyMethod h && KhongCo(tim, h))
                            ds.RemoveAt(i);
                    if (ds.Count > 0 && ds.Count < truoc)
                        try { __result = __instance.Patch(); con = true; }
                        catch (Exception e) { goc = Goc(e); }
                }
                __result ??= new List<MethodInfo>();
                GhiVa(___instance.Id, ___containerType, goc, con);
                return null;
            }
            finally { DangLam = false; }
        }

        private static bool KhongCo(MethodInfo tim, HarmonyMethod h)
        {
            try { return tim.Invoke(null, new object[] { h }) == null; }
            catch { return true; }
        }

        private static Exception? SauPatch(Harmony __instance, MethodBase? original, HarmonyMethod? prefix, HarmonyMethod? postfix, HarmonyMethod? transpiler, HarmonyMethod? finalizer, Exception? __exception)
        {
            if (__exception == null || DangLam || __instance == May || CoAiBat(new StackTrace(false))) return __exception;
            MethodInfo? f = (prefix ?? postfix ?? transpiler ?? finalizer)?.method;
            Exception g = Goc(__exception);
            if (original == null) g = new MissingMethodException($"Harmony.Patch target is null (method no longer exists in this game version); patch method {Ten(f)}.");
            GhiVa(__instance.Id, f?.DeclaringType, g, false);
            return null;
        }

        private static void GhiVa(string ma, Type? lop, Exception e, bool con)
        {
            (string Ma, string Ten) m = DanhSachMod.Tim(lop?.Assembly) ?? DanhSachMod.TimMa(ma) ?? (ma, ma);
            Kho.Ghi(new SuCo
            {
                MaMod = m.Ma, TenMod = m.Ten, Loai = Loai.VaHarmony, Nang = false,
                Loi = $"Harmony patch {lop?.FullName}: {DocLoi.Dong(e.Message)}", KyThuat = e.ToString(),
                DaDo = "Đã bỏ riêng chỗ này, phần còn lại của mod vẫn chạy.",
            });
            Log($"{m.Ten}: bỏ qua một chỗ sửa game không gắn được ({lop?.FullName}{(con ? ", các chỗ khác trong lớp vẫn gắn" : "")}). {e}");
        }

        private static Exception Goc(Exception e)
        {
            while (e.InnerException != null && (e is TargetInvocationException || e.GetType().Name == "HarmonyException")) e = e.InnerException;
            return e;
        }

        /// <summary>Trong các hàm đang gọi (tới SMAPI thì dừng) có hàm nào của mod hay của game đặt try/catch quanh chỗ này không.</summary>
        public static bool CoAiBat(StackTrace vet) => CoAiBat(vet.GetFrames());

        public static bool CoAiBat(IEnumerable<StackFrame> vet)
        {
            foreach (StackFrame k in vet)
            {
                MethodBase? m = k.GetMethod();
                Assembly? a = m?.DeclaringType?.Assembly;
                if (a == null || a == typeof(ChongVang).Assembly || a == typeof(Harmony).Assembly) continue;
                if (a == typeof(IMod).Assembly) return false;
                int il = k.GetILOffset();
                if (il < 0) continue;
                try
                {
                    if (m!.GetMethodBody()?.ExceptionHandlingClauses.Any(c => c.Flags is ExceptionHandlingClauseOptions.Clause or ExceptionHandlingClauseOptions.Filter && il >= c.TryOffset && il <= c.TryOffset + c.TryLength) == true)
                        return true;
                }
                catch { }
            }
            return false;
        }

        // ---- lỗi lúc chạy ----

        /// <summary>SMAPI gọi hàm này cho mọi lỗi nó bắt được, nên đây là chỗ duy nhất cần nghe.</summary>
        private static void TruocTomTat(Exception? exception)
        {
            if (exception == null || DangLam) return;
            DangLam = true;
            try { LoiVuaRoi = exception; DaLo = XuLy(exception); }
            catch (Exception e) { Log("Lớp chống văng gặp lỗi: " + e); }
            finally { DangLam = false; }
        }

        /// <returns>true nếu đã ghi thành một chuyện riêng, khỏi ghi lại từ nhật ký.</returns>
        private static bool XuLy(Exception ngoai)
        {
            Exception e = ngoai;
            while (e.InnerException != null) e = e.InnerException;
            StackFrame[] khung = new StackTrace(e, false).GetFrames();
            Dictionary<MethodBase, List<(MethodBase Dich, Patch Va, HarmonyPatchType Kieu)>>? cacVa = null;
            foreach (StackFrame k in khung)
            {
                MethodBase? m = k.GetMethod();
                if (m == null) continue;
                cacVa ??= CacVa();
                if (cacVa.TryGetValue(m, out var cho)) { BocVa((MethodInfo)m, cho, e); return true; }
                // hàm game đã bị sửa mà chính thân hàm hỏng: phần sửa kiểu chèn mã (transpiler) không hợp với bản này
                if (e is InvalidProgramException or MissingMethodException or MissingFieldException or TypeLoadException && m.DeclaringType == null && HamGoc(k) is { } goc && GoChen(goc, e)) return true;
            }
            return ChanVatThe(khung, e);
        }

        private static Dictionary<MethodBase, List<(MethodBase, Patch, HarmonyPatchType)>> CacVa()
        {
            var ra = new Dictionary<MethodBase, List<(MethodBase, Patch, HarmonyPatchType)>>();
            foreach (MethodBase dich in Harmony.GetAllPatchedMethods().ToArray())
            {
                if (Harmony.GetPatchInfo(dich) is not { } i) continue;
                void Them(IEnumerable<Patch> ds, HarmonyPatchType kieu)
                {
                    foreach (Patch p in ds.Where(p => p.owner != May.Id))
                    {
                        if (!ra.TryGetValue(p.PatchMethod, out var l)) ra[p.PatchMethod] = l = new();
                        l.Add((dich, p, kieu));
                    }
                }
                Them(i.Prefixes, HarmonyPatchType.Prefix); Them(i.Postfixes, HarmonyPatchType.Postfix); Them(i.Finalizers, HarmonyPatchType.Finalizer);
            }
            return ra;
        }

        /// <summary>Phần sửa của mod báo lỗi: từ giờ nuốt lỗi ngay trong nó, hàm của game chạy tiếp như không có gì.</summary>
        private static void BocVa(MethodInfo f, List<(MethodBase Dich, Patch Va, HarmonyPatchType Kieu)> cho, Exception e)
        {
            if (!DaBoc.Add(f)) return;
            string cach;
            try
            {
                if (f.ReturnType != typeof(void) && f.ReturnType != typeof(bool)) throw new NotSupportedException("kiểu trả về " + f.ReturnType);
                May.Patch(f, finalizer: new HarmonyMethod(typeof(ChongVang), f.ReturnType == typeof(bool) ? nameof(NuotDung) : nameof(Nuot)));
                // hàm ngắn có thể đã được dịch thẳng vào hàm game, phải dựng lại hàm game thì mới có tác dụng
                foreach (MethodBase d in cho.Select(c => c.Dich).Distinct()) May.CreateProcessor(d).Patch();
                cach = "Đã chặn lỗi ở đúng chỗ này, game và phần còn lại của mod vẫn chạy.";
            }
            catch (Exception loi)
            {
                // không đọc nổi thân hàm, tức là nó gọi thứ không còn trong game: chạy lần nào cũng lỗi, nên tháo ra
                foreach (var (dich, _, _) in cho) try { May.Unpatch(dich, f); } catch { }
                cach = "Phần này dùng thứ không còn trong game nên đã tháo ra, phần còn lại của mod vẫn chạy.";
                Log($"Tháo {Ten(f)}: {loi.Message}");
            }
            GhiChay(f.DeclaringType?.Assembly, cho[0].Va.owner, $"{Ten(f)} (sửa {Ten(cho[0].Dich)})", e, cach);
        }

        private static bool GoChen(MethodBase goc, Exception e)
        {
            if (Harmony.GetPatchInfo(goc) is not { Transpilers.Count: > 0 } i) return false;
            Patch p = i.Transpilers.OrderBy(x => x.index).Last();
            try { May.Unpatch(goc, p.PatchMethod); } catch { return false; }
            GhiChay(p.PatchMethod.DeclaringType?.Assembly, p.owner, $"{Ten(p.PatchMethod)} (sửa {Ten(goc)})", e, "Phần này làm hỏng một hàm của game nên đã tháo ra, phần còn lại của mod vẫn chạy.");
            return true;
        }

        private static MethodBase? HamGoc(StackFrame k) { try { return Harmony.GetOriginalMethodFromStackframe(k); } catch { return null; } }

        private static readonly HashSet<string> TenHam = new(StringComparer.OrdinalIgnoreCase) { "draw", "update", "updateWhenCurrentLocation", "updateWhenNotCurrentLocation", "updateWhenFarmNotCurrentLocation", "updateMovement", "tickUpdate", "drawAboveFrontLayer", "drawAboveAlwaysFrontLayer", "drawAboveAllLayers", "drawInMenu", "drawWhenHeld", "drawShadow", "behaviorAtGameTick", "performTenMinuteUpdate", "minutesElapsed", "MovePosition", "drawBreathing" };
        private static readonly Type[] VatThe = { typeof(Character), typeof(StardewValley.TerrainFeatures.TerrainFeature), typeof(Item), typeof(StardewValley.Buildings.Building), typeof(StardewValley.BellsAndWhistles.Critter), typeof(TemporaryAnimatedSprite), typeof(StardewValley.Projectiles.Projectile), typeof(StardewValley.Menus.IClickableMenu) };

        /// <summary>Không phải lỗi trong phần sửa của mod: tìm vật thể gần chỗ lỗi nhất. Lỗi tới lần thứ 3 thì chặn riêng nó; gần tới ngưỡng SMAPI đóng game (60) mà vẫn lỗi thì chặn cả màn vẽ của địa điểm.</summary>
        /// <returns>true nếu lỗi nằm ở một vật thể đang được theo dõi.</returns>
        private static bool ChanVatThe(StackFrame[] khung, Exception e)
        {
            MethodInfo? chon = null, rong = null;
            foreach (StackFrame k in khung)
            {
                MethodInfo? m = (k.GetMethod() is { DeclaringType: not null } t ? t : HamGoc(k)) as MethodInfo;
                if (m == null || m.ReturnType != typeof(void) || m.IsStatic || m.ContainsGenericParameters || m.DeclaringType is not { } lop || !TenHam.Contains(m.Name)) continue;
                if (VatThe.Any(v => v.IsAssignableFrom(lop)) && lop != typeof(Farmer)) { chon = m; break; }
                if (rong == null && typeof(GameLocation).IsAssignableFrom(lop)) rong = m;
            }
            MethodInfo? lay = chon ?? rong;
            if (lay == null || typeof(StardewValley.Menus.IClickableMenu).IsAssignableFrom(lay.DeclaringType!)) return false;    // menu hỏng thì SMAPI tự đóng menu
            string khoa = lay.DeclaringType + "." + lay.Name;
            int lan = LanVatThe[khoa] = LanVatThe.GetValueOrDefault(khoa) + 1;
            if (lan < (chon != null ? 3 : 45) || !DaBoc.Add(lay)) return true;
            try
            {
                May.Patch(lay, finalizer: new HarmonyMethod(typeof(ChongVang), nameof(Nuot)));
                Log($"{Ten(lay)} lỗi liên tục, từ giờ bỏ qua vật thể bị lỗi: {e}");
                string ma = khung.Select(k => k.GetMethod()?.DeclaringType?.Assembly).Select(DanhSachMod.Tim).FirstOrDefault(x => x != null)?.Ma ?? "";
                Kho.Ghi(new SuCo { MaMod = ma, TenMod = ma == "" ? "Chưa rõ mod nào" : DanhSachMod.TimMa(ma)!.Value.Ten, Loai = ma == "" ? Loai.LoiGame : Loai.LoiLucChay, Nang = true, Loi = $"{e.GetType().Name} in {Ten(lay)}: {DocLoi.Dong(e.Message)}", KyThuat = e.ToString(), DaDo = "Vật thể bị lỗi được bỏ qua, game vẫn chạy." });
            }
            catch (Exception loi) { Log($"Không chặn được {Ten(lay)}: {loi.Message}"); }
            return true;
        }

        private static void GhiChay(Assembly? a, string chu, string cho, Exception e, string cach)
        {
            (string Ma, string Ten) m = DanhSachMod.Tim(a) ?? DanhSachMod.TimMa(chu) ?? (chu, chu);
            Log($"{m.Ten}: {cho} báo lỗi. {cach}\n{e}");
            Kho.Ghi(new SuCo { MaMod = m.Ma, TenMod = m.Ten, Loai = Loai.LoiLucChay, Loi = $"{e.GetType().Name} in {cho}: {DocLoi.Dong(e.Message)}", KyThuat = e.ToString(), DaDo = cach });
        }

        /// <summary>Mod dùng sự kiện SMAPI 2: SMAPI không biết các hàm này nên tự ghi lỗi thay nó.</summary>
        public static void BaoLoiSuKien(Delegate h, Exception e)
        {
            string cho = $"{h.Method.DeclaringType?.FullName}.{h.Method.Name}";
            if (DaBaoSuKien.TryGetValue(cho, out int n) && n >= 5) return;
            DaBaoSuKien[cho] = n + 1;
            GhiChay(h.Method.DeclaringType?.Assembly, "", cho, e, "Lần gọi bị lỗi được bỏ qua, mod vẫn chạy tiếp.");
        }
        private static readonly Dictionary<string, int> DaBaoSuKien = new();

        private static Exception? Nuot(Exception? __exception, MethodBase __originalMethod)
        {
            if (__exception != null) Dem(__originalMethod, __exception);
            return null;
        }

        private static Exception? NuotDung(Exception? __exception, MethodBase __originalMethod, ref bool __result)
        {
            if (__exception == null) return null;
            Dem(__originalMethod, __exception);
            __result = true;    // hàm gốc của game vẫn phải chạy
            return null;
        }

        private static readonly Dictionary<MethodBase, int> LanNuot = new();
        private static void Dem(MethodBase m, Exception e)
        {
            int n;
            lock (LanNuot) n = LanNuot[m] = LanNuot.GetValueOrDefault(m) + 1;
            if (n is 1 or 100 or 10000) Log($"Đã chặn lỗi lần {n} ở {Ten(m)}: {e.GetType().Name}: {e.Message}");
        }

        private static string Ten(MethodBase? m) => m == null ? "?" : $"{m.DeclaringType?.FullName}.{m.Name}";

        // ---- nhật ký ----

        private static readonly Dictionary<string, (int Lan, long Luc)> LapLai = new();

        /// <returns>false nếu lời báo này vừa ghi rồi, khỏi ghi nữa.</returns>
        private static bool TruocLog(string source, string message, object level)
        {
            if (DangLam) return true;
            if (source == "SMAPI" && message.Contains("Broken code in ", StringComparison.Ordinal)) { MaHong.Ghi(message); return true; }
            int muc = (int)Convert.ChangeType(level, typeof(int));     // 0 Trace, 1 Debug, 2 Info, 3 Warn, 4 Error, 5 Alert
            if (muc is < 3 or > 5 || string.IsNullOrEmpty(message)) return true;
            DangLam = true;
            try
            {
                Exception? e = LoiVuaRoi;
                LoiVuaRoi = null;
                if (!DaLo) DanhSachMod.GhiNhatKy(source, message, muc, e);
                DaLo = false;
                if (muc < 4) return true;
                string khoa = source + "|" + (message.Length > 300 ? message[..300] : message);
                long nay = Environment.TickCount64;
                lock (LapLai)
                {
                    if (LapLai.Count > 500) LapLai.Clear();
                    LapLai.TryGetValue(khoa, out var c);
                    if (nay - c.Luc > 10000) c.Lan = 0;     // lâu rồi mới lại: coi như lần đầu
                    LapLai[khoa] = (c.Lan + 1, c.Lan >= 10 ? c.Luc : nay);
                    return c.Lan < 10;      // 10 lần đầu ghi đủ, sau đó 10 giây một đợt
                }
            }
            catch { return true; }
            finally { DangLam = false; }
        }

        private static void TruocVang() { BaoSuCo.Vang = true; DauVang.Ghi(true); }
    }

    /// <summary>Nhớ lần chơi trước kết thúc ra sao, để lần mở này chỉ được mod đáng nghi.</summary>
    internal static class DauVang
    {
        public static string Tep = "";

        /// <summary>Đặt lúc vào ván, xóa lúc thoát đàng hoàng hoặc về màn hình chính.</summary>
        public static void Ghi(bool vang)
        {
            try
            {
                if (Tep == "") return;
                SuCo? s = Kho.TatCa().LastOrDefault(x => x.MaMod != "" && x.Loai is Loai.LoiLucChay or Loai.LoiKhoiDong or Loai.LoiGame && x.DaDo == "");
                File.WriteAllLines(Tep, new[] { vang ? "vang" : "dang-choi", s?.MaMod ?? "", s?.TenMod ?? "", DocLoi.Dong(s?.Loi ?? "") });
            }
            catch { }
        }

        public static void Xoa() { try { if (Tep != "") File.Delete(Tep); } catch { } }

        public static void DocLanTruoc()
        {
            if (Tep == "" || !File.Exists(Tep)) return;
            string[] d = File.ReadAllLines(Tep);
            Xoa();
            if (d.Length < 4 || d[0] != "vang" && d[1] == "") return;   // tắt ngang bằng trình quản lý ứng dụng cũng để lại dấu: không có mod nào báo lỗi thì thôi
            string nhatKy = "";
            try { string f = Path.Combine(Constants.LogDir, "SMAPI-crash.txt"); if (d[0] == "vang" && File.Exists(f)) nhatKy = Cuoi(File.ReadAllText(f), 5000); } catch { }
            Kho.Ghi(new SuCo { MaMod = d[1], TenMod = d[1] == "" ? "Lần chơi trước" : d[2], Loai = d[1] == "" ? Loai.LoiGame : Loai.VangGame, Nang = true, Loi = d[3] == "" ? "The game crashed in the previous session." : d[3], KyThuat = nhatKy });
        }

        private static string Cuoi(string s, int n) => s.Length > n ? s[^n..] : s;
    }
}

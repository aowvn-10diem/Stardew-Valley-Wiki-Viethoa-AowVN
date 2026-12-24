#if ANDROID
#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace AowVN.MenuMod
{
    /// <summary>SMAPI Android có sẵn danh sách mod tắt (DisabledMods trong .smapi/settings.json), nên dùng danh sách đó thay vì đổi tên thư mục.</summary>
    internal static class CauAndroid
    {
        private static readonly HashSet<string> LucMo = new(StringComparer.OrdinalIgnoreCase);
        private static readonly Type? CaiDat = AccessTools.TypeByName("StardewModdingAPI.Android.Configuration.AndroidSettings");

        private static IEnumerable<string> DangTat()
        {
            object? s = CaiDat?.GetProperty("Current")?.GetValue(null);
            return s is null ? [] : ((IEnumerable)CaiDat!.GetProperty("DisabledMods")!.GetValue(s)!).Cast<string>();
        }

        /// <summary>Danh sách SMAPI đã dùng khi tải mod ở lần chạy này.</summary>
        public static void GhiNhoLucMo() => LucMo.UnionWith(DangTat());

        private static string[] Khoa(MucMod m) => [m.MaMod, Path.GetFileName(m.ThuMuc), m.DuongDan, "Mods/" + m.DuongDan];

        public static void DocTrangThai(MucMod m, string duongDan)
        {
            m.DuongDan = duongDan.Replace('\\', '/');
            bool cham = !m.DangBat;
            var nay = new HashSet<string>(DangTat(), StringComparer.OrdinalIgnoreCase);
            m.DangBat = !cham && !Khoa(m).Any(LucMo.Contains);
            m.MuonBat = !cham && !Khoa(m).Any(nay.Contains);
        }

        public static void Luu(List<MucMod> ds)
        {
            MethodInfo dat = CaiDat?.GetMethod("SetModDisabled") ?? throw new InvalidOperationException("SMAPI Android đã đổi cách tắt mod.");
            var nay = new HashSet<string>(DangTat(), StringComparer.OrdinalIgnoreCase);
            foreach (MucMod m in ds)
            {
                string[] k = Khoa(m).Where(nay.Contains).ToArray();
                if (m.MuonBat)
                {
                    foreach (string x in k)
                        dat.Invoke(null, [x, false]);
                    if (Path.GetFileName(m.ThuMuc).StartsWith('.')) // mod bị tắt kiểu cũ, bằng dấu chấm ở tên thư mục
                    {
                        string moi = Path.Combine(Path.GetDirectoryName(m.ThuMuc)!, Path.GetFileName(m.ThuMuc).TrimStart('.'));
                        if (!Directory.Exists(moi))
                        {
                            Directory.Move(m.ThuMuc, moi);
                            m.ThuMuc = moi;
                        }
                    }
                }
                else if (k.Length == 0 && !Path.GetFileName(m.ThuMuc).StartsWith('.'))
                    dat.Invoke(null, [m.MaMod != "" ? m.MaMod : Path.GetFileName(m.ThuMuc), true]);
            }
        }

        /// <summary>Gọi vỏ app AowVN (Launcher.AowVN). Trả về false nếu đang chạy bằng trình khởi động khác.</summary>
        public static bool Goi(string ham)
        {
            try
            {
                MethodInfo? m = AccessTools.TypeByName("Launcher.AowVN")?.GetMethod(ham);
                m?.Invoke(null, null);
                return m != null;
            }
            catch { return false; }
        }
    }
}
#endif

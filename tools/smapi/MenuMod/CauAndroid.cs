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
            // bật trước: bỏ mã mod khỏi danh sách tắt là mọi bản cùng mã đều bật, bản trùng phải tắt lại sau, bằng đường dẫn
            foreach (MucMod m in ds.OrderByDescending(m => m.MuonBat))
            {
                var nay = new HashSet<string>(DangTat(), StringComparer.OrdinalIgnoreCase);
                string[] k = Khoa(m).Where(nay.Contains).ToArray();
                if (m.MuonBat)
                {
                    foreach (string x in k)
                        dat.Invoke(null, [x, false]);
                    if (Path.GetFileName(m.ThuMuc).StartsWith('.')) // mod bị tắt kiểu cũ, bằng dấu chấm ở tên thư mục
                    {
                        string moi = Path.Combine(Path.GetDirectoryName(m.ThuMuc)!, Path.GetFileName(m.ThuMuc).TrimStart('.'));
                        string goc = moi;
                        for (int i = 2; Directory.Exists(moi); i++) moi = $"{goc} ({i})";
                        Directory.Move(m.ThuMuc, moi);
                        m.DuongDan = m.DuongDan[..^Path.GetFileName(m.ThuMuc).Length] + Path.GetFileName(moi);
                        m.ThuMuc = moi;
                    }
                }
                else if (k.Length == 0 && !Path.GetFileName(m.ThuMuc).StartsWith('.'))
                    dat.Invoke(null, [ds.Any(x => x != m && x.MaMod.Equals(m.MaMod, StringComparison.OrdinalIgnoreCase)) ? m.DuongDan : m.MaMod != "" ? m.MaMod : Path.GetFileName(m.ThuMuc), true]);
            }
        }

        /// <summary>Mod đã xóa thì bỏ khỏi danh sách tắt, không thì cài lại sẽ bị tắt sẵn. Khóa nào còn mod khác dùng thì giữ.</summary>
        public static void Quen(MucMod m, List<MucMod> con)
        {
            MethodInfo? dat = CaiDat?.GetMethod("SetModDisabled");
            var giu = new HashSet<string>(con.SelectMany(Khoa), StringComparer.OrdinalIgnoreCase);
            var nay = new HashSet<string>(DangTat(), StringComparer.OrdinalIgnoreCase);
            foreach (string k in Khoa(m).Where(k => nay.Contains(k) && !giu.Contains(k)))
                dat?.Invoke(null, [k, false]);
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

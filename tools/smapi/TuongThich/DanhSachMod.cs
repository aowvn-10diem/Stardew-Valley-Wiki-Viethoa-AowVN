#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using StardewModdingAPI;

namespace AowVN.TuongThich
{
    /// <summary>Tra xem một đoạn mã, một lời báo hay một thư mục thuộc mod nào. Đọc thêm phần trong của SMAPI vì API công khai chỉ kể mod đã chạy.</summary>
    internal static class DanhSachMod
    {
        internal sealed class BiBo { public IManifest? Manifest; public string ThuMuc = "", Ten = "", LyDo = "", Loi = "", ChiTiet = ""; }

        public static IModRegistry? So;
        public static string ThuMucMods = "";
        public static readonly List<BiBo> CacBiBo = new();
        private static Dictionary<string, (string, string)>? TheoDll;
        private static readonly string[] BoQua = { "AowVN.TuongThich", "AowVN.MenuMod", "SMAPI.ConsoleCommands", "SMAPI.SaveBackup" };

        private static object? Lay(object o, string ten) => o.GetType().GetProperty(ten, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(o);

        public static string? ThuMuc(IModInfo m) => Lay(m, "DirectoryPath") as string;

        public static (string Ma, string Ten)? TimMa(string? ma) => ma is { Length: > 0 } && So?.Get(ma) is { } m ? (m.Manifest.UniqueID, m.Manifest.Name) : null;

        public static (string Ma, string Ten)? Tim(Assembly? a)
        {
            if (a == null || a == typeof(DanhSachMod).Assembly || So == null) return null;
            if (TheoDll == null)
            {
                // một mod có thể kèm nhiều DLL, nên tra theo tên tệp trong thư mục mod
                var ra = new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase);
                foreach (IModInfo m in So.GetAll().Where(m => !m.IsContentPack && !BoQua.Contains(m.Manifest.UniqueID)))
                    try
                    {
                        if (ThuMuc(m) is not { } d) continue;
                        foreach (string f in Directory.EnumerateFiles(d, "*.dll", SearchOption.AllDirectories))
                            ra.TryAdd(Path.GetFileNameWithoutExtension(f), (m.Manifest.UniqueID, m.Manifest.Name));
                        if (Lay(m, "Mod") is IMod mod && mod.GetType().Assembly.GetName().Name is { } t) ra[t] = (m.Manifest.UniqueID, m.Manifest.Name);
                    }
                    catch (IOException) { }
                if (ra.Count == 0) return null;     // SMAPI chưa nạp xong
                TheoDll = ra;
            }
            return a.GetName().Name is { } ten && TheoDll.TryGetValue(ten, out var c) ? c : null;
        }

        /// <summary>Danh sách mod SMAPI vừa nạp thêm xong thì tra lại từ đầu.</summary>
        public static void LamMoi() => TheoDll = null;

        /// <summary>Mod gần chỗ đang chạy nhất, xem theo vết gọi hàm.</summary>
        public static (string Ma, string Ten)? TimVet(StackTrace vet) => vet.GetFrames().Select(k => k.GetMethod()?.DeclaringType?.Assembly).Distinct().Select(Tim).FirstOrDefault(x => x != null);

        // ---- mod SMAPI bỏ ----

        public static void GhiBiBo(object m)
        {
            string lyDo = Lay(m, "FailReason")?.ToString() ?? "";
            if (lyDo == "DisabledByDotConvention") return;
            var b = new BiBo
            {
                Manifest = Lay(m, "Manifest") as IManifest, ThuMuc = Lay(m, "DirectoryPath") as string ?? "", Ten = Lay(m, "DisplayName") as string ?? "?",
                LyDo = lyDo, Loi = Lay(m, "Error") as string ?? "", ChiTiet = Lay(m, "ErrorDetails") as string ?? "",
            };
            CacBiBo.Add(b);
        }

        /// <summary>Đổi danh sách bị bỏ thành lời báo. Gọi sau khi đã biết mod XNB nào được lớp tương thích nhận.</summary>
        public static void BaoBiBo(Func<string, bool> daNhan)
        {
            var id = new HashSet<string>(So!.GetAll().Select(m => m.Manifest.UniqueID), StringComparer.OrdinalIgnoreCase);
            foreach (BiBo b in CacBiBo.Where(b => !daNhan(b.ThuMuc)))
            {
                Loai loai = DocLoi.TuSmapi(b.LyDo, b.Loi);
                var s = new SuCo { MaMod = b.Manifest?.UniqueID ?? Path.GetFileName(b.ThuMuc), TenMod = b.Ten, Loai = loai, Nang = loai is not (Loai.KhongPhaiMod or Loai.BiChan), Loi = b.Loi, KyThuat = b.ChiTiet };
                switch (loai)
                {
                    case Loai.ThieuMod:
                        s.Can.AddRange(DocLoi.TenThieu(b.Loi).Select(x => x.Ten));
                        break;
                    case Loai.ModCanCu:
                        s.Can.AddRange(Regex.Matches(b.Loi, @"(?:^.*?some mods: |, )(.+?) \(needs (\S+) or later\)").Select(x => $"{x.Groups[1].Value} (từ bản {x.Groups[2].Value})"));
                        break;
                    case Loai.DuaVaoModHong:
                        s.Can.AddRange(Regex.Matches(b.Loi, @"needs the '(.+?)' mod").Select(x => x.Groups[1].Value));
                        break;
                }
                Kho.Ghi(s);
            }
        }

        // ---- lời báo trong nhật ký ----

        public static void GhiNhatKy(string nguon, string loi, int muc, Exception? e)
        {
            if (So == null || nguon is "SMAPI" or "Tương thích mod" || loi.StartsWith("[Tương thích]", StringComparison.Ordinal)) return;
            if (muc == 3 && !DocLoi.DangNoi(nguon, loi)) return;
            Loai loai = DocLoi.TuNhatKy(nguon, loi);
            (string Ma, string Ten)? m = null;
            if (nguon == "game")
            {
                m = e != null ? TimVet(new StackTrace(e, false)) : TimVet(new StackTrace(false));
                m ??= DocLoi.AiVa(loi).Select(TimMa).FirstOrDefault(x => x != null);
                if (loai == Loai.LoiLucChay && m == null)
                {
                    if (muc < 4 || !loi.StartsWith("An error occurred in the", StringComparison.Ordinal)) return;      // game tự báo chuyện vặt, không có mod nào dính
                    loai = Loai.LoiGame;
                }
            }
            else
            {
                IModInfo? chu = So.GetAll().FirstOrDefault(x => x.Manifest.Name == nguon);
                if (chu != null && BoQua.Contains(chu.Manifest.UniqueID)) return;
                // mod khung (Content Patcher, Json Assets...) báo lỗi hộ các gói của nó: nêu đúng tên gói
                IModInfo? goi = chu == null ? null : So.GetAll().Where(x => x.IsContentPack && string.Equals(x.Manifest.ContentPackFor?.UniqueID, chu.Manifest.UniqueID, StringComparison.OrdinalIgnoreCase) && x.Manifest.Name.Length > 3 && loi.Contains(x.Manifest.Name, StringComparison.OrdinalIgnoreCase)).OrderByDescending(x => x.Manifest.Name.Length).FirstOrDefault();
                chu = goi ?? chu;
                m = chu != null ? (chu.Manifest.UniqueID, chu.Manifest.Name) : (nguon, nguon);
            }
            var s = new SuCo { MaMod = m?.Ma ?? "", TenMod = m?.Ten ?? "Chưa rõ mod nào", Loai = loai, Nang = loai == Loai.LoiKhoiDong, Loi = DocLoi.LoiChinh(loi), KyThuat = e != null ? loi + "\n" + e : loi };
            if (loai == Loai.ThieuTieng && Regex.Match(loi, @"audio ID '([^']+)'|Error loading sound: (\S+)") is { Success: true } a)
            {
                string cue = a.Groups[1].Success ? a.Groups[1].Value : Path.GetFileName(a.Groups[2].Value);
                (s.Can, s.Loi) = (new List<string> { cue }, "Missing audio cue or sound file.");
                s.KyThuat = DocLoi.Dong(loi);
            }
            Kho.Ghi(s);
        }

        /// <summary>Đoán mod từ tên tài nguyên kiểu Mods/Ma.Mod/hinh.</summary>
        public static (string Ma, string Ten)? TimTaiNguyen(string ten)
        {
            string t = "/" + ten.Replace('\\', '/').Replace('_', '/') + "/", g = "/" + ten.Replace('\\', '/');
            foreach (IModInfo m in So?.GetAll() ?? Array.Empty<IModInfo>())
                if (!BoQua.Contains(m.Manifest.UniqueID) && (t.Contains("/" + m.Manifest.UniqueID + "/", StringComparison.OrdinalIgnoreCase) || g.Contains(m.Manifest.UniqueID, StringComparison.OrdinalIgnoreCase)))
                    return (m.Manifest.UniqueID, m.Manifest.Name);
            return null;
        }
    }
}

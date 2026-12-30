using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace BoCaiPc
{
    /// <summary>Một thư mục game tìm được. LyDo khác null là không cài được, kèm lý do cho người chơi.</summary>
    class Game
    {
        public string Nguon, Duong, Ban, LyDo;
        public bool DaCai;
        public override string ToString() => Nguon + ": " + Duong;
    }

    /// <summary>Tìm game đã cài qua Steam, GOG, Epic. Không quét cả ổ đĩa.</summary>
    static class TimGame
    {
        const string SteamId = "413150", GogId = "1453375253";
        public const string BanHoTro = "1.6.15";

        public static List<Game> Tim(Action<string> ghi)
        {
            var ra = new List<Game>();
            var co = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var nguon in new (string ten, Func<Action<string>, IEnumerable<string>> tim)[] { ("Steam", Steam), ("GOG", Gog), ("Epic Games", Epic) })
            {
                var ds = new List<string>();
                try { ds.AddRange(nguon.tim(ghi)); }
                catch (Exception e) { ghi("Lỗi khi dò " + nguon.ten + ": " + e.Message); }
                int truoc = ra.Count;
                foreach (var d in ds)
                {
                    string p = Chuan(d);
                    if (p != null && LaGame(p) && co.Add(p)) ra.Add(Xem(p, nguon.ten));
                }
                ghi("Dò " + nguon.ten + ": " + (ra.Count == truoc ? "không thấy game" : string.Join("; ", ra.Skip(truoc).Select(g => g.Duong + " (bản " + g.Ban + ")"))));
            }
            return ra;
        }

        public static string Chuan(string d)
        {
            if (string.IsNullOrWhiteSpace(d)) return null;
            try { return Path.GetFullPath(d.Trim().Trim('"').Replace('/', Path.DirectorySeparatorChar)).TrimEnd('\\', '/'); }
            catch (Exception) { return null; }
        }

        public static bool LaGame(string d) => File.Exists(Path.Combine(d, "Stardew Valley.exe")) && Directory.Exists(Path.Combine(d, "Content"));

        public static Game Xem(string d, string nguon)
        {
            var g = new Game { Nguon = nguon, Duong = d, Ban = "?" };
            string dll = Path.Combine(d, "Stardew Valley.dll");
            if (File.Exists(dll)) g.Ban = FileVersionInfo.GetVersionInfo(dll).FileVersion ?? "?";
            else g.LyDo = "bản game quá cũ (trước 1.5.5)";
            if (g.LyDo == null && !(g.Ban + ".").StartsWith(BanHoTro + ".")) g.LyDo = "game bản " + g.Ban + ", bộ cài này chỉ dành cho " + BanHoTro;
            g.DaCai = File.Exists(CaiDat.SoCai(d));
            return g;
        }

        static IEnumerable<string> Khoa(RegistryHive goc, string khoa, string ten)
        {
            foreach (var kieu in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                string v = null;
                try
                {
                    using (var b = RegistryKey.OpenBaseKey(goc, kieu))
                    using (var k = b.OpenSubKey(khoa)) v = k?.GetValue(ten) as string;
                }
                catch (Exception) { }
                if (!string.IsNullOrEmpty(v)) yield return v;
            }
        }

        static string ThuMuc(Environment.SpecialFolder f, params string[] t) => Path.Combine(new[] { Environment.GetFolderPath(f) }.Concat(t).ToArray());

        static IEnumerable<string> Steam(Action<string> ghi)
        {
            var goc = Khoa(RegistryHive.CurrentUser, @"Software\Valve\Steam", "SteamPath")
                .Concat(Khoa(RegistryHive.LocalMachine, @"SOFTWARE\Valve\Steam", "InstallPath"))
                .Concat(new[] { ThuMuc(Environment.SpecialFolder.ProgramFilesX86, "Steam") })
                .Select(Chuan).Where(x => x != null && Directory.Exists(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var kho = new List<string>(goc);
            foreach (var g in goc)
                foreach (var t in new[] { Path.Combine(g, "steamapps", "libraryfolders.vdf"), Path.Combine(g, "config", "libraryfolders.vdf") })
                    if (File.Exists(t))
                        // bản mới ghi "path" "D:\\Steam", bản cũ ghi "1" "D:\\Steam"
                        foreach (Match m in Regex.Matches(File.ReadAllText(t), "\"(?:path|\\d+)\"\\s+\"([^\"]*[\\\\/][^\"]*)\""))
                            kho.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
            foreach (var k in kho.Select(Chuan).Where(x => x != null).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                string ten = "Stardew Valley", acf = Path.Combine(k, "steamapps", "appmanifest_" + SteamId + ".acf");
                if (File.Exists(acf))
                {
                    string s = File.ReadAllText(acf);
                    string Lay(string n) => Regex.Match(s, "\"" + n + "\"\\s+\"([^\"]*)\"", RegexOptions.IgnoreCase).Groups[1].Value;
                    if (Lay("installdir") != "") ten = Lay("installdir");
                    ghi("Steam: " + acf + ", buildid " + Lay("buildid") + ", nhánh " + (Lay("BetaKey") == "" ? "chính" : Lay("BetaKey")));
                }
                yield return Path.Combine(k, "steamapps", "common", ten);
            }
        }

        static IEnumerable<string> Gog(Action<string> ghi) =>
            Khoa(RegistryHive.LocalMachine, @"SOFTWARE\GOG.com\Games\" + GogId, "path")
                .Concat(Khoa(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\" + GogId + "_is1", "InstallLocation"))
                .Concat(Khoa(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\" + GogId + "_is1", "InstallLocation"))
                .Concat(new[] { ThuMuc(Environment.SpecialFolder.ProgramFilesX86, "GOG Galaxy", "Games", "Stardew Valley"), Path.Combine(Path.GetPathRoot(Environment.SystemDirectory) ?? @"C:\", "GOG Games", "Stardew Valley") });

        static IEnumerable<string> Epic(Action<string> ghi)
        {
            // Epic ghi mỗi game một tệp .item (JSON). Không dựa vào mã game: thư mục nào có Stardew Valley thì nhận.
            string kho = ThuMuc(Environment.SpecialFolder.CommonApplicationData, "Epic", "EpicGamesLauncher", "Data", "Manifests");
            var tep = Directory.Exists(kho) ? Directory.GetFiles(kho, "*.item").ToList() : new List<string>();
            tep.Add(ThuMuc(Environment.SpecialFolder.CommonApplicationData, "Epic", "UnrealEngineLauncher", "LauncherInstalled.dat"));
            foreach (var t in tep.Where(File.Exists))
                foreach (Match m in Regex.Matches(File.ReadAllText(t), "\"InstallLocation\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\""))
                    yield return Regex.Unescape(m.Groups[1].Value.Replace(@"\/", "/"));
            yield return ThuMuc(Environment.SpecialFolder.ProgramFiles, "Epic Games", "Stardew Valley");
            yield return ThuMuc(Environment.SpecialFolder.ProgramFiles, "Epic Games", "StardewValley");
        }
    }
}

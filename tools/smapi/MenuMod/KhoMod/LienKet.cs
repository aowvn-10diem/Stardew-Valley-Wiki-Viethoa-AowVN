#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace AowVN.KhoMod
{
    /// <summary>Nhận link trang mod mà người chơi dán vào ô tìm.</summary>
    public static class LienKet
    {
        private static readonly Regex Dang = new(@"nxm://\S+|(?:https?://)?(?:[\w-]+\.)*(?:nexusmods\.com|curseforge\.com|moddrop\.com|github\.com|aow\.vn)/\S*|https?://\S+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly (Regex Mau, string Dau)[] Trang = new[]
        {
            (@"nexusmods\.com/(?:games/)?stardewvalley/mods/(\d+)", "nexus-"),
            (@"^nxm://stardewvalley/mods/(\d+)", "nexus-"),
            (@"moddrop\.com/stardew-valley/mods/(\d+)", "moddrop-"),
            (@"curseforge\.com/projects/(\d+)", "curseforge-"),
            (@"curseforge\.com/stardewvalley/[\w-]+/([\w-]+)", "curseforge/"),
            (@"^(?:https?://)?(?:www\.)?github\.com/([\w.-]+/[\w.-]+)", "github/"),
            (@"aow\.vn/mod/[^#]*#([a-z]+-\d+)$", ""),
        }.Select(x => (new Regex(x.Item1, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant), x.Item2)).ToArray();

        /// <summary>Khóa để tra trong kho ("nexus-1915", "github/chủ/repo"). null: đây là chữ thường, không phải link. "": là link nhưng không phải trang mod Stardew Valley.</summary>
        public static string? Doc(string chu) => Tach(chu).Khoa;

        /// <summary>Phần link nhận ra được, bỏ https:// và phần đuôi, để hiện vừa ô tìm. Không phải link mod thì trả lại nguyên chữ.</summary>
        public static string Gon(string chu) => Tach(chu).Gon;

        private static (string? Khoa, string Gon) Tach(string chu)
        {
            Match m = Dang.Match(chu);
            if (!m.Success)
                return (null, chu);
            string link = m.Value.TrimEnd('.', ',', ')', ']', '>', '"', '\'');
            foreach ((Regex mau, string dau) in Trang)
                if (mau.Match(link) is { Success: true } x)
                {
                    string k = dau + x.Groups[1].Value.ToLowerInvariant();
                    string gon = Regex.Replace(x.Value.Replace("nxm://", "nexusmods.com/", StringComparison.OrdinalIgnoreCase), @"^(https?://)?(www\.)?", "", RegexOptions.IgnoreCase);
                    return (k.EndsWith(".git", StringComparison.Ordinal) ? k[..^4] : k, gon);
                }
            return ("", chu);
        }

        /// <summary>Các mod trong kho ứng với một khóa link. Một repo GitHub có thể chứa nhiều mod.</summary>
        public static async Task<List<MucTim>> Tim(Kho kho, List<MucTim> ds, string khoa, bool android)
        {
            List<MucTim> ra = ds.Where(m => m.K == khoa).ToList();
            if (ra.Count > 0 || khoa == "")
                return ra;
            var ks = new HashSet<string>(await kho.TraLink(khoa).ConfigureAwait(false));
            return Kho.Xep(ds.Where(m => ks.Contains(m.K)), android).ToList();
        }
    }
}

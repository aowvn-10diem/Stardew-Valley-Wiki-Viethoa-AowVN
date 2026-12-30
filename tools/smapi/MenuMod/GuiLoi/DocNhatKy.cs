#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace AowVN.GuiLoi
{
    /// <summary>Đọc nhật ký SMAPI: tách từng lời báo, tìm lỗi làm game dừng, lấy danh sách mod.</summary>
    internal static class DocNhatKy
    {
        /// <summary>Một lời báo: dòng đầu dạng "[10:44:12 ERROR SMAPI] ...", các dòng sau không có đầu ngoặc là phần tiếp.</summary>
        internal readonly record struct Loi(string Muc, string Nguon, string Chu)
        {
            public bool Nang => this.Muc is "ERROR" or "ALERT";
            public bool CoVet => Vet.IsMatch(this.Chu);
        }

        private static readonly Regex DongDau = new(@"^\[\d\d:\d\d:\d\d (TRACE|DEBUG|INFO|WARN|ERROR|ALERT)\s*(?:screen_\d+ )?([^\]]*)\] ?");
        private static readonly Regex Vet = new(@"^\s+at \S", RegexOptions.Multiline);

        public static List<Loi> Tach(string s)
        {
            var ra = new List<Loi>();
            var b = new StringBuilder();
            string muc = "", nguon = "";
            void Xong() { if (b.Length > 0) ra.Add(new Loi(muc, nguon, b.ToString().TrimEnd())); b.Clear(); }
            foreach (string d in s.Split('\n'))
            {
                Match m = DongDau.Match(d);
                if (m.Success) { Xong(); (muc, nguon) = (m.Groups[1].Value, m.Groups[2].Value.Trim()); }
                b.Append(d.TrimEnd('\r')).Append('\n');
            }
            Xong();
            return ra;
        }

        /// <summary>Lỗi đáng xem nhất: lời báo nặng cuối cùng có vết lỗi, không có thì lời báo nặng cuối cùng. Rỗng nếu nhật ký không có lỗi nào.</summary>
        public static string LoiChinh(List<Loi> ds)
        {
            Loi[] nang = ds.Where(l => l.Nang && !l.Chu.Contains("The game crashed last time you played")).ToArray();
            if (nang.Length == 0) return "";
            Loi chon = nang.LastOrDefault(l => l.CoVet);
            // lỗi có vết nhưng đã lâu, sau đó game còn báo nhiều chuyện khác: lấy lời báo cuối cho khỏi đổ oan
            if (chon.Chu == null || Array.LastIndexOf(nang, chon) < nang.Length - 40) chon = nang[^1];
            string cuoi = nang[^1].Chu;
            return Ngan(chon.Chu, 6000) + (cuoi != chon.Chu && cuoi.Contains("game crashed", StringComparison.OrdinalIgnoreCase) ? "\n" + Ngan(cuoi, 600) : "");
        }

        /// <summary>Tên và số bản các mod, bỏ phần mô tả.</summary>
        public static string DanhSachMod(List<Loi> ds)
        {
            var b = new StringBuilder();
            bool trong = false;
            foreach (Loi l in ds)
            {
                if (l.Nguon != "SMAPI") { trong = false; continue; }
                string chu = DongDau.Replace(l.Chu, "");
                if (Regex.IsMatch(chu, @"^Loaded \d+ (mods|content packs)")) trong = true;
                else if (chu.TrimStart().StartsWith("Skipped mods", StringComparison.Ordinal)) trong = true;
                else if (!chu.StartsWith("   ", StringComparison.Ordinal)) { trong = false; continue; }
                if (trong) b.Append(chu.Split(" | ")[0].TrimEnd()).Append('\n');
            }
            return b.ToString().TrimEnd();
        }

        /// <summary>Mọi lời báo WARN trở lên, lời giống nhau chỉ giữ một, mới nhất ở cuối.</summary>
        public static string CacLoi(List<Loi> ds, int toiDa)
        {
            var ra = new List<string>();
            var thay = new HashSet<string>();
            int dai = 0;
            foreach (Loi l in ds.Where(l => l.Nang || l.Muc == "WARN").Reverse())
            {
                if (!thay.Add(Regex.Replace(DongDau.Replace(l.Chu, ""), @"\d+", "#"))) continue;
                string s = Ngan(l.Chu, 1500);
                if ((dai += s.Length + 1) > toiDa) { ra.Add("... (còn lỗi cũ hơn, xem tệp gốc trên máy người chơi)"); break; }
                ra.Add(s);
            }
            ra.Reverse();
            return string.Join("\n", ra);
        }

        public static string Ngan(string s, int dai) => s.Length <= dai ? s : s[..Cat(s, dai)] + "\n... (đã cắt)";
        public static string Cuoi(string s, int dai) => s.Length <= dai ? s : "... (đã cắt phần trước)\n" + s[Cat(s, s.Length - dai)..];
        /// <summary>Không cắt giữa một ký tự ghép đôi.</summary>
        private static int Cat(string s, int i) => i > 0 && i < s.Length && char.IsLowSurrogate(s[i]) ? i - 1 : i;
    }
}

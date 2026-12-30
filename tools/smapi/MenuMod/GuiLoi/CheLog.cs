#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using AowVN.TuongThich;

namespace AowVN.GuiLoi
{
    /// <summary>
    /// Che thông tin riêng trong nhật ký trước khi ghi ra tệp gom. Phần đường dẫn, email dùng chung DocLoi.Che với nút Gói cho AI; ở đây thêm những thứ
    /// chỉ đáng ngại khi nhật ký thành công khai: tên máy, tên tài khoản, địa chỉ mạng, khóa, số Steam, tên ván. Máy nhận che lại lần nữa (tools/nhan-loi).
    /// </summary>
    public sealed class CheLog
    {
        private readonly (string That, string Thay)[] Duong;
        private readonly (Regex Tim, string Thay)[] Ten;

        /// <param name="duong">Thư mục thật và chữ thay, thư mục con đứng trước thư mục cha.</param>
        /// <param name="nguoi">Tên tài khoản trên máy.</param>
        /// <param name="may">Tên máy.</param>
        public CheLog(IEnumerable<(string That, string Thay)> duong, string nguoi, string may)
        {
            // "/" hay "C:\" mà thay thì nát cả nhật ký; đường dẫn không trọn (máy không khai thư mục dữ liệu) như "StardewValley" thì thay nhầm cả tên lớp của game
            this.Duong = duong.Where(d => d.That.TrimEnd('/', '\\').Length > 3 && Regex.IsMatch(d.That, @"^(/|\\\\|[A-Za-z]:[\\/])")).ToArray();
            this.Ten = new[] { (nguoi, "<nguoi-choi>"), (may, "<ten-may>") }.Where(t => DangChe(t.Item1))
                .Select(t => (new Regex($@"(?<![\w.]){Regex.Escape(t.Item1)}(?![\w.])", RegexOptions.IgnoreCase), t.Item2)).ToArray();
        }

        /// <summary>Tên quá ngắn hoặc là từ hay gặp thì không che riêng: chúng không chỉ ra ai, mà thay thì hỏng nhật ký.</summary>
        private static bool DangChe(string s) => s.Length >= 3 && !Thuong.Contains(s);
        private static readonly HashSet<string> Thuong = new(StringComparer.OrdinalIgnoreCase)
            { "user", "users", "root", "admin", "administrator", "player", "game", "mod", "mods", "smapi", "stardew", "android", "mobile", "localhost", "switch", "windows", "system", "guest", "home", "public", "default", "owner" };

        // bốn số cách nhau bằng dấu chấm cũng là số bản (4.5.2.5, Version=13.0.0.0): chỉ che khi giống địa chỉ thật
        private static readonly Regex Ip4 = new(@"(?<!version[=: ]\s*|[\w.-])(\d{1,3})\.(\d{1,3})\.(\d{1,3})\.(\d{1,3})(:\d{1,5})?(?![\w.-])", RegexOptions.IgnoreCase);
        private static readonly Regex Ip6 = new(@"(?<![\w:])(?:(?:[0-9a-f]{1,4}:){7}[0-9a-f]{1,4}|(?:[0-9a-f]{1,4}:){1,6}(?::[0-9a-f]{1,4}){1,6})(?![\w:])", RegexOptions.IgnoreCase);
        private static readonly (Regex, string)[] Khac =
        {
            (new(@"\b(?:gh[pousr]_\w{20,}|github_pat_\w{20,}|sk-[\w-]{20,}|AIza[\w-]{30,}|xox[abprs]-[\w-]{10,}|eyJ[\w-]{10,}\.[\w-]{10,}\.[\w-]+)"), "<khoa>"),
            (new(@"\b(bearer)\s+[\w.~+/=-]{8,}", RegexOptions.IgnoreCase), "$1 <khoa>"),
            (new(@"\b((?:pass(?:word|wd)?|api[_-]?key|(?:access|auth|refresh)?[_-]?token|secret|authorization)[""']?\s*[:=]\s*[""']?)(?!<)[\w.~+/-]{8,}=*", RegexOptions.IgnoreCase), "$1<khoa>"),
            (new(@"([\\/]Saves[\\/]+)[^\\/\r\n'""]+", RegexOptions.IgnoreCase), "$1<ten-van>"),
            (new(@"(?<=')[^'\r\n]{1,40}_\d{6,}(?=')"), "<ten-van>"),
            (new(@"(/(?:run/)?media/)(?!<)[^/\s""']+"), "$1<nguoi-choi>"),
            (new(@"(?<![\w.])-?\d{16,20}(?![\w.])"), "<so-nguoi-choi>"),       // số Steam và số người chơi của ván nhiều người
        };

        public string Che(string s)
        {
            s = Sach(s);
            s = DocLoi.Che(s, this.Duong);
            foreach (var (tim, thay) in Khac) s = tim.Replace(s, thay);
            s = Ip4.Replace(s, m =>
            {
                int[] o = Enumerable.Range(1, 4).Select(i => int.Parse(m.Groups[i].Value)).ToArray();
                bool that = o.All(x => x < 256) && o[0] != 0 && o[0] != 127;
                bool rieng = o[0] == 10 && o.Skip(1).Any(x => x > 0) || o[0] == 192 && o[1] == 168 || o[0] == 172 && o[1] is >= 16 and < 32;
                return that && (m.Groups[5].Success || rieng || o.Max() >= 64) ? "<dia-chi-mang>" : m.Value;
            });
            s = Ip6.Replace(s, m => Regex.IsMatch(m.Value, "[0-9a-f]{3}", RegexOptions.IgnoreCase) ? "<dia-chi-mang>" : m.Value);     // 12:30:45 không phải địa chỉ
            foreach (var (tim, thay) in this.Ten) s = tim.Replace(s, thay);
            return s;
        }

        /// <summary>Bỏ ký tự điều khiển, ký tự đảo chiều và ký tự tàng hình: chúng làm chữ người đọc thấy khác chữ thật.</summary>
        public static string Sach(string s)
        {
            s = Regex.Replace(s.Replace("\r\n", "\n").Replace('\r', '\n'), @"\x1b\[[0-9;?]*[A-Za-z]", "");
            var b = new StringBuilder(s.Length);
            foreach (char c in s)
                if (c is '\n' or '\t' || c >= ' ' && c != '\x7f' && c is not (>= '\x80' and < '\xa0') and not (>= '\u200b' and <= '\u200f') and not (>= '\u202a' and <= '\u202e') and not (>= '\u2060' and <= '\u206f') and not '\ufeff')
                    b.Append(c);
            return b.ToString();
        }
    }
}

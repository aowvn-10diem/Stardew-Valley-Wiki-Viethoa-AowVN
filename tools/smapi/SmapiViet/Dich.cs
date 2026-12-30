using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace AowVN.SmapiViet
{
    /// <summary>Dịch chữ SMAPI ghi ra console. Tệp nhật ký vẫn là tiếng Anh để smapi.io/log và người hỗ trợ đọc được.</summary>
    /// <remarks>Mọi lỗi trong lớp này đều trả về câu gốc: bản dịch hỏng thì hiện tiếng Anh, không được làm hỏng SMAPI.
    /// Không dùng Regex, LINQ hay List.Sort: bộ cài SMAPI mang theo .NET đã cắt gọn, thiếu các hàm đó. va_smapi.py kiểm việc này.</remarks>
    public static class Dich
    {
        private sealed class Mau
        {
            public string[] Chu;        // các đoạn chữ cố định, xen giữa là chỗ trống
            public int[] So;            // số của từng chỗ trống: Chu[0] {So[0]} Chu[1] {So[1]} ... Chu[n]
            public string Viet;
        }

        private static readonly Dictionary<string, string> Nguyen = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly List<Mau> CacMau = new List<Mau>();
        private const int SauToiDa = 4;

        static Dich()
        {
            try { Nap(); }
            catch { Nguyen.Clear(); CacMau.Clear(); }
        }

        // ---- thay cho System.Console trong StardewModdingAPI.dll và SMAPI.Installer.dll ----
        public static void WriteLine(string s) { Console.WriteLine(Cau(s)); }
        public static void Write(string s) { Console.Write(Cau(s)); }
        public static void SetTitle(string s) { Console.Title = Cau(s); }

        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        private static extern IntPtr GetConsoleWindow();
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr cuaSo, int kieu);

        /// <summary>Bản gắn thẳng vào game: thu cửa sổ console xuống thanh tác vụ cho gọn. Vẫn bấm mở lại được để đọc lỗi.</summary>
        private static void ThuNhoConsole(string thuMuc)
        {
            if (Path.DirectorySeparatorChar != '\\' || !File.Exists(Path.Combine(thuMuc, "aowvn-tich-hop")))
                return;
            IntPtr c = GetConsoleWindow();
            if (c != IntPtr.Zero)
                ShowWindow(c, 6); // SW_MINIMIZE
        }

        /// <summary>SMAPI gọi hàm này đầu tiên khi chạy. Bật tắt mod theo lựa chọn ở menu MOD trong game. Làm lúc SMAPI vừa chạy vì sau đó Windows khóa DLL của mod.</summary>
        public static void BatTatMod()
        {
            try
            {
                string thuMuc = Path.GetDirectoryName(typeof(Dich).Assembly.Location);
                try { ThuNhoConsole(thuMuc); } catch { /* chỉ để cho gọn */ }
                // Sau khi game văng, SMAPI đứng chờ bấm phím ở cửa sổ console. Cửa sổ đó đang thu nhỏ nên người chơi tưởng game không mở được.
                try { if (File.Exists(Path.Combine(thuMuc, "aowvn-tich-hop"))) File.Delete(Path.Combine(thuMuc, "StardewModdingAPI.crash.marker")); } catch { }
                string tep = Path.Combine(thuMuc, "aowvn-bat-tat-mod.txt");
                if (!File.Exists(tep))
                    return;
                string noiDung = File.ReadAllText(tep);
                File.Delete(tep); // xóa trước để lỗi giữa chừng không lặp lại mãi
                foreach (string d in noiDung.Split('\n'))
                {
                    int t = d.IndexOf('\t');
                    if (t <= 0)
                        continue;
                    string tu = d.Substring(0, t), den = d.Substring(t + 1).Trim();
                    try
                    {
                        if (Directory.Exists(tu) && !Directory.Exists(den))
                            Directory.Move(tu, den);
                    }
                    catch (Exception e) { Console.WriteLine("[SMAPI] Không bật/tắt được mod " + tu + ": " + e.Message); }
                }
            }
            catch { /* không để việc này chặn game */ }
        }

        /// <summary>Dịch một thông báo (có thể nhiều dòng, có thể có tiền tố [SMAPI] hoặc [giờ mức nguồn]).</summary>
        public static string Cau(string s)
        {
            if (string.IsNullOrEmpty(s))
                return s;
            try
            {
                int dau = DauDong(s);
                if (dau > 0)
                    return s.Substring(0, dau) + Than(s.Substring(dau));
                return Than(s);
            }
            catch
            {
                return s;
            }
        }

        private static string Than(string s)
        {
            if (Thu(s, 0, out string ca))
                return ca;
            if (s.IndexOf('\n') < 0)
                return s;

            string[] dong = s.Split('\n');
            for (int i = 0; i < dong.Length; i++)
            {
                string d = dong[i];
                string duoi = d.EndsWith("\r", StringComparison.Ordinal) ? "\r" : "";
                if (duoi.Length > 0)
                    d = d.Substring(0, d.Length - 1);
                if (Thu(d, 0, out string v))
                    dong[i] = v + duoi;
            }
            return string.Join("\n", dong);
        }

        private static bool Thu(string s, int sau, out string ra)
        {
            ra = s;
            int a = 0, b = s.Length;
            while (a < b && char.IsWhiteSpace(s[a])) a++;
            while (b > a && char.IsWhiteSpace(s[b - 1])) b--;
            if (a == b)
                return false;
            string loi = s.Substring(a, b - a);
            string viet = null;

            if (Nguyen.TryGetValue(loi, out string n))
                viet = n;
            else if (loi.IndexOf('\n') < 0) // mẫu có chỗ trống chỉ áp trên từng dòng, tránh nuốt cả khối nhiều dòng
            {
                foreach (Mau m in CacMau)
                {
                    string[] o = Khop(m, loi);
                    if (o == null)
                        continue;
                    viet = Dien(m.Viet, o, sau);
                    break;
                }

                // dòng đầu của 'help <lệnh>': "player_add: Gives the player an item."
                if (viet == null && sau == 0)
                {
                    int t = TenLenh(loi);
                    if (t > 0 && Thu(loi.Substring(t), 1, out string mo))
                        viet = loi.Substring(0, t) + mo;
                }
            }

            if (viet == null)
                return false;
            ra = s.Substring(0, a) + viet + s.Substring(b);
            return true;
        }

        /// <summary>Độ dài tiền tố dạng "[SMAPI] " ở đầu dòng, 0 nếu không có.</summary>
        private static int DauDong(string s)
        {
            if (s[0] != '[')
                return 0;
            int k = s.IndexOf(']');
            if (k < 2 || k + 1 >= s.Length || s[k + 1] != ' ')
                return 0;
            for (int i = 0; i < k; i++)
                if (s[i] == '\n' || s[i] == '\r')
                    return 0;
            return k + 2;
        }

        /// <summary>Độ dài tiền tố dạng "player_add: ", 0 nếu không có.</summary>
        private static int TenLenh(string s)
        {
            int i = 0;
            while (i < s.Length && ((s[i] >= 'a' && s[i] <= 'z') || (i > 0 && (s[i] == '_' || (s[i] >= '0' && s[i] <= '9')))))
                i++;
            return i >= 2 && i + 2 < s.Length && s[i] == ':' && s[i + 1] == ' ' && !char.IsWhiteSpace(s[i + 2]) ? i + 2 : 0;
        }

        /// <summary>Khớp câu với mẫu; chỗ trống có thể rỗng (ví dụ chưa đặt tên nhân vật). Trả về chữ theo số chỗ trống, hoặc null.</summary>
        private static string[] Khop(Mau m, string s)
        {
            if (!s.StartsWith(m.Chu[0], StringComparison.Ordinal))
                return null;
            var o = new string[10];
            int i = m.Chu[0].Length, n = m.So.Length;
            for (int k = 0; k < n; k++)
            {
                string sauDo = m.Chu[k + 1];
                int j;
                if (k == n - 1)
                {
                    j = s.Length - sauDo.Length;
                    if (j < i || !s.EndsWith(sauDo, StringComparison.Ordinal))
                        return null;
                }
                else
                {
                    j = s.IndexOf(sauDo, i, StringComparison.Ordinal);
                    if (j < 0)
                        return null;
                }
                o[m.So[k]] = s.Substring(i, j - i);
                i = j + sauDo.Length;
            }
            return o;
        }

        /// <summary>Vị trí chỗ trống {0} hoặc {0*} kế tiếp, -1 nếu hết.</summary>
        private static int ChoTrong(string s, int tu, out int so, out bool dichTiep, out int dai)
        {
            for (int i = tu; i + 2 < s.Length; i++)
            {
                if (s[i] != '{' || s[i + 1] < '0' || s[i + 1] > '9')
                    continue;
                dichTiep = s[i + 2] == '*';
                dai = dichTiep ? 4 : 3;
                if (i + dai <= s.Length && s[i + dai - 1] == '}')
                {
                    so = s[i + 1] - '0';
                    return i;
                }
            }
            so = 0; dichTiep = false; dai = 0;
            return -1;
        }

        private static string Dien(string viet, string[] o, int sau)
        {
            string ra = "";
            int i = 0, j;
            while ((j = ChoTrong(viet, i, out int so, out bool dichTiep, out int dai)) >= 0)
            {
                string g = o[so] ?? "";
                if (dichTiep && sau < SauToiDa && Thu(g, sau + 1, out string gv))
                    g = gv;
                ra = ra + viet.Substring(i, j - i) + g;
                i = j + dai;
            }
            return ra + viet.Substring(i);
        }

        /// <remarks>va_smapi.py đã xếp sẵn: mẫu có nhiều chữ cố định hơn (cụ thể hơn) đứng trước.</remarks>
        private static void Nap()
        {
            using (Stream st = typeof(Dich).Assembly.GetManifestResourceStream("console.tsv"))
            using (var r = new StreamReader(st, Encoding.UTF8))
            {
                string d;
                while ((d = r.ReadLine()) != null)
                {
                    int t = d.IndexOf('\t');
                    if (t <= 0)
                        continue;
                    string en = d.Substring(0, t).Trim(), vi = d.Substring(t + 1).Trim();
                    if (ChoTrong(en, 0, out _, out _, out _) >= 0)
                        CacMau.Add(TaoMau(en, vi));
                    else
                        Nguyen[en] = vi;
                }
            }
        }

        private static Mau TaoMau(string en, string vi)
        {
            var chu = new List<string>();
            var so = new List<int>();
            int i = 0, j;
            while ((j = ChoTrong(en, i, out int k, out _, out int dai)) >= 0)
            {
                chu.Add(en.Substring(i, j - i));
                so.Add(k);
                i = j + dai;
            }
            chu.Add(en.Substring(i));
            return new Mau { Chu = chu.ToArray(), So = so.ToArray(), Viet = vi };
        }
    }
}

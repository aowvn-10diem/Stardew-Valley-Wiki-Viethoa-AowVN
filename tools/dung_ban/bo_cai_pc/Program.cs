using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Principal;
using System.Text;
using System.Windows.Forms;

namespace BoCaiPc
{
    /// <summary>
    /// Không tham số: mở cửa sổ. "--cai|--go thư mục..." : mở cửa sổ và làm luôn (dùng khi xin quyền quản trị).
    /// "--im --tim", "--im --cai|--go thư mục...": không cửa sổ, chỉ ghi nhật ký, mã thoát 0 là xong. Dùng để kiểm thử.
    /// </summary>
    static class Program
    {
        public static readonly string Ban = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "?";
        public static bool LaQuanTri { get { try { using (var i = WindowsIdentity.GetCurrent()) return new WindowsPrincipal(i).IsInRole(WindowsBuiltInRole.Administrator); } catch (Exception) { return false; } } }
        public static string NhatKy { get; private set; }

        /// <summary>Nhật ký nằm cạnh bộ cài cho dễ gửi, không ghi được thì về %TEMP%.</summary>
        static void MoNhatKy()
        {
            foreach (var d in new[] { Path.GetDirectoryName(Application.ExecutablePath), Path.GetTempPath() })
                try { NhatKy = Path.Combine(d, "nhat-ky-viet-hoa.txt"); File.AppendAllText(NhatKy, "", new UTF8Encoding(true)); break; }
                catch (Exception) { }
            Ghi("=== Bộ cài " + Ban + " | " + Environment.OSVersion + (Environment.Is64BitOperatingSystem ? " 64 bit" : " 32 bit") + " | quản trị: " + (LaQuanTri ? "có" : "không"));
        }
        public static void Ghi(string s)
        {
            try { File.AppendAllText(NhatKy, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + s + "\r\n", new UTF8Encoding(true)); } catch (Exception) { }
        }

        /// <summary>Chạy một việc trên một thư mục, trả null nếu xong, không thì câu báo lỗi.</summary>
        public static string Lam(bool cai, string game, Action<string> ghi, Action<int> tien)
        {
            try { var c = new CaiDat(game, ghi, tien); if (cai) c.Cai(); else c.Go(); return null; }
            catch (LoiCai e) { ghi("LỖI: " + e.Message); return e.Message; }
            catch (Exception e)
            {
                Ghi(e.ToString());
                string s = e is UnauthorizedAccessException ? "Windows không cho ghi vào thư mục game (" + e.Message + "). Kiểm tra phần mềm diệt virus." : e is IOException ? "Tệp game đang bị chương trình khác giữ hoặc ổ đĩa lỗi (" + e.Message + "). Tắt game, Steam, GOG rồi bấm lại, cài lại không mất gì." : e.Message;
                ghi("LỖI: " + s); return s;
            }
        }

        [STAThread]
        static int Main(string[] a)
        {
            MoNhatKy();
            bool im = a.Contains("--im"); var thu = a.Where(x => !x.StartsWith("--")).Select(TimGame.Chuan).ToList();
            bool cai = a.Contains("--cai"), go = a.Contains("--go");
            if (im)
            {
                if (a.Contains("--tim")) { TimGame.Tim(Ghi); return 0; }
                return thu.Count(t => Lam(cai, t, Ghi, x => { }) != null);
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new CuaSo(thu, cai ? true : go ? false : (bool?)null));
            return 0;
        }

        public static bool XinQuyen(bool cai, IEnumerable<string> thu)
        {
            try
            {
                Process.Start(new ProcessStartInfo(Application.ExecutablePath, (cai ? "--cai " : "--go ") + string.Join(" ", thu.Select(t => "\"" + t + "\""))) { Verb = "runas", UseShellExecute = true });
                return true;
            }
            catch (System.ComponentModel.Win32Exception) { return false; }   // người chơi bấm Không
        }
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;

namespace BoCaiPc
{
    class LoiCai : Exception { public LoiCai(string s) : base(s) { } }

    /// <summary>
    /// Cài, gỡ trong một thư mục game. Mọi thứ của bộ cài nằm ở &lt;game&gt;\aowvn-viethoa: sao-luu\ (tệp gốc) và da-cai.tsv (sổ).
    /// Sổ: "đường dẫn, thay|moi, mã băm các bản AowVN từng ghi". Tệp có mã băm nằm trong sổ là của AowVN; khác đi là của
    /// game (Steam vừa cập nhật, kiểm tra tệp) hoặc của người chơi, nên lần cài sau sao lưu lại, còn lúc gỡ thì để yên.
    /// Thứ tự: sao lưu hết, ghi sổ, rồi mới thay tệp (ghi tệp tạm rồi đổi tên). Đứt lúc nào cũng cài lại hoặc gỡ được.
    /// </summary>
    class CaiDat
    {
        const string Kho = "aowvn-viethoa", Exe = "Stardew Valley.exe", ExeKhongMod = "Stardew Valley - khong mod.exe", Hash = "Content/ContentHashes.json";
        public static string SoCai(string game) => Path.Combine(game, Kho, "da-cai.tsv");

        class Muc { public bool Moi; public List<string> Bam = new List<string>(); }

        readonly string game;
        readonly Action<string> ghi;
        readonly Action<int> tien;
        int thieu;
        public CaiDat(string game, Action<string> ghi, Action<int> tien) { this.game = game; this.ghi = ghi; this.tien = tien; }

        /// <summary>Đường thật của một tệp. Menu MOD tắt mod bằng cách thêm dấu chấm trước tên thư mục, nên Mods/X có thể đang là Mods/.X.</summary>
        string That(string rel)
        {
            var t = rel.Split('/');
            if (t[0] == "Mods" && t.Length > 2 && !Directory.Exists(Path.Combine(game, "Mods", t[1])) && Directory.Exists(Path.Combine(game, "Mods", "." + t[1]))) t[1] = "." + t[1];
            return Path.Combine(new[] { game }.Concat(t).ToArray());
        }
        string SaoLuu(string rel) => Path.Combine(new[] { game, Kho, "sao-luu" }.Concat(rel.Split('/')).ToArray());

        static string BamByte(byte[] b) { using (var m = MD5.Create()) return BitConverter.ToString(m.ComputeHash(b)).Replace("-", ""); }
        static string BamTep(string p) { using (var m = MD5.Create()) using (var f = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) return BitConverter.ToString(m.ComputeHash(f)).Replace("-", ""); }

        static void GhiTep(string p, byte[] d)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(p));
            string tam = p + ".aowvn-tam";
            using (var f = new FileStream(tam, FileMode.Create, FileAccess.Write)) { f.Write(d, 0, d.Length); f.Flush(true); }
            DoiCho(tam, p);
        }
        /// <summary>Phần mềm diệt virus hay giữ tệp vừa ghi một lúc ngắn: đợi rồi làm lại, tối đa khoảng 6 giây.</summary>
        static void Thu(Action viec)
        {
            for (int i = 1; ; i++)
                try { viec(); return; }
                catch (IOException e) when (i < 20 && !(e is FileNotFoundException) && !(e is DirectoryNotFoundException)) { System.Threading.Thread.Sleep(300); }
        }
        static void DoiCho(string tam, string p) => Thu(() =>
        {
            if (File.Exists(p))
            {
                File.SetAttributes(p, FileAttributes.Normal);   // tệp chỉ đọc thì không thay được
                File.Replace(tam, p, null);
            }
            else File.Move(tam, p);
        });
        static void Chep(string tu, string den)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(den));
            Thu(() => File.Copy(tu, den + ".aowvn-tam", true));
            File.SetAttributes(den + ".aowvn-tam", FileAttributes.Normal);
            DoiCho(den + ".aowvn-tam", den);
        }

        Dictionary<string, Muc> DocSo()
        {
            var so = new Dictionary<string, Muc>(StringComparer.OrdinalIgnoreCase);
            if (File.Exists(SoCai(game)))
                foreach (var d in File.ReadAllLines(SoCai(game)))
                {
                    var c = d.Split('\t');
                    if (c.Length == 3) so[c[0]] = new Muc { Moi = c[1] == "moi", Bam = c[2].Split(',').ToList() };
                }
            return so;
        }
        void GhiSo(Dictionary<string, Muc> so) => GhiTep(SoCai(game), Encoding.UTF8.GetBytes(string.Concat(so.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => x.Key + "\t" + (x.Value.Moi ? "moi" : "thay") + "\t" + string.Join(",", x.Value.Bam) + "\n"))));

        public static bool GhiDuoc(string game)
        {
            try
            {
                foreach (var d in new[] { game, Path.Combine(game, "Content") })
                {
                    string t = Path.Combine(d, ".aowvn-thu-" + Guid.NewGuid().ToString("N"));
                    File.WriteAllText(t, ""); File.Delete(t);
                }
                using (File.Open(Path.Combine(game, Exe), FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite)) { }
                return true;
            }
            catch (UnauthorizedAccessException) { return false; }
            catch (IOException) { return true; }   // tệp đang bị giữ: để bước kiểm game đang chạy báo rõ hơn
        }

        static void KiemDangChay()
        {
            foreach (var t in new[] { "Stardew Valley", "Stardew Valley - khong mod", "StardewModdingAPI" })
                if (Process.GetProcessesByName(t).Length > 0) throw new LoiCai("Game đang chạy. Tắt game (cả cửa sổ đen của SMAPI) rồi bấm lại.");
        }

        static Dictionary<string, byte[]> DocGoi()
        {
            var ra = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("goi.zip"))
            {
                if (s == null) throw new LoiCai("Bộ cài thiếu dữ liệu. Hãy tải lại.");
                using (var z = new ZipArchive(s, ZipArchiveMode.Read))
                    foreach (var e in z.Entries)
                        using (var f = e.Open()) using (var m = new MemoryStream()) { f.CopyTo(m); ra[e.FullName] = m.ToArray(); }
            }
            return ra;
        }
        static string[] Dong(byte[] b) => Encoding.UTF8.GetString(b).Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);

        /// <summary>Tệp .exe của game chỉ là vỏ gọi "Stardew Valley.dll". Đổi sang gọi SMAPI, giữ biểu tượng. SMAPI cần cửa sổ console nên đổi loại chương trình 2 -> 3. Trả null nếu vỏ có cấu trúc lạ.</summary>
        static byte[] DoiExe(byte[] g)
        {
            byte[] cu = Encoding.ASCII.GetBytes("Stardew Valley.dll\0\0\0\0"), moi = Encoding.ASCII.GetBytes("StardewModdingAPI.dll\0");
            var b = (byte[])g.Clone(); int dem = 0;
            for (int i = Array.IndexOf(b, cu[0]); i >= 0 && i <= b.Length - cu.Length; i = Array.IndexOf(b, cu[0], i + 1))
            {
                int j = 1; while (j < cu.Length && b[i + j] == cu[j]) j++;
                if (j == cu.Length) { Array.Copy(moi, 0, b, i, moi.Length); dem++; }
            }
            if (dem != 1 || b.Length < 0x40) return null;
            int pe = BitConverter.ToInt32(b, 0x3C);
            if (pe < 0 || pe + 94 > b.Length || b[pe] != 'P' || b[pe + 1] != 'E' || b[pe + 92] != 2) return null;
            b[pe + 92] = 3;
            return b;
        }

        public void Cai()
        {
            var g = TimGame.Xem(game, "");
            ghi("Cài vào " + game + " (game " + g.Ban + ")");
            if (!TimGame.LaGame(game)) throw new LoiCai("Thư mục này không có Stardew Valley.");
            if (g.LyDo != null) throw new LoiCai("Không cài được: " + g.LyDo + ".");
            KiemDangChay();
            var o = new DriveInfo(Path.GetPathRoot(game));
            if (o.AvailableFreeSpace < 200L << 20) throw new LoiCai("Ổ " + o.Name + " còn dưới 200 MB trống.");

            var goi = DocGoi(); var cu = DocSo(); bool smapiCo = File.Exists(Path.Combine(game, "StardewModdingAPI.dll")) && !cu.ContainsKey("StardewModdingAPI.dll");
            if (cu.Count > 0) ghi("Đã có bản Việt hóa AowVN, cài đè để cập nhật.");
            if (smapiCo) ghi("Game đã có SMAPI cài riêng: thay bằng SMAPI Việt hóa, mod đang có giữ nguyên, gỡ thì trả lại.");
            var goc = Dong(goi["goc.txt"]).Select(x => x.Split('\t')).ToDictionary(x => x[0], x => x[1], StringComparer.OrdinalIgnoreCase);
            var tiengAnh = Dong(goi["tieng-anh.txt"]);

            // 1. Sao lưu. Của = tệp đang có là do AowVN ghi lần trước (bản gốc đã nằm trong sao-luu).
            var dich = goi.Keys.Where(k => k.StartsWith("game/")).Select(k => k.Substring(5)).ToList();
            var het = dich.Concat(tiengAnh.Select(t => t + ".ru-RU.xnb")).Concat(new[] { Exe, ExeKhongMod, "StardewModdingAPI.deps.json", Hash }).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var so = new Dictionary<string, Muc>(StringComparer.OrdinalIgnoreCase); int la = 0, luu = 0, i = 0;
            foreach (var rel in het)
            {
                string p = That(rel); var m = new Muc { Moi = true }; cu.TryGetValue(rel, out var mc);
                if (File.Exists(p))
                {
                    string h = BamTep(p);
                    if (mc != null && mc.Bam.Contains(h) && (mc.Moi || File.Exists(SaoLuu(rel)))) m = new Muc { Moi = mc.Moi };
                    else if (mc != null && mc.Moi && !rel.StartsWith("Content/")) m = new Muc { Moi = true };   // tệp AowVN thêm, người chơi chỉnh (config.json)
                    else
                    {
                        m.Moi = false; Chep(p, SaoLuu(rel)); luu++;
                        if (goc.TryGetValue(rel, out var hg) && hg != h) { la++; ghi("  khác bản gốc: " + rel); }
                    }
                }
                if (mc != null) m.Bam.AddRange(mc.Bam);
                so[rel] = m; tien(++i * 40 / het.Count);
            }
            ghi("Đã sao lưu " + luu + " tệp gốc vào " + Path.Combine(game, Kho, "sao-luu"));
            if (la > 0) ghi("CHÚ Ý: game đã bị sửa từ trước (" + la + " tệp khác bản gốc 1.6.15). Việt hóa vẫn chạy, nhưng nút ENGLISH có thể không ra tiếng Anh. Muốn sạch thì gỡ, cho Steam hoặc GOG kiểm tra tệp game rồi cài lại.");

            // 2. Tính nội dung mới của từng tệp
            byte[] Goc(string rel) => File.ReadAllBytes(so.TryGetValue(rel, out var m) && !m.Moi ? SaoLuu(rel) : That(rel));
            var viet = dich.ToDictionary(r => r, r => goi["game/" + r], StringComparer.OrdinalIgnoreCase);
            foreach (var t in tiengAnh) viet[t + ".ru-RU.xnb"] = Goc(t + ".xnb");
            var exe = Goc(Exe); viet[ExeKhongMod] = exe;
            if ((viet[Exe] = DoiExe(exe)) == null)
            {
                ghi("CHÚ Ý: " + Exe + " có cấu trúc lạ, dùng tệp chạy của SMAPI thay vào (biểu tượng game có thể khác).");
                viet[Exe] = goi["game/StardewModdingAPI.exe"];
            }
            viet["StardewModdingAPI.deps.json"] = Goc("Stardew Valley.deps.json");   // trình cài SMAPI cũng làm vậy
            // SMAPI so MD5 từng XNB với tệp này, không sửa thì nó báo game bị hỏng
            viet[Hash] = Encoding.UTF8.GetBytes(Regex.Replace(Encoding.UTF8.GetString(Goc(Hash)).TrimStart('\uFEFF'), "\"([^\"]+)\"(\\s*:\\s*)\"[0-9A-Fa-f]{32}\"", m =>
                viet.TryGetValue("Content/" + m.Groups[1].Value.Replace(@"\\", "/").Replace(@"\/", "/"), out var d) ? "\"" + m.Groups[1].Value + "\"" + m.Groups[2].Value + "\"" + BamByte(d) + "\"" : m.Value));

            // 3. Ghi sổ trước, rồi mới thay tệp
            var bam = viet.ToDictionary(x => x.Key, x => BamByte(x.Value), StringComparer.OrdinalIgnoreCase);
            foreach (var r in het) if (!so[r].Bam.Contains(bam[r])) so[r].Bam.Add(bam[r]);
            var bo = cu.Where(x => !so.ContainsKey(x.Key)).ToList();
            foreach (var x in bo) so[x.Key] = x.Value;
            GhiSo(so);
            foreach (var x in bo) { TraLai(x.Key, x.Value); so.Remove(x.Key); }   // tệp bản trước có, bản này không
            i = 0;
            foreach (var r in het) { GhiTep(That(r), viet[r]); tien(40 + ++i * 50 / het.Count); }

            // 4. Đọc lại để chắc
            i = 0;
            foreach (var r in het)
            {
                if (BamTep(That(r)) != bam[r]) throw new LoiCai("Ghi xong nhưng đọc lại sai: " + r + ". Kiểm tra ổ đĩa hoặc phần mềm diệt virus rồi cài lại.");
                so[r].Bam = new List<string> { bam[r] }; tien(90 + ++i * 10 / het.Count);
            }
            GhiSo(so); MoQuyen();
            ghi("CÀI XONG: " + het.Count + " tệp, bản " + Program.Ban + ".");
        }

        /// <summary>Game nằm ở chỗ chỉ quản trị ghi được thì menu MOD không tải, bật tắt mod được. Mở quyền đúng hai thư mục đó.</summary>
        void MoQuyen()
        {
            if (!Program.LaQuanTri) return;
            foreach (var t in new[] { "Mods", "smapi-internal" })
                try
                {
                    var d = new DirectoryInfo(Path.Combine(game, t)); var q = d.GetAccessControl();
                    q.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null), FileSystemRights.Modify, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
                    d.SetAccessControl(q);
                }
                catch (Exception e) { ghi("Không mở được quyền ghi cho " + t + ": " + e.Message); }
        }

        void TraLai(string rel, Muc m)
        {
            string p = That(rel), s = SaoLuu(rel);
            if (File.Exists(p + ".aowvn-tam")) File.Delete(p + ".aowvn-tam");   // sót lại nếu lần cài trước đứt đúng lúc đang ghi
            if (m.Moi) { if (File.Exists(p)) Thu(() => { File.SetAttributes(p, FileAttributes.Normal); File.Delete(p); }); return; }
            if (File.Exists(p) && !m.Bam.Contains(BamTep(p))) { if (!File.Exists(s) || BamTep(s) != BamTep(p)) ghi("  để yên (đã đổi sau khi cài): " + rel); return; }
            if (!File.Exists(s)) { thieu++; ghi("  mất bản sao lưu: " + rel); return; }
            Chep(s, p);
        }

        public void Go()
        {
            ghi("Gỡ khỏi " + game);
            var so = DocSo();
            if (so.Count == 0) throw new LoiCai("Thư mục này chưa cài bản Việt hóa AowVN.");
            KiemDangChay();
            bool smapiRieng = so.TryGetValue("StardewModdingAPI.dll", out var sm) && !sm.Moi; int i = 0;
            foreach (var x in so) { TraLai(x.Key, x.Value); tien(++i * 95 / so.Count); }
            // tệp menu MOD tự sinh lúc chạy
            foreach (var d in new[] { "Mods/AowVN.MenuMod", "Mods/AowVN.TuongThich", "Mods/.AowVN.MenuMod", "Mods/.AowVN.TuongThich" }.Concat(smapiRieng ? new string[0] : new[] { "smapi-internal" }))
            {
                string p = Path.Combine(new[] { game }.Concat(d.Split('/')).ToArray());
                if (Directory.Exists(p)) Directory.Delete(p, true);
            }
            foreach (var d in so.Keys.Select(k => Path.GetDirectoryName(That(k))).Distinct().OrderByDescending(d => d.Length).Concat(new[] { Path.Combine(game, "Mods") }))
                if (d.Length > game.Length && Directory.Exists(d) && !Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d);
            Directory.Delete(Path.Combine(game, Kho), true);
            tien(100);
            if (thieu > 0) { ghi("GỠ XONG, nhưng " + thieu + " tệp không còn bản sao lưu. Hãy cho Steam hoặc GOG kiểm tra tệp game để lấy lại."); return; }
            ghi("GỠ XONG. " + (Directory.Exists(Path.Combine(game, "Mods")) ? "Thư mục Mods còn mod của bạn nên được giữ lại." : "Game về như trước khi cài."));
        }
    }
}

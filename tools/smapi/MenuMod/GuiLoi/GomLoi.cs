#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace AowVN.GuiLoi
{
    /// <summary>Một tệp gom đã đọc lại, kèm bản rút gọn để gửi.</summary>
    public sealed class BanGui
    {
        public string Tep = "", Loi = "", NoiDung = "";
        public Dictionary<string, string> ThongTin = new();
        public string Lay(string k) => this.ThongTin.TryGetValue(k, out string? v) ? v : "";
    }

    /// <summary>
    /// Gom mọi nhật ký của một lần mở game thành một tệp chữ AowVN-loi-*.txt đã che thông tin riêng. Tệp này để gửi tay cho đội sửa, và cũng là nguồn của nút Gửi log lỗi.
    /// </summary>
    public static class GomLoi
    {
        public const string Dau = "AowVN - NHẬT KÝ LỖI STARDEW VALLEY", DaGui = "da-gui";
        private const string Vach = "##### ", MucLoi = "LỖI CHÍNH", MucMod = "DANH SÁCH MOD", MucNhatKy = "NHẬT KÝ SMAPI";
        private const int GiuTep = 5;
        /// <summary>Issue của GitHub chứa tối đa 65.536 ký tự, chừa chỗ cho phần đầu do máy nhận viết.</summary>
        public const int GuiToiDa = 50_000;

        /// <param name="phien">Thư mục của GhiPhien.</param>
        /// <param name="them">Nhật ký do máy ghi, tên và nội dung.</param>
        /// <returns>Đường dẫn tệp gom.</returns>
        public static string Gom(string phien, string goc, CheLog che, string kieu, IEnumerable<(string Ten, string Chu)>? them = null)
        {
            string nhatKy = CheLog.Sach(TepXoay.Doc(phien, GhiPhien.NhatKy));
            List<DocNhatKy.Loi> ds = DocNhatKy.Tach(nhatKy);
            string loi = DocNhatKy.LoiChinh(ds);
            string[] tt = File.Exists(Path.Combine(phien, GhiPhien.TepTrangThai)) ? File.ReadAllLines(Path.Combine(phien, GhiPhien.TepTrangThai)) : Array.Empty<string>();
            string[] thongTin = File.Exists(Path.Combine(phien, GhiPhien.TepThongTin)) ? File.ReadAllLines(Path.Combine(phien, GhiPhien.TepThongTin)) : Array.Empty<string>();

            var b = new StringBuilder();
            b.Append(Dau).Append('\n').Append("ma: ").Append(Path.GetFileName(phien)).Append('\n').Append("kieu: ").Append(kieu).Append('\n');
            foreach (string s in thongTin) b.Append(s).Append('\n');
            // lúc ghi cuối cùng của nhật ký gần với lúc game dừng hơn lúc đổi trạng thái
            b.Append("dung_luc: ").Append(LucCuoi(phien, tt)).Append('\n');
            void Muc(string ten, string chu) { if (chu.Trim() != "") b.Append('\n').Append(Vach).Append(ten).Append('\n').Append(CheLog.Sach(chu).Replace("\n" + Vach, "\n " + Vach).Trim('\n')).Append('\n'); }
            Muc(MucLoi, loi != "" ? loi : "Nhật ký không có lời báo lỗi nào. Dòng cuối trước khi game dừng:\n" + string.Join("\n", ds.TakeLast(6).Select(l => DocNhatKy.Ngan(l.Chu, 400))));
            Muc(MucMod, DocNhatKy.DanhSachMod(ds));
            foreach (var (ten, chu) in them ?? Array.Empty<(string, string)>()) Muc(ten, chu);
            foreach (string f in Directory.GetFiles(phien, "kem-*.txt").Select(f => Path.GetFileNameWithoutExtension(f)).Select(t => t.EndsWith("-dau", StringComparison.Ordinal) ? t[..^4] : t.EndsWith("-cu", StringComparison.Ordinal) ? t[..^3] : t).Distinct().OrderBy(t => t, StringComparer.Ordinal))
                Muc(f["kem-".Length..], TepXoay.Doc(phien, f));
            Muc(MucNhatKy, nhatKy);

            Directory.CreateDirectory(goc);
            string ra = Path.Combine(goc, $"AowVN-loi-{Path.GetFileName(phien)}.txt");
            File.WriteAllText(ra + ".tam", che.Che(b.ToString()), new UTF8Encoding(false));
            File.Move(ra + ".tam", ra, true);
            return ra;
        }

        private static string LucCuoi(string phien, string[] trangThai)
        {
            DateTime l = new[] { "-dau.txt", ".txt" }.Select(d => Path.Combine(phien, GhiPhien.NhatKy + d)).Where(File.Exists).Select(File.GetLastWriteTime).DefaultIfEmpty(DateTime.MinValue).Max();
            return l > DateTime.MinValue ? l.ToString("yyyy-MM-dd HH:mm:ss") : trangThai.Length > 1 ? trangThai[1] : "không rõ";
        }

        public static string DocTrangThai(string phien)
        {
            string f = Path.Combine(phien, GhiPhien.TepTrangThai);
            string s = File.Exists(f) ? File.ReadLines(f).FirstOrDefault() ?? "" : "";
            return s is TrangThai.Nen or TrangThai.Treo or TrangThai.Vang ? s : TrangThai.Chay;     // tệp trống là máy tắt đúng lúc đang ghi
        }

        // ---- tệp chờ gửi ----

        /// <summary>Các tệp chưa gửi, mới nhất đứng đầu.</summary>
        public static string[] ChuaGui(string goc) => !Directory.Exists(goc) ? Array.Empty<string>() : Directory.GetFiles(goc, "AowVN-loi-*.txt").OrderByDescending(Path.GetFileName, StringComparer.Ordinal).ToArray();

        /// <summary>Chỉ giữ vài tệp mới nhất.</summary>
        public static void Don(string goc)
        {
            foreach (string d in new[] { goc, Path.Combine(goc, DaGui) })
                foreach (string f in ChuaGui(d).Skip(GiuTep)) File.Delete(f);
        }

        /// <returns>Chỗ mới của tệp.</returns>
        public static string DanhDauDaGui(string tep)
        {
            string goc = Path.GetDirectoryName(tep)!, d = Path.Combine(goc, DaGui), moi = Path.Combine(d, Path.GetFileName(tep));
            Directory.CreateDirectory(d);
            File.Move(tep, moi, true);
            Don(goc);
            return moi;
        }

        /// <summary>Đọc tệp gom và rút gọn cho vừa một issue. Đây cũng là chữ người chơi được xem trước, không sai một ký tự.</summary>
        public static BanGui Doc(string tep, int toiDa = GuiToiDa)
        {
            string[] phan = ("\n" + TepXoay.DocChu(tep)).Split("\n" + Vach);
            var g = new BanGui { Tep = tep };
            string[] dau = phan[0].Split('\n', StringSplitOptions.RemoveEmptyEntries);
            foreach (string d in dau.Skip(1))
                if (d.IndexOf(": ", StringComparison.Ordinal) is > 0 and var i) g.ThongTin[d[..i]] = d[(i + 2)..].Trim();
            var muc = phan.Skip(1).Select(p => p.IndexOf('\n') is >= 0 and var i ? (Ten: p[..i], Chu: p[(i + 1)..].TrimEnd()) : (Ten: p, Chu: "")).ToArray();
            string Lay(string ten) => muc.FirstOrDefault(m => m.Ten == ten).Chu ?? "";

            g.Loi = Lay(MucLoi);
            var b = new StringBuilder(string.Join("\n", dau)).Append('\n');
            void Them(string ten, string chu) { if (chu != "") b.Append('\n').Append(Vach).Append(ten).Append('\n').Append(chu).Append('\n'); }
            Them(MucLoi, DocNhatKy.Ngan(g.Loi, 7000));
            Them(MucMod, DocNhatKy.Ngan(Lay(MucMod), 9000));
            foreach (var m in muc.Where(m => m.Ten is not (MucLoi or MucMod or MucNhatKy)).Take(4)) Them(m.Ten, DocNhatKy.Cuoi(m.Chu, 5000));
            string nk = Lay(MucNhatKy);
            int con = toiDa - b.Length - 200;
            if (nk.Length <= con) Them(MucNhatKy, nk);
            else if (con > 1000)
            {
                List<DocNhatKy.Loi> ds = DocNhatKy.Tach(nk);
                Them(MucNhatKy + ", ĐOẠN ĐẦU", DocNhatKy.Ngan(nk, Math.Min(2500, con / 8)));
                Them("CÁC LỜI BÁO LỖI, MỖI LỖI MỘT LẦN", DocNhatKy.CacLoi(ds, Math.Min(10_000, con / 3)));
                Them(MucNhatKy + ", ĐOẠN CUỐI", DocNhatKy.Cuoi(nk, Math.Max(0, toiDa - b.Length - 100)));
            }
            g.NoiDung = b.ToString();
            return g;
        }
    }
}

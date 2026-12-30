#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace AowVN.TuongThich
{
    internal enum Loai { ThieuMod, ModCanCu, DuaVaoModHong, MaCu, CanSmapiMoi, CanGameMoi, ThieuDll, ManifestHong, TrungMod, KhongPhaiMod, DocHai, BiChan, LoiKhoiDong, LoiLucChay, VaHarmony, ThieuTep, ThieuAnh, ThieuTieng, BoSot, VangGame, LoiGame }

    /// <summary>Một chuyện không ổn của một mod, đủ để nói với người chơi và để gói cho AI.</summary>
    internal sealed class SuCo
    {
        public string MaMod = "", TenMod = "";
        public Loai Loai;
        /// <summary>Mod không chạy, hoặc làm hỏng việc chơi. Không thì chỉ là thiếu một phần nhỏ.</summary>
        public bool Nang;
        /// <summary>Lớp tương thích đã xử lý để game chạy tiếp.</summary>
        public string DaDo = "";
        /// <summary>Lời báo gốc, tiếng Anh, một dòng.</summary>
        public string Loi = "";
        /// <summary>Chi tiết kỹ thuật, có vết lỗi.</summary>
        public string KyThuat = "";
        /// <summary>Mod cần thêm hay cần nâng, hoặc tên tệp thiếu.</summary>
        public List<string> Can = new();
        public int Lan = 1;

        public string Khoa => $"{this.MaMod}|{this.Loai}|{DocLoi.RutGon(this.Loi)}";
    }

    /// <summary>Phần đọc lỗi, không dùng gì của game để chạy thử được trên GitHub.</summary>
    internal static class DocLoi
    {
        /// <summary>Đổi lý do SMAPI không nạp mod thành loại chuyện. Lý do là tên trong ModFailReason, lời báo là câu tiếng Anh của SMAPI.</summary>
        public static Loai TuSmapi(string lyDo, string loi)
        {
            bool Co(string s) => loi.Contains(s, StringComparison.OrdinalIgnoreCase);
            return lyDo switch
            {
                "MissingDependencies" => Co("newer versions of some mods") ? Loai.ModCanCu : Co("which couldn't be loaded") ? Loai.DuaVaoModHong : Loai.ThieuMod,
                "Duplicate" => Loai.TrungMod,
                "EmptyFolder" or "XnbMod" => Loai.KhongPhaiMod,
                "Malicious" => Loai.DocHai,
                "InvalidManifest" => Co("DLL") ? Loai.ThieuDll : Co("none of them are manifest") ? Loai.KhongPhaiMod : Loai.ManifestHong,
                "Obsolete" => Loai.BiChan,
                "Incompatible" => Co("needs SMAPI") ? Loai.CanSmapiMoi : Co("needs Stardew Valley") ? Loai.CanGameMoi : Loai.MaCu,
                "LoadFailed" => Co("doesn't exist") ? Loai.ThieuDll : Co("already loaded") ? Loai.TrungMod : Loai.MaCu,
                _ => Loai.MaCu,
            };
        }

        /// <summary>Tên mod còn thiếu trong câu "it requires mods which aren't installed (Tên: địa chỉ, Tên)."</summary>
        public static (string Ten, string DiaChi)[] TenThieu(string loi)
        {
            Match m = Regex.Match(loi, @"aren't installed \((.*)\)\.?\s*$", RegexOptions.Singleline);
            if (!m.Success) return Array.Empty<(string, string)>();
            return m.Groups[1].Value.Split(", ").Select(s =>
            {
                Match u = Regex.Match(s, @"^(.*?):?\s*(https?://\S+)$");
                return u.Success ? (u.Groups[1].Value.Trim(), u.Groups[2].Value) : (s.Trim(), "");
            }).ToArray();
        }

        /// <summary>Câu ngắn nói chuyện gì xảy ra.</summary>
        public static string ChuyenGi(SuCo s) => s.Loai switch
        {
            Loai.ThieuMod => "Thiếu mod đi kèm: " + Ke(s.Can),
            Loai.ModCanCu => "Mod đi kèm đã cũ: " + Ke(s.Can),
            Loai.DuaVaoModHong => "Dựa vào một mod khác đang không chạy: " + Ke(s.Can),
            Loai.MaCu => "Viết cho bản game cũ, SMAPI không cho chạy",
            Loai.CanSmapiMoi => "Cần SMAPI mới hơn bản trong game",
            Loai.CanGameMoi => "Cần bản game mới hơn",
            Loai.ThieuDll => "Thiếu tệp chính của mod (.dll)",
            Loai.ManifestHong => "Tệp manifest.json bị hỏng hoặc thiếu mục",
            Loai.TrungMod => "Cài trùng nhiều bản của cùng một mod",
            Loai.KhongPhaiMod => "Thư mục này không phải mod SMAPI",
            Loai.DocHai => "SMAPI cảnh báo mod này có mã độc",
            Loai.BiChan => "Mod đã ngừng phát triển hoặc có phần thay thế",
            Loai.LoiKhoiDong => "Lỗi lúc khởi động, một số tính năng có thể không chạy",
            Loai.LoiLucChay => "Báo lỗi khi đang chơi",
            Loai.VaHarmony => "Có phần sửa game không gắn được vào bản này",
            Loai.ThieuTep => "Mod tìm một tệp mà không thấy",
            Loai.ThieuAnh => "Thiếu hình: " + Ke(s.Can),
            Loai.ThieuTieng => "Thiếu âm thanh: " + Ke(s.Can),
            Loai.BoSot => "Có tệp chưa dùng được: " + Ke(s.Can),
            Loai.VangGame => "Lần chơi trước game bị văng, nghi do mod này",
            _ => "Game báo lỗi, chưa rõ do mod nào",
        };

        /// <summary>Người chơi nên làm gì, từng bước.</summary>
        public static string[] CachSua(SuCo s)
        {
            string[] Moi(params string[] sau) => new[] { "Tải bản mới nhất của mod này rồi cài đè." }.Concat(sau).ToArray();
            const string GoiAi = "Chưa có bản mới: bấm Gói cho AI rồi gửi tệp đó cho AI bạn hay dùng.";
            return s.Loai switch
            {
                Loai.ThieuMod => new[] { "Mở Tải mod, tìm và cài: " + Ke(s.Can) + ".", "Mở lại game." },
                Loai.ModCanCu => new[] { "Cập nhật: " + Ke(s.Can) + ".", "Mở lại game." },
                Loai.DuaVaoModHong => new[] { "Sửa mod kia trước (xem trong danh sách này). Mod kia chạy thì mod này chạy theo." },
                Loai.MaCu => Moi("Không có bản mới: mở Túi mod, chọn mod này, bấm Chạy thử. Game tự sao lưu ván trước.", GoiAi),
                Loai.CanSmapiMoi => new[] { "Cập nhật bản việt hóa AowVN, SMAPI đi kèm sẽ mới theo.", "Chưa có bản mới: cài bản cũ hơn một chút của mod này." },
                Loai.CanGameMoi => new[] { "Cài bản mod dành cho game 1.6.15, thường nằm ở mục tệp cũ (Old files) trên trang mod." },
                Loai.ThieuDll => new[] { "Giải nén thiếu tệp, hoặc phần mềm diệt virus đã xóa. Tải lại rồi giải nén đủ cả thư mục.", "Nếu tải từ GitHub, hãy lấy ở mục Releases, đừng lấy Source code." },
                Loai.ManifestHong => new[] { "Tải lại mod rồi cài đè.", GoiAi },
                Loai.TrungMod => new[] { "Mở Túi mod, tìm tên mod này, giữ bản mới nhất và bấm thùng rác để xóa bản thừa.", "Mở lại game." },
                Loai.KhongPhaiMod => new[] { "Mở thư mục ra xem: nếu bên trong còn một thư mục mod nữa thì đưa nó ra ngoài.", "Nếu trống thì xóa đi." },
                Loai.DocHai => new[] { "Xóa mod này ngay, quét virus, rồi đổi mật khẩu quan trọng." },
                Loai.BiChan => new[] { "Xóa mod này. Tính năng của nó đã có sẵn trong game hoặc trong mod khác." },
                Loai.LoiKhoiDong or Loai.LoiLucChay or Loai.VaHarmony => Moi("Cập nhật cả các mod mà nó cần.", GoiAi),
                Loai.ThieuTep or Loai.ThieuAnh => new[] { "Tải lại mod và giải nén đủ cả thư mục, đừng đổi tên tệp bên trong.", "Mod có nhiều phần tùy chọn: xem trang mod còn phần nào chưa cài.", GoiAi },
                Loai.ThieuTieng => new[] { "Tải lại mod và giải nén đủ, nhất là thư mục có tệp .ogg, .wav.", GoiAi },
                Loai.BoSot => new[] { "Tìm bản của mod này cho Content Patcher, bản đó chạy trọn vẹn.", GoiAi },
                Loai.VangGame => new[] { "Vào Túi mod tắt mod này rồi chơi thử. Hết văng thì đúng là do nó.", "Tải bản mới nhất, hoặc bấm Gói cho AI để nhờ sửa." },
                _ => new[] { "Tắt bớt mod mới cài gần đây rồi thử lại để tìm mod gây lỗi.", "Hoặc bấm Gói cho AI rồi gửi cho AI để nhờ tìm nguyên nhân." },
            };
        }

        public static string Ke(IEnumerable<string> ds)
        {
            string[] a = ds.Distinct().ToArray();
            return a.Length == 0 ? "chưa rõ tên" : a.Length <= 4 ? string.Join(", ", a) : string.Join(", ", a.Take(4)) + $" và {a.Length - 4} mục nữa";
        }

        /// <summary>Dòng đầu của lời báo, bỏ số để các lần lặp gộp làm một.</summary>
        public static string RutGon(string s)
        {
            string d = Dong(s);
            d = Regex.Replace(d, @"\d+", "#");
            return d.Length > 180 ? d[..180] : d;
        }

        public static string Dong(string s) => s.Split('\n').Select(x => x.Trim()).FirstOrDefault(x => x != "") ?? "";

        /// <summary>Lời báo của SMAPI cho lỗi trong mod gồm câu dẫn và vết lỗi ở dòng sau: lấy dòng có ích.</summary>
        public static string LoiChinh(string s)
        {
            string[] d = s.Split('\n').Select(x => x.Trim()).Where(x => x != "").ToArray();
            if (d.Length > 1 && Regex.IsMatch(d[0], @"Technical details:?$|^An? .*error occurred", RegexOptions.IgnoreCase) && !d[0].Contains("Exception"))
                return Regex.Replace(d[0], @"\s*Technical details:?$", "") + " " + d[1];
            return d.FirstOrDefault() ?? "";
        }

        /// <summary>Lời báo ở mức cảnh báo mà đáng nói: Content Patcher bỏ một phần của gói, thiếu tệp.</summary>
        public static bool DangNoi(string nguon, string s) =>
            nguon == "Content Patcher" ? Regex.IsMatch(s, @"^(Ignored|Can't (load|apply|edit)|.*(doesn't exist|couldn't be (loaded|found)|isn't a valid|out of range))", RegexOptions.IgnoreCase)
            : Regex.IsMatch(s, @"(file|image|texture|map|asset|sound|cue)\b.*(doesn't exist|not found|missing|couldn't be (loaded|found)|failed to load)|(failed|unable) to load .*\.(png|json|tmx|tbin|ogg|wav|xnb)", RegexOptions.IgnoreCase);

        public static Loai TuNhatKy(string nguon, string s)
        {
            if (s.StartsWith("Mod crashed on entry", StringComparison.Ordinal)) return Loai.LoiKhoiDong;
            if (Regex.IsMatch(s, @"audio ID '|Error loading sound|audio cue", RegexOptions.IgnoreCase)) return Loai.ThieuTieng;
            if (DangNoi(nguon, s) && Regex.IsMatch(s, @"exist|not found|missing|couldn't be found", RegexOptions.IgnoreCase)) return Loai.ThieuTep;
            return Loai.LoiLucChay;
        }

        /// <summary>Tên người dùng của máy nằm trong đường dẫn: che đi trước khi đưa ra ngoài.</summary>
        public static string Che(string s, params (string That, string Thay)[] duong)
        {
            foreach (var (that, thay) in duong.Where(d => d.That.Length > 3).OrderByDescending(d => d.That.Length))
            {
                s = s.Replace(that, thay, StringComparison.OrdinalIgnoreCase);
                s = s.Replace(that.Replace('\\', '/'), thay, StringComparison.OrdinalIgnoreCase);
                s = s.Replace(that.Replace("\\", "\\\\"), thay, StringComparison.OrdinalIgnoreCase);
            }
            s = Regex.Replace(s, @"([A-Za-z]:[\\/]+Users[\\/]+)[^\\/\r\n""']+", "$1<nguoi-choi>");
            s = Regex.Replace(s, @"(/(?:home|Users)/)[^/\s""']+", "$1<nguoi-choi>");
            s = Regex.Replace(s, @"\b(\d{1,3}\.){3}\d{1,3}:\d+\b", "<dia-chi-mang>");
            return Regex.Replace(s, @"[\w.+-]+@[\w-]+\.[\w.-]+", "<email>");
        }

        /// <summary>Mã mod trong tên hàm mà SMAPI ghi kiểu Ham_PatchedBy&lt;MaMod, MaMod2&gt;.</summary>
        public static string[] AiVa(string vet) => Regex.Matches(vet, @"_PatchedBy<([^>]+)>").SelectMany(m => m.Groups[1].Value.Split(',')).Select(x => x.Trim()).Distinct().ToArray();
    }

    /// <summary>Mọi chuyện đã gặp trong lần mở game này. Ghi được từ luồng nền.</summary>
    internal static class Kho
    {
        private static readonly object KhoaKho = new();
        private static readonly Dictionary<string, SuCo> Ds = new(StringComparer.OrdinalIgnoreCase);
        private const int NhieuNhat = 300, MoiMod = 25;
        /// <summary>Tăng khi có chuyện mới, để màn hình biết mà vẽ lại.</summary>
        public static int Dot { get; private set; }

        public static SuCo? Ghi(SuCo s)
        {
            if (s.KyThuat.Length > 6000) s.KyThuat = s.KyThuat[..6000] + "\n...";
            if (s.Loi.Length > 600) s.Loi = s.Loi[..600] + "...";
            lock (KhoaKho)
            {
                if (Ds.TryGetValue(s.Khoa, out SuCo? cu))
                {
                    cu.Lan++;
                    if (cu.DaDo == "") cu.DaDo = s.DaDo;
                    foreach (string c in s.Can.Where(c => !cu.Can.Contains(c)).Take(Math.Max(0, 60 - cu.Can.Count))) cu.Can.Add(c);
                    return null;
                }
                if (Ds.Count >= NhieuNhat || Ds.Values.Count(x => x.MaMod == s.MaMod) >= MoiMod) return null;
                Ds[s.Khoa] = s;
                Dot++;
                return s;
            }
        }

        public static SuCo[] TatCa() { lock (KhoaKho) return Ds.Values.ToArray(); }

        /// <summary>Gộp theo mod, mod không chạy được đứng trước.</summary>
        public static (string Ma, string Ten, SuCo[] Ds)[] TheoMod() => TatCa().GroupBy(s => s.MaMod, StringComparer.OrdinalIgnoreCase)
            .Select(g => (g.Key, g.First().TenMod, g.OrderByDescending(s => s.Nang).ThenBy(s => s.Loai).ToArray()))
            .OrderByDescending(g => g.Item3[0].Nang).ThenBy(g => g.TenMod, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }
}

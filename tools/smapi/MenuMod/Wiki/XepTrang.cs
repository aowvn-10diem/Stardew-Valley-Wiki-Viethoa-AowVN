#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace AowVN.MenuMod.Wiki
{
    /// <summary>Kiểu chữ của một dòng đã xếp.</summary>
    public enum KieuDong { Thuong, Tieu1, Tieu2, Nhan, Phu }
    /// <summary>Một mảnh nằm trên dòng: chữ hoặc hình, có thể là liên kết.</summary>
    public sealed record ManhDoc(string Chu, bool LaHinh, int X, int Rong, string? Lien);
    /// <summary>Một dòng đã xếp. Y và Cao tính bằng nấc, một dòng chữ thường cao 2 nấc.</summary>
    public sealed record DongDoc(int Y, int Cao, KieuDong Kieu, List<ManhDoc> Manh);
    /// <summary>Nền màu, gạch kẻ sau chữ. Loai: 0 hàng chẵn, 1 hàng đầu bảng, 2 gạch dưới tiêu đề, 3 vạch đứng của đoạn trích, 4 chấm đầu dòng, 5 kẻ ngang mảnh.</summary>
    public sealed record NenDoc(int Y, int Cao, int X, int Rong, int Loai);
    public sealed record MucDoc(string Ten, int Bac, int Y, string[] Neo);

    /// <summary>
    /// Xếp một bài wiki thành các dòng vừa bề ngang cho trước. Bảng rộng quá thì mỗi hàng thành một thẻ, đọc được trên điện thoại dọc.
    /// Không vẽ và không gọi gì của game: bề ngang chữ do bên gọi đo.
    /// </summary>
    public sealed class XepTrang
    {
        public const int CoHinh = 32;
        /// <summary>Tên hình rỗng, chỉ chừa chỗ để các dòng thẳng hàng.</summary>
        public const string Trong = "_";
        private const int Cach = 10, LeO = 10;
        public readonly List<DongDoc> Dong = new();
        public readonly List<NenDoc> Nen = new();
        public readonly List<MucDoc> Muc = new();
        /// <summary>Tổng số nấc.</summary>
        public int Cao { get; private set; }

        private readonly int Rong;
        private readonly Func<KieuDong, string, float> Do;
        private readonly Func<string, bool> CoHinhNay;
        private readonly Dictionary<string, float> NhoDo = new();

        /// <param name="doChu">Bề ngang của chữ, theo điểm ảnh.</param>
        /// <param name="coHinh">Hình này có vẽ được không, không thì bỏ.</param>
        public XepTrang(string[] bai, int rong, Func<KieuDong, string, float> doChu, Func<string, bool> coHinh)
        {
            (this.Rong, this.Do, this.CoHinhNay) = (Math.Max(rong, 120), doChu, coHinh);
            for (int i = 0; i < bai.Length; i++)
            {
                string d = bai[i], s = d[1..];
                switch (d[0])
                {
                    case '1' or '2' or '3': this.Tieu(d[0] - '0', s.Split('\x07')); break;
                    case 's':
                        this.Cao += this.Cao > 0 ? 1 : 0;
                        this.Nen.Add(new(this.Cao, 2, 0, this.Rong, 1));
                        this.Chay(s, LeO, this.Rong - 2 * LeO, KieuDong.Nhan);
                        break;
                    case 'k': this.HaiCot(s.Split('\t', 2)); break;
                    case 'a': this.HangHinh(s.Split('\t')); break;
                    case 't':
                        int cuoi = i + 1;
                        while (cuoi < bai.Length && bai[cuoi][0] is 'h' or 'r') cuoi++;
                        this.Bang(bai[(i + 1)..cuoi]);
                        i = cuoi - 1;
                        break;
                    case '-':
                        int bac = 1;
                        while (s.StartsWith('-')) { bac++; s = s[1..]; }
                        int x = 28 * Math.Min(bac, 5);
                        this.Nen.Add(new(this.Cao, 2, x - 18, 8, 4));
                        this.Chay(s, x, this.Rong - x, KieuDong.Thuong);
                        break;
                    case 'q':
                        int y = this.Cao;
                        this.Chay(s, 24, this.Rong - 24, KieuDong.Phu);
                        this.Nen.Add(new(y, this.Cao - y, 6, 6, 3));
                        this.Cao++;
                        break;
                    default:
                        this.Chay(s, 0, this.Rong, KieuDong.Thuong);
                        this.Cao++;
                        break;
                }
                // danh sách, hộp thông tin: chỉ chừa khoảng trống khi sang loại khác
                char ke = i + 1 < bai.Length ? bai[i + 1][0] : ' ';
                if (d[0] is '-' or 'k' && ke is not ('-' or 'k' or 's') || d[0] == '-' && ke == 'k' || d[0] == 't') this.Cao++;
            }
        }

        // ===== Tách chữ thành các mảnh không xuống dòng giữa chừng =====

        private readonly record struct Tu(string Chu, bool LaHinh, string? Lien, bool CachTruoc, bool XuongDong);

        private List<Tu> Tach(string s)
        {
            var ra = new List<Tu>();
            var b = new StringBuilder();
            string? lien = null;
            bool cach = false, xuong = false;
            void Day(bool hinh = false)
            {
                if (b.Length == 0) return;
                ra.Add(new(b.ToString(), hinh, lien, cach, xuong));
                b.Clear();
                (cach, xuong) = (false, false);
            }
            for (int i = 0; i < s.Length; i++)
                switch (s[i])
                {
                    case '\x01':
                        Day();
                        int c = s.IndexOf('\x02', i);
                        if (c < 0) break;
                        lien = s[(i + 1)..c];
                        i = c;
                        break;
                    case '\x03': Day(); lien = null; break;
                    case '\x04':
                        Day();
                        int k = s.IndexOf('\x05', i);
                        if (k < 0) break;
                        string ten = s[(i + 1)..k];
                        i = k;
                        if (ten == Trong || this.CoHinhNay(ten)) { b.Append(ten); Day(hinh: true); }
                        break;
                    case '\x06': Day(); xuong = true; break;
                    case ' ' or '\t' or '\x0b': Day(); cach = true; break;
                    default: b.Append(s[i]); break;
                }
            Day();
            return ra;
        }

        private float RongCua(KieuDong k, string s)
        {
            string khoa = (char)('0' + (int)k) + s;
            return this.NhoDo.TryGetValue(khoa, out float r) ? r : this.NhoDo[khoa] = this.Do(k, s);
        }
        private int RongTu(KieuDong k, Tu t) => t.LaHinh ? CoHinh : (int)Math.Ceiling(this.RongCua(k, t.Chu));

        /// <summary>Chia chữ thành các dòng vừa bề ngang. Có mốc cột thì canh thẳng các dòng ở mốc, không đủ chỗ thì coi mốc như dấu cách.</summary>
        private List<List<ManhDoc>> Gay(string s, int rong, KieuDong kieu)
        {
            if (!s.Contains('\x0b')) return this.GayThuong(s, rong, kieu);
            List<List<List<ManhDoc>>[]> dong = s.Split('\x06').Select(d => d.Split('\x0b').Select(o => this.GayThuong(o, int.MaxValue / 2, kieu)).ToArray()).ToList();
            var bat = new int[dong.Max(d => d.Length) + 1];
            for (int c = 0; c + 1 < bat.Length; c++)
                bat[c + 1] = bat[c] + 2 * Cach + dong.Where(d => c < d.Length && d[c].Count > 0).Select(d => d[c][0][^1].X + d[c][0][^1].Rong).DefaultIfEmpty(0).Max();
            if (bat[^1] - 2 * Cach > rong) return this.GayThuong(s, rong, kieu);
            return dong.Select(d => d.SelectMany((o, c) => o.Count == 0 ? Enumerable.Empty<ManhDoc>() : o[0].Select(m => m with { X = m.X + bat[c] })).ToList()).Where(d => d.Count > 0).ToList();
        }

        private List<List<ManhDoc>> GayThuong(string s, int rong, KieuDong kieu)
        {
            var ra = new List<List<ManhDoc>>();
            var nay = new List<ManhDoc>();
            int x = 0, trang = (int)Math.Ceiling(this.RongCua(kieu, " "));
            void Xong() { if (nay.Count > 0) ra.Add(nay); nay = new(); x = 0; }
            foreach (Tu goc in this.Tach(s))
            {
                Tu t = goc;
                if (t.XuongDong) Xong();
                int r = this.RongTu(kieu, t), cach = nay.Count == 0 ? 0 : t.CachTruoc ? trang : nay[^1].LaHinh || t.LaHinh ? 3 : 0;
                if (x + cach + r > rong && nay.Count > 0)
                {
                    // hình đứng trước chữ của nó: chữ xuống dòng thì hình xuống theo
                    int tu = nay.Count;
                    while (!t.LaHinh && tu > 0 && nay[tu - 1].LaHinh) tu--;
                    List<ManhDoc> theo = tu > 0 ? nay.GetRange(tu, nay.Count - tu) : new();
                    int het = theo.Count == 0 ? 0 : theo[^1].X + theo[^1].Rong - theo[0].X;
                    if (het + cach + r > rong) theo.Clear();
                    nay.RemoveRange(nay.Count - theo.Count, theo.Count);
                    Xong();
                    if (theo.Count == 0) cach = 0;
                    else { nay.AddRange(theo.Select(m => m with { X = m.X - theo[0].X })); x = het; }
                }
                while (r > rong && !t.LaHinh && t.Chu.Length > 1)       // một từ dài hơn cả dòng
                {
                    int n = t.Chu.Length - 1;
                    while (n > 1 && this.RongCua(kieu, t.Chu[..n]) > rong) n--;
                    nay.Add(new(t.Chu[..n], false, 0, rong, t.Lien));
                    Xong();
                    t = t with { Chu = t.Chu[n..] };
                    r = this.RongTu(kieu, t);
                }
                // nối vào mảnh trước nếu cùng loại, để gạch chân liền và chữ không lệch vì làm tròn
                if (nay.Count > 0 && !t.LaHinh && !nay[^1].LaHinh && nay[^1].Lien == t.Lien)
                {
                    ManhDoc m = nay[^1];
                    string chu = m.Chu + (cach > 0 ? " " : "") + t.Chu;
                    int rm = (int)Math.Ceiling(this.RongCua(kieu, chu));
                    if (m.X + rm <= rong) { nay[^1] = m with { Chu = chu, Rong = rm }; x = m.X + rm; continue; }
                    Xong();
                    cach = 0;
                }
                nay.Add(new(t.Chu, t.LaHinh, x + cach, r, t.Lien));
                x += cach + r;
            }
            Xong();
            return ra;
        }

        /// <summary>Đặt chữ vào cột bắt đầu ở x, tính từ nấc hiện tại, rồi đẩy nấc xuống.</summary>
        private int Chay(string s, int x, int rong, KieuDong kieu, bool day = true, int? tuY = null)
        {
            int y = tuY ?? this.Cao, cao = kieu == KieuDong.Tieu1 ? 3 : 2;
            foreach (List<ManhDoc> d in this.Gay(s, rong, kieu))
            {
                this.Dong.Add(new(y, cao, kieu, d.Select(m => m with { X = m.X + x }).ToList()));
                y += cao;
            }
            if (day) this.Cao = y;
            return y;
        }

        private void Tieu(int bac, string[] o)
        {
            if (this.Cao > 0) this.Cao++;
            this.Muc.Add(new(TranChu(o[0]), bac, this.Cao, o[1..]));
            this.Chay(o[0], 0, this.Rong, bac == 1 ? KieuDong.Tieu1 : KieuDong.Tieu2);
            if (bac == 1) this.Nen.Add(new(this.Cao, 1, 0, this.Rong, 2));
            this.Cao += bac == 1 ? 1 : 0;
        }

        /// <summary>Bề ngang (điểm ảnh) và chiều cao (nấc) dành cho hình lớn: bản đồ nông trại, cây cao 32 điểm, hạt giống.</summary>
        private static (int Rong, int Cao) KhungLon(string ten) => ten.StartsWith("Farm ", StringComparison.Ordinal) ? (262, 8) : (56, 6);

        /// <summary>Hàng hình lớn, chữ nằm giữa bên phải hình. Hình không có thì bỏ luôn chữ của nó.</summary>
        private void HangHinh(string[] o)
        {
            var nay = new List<ManhDoc>();
            int x = LeO, cao = 0;
            void Xong() { if (nay.Count > 0) { this.Dong.Add(new(this.Cao, cao, KieuDong.Thuong, nay)); this.Cao += cao; } (nay, x, cao) = (new(), LeO, 0); }
            for (int i = 0; i + 1 < o.Length; i += 2)
            {
                if (!this.CoHinhNay(o[i])) continue;
                var (r, c) = KhungLon(o[i]);
                r = Math.Min(r, this.Rong - 2 * LeO);
                int chu = o[i + 1] == "" ? 0 : (int)Math.Ceiling(this.RongCua(KieuDong.Thuong, o[i + 1]));
                bool vua = r + Cach + chu <= this.Rong - 2 * LeO;
                int het = r + (chu > 0 && vua ? Cach + chu : 0);
                if (x + het > this.Rong - LeO) Xong();
                nay.Add(new(o[i], true, x, r, null));
                if (chu > 0 && vua) nay.Add(new(o[i + 1], false, x + r + Cach, chu, null));
                x += het + 3 * Cach;
                cao = Math.Max(cao, c);
            }
            Xong();
        }

        private int SoHang;
        private void HaiCot(string[] o)
        {
            int y = this.Cao;
            string gia = o.Length > 1 ? o[1] : "";
            if (o[0] == "") this.Chay(gia, LeO, this.Rong - 2 * LeO, KieuDong.Thuong);
            else if (this.Rong >= 480)
            {
                int c = Math.Min(300, this.Rong * 36 / 100);
                int a = this.Chay(o[0], LeO, c - LeO - Cach, KieuDong.Nhan, day: false), b = this.Chay(gia, c, this.Rong - c - LeO, KieuDong.Thuong, day: false);
                this.Cao = Math.Max(a, b);
            }
            else
            {
                this.Chay(o[0], LeO, this.Rong - 2 * LeO, KieuDong.Nhan);
                this.Chay(gia, LeO + 16, this.Rong - 2 * LeO - 16, KieuDong.Thuong);
            }
            if (this.SoHang++ % 2 == 0) this.Nen.Add(new(y, this.Cao - y, 0, this.Rong, 0));
        }

        // ===== Bảng =====

        private void Bang(string[] hang)
        {
            if (hang.Length == 0) return;
            List<string[]> o = hang.Select(h => h[1..].Split('\t')).ToList();
            int cot = o.Max(h => h.Length);
            bool[] dau = hang.Select(h => h[0] == 'h').ToArray();
            // hàng chỉ có một ô chữ là tên của bảng, không dùng để tính bề ngang cột
            bool MotO(int i) => cot > 1 && o[i].Skip(1).All(s => s == "") && o[i][0] != "";
            var vua = new int[cot];
            var hep = new int[cot];
            for (int i = 0; i < o.Count; i++)
            {
                if (MotO(i)) continue;
                KieuDong k = dau[i] ? KieuDong.Nhan : KieuDong.Thuong;
                for (int c = 0; c < o[i].Length; c++)
                {
                    foreach (List<ManhDoc> d in this.Gay(o[i][c], int.MaxValue / 2, k)) vua[c] = Math.Max(vua[c], d[^1].X + d[^1].Rong);
                    foreach (Tu t in this.Tach(o[i][c])) hep[c] = Math.Max(hep[c], this.RongTu(k, t));
                }
            }
            int con = this.Rong - 2 * LeO - (cot - 1) * Cach;
            int[]? rong = null;
            if (vua.Sum() <= con)
            {
                int thua = Math.Min(con - vua.Sum(), 40 * cot);
                rong = vua.Select(v => v + thua / cot).ToArray();
            }
            else
            {
                // cột chữ dài co lại, nhưng còn tối thiểu 130 điểm để không thành một cột từng chữ
                int[] nho = vua.Select((v, c) => Math.Max(hep[c], Math.Min(v, 130))).ToArray();
                if (nho.Sum() <= con)
                {
                    long them = con - nho.Sum(), can = vua.Select((v, c) => (long)v - nho[c]).Sum();
                    rong = nho.Select((n, c) => n + (int)(can == 0 ? 0 : them * (vua[c] - n) / can)).ToArray();
                }
            }
            if (rong == null) { this.The(o, dau, MotO); return; }

            int soHang = 0;
            for (int i = 0; i < o.Count; i++)
            {
                int y = this.Cao, day = y + 2;
                if (MotO(i)) day = this.Chay(o[i][0], LeO, this.Rong - 2 * LeO, dau[i] ? KieuDong.Nhan : KieuDong.Thuong, day: false);
                else
                    for (int c = 0, x = LeO; c < o[i].Length; x += rong[c] + Cach, c++)
                        day = Math.Max(day, this.Chay(o[i][c], x, rong[c], dau[i] ? KieuDong.Nhan : KieuDong.Thuong, day: false));
                this.Cao = day;
                if (dau[i]) { this.Nen.Add(new(y, day - y, 0, this.Rong, 1)); soHang = 0; }
                else
                {
                    if (soHang++ % 2 == 1) this.Nen.Add(new(y, day - y, 0, this.Rong, 0));
                    if (day - y > 2) this.Nen.Add(new(day, 1, 0, this.Rong, 5));
                }
            }
        }

        /// <summary>Bảng không vừa: mỗi hàng thành một thẻ, ô đầu làm tên thẻ, các ô sau ghi kèm tên cột.</summary>
        private void The(List<string[]> o, bool[] dau, Func<int, bool> motO)
        {
            string[] ten = Array.Empty<string>();
            bool truocLaDau = false;
            for (int i = 0; i < o.Count; i++)
            {
                if (motO(i))
                {
                    int y = this.Cao;
                    this.Chay(o[i][0], LeO, this.Rong - 2 * LeO, KieuDong.Nhan);
                    this.Nen.Add(new(y, this.Cao - y, 0, this.Rong, 1));
                    truocLaDau = false;
                    continue;
                }
                if (dau[i])
                {
                    // hàng đầu hai tầng: ghép tên hai tầng lại
                    ten = truocLaDau ? Enumerable.Range(0, Math.Max(ten.Length, o[i].Length)).Select(c => string.Join(" ", new[] { ten.ElementAtOrDefault(c) ?? "", o[i].ElementAtOrDefault(c) ?? "" }.Where(s => s != "").Distinct())).ToArray() : o[i];
                    truocLaDau = true;
                    continue;
                }
                truocLaDau = false;
                int tu = this.Cao;
                int c0 = Array.FindIndex(o[i], s => TranChu(s) != "");
                if (c0 < 0) continue;
                this.Chay(o[i][c0], LeO, this.Rong - 2 * LeO, KieuDong.Nhan);
                this.Nen.Add(new(tu, this.Cao - tu, 0, this.Rong, 0));
                for (int c = 0; c < o[i].Length; c++)
                {
                    if (c == c0 || o[i][c] == "") continue;
                    string cotTen = c < ten.Length ? TranChu(ten[c]) : "";
                    string gia = o[i][c];
                    this.Chay((cotTen != "" ? cotTen + ": " : "") + gia, LeO + 14, this.Rong - 2 * LeO - 14, KieuDong.Thuong);
                }
                this.Nen.Add(new(this.Cao, 1, 0, this.Rong, 5));
            }
        }

        /// <summary>Chữ người đọc thấy, bỏ mã liên kết và hình.</summary>
        public static string TranChu(string s)
        {
            var b = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
                switch (s[i])
                {
                    case '\x01': i = Math.Max(i, s.IndexOf('\x02', i)); break;
                    case '\x04': i = Math.Max(i, s.IndexOf('\x05', i)); break;
                    case '\x03': break;
                    case '\x06' or '\t' or '\x0b': b.Append(' '); break;
                    case '\x07': return b.ToString().Trim();
                    default: b.Append(s[i]); break;
                }
            return b.ToString().Trim();
        }

        /// <summary>Nấc của một mục theo neo trong liên kết, 0 nếu không có.</summary>
        public int CuaNeo(string neo) => this.Muc.FirstOrDefault(m => m.Neo.Contains(neo))?.Y ?? 0;
    }
}

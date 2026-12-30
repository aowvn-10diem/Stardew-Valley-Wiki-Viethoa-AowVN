#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace AowVN.MenuMod.TayCam
{
    /// <summary>Nút thật trên tay cầm. Giá trị trùng với Buttons của XNA, để tệp này không cần DLL game và kiểm được trên máy chủ.</summary>
    [Flags]
    public enum Nut
    {
        Khong = 0, Len = 1, Xuong = 2, Trai = 4, Phai = 8, Start = 16, Back = 32, LS = 64, RS = 128, LB = 256, RB = 512,
        A = 4096, B = 8192, X = 16384, Y = 32768, RT = 4194304, LT = 8388608,
    }

    public enum Lop { Choi, Menu }

    /// <summary>Một nút, hoặc giữ một nút rồi bấm nút khác.</summary>
    public readonly record struct Gan(Nut Bam, Nut Giu = Nut.Khong)
    {
        public bool Trong => this.Bam == Nut.Khong;
        public override string ToString() => this.Trong ? "" : this.Giu == Nut.Khong ? this.Bam.ToString() : this.Giu + "+" + this.Bam;

        /// <summary>Đọc lại chữ đã lưu. Chữ hỏng hay nút lạ thì coi như chưa gán.</summary>
        public static Gan Doc(string? s)
        {
            string[] p = (s ?? "").Split('+');
            Nut Mot(string t) => Enum.TryParse(t.Trim(), out Nut n) && BoDoiPhim.TatCa.Contains(n) ? n : Nut.Khong;
            if (p.Length == 1) return new(Mot(p[0]));
            Nut giu = Mot(p[0]), bam = Mot(p[1]);
            return p.Length == 2 && giu != bam && bam != Nut.Khong && BoDoiPhim.LamNutGiu(giu) ? new(bam, giu) : default;
        }
    }

    /// <summary>Một việc trong game. Việc có sẵn trên tay cầm thì phát ra nút Ao, việc chỉ có ở bàn phím thì phát ra Phim.</summary>
    /// <param name="Phim">Tên ô phím trong Options của game, hoặc "mod1".."mod4".</param>
    /// <param name="GiuLau">Việc có lúc phải giữ nút, nên nút của nó không làm nút giữ được.</param>
    public sealed record Viec(string Ma, string Ten, Lop Lop, Nut Ao, string Phim = "", bool GiuLau = false, bool BatBuoc = false)
    {
        /// <summary>Nút mặc định của việc không có sẵn trên tay cầm: game không dùng nút này nên không phát ra nút Ao.</summary>
        public Nut Rieng { get; init; }
        public Gan MacDinh => new(this.Ao != Nut.Khong ? this.Ao : this.Rieng);
    }

    /// <summary>
    /// Bộ đổi phím: nhận nút thật đang giữ, trả về nút và phím mà game phải thấy.
    /// Không biết gì về game, mỗi người chơi (chia đôi màn hình) một bộ riêng.
    /// </summary>
    public sealed class BoDoiPhim
    {
        public static readonly Nut[] TatCa =
        {
            Nut.A, Nut.B, Nut.X, Nut.Y, Nut.LB, Nut.RB, Nut.LT, Nut.RT, Nut.LS, Nut.RS, Nut.Back, Nut.Start, Nut.Len, Nut.Xuong, Nut.Trai, Nut.Phai,
        };
        public static bool LamNutGiu(Nut n) => n is Nut.LB or Nut.RB or Nut.LT or Nut.RT or Nut.LS or Nut.RS or Nut.Back;

        public const int SoPhimMod = 4;
        public static readonly Viec[] CacViec = LapViec();

        private static Viec[] LapViec()
        {
            var ds = new List<Viec>
            {
                new("lam", "Kiểm tra, nói chuyện", Lop.Choi, Nut.A, GiuLau: true),
                new("dung", "Dùng công cụ", Lop.Choi, Nut.X, GiuLau: true),
                new("tui", "Mở túi đồ, hủy", Lop.Choi, Nut.B),
                new("tui2", "Mở túi đồ (nút thứ hai)", Lop.Choi, Nut.Start),
                new("chetao", "Chế tạo", Lop.Choi, Nut.Y),
                new("nhatky", "Nhật ký", Lop.Choi, Nut.Back),
                new("montruoc", "Món bên trái", Lop.Choi, Nut.LT),
                new("monsau", "Món bên phải", Lop.Choi, Nut.RT),
                new("hangtruoc", "Hàng đồ trước", Lop.Choi, Nut.LB),
                new("hangsau", "Hàng đồ sau", Lop.Choi, Nut.RB),
                new("chat", "Trò chuyện, biểu cảm", Lop.Choi, Nut.RS, GiuLau: true),
                new("len", "Đi lên", Lop.Choi, Nut.Len, GiuLau: true),
                new("xuong", "Đi xuống", Lop.Choi, Nut.Xuong, GiuLau: true),
                new("trai", "Đi sang trái", Lop.Choi, Nut.Trai, GiuLau: true),
                new("phai", "Đi sang phải", Lop.Choi, Nut.Phai, GiuLau: true),
                new("bando", "Mở bản đồ", Lop.Choi, Nut.Khong, "mapButton"),
                new("dicham", "Đi chậm (giữ)", Lop.Choi, Nut.Khong, "runButton", GiuLau: true),
                new("bieucam", "Bảng biểu cảm", Lop.Choi, Nut.Khong, "emoteButton"),
                new("wiki", "Tra cứu wiki", Lop.Choi, Nut.Khong, "wiki") { Rieng = Nut.LS },
            };
            for (int i = 1; i <= 12; i++) ds.Add(new("mon" + i, "Cầm món số " + i, Lop.Choi, Nut.Khong, "inventorySlot" + i));
            for (int i = 1; i <= SoPhimMod; i++) ds.Add(new("mod" + i, "Phím của mod " + i, Lop.Choi, Nut.Khong, "mod" + i, GiuLau: true));
            ds.AddRange(new Viec[]
            {
                new("m.chon", "Chọn", Lop.Menu, Nut.A, GiuLau: true, BatBuoc: true),
                new("m.lui", "Quay lại, đóng", Lop.Menu, Nut.B, BatBuoc: true),
                new("m.phai", "Lấy một món, tặng", Lop.Menu, Nut.X, GiuLau: true),
                new("m.y", "Nút phụ", Lop.Menu, Nut.Y),
                new("m.thetruoc", "Thẻ bên trái", Lop.Menu, Nut.LT),
                new("m.thesau", "Thẻ bên phải", Lop.Menu, Nut.RT),
                new("m.trangtruoc", "Trang trước", Lop.Menu, Nut.LB),
                new("m.trangsau", "Trang sau", Lop.Menu, Nut.RB),
            });
            return ds.ToArray();
        }

        public static Viec Tim(string ma) => CacViec.First(v => v.Ma == ma);

        // ===== Bảng gán =====

        private Dictionary<string, Gan> Bang = new();
        /// <summary>Các nút thật đang làm nút giữ của tổ hợp nào đó.</summary>
        private Nut CacNutGiu;

        /// <summary>Đang để y như game gốc thì khỏi đụng vào tay cầm.</summary>
        public bool NhuGoc { get; private set; } = true;

        public void Nap(IReadOnlyDictionary<string, string> luu)
        {
            this.Bang = Doc(luu);
            this.CacNutGiu = this.Bang.Values.Aggregate(Nut.Khong, (a, g) => a | g.Giu);
            this.NhuGoc = CacViec.All(v => this.Bang[v.Ma] == v.MacDinh);
            this.Xoa();
        }

        /// <summary>Bảng đủ mọi việc: việc chưa lưu thì lấy mặc định, trừ khi nút mặc định đã bị việc khác lấy.</summary>
        public static Dictionary<string, Gan> Doc(IReadOnlyDictionary<string, string> luu)
        {
            var b = new Dictionary<string, Gan>();
            foreach (Viec v in CacViec)
                if (luu.TryGetValue(v.Ma, out string? s))
                {
                    Gan g = Gan.Doc(s);
                    if (v.Lop == Lop.Menu && g.Giu != Nut.Khong) g = default;
                    b[v.Ma] = !g.Trong && CacViec.Any(k => k.Lop == v.Lop && b.TryGetValue(k.Ma, out Gan c) && c == g) ? default : g;
                }
            foreach (Viec v in CacViec)
                if (!b.ContainsKey(v.Ma))
                    b[v.Ma] = CacViec.Any(k => k.Lop == v.Lop && b.TryGetValue(k.Ma, out Gan c) && c == v.MacDinh) ? default : v.MacDinh;
            // tệp bị sửa tay làm mất nút Chọn hay Quay lại thì trả cả lớp menu về gốc, không thì người chơi kẹt
            if (CacViec.Any(v => v.BatBuoc && b[v.Ma].Trong))
                foreach (Viec v in CacViec.Where(v => v.Lop == Lop.Menu)) b[v.Ma] = v.MacDinh;
            return b;
        }

        public static Dictionary<string, string> Ghi(Dictionary<string, Gan> bang) =>
            CacViec.Where(v => bang[v.Ma] != v.MacDinh).ToDictionary(v => v.Ma, v => bang[v.Ma].ToString());

        /// <summary>Gán nút cho một việc. Nút đang thuộc việc khác thì hai việc đổi nút cho nhau. Trả về câu báo, và bảng chỉ đổi khi Duoc.</summary>
        public static (bool Duoc, string Bao) Dat(Dictionary<string, Gan> bang, Viec v, Gan moi)
        {
            Gan cu = bang[v.Ma];
            if (moi == cu) return (true, "");
            if (moi.Trong)
            {
                if (v.BatBuoc) return (false, $"\"{v.Ten}\" phải luôn có nút.");
                bang[v.Ma] = default;
                return (true, $"Đã bỏ nút của \"{v.Ten}\".");
            }
            if (moi.Giu != Nut.Khong && (v.Lop == Lop.Menu || !LamNutGiu(moi.Giu))) return (false, "Không ghép được hai nút này.");

            Viec? kia = CacViec.FirstOrDefault(k => k != v && k.Lop == v.Lop && bang[k.Ma] == moi);
            var thu = new Dictionary<string, Gan>(bang) { [v.Ma] = moi };
            if (kia != null)
            {
                if (kia.BatBuoc && cu.Trong) return (false, $"Nút này đang là \"{kia.Ten}\" và không bỏ được.");
                thu[kia.Ma] = cu;
            }
            // việc phải giữ nút mà nút đó lại là nút giữ của tổ hợp khác thì hai việc giẫm nhau
            foreach (Viec k in CacViec.Where(k => k.Lop == Lop.Choi && k.GiuLau && thu[k.Ma] is { Trong: false, Giu: Nut.Khong }))
                if (CacViec.Any(c => c.Lop == Lop.Choi && thu[c.Ma].Giu == thu[k.Ma].Bam))
                    return (false, $"Nút này vừa phải giữ để \"{k.Ten}\" vừa để ghép, hãy chọn nút khác.");
            foreach (var (ma, g) in thu) bang[ma] = g;
            return (true, kia == null ? "" : cu.Trong ? $"\"{kia.Ten}\" vừa mất nút này." : $"Đã đổi nút với \"{kia.Ten}\".");
        }

        /// <summary>Đổi chỗ A với B, X với Y ở mọi việc, cho người quen tay cầm Nintendo.</summary>
        public static void KieuNintendo(Dictionary<string, Gan> bang)
        {
            foreach (Viec v in CacViec)
            {
                Gan g = bang[v.Ma];
                bang[v.Ma] = g with { Bam = g.Bam switch { Nut.A => Nut.B, Nut.B => Nut.A, Nut.X => Nut.Y, Nut.Y => Nut.X, _ => g.Bam } };
            }
        }

        // ===== Chạy mỗi khung hình =====

        private const int XungMs = 60, XungBuoc = 3;    // một cú chạm giả phải đủ dài để game và mod đều thấy
        public const int GiuVeGocMs = 3000;

        private Nut Truoc;
        private readonly Dictionary<Nut, Viec?> DangGiu = new();        // nút thật -> việc đã chọn lúc bấm xuống, giữ nguyên tới khi thả
        private readonly Dictionary<Nut, Lop> ChoTha = new();           // nút giữ vừa bấm, chưa biết là chạm hay để ghép
        private readonly List<(Viec Viec, long Het, int Buoc)> Xung = new();
        private long LucGiuHai = -1;
        private bool ChoThaHet;
        /// <summary>Còn chờ người chơi thả hết các nút đang đè.</summary>
        public bool DangCho => this.ChoThaHet;

        /// <summary>Bỏ mọi thứ đang giữ. Các nút còn đè chỉ được tính lại sau khi thả hết.</summary>
        public void Xoa()
        {
            this.DangGiu.Clear();
            this.ChoTha.Clear();
            this.Xung.Clear();
            this.ChoThaHet = true;
        }

        /// <summary>Giữ Back và Start 3 giây: đường thoát khi lỡ gán nút tới mức không bấm được gì.</summary>
        public bool DoiVeGoc(Nut that, long luc)
        {
            const Nut hai = Nut.Back | Nut.Start;
            if ((that & hai) != hai) { this.LucGiuHai = -1; return false; }
            if (this.LucGiuHai < 0) this.LucGiuHai = luc;
            if (this.LucGiuHai == long.MaxValue || luc - this.LucGiuHai < GiuVeGocMs) return false;
            this.LucGiuHai = long.MaxValue;     // chỉ báo một lần cho mỗi lần giữ
            return true;
        }

        public (Nut Nut, List<string> Phim) Buoc(Nut that, Lop lop, long luc)
        {
            if (this.ChoThaHet)
            {
                this.Truoc = that;
                if (that != Nut.Khong) return (Nut.Khong, new());
                this.ChoThaHet = false;
            }

            Nut xuong = that & ~this.Truoc, len = this.Truoc & ~that;
            this.Truoc = that;

            foreach (Nut n in TatCa)
                if ((len & n) != 0)
                {
                    this.DangGiu.Remove(n);
                    // chạm nút giữ rồi thả mà không ghép với gì: lúc này mới làm việc riêng của nó
                    if (this.ChoTha.Remove(n, out Lop l) && l == lop && this.ViecCua(new Gan(n), lop) is { } rieng)
                        this.Xung.Add((rieng, luc + XungMs, XungBuoc));
                }

            // nút giữ xét trước, để hai nút bấm cùng khung hình vẫn thành tổ hợp
            foreach (Nut n in TatCa.OrderBy(n => (this.CacNutGiu & n) == 0))
            {
                if ((xuong & n) == 0) continue;
                Viec? ghep = lop == Lop.Choi ? CacViec.FirstOrDefault(v => v.Lop == Lop.Choi && this.Bang[v.Ma] is { Trong: false } g && g.Bam == n && g.Giu != Nut.Khong && (that & g.Giu) != 0) : null;
                if (ghep != null)
                {
                    this.ChoTha.Remove(this.Bang[ghep.Ma].Giu);
                    this.DangGiu[n] = ghep;
                }
                else if (lop == Lop.Choi && (this.CacNutGiu & n) != 0) this.ChoTha[n] = lop;
                else this.DangGiu[n] = this.ViecCua(new Gan(n), lop);
            }

            Nut ra = Nut.Khong;
            var phim = new List<string>();
            void Phat(Viec v)
            {
                ra |= v.Ao;
                if (v.Phim != "" && !phim.Contains(v.Phim)) phim.Add(v.Phim);
            }
            foreach (var (n, v) in this.DangGiu)
                if (v != null) Phat(v);
                else if (lop == Lop.Menu && LuonQua(n)) ra |= n;
            for (int i = this.Xung.Count - 1; i >= 0; i--)
            {
                var (v, het, buoc) = this.Xung[i];
                if (luc >= het && buoc <= 0) { this.Xung.RemoveAt(i); continue; }
                Phat(v);
                this.Xung[i] = (v, het, buoc - 1);
            }
            return (ra, phim);
        }

        /// <summary>Trong menu, các nút không có trong bảng vẫn chạy như game gốc.</summary>
        private static bool LuonQua(Nut n) => n is Nut.Len or Nut.Xuong or Nut.Trai or Nut.Phai or Nut.Start or Nut.Back or Nut.LS or Nut.RS;

        private Viec? ViecCua(Gan g, Lop lop) => CacViec.FirstOrDefault(v => v.Lop == lop && this.Bang.TryGetValue(v.Ma, out Gan c) && c == g);

        // ===== Cần gạt =====

        /// <summary>Bỏ phần lệch nhỏ quanh tâm (cần bị trôi), phần còn lại giãn đều nên vẫn đẩy được hết cỡ.</summary>
        public static (float X, float Y) VungChet(float x, float y, int phanTram)
        {
            float d = MathF.Sqrt(x * x + y * y), v = Math.Clamp(phanTram, 0, 90) / 100f;
            if (v <= 0f) return (x, y);
            if (d <= v) return (0f, 0f);
            float k = Math.Min(1f, (d - v) / (1f - v)) / d;
            return (x * k, y * k);
        }
    }
}

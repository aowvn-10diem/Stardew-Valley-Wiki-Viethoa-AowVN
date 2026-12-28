#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

// Phần này không dùng gì của game hay SMAPI để kiểm thử được riêng (tools/smapi/KiemTaiMod).
namespace AowVN.KhoMod
{
    /// <summary>Một mod bắt buộc phải có, kèm bản thấp nhất dùng được ("" là bản nào cũng được).</summary>
    public sealed record CanMod(string Ma, string ToiThieu);

    /// <summary>Tệp tải về của một mod trong kho.</summary>
    public sealed class TepTai
    {
        public string Noi = "", Ten = "", Ban = "", Smapi = "", Url = "", Sha256 = "";
        public long Mod, Tep, Co;
        /// <summary>Nằm ở máy phát của AowVN, phải có vé mới tải được.</summary>
        public bool CanVe;
        public string[] CoMa = Array.Empty<string>();
        public CanMod[] Can = Array.Empty<CanMod>();

        internal static TepTai? Doc(JToken? j, bool canVe = false)
        {
            if (j is not JObject o)
                return null;
            string Chu(string k) => (string?)o[k] ?? "";
            return new TepTai
            {
                CanVe = canVe,
                Noi = Chu("noi"), Ten = Chu("ten"), Ban = Chu("ban"), Smapi = Chu("smapi"), Url = Chu("url"), Sha256 = Chu("sha256"),
                Mod = (long?)o["mod"] ?? 0, Tep = (long?)o["tep"] ?? 0, Co = (long?)o["co"] ?? 0,
                CoMa = o["co_ma"]?.Select(x => (string)x!).ToArray() ?? Array.Empty<string>(),
                Can = o["can"]?.Select(x => new CanMod((string)x[0]!, (string?)x[1] ?? "")).ToArray() ?? Array.Empty<CanMod>(),
            };
        }
    }

    /// <summary>Bản việt hóa của AowVN cho một mod: các câu dịch, ghép vào tệp i18n của mod lúc cài.</summary>
    public sealed record VietHoa(string Tep, string Sha256, string Vao, int SoCau)
    {
        internal static VietHoa? Doc(JToken? j) => j is JObject o && (string?)o["sha256"] is { Length: 64 } s
            ? new VietHoa((string?)o["tep"] ?? "", s, (string?)o["vao"] ?? "default.json", (int?)o["so_cau"] ?? 0) : null;
    }

    /// <summary>Cách tải một mod: mục trong api/v1/tai/&lt;xx&gt;.json, đã chọn theo máy đang chạy.</summary>
    public sealed class MucTai
    {
        public string Ten = "", Link = "";
        public TepTai? Tep;
        /// <summary>Các bản game tự tải được, ưu tiên từ trên xuống: tác giả phát hành trên GitHub, rồi bản AowVN lưu sẵn.</summary>
        public TepTai[] TuDong = Array.Empty<TepTai>();
        public VietHoa? VietHoa;

        public static MucTai Doc(JObject o, bool android, bool coVe = false) => new()
        {
            Ten = (string?)o["ten"] ?? "", Link = (string?)o["link"] ?? "",
            Tep = android ? (bool?)o["chua_duoc_android"] == true ? null : TepTai.Doc(o["tep_android"]) ?? TepTai.Doc(o["tep"]) : TepTai.Doc(o["tep"]),
            // tác giả có tệp riêng cho Android thì bản trên GitHub là của PC
            TuDong = new[]
            {
                android && (o["tep_android"] != null || (bool?)o["chua_duoc_android"] == true) ? null : TepTai.Doc(o["tu_dong"]),
                coVe ? TepTai.Doc(o[android ? "luu_android" : "luu"], true) : null,
            }.OfType<TepTai>().ToArray(),
            VietHoa = VietHoa.Doc(o["aowvn"]),
        };

        /// <summary>Trang để người chơi tự bấm tải đúng tệp này.</summary>
        public string TrangTai => this.Tep is not { Tep: > 0 } t ? this.Link : t.Noi switch
        {
            "nexus" => $"https://www.nexusmods.com/stardewvalley/mods/{t.Mod}?tab=files&file_id={t.Tep}",
            "curseforge" => $"{this.Link.TrimEnd('/')}/files/{t.Tep}",
            _ => this.Link,
        };
    }

    /// <summary>Một dòng trong danh sách tìm kiếm.</summary>
    public sealed class MucTim
    {
        public string K = "", Ten = "", TenVi = "", MoTaVi = "", TacGia = "", Loai = "", DanhMuc = "", Pc = "", Android = "", Ngay = "";
        public int DuocCan, BanDich;
        public bool AowVN;      // có bản việt hóa của AowVN
        internal string Tim = "";
        /// <summary>Mod có tiếng Việt luôn đứng đầu, bản AowVN việt hóa trước nhất. Trang kho mod xếp y như vậy.</summary>
        internal int BacViet => this.AowVN ? 2 : this.BanDich > 0 ? 1 : 0;
        /// <summary>Mod hỏng, quá cũ hoặc ghi đè tệp game trên máy này. Trang kho mod mặc định ẩn các mod này, trong game thì xuống cuối.</summary>
        internal bool Xau(bool android) => (android ? this.Android : this.Pc) is "loi" or "bo" or "thay_the" or "xnb" or "cu" or "chua_duoc";
    }

    public static class SoBan
    {
        /// <summary>So hai số bản kiểu 1.2.3-beta.1. Âm là a cũ hơn b. Chuỗi rỗng là cũ nhất.</summary>
        public static int So(string? a, string? b)
        {
            (int[] s1, string d1) = Tach(a);
            (int[] s2, string d2) = Tach(b);
            for (int i = 0; i < Math.Max(s1.Length, s2.Length); i++)
            {
                int c = (i < s1.Length ? s1[i] : 0).CompareTo(i < s2.Length ? s2[i] : 0);
                if (c != 0) return c;
            }
            // 1.0-beta cũ hơn 1.0
            return d1 == d2 ? 0 : d1 == "" ? 1 : d2 == "" ? -1 : string.Compare(d1, d2, StringComparison.OrdinalIgnoreCase);
        }

        private static (int[], string) Tach(string? s)
        {
            s = (s ?? "").Trim().TrimStart('v', 'V').Split('+')[0];
            int g = s.IndexOf('-');
            string dau = g < 0 ? s : s[..g];
            return (dau.Split('.').Select(x => int.TryParse(x, out int n) ? n : 0).ToArray(), g < 0 ? "" : s[(g + 1)..]);
        }
    }

    /// <summary>Đọc kho mod AowVN và tải tệp. Mọi lỗi mạng đều ném ra để giao diện báo người chơi.</summary>
    public sealed class Kho
    {
        public const string Goc = "https://sv.aow.vn/mod/api/v1/";
        private const long ToiDa = 1L << 30;
        private readonly string Dem;
        private readonly bool Android;
        private readonly HttpClient Mang;
        private readonly Ve? Ve;
        private readonly ConcurrentDictionary<string, Task<JObject?>> Nho = new();

        /// <param name="bai">Cách chứng minh với máy phát, null thì không dùng mod nền lưu sẵn.</param>
        public Kho(string thuMucDem, bool android, HttpMessageHandler? cong = null, LamBai? bai = null)
        {
            this.Dem = thuMucDem;
            this.Android = android;
            this.Mang = new HttpClient(cong ?? new HttpClientHandler { AutomaticDecompression = DecompressionMethods.All }) { Timeout = TimeSpan.FromMinutes(20) };
            this.Mang.DefaultRequestHeaders.UserAgent.ParseAdd("AowVN-MenuMod/1.0");
            this.Ve = bai == null ? null : new Ve(this.Mang, bai);
        }

        private Task<JObject?> LayJson(string duong) => this.Nho.GetOrAdd(duong, async d =>
        {
            try
            {
                using var het = new CancellationTokenSource(TimeSpan.FromSeconds(40));
                using HttpResponseMessage r = await this.Mang.GetAsync(Goc + d, het.Token).ConfigureAwait(false);
                if (r.StatusCode == HttpStatusCode.NotFound)
                    return null;
                r.EnsureSuccessStatusCode();
                return JObject.Parse(await r.Content.ReadAsStringAsync().ConfigureAwait(false));
            }
            catch
            {
                this.Nho.TryRemove(d, out _);  // lần bấm sau hỏi lại
                throw;
            }
        });

        /// <summary>Cách tải mod có mã này, null nếu kho không có.</summary>
        public async Task<MucTai?> Tra(string ma)
        {
            ma = ma.Trim().ToLowerInvariant();
            string nhom = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(ma)))[..2].ToLowerInvariant();
            return (await this.LayJson($"tai/{nhom}.json").ConfigureAwait(false))?[ma] is JObject o ? MucTai.Doc(o, this.Android, this.Ve != null) : null;
        }

        /// <summary>Mã mod chính của một trang trong kho ("nexus-1915" -> "Pathoschild.ContentPatcher").</summary>
        public async Task<string?> MaCuaTrang(string k)
        {
            string[] x = k.Split('-');
            string nhom = x[0] + "-" + long.Parse(x[1]) / (x[0] == "nexus" ? 500 : 200000);
            return (string?)(await this.LayJson($"trang/{nhom}.json").ConfigureAwait(false))?[k]?["id"];
        }

        /// <summary>Khóa các trang trong kho ứng với link mà mục lục không có sẵn khóa: tên trên CurseForge, repo GitHub, trang bản dịch, trang trùng.</summary>
        internal async Task<string[]> TraLink(string khoa) =>
            (await this.LayJson("link.json").ConfigureAwait(false))?[khoa]?.Select(x => (string)x!).ToArray() ?? Array.Empty<string>();

        /// <summary>Danh sách mod để tìm. Lưu trên máy; quá một ngày thì hỏi lại, mất mạng thì dùng bản đã lưu.</summary>
        public async Task<List<MucTim>> MucLuc()
        {
            string tep = Path.Combine(this.Dem, "muc-luc.json");
            if (!File.Exists(tep) || DateTime.UtcNow - File.GetLastWriteTimeUtc(tep) > TimeSpan.FromDays(1))
                try
                {
                    byte[] b = await this.Mang.GetByteArrayAsync(Goc + "muc-luc.json").ConfigureAwait(false);
                    DocMucLuc(Encoding.UTF8.GetString(b));   // hỏng thì ném lỗi trước khi ghi đè bản đang có
                    Directory.CreateDirectory(this.Dem);
                    File.WriteAllBytes(tep + ".tam", b);
                    File.Move(tep + ".tam", tep, true);
                }
                catch when (File.Exists(tep)) { }
            List<MucTim> ds = DocMucLuc(File.ReadAllText(tep));
            if (this.Android) NhanAndroid.GhiDe(ds);
            return ds;
        }

        public static List<MucTim> DocMucLuc(string s)
        {
            var o = JObject.Parse(s);
            var cot = o["cot"]!.Select((x, i) => ((string)x!, i)).ToDictionary(x => x.Item1, x => x.i);
            string[] danhMuc = o["danh_muc"]?.Select(x => (string?)x ?? "").ToArray() ?? Array.Empty<string>();
            var ra = new List<MucTim>();
            foreach (JToken m in o["mod"]!)
            {
                string Chu(string k) => (string?)m[cot[k]] ?? "";
                var t = new MucTim
                {
                    K = Chu("k"), Ten = Chu("ten"), TenVi = Chu("ten_vi"), MoTaVi = Chu("mo_ta_vi"), TacGia = Chu("tac_gia"), Loai = Chu("loai"), Pc = Chu("pc"),
                    Android = Chu("android"), Ngay = Chu("ngay"), DuocCan = (int)m[cot["duoc_can"]]!, BanDich = (int)m[cot["so_ban_dich"]]!,
                    AowVN = cot.TryGetValue("aowvn", out int c) && (int)m[c]! == 1,
                };
                if (cot.TryGetValue("danh_muc", out int dm) && (int?)m[dm] is int so && so >= 0 && so < danhMuc.Length) t.DanhMuc = danhMuc[so];
                t.Tim = BoDau(t.Ten + " " + t.TenVi + " " + t.TacGia);
                if (t.Loai is "smapi" or "goi")
                    ra.Add(t);
            }
            return ra;
        }

        /// <summary>Tìm không phân biệt hoa thường và dấu. Mọi từ đều phải có; mod có tiếng Việt đứng trước (mod hỏng xuống cuối), rồi tên bắt đầu bằng chữ cần tìm, rồi tới mod được nhiều mod khác cần.</summary>
        public static List<MucTim> Tim(List<MucTim> ds, string chu, bool android = false)
        {
            string dau = BoDau(chu);
            if (dau == "")      // chưa gõ gì: mod AowVN việt hóa, rồi mod có người khác dịch
                return Xep(ds.Where(m => m.BacViet > 0), android).ToList();
            return ds.Where(m => Khop(dau, m.Tim))
                .OrderBy(m => m.Xau(android)).ThenByDescending(m => m.BacViet).ThenByDescending(m => m.Tim.StartsWith(dau)).ThenByDescending(m => m.TenVi != "").ThenByDescending(m => m.DuocCan).ThenByDescending(m => m.Ngay, StringComparer.Ordinal)
                .Take(300).ToList();
        }

        internal static IEnumerable<MucTim> Xep(IEnumerable<MucTim> ds, bool android) =>
            ds.OrderBy(m => m.Xau(android)).ThenByDescending(m => m.BacViet).ThenByDescending(m => m.DuocCan).ThenByDescending(m => m.Ngay, StringComparer.Ordinal);

        /// <summary>Mọi từ đang tìm đều có trong chữ kia; cả hai đã qua BoDau. Chưa gõ gì là khớp hết.</summary>
        public static bool Khop(string tim, string chu) => tim.Split(' ').All(chu.Contains);

        public static string BoDau(string s)
        {
            var b = new StringBuilder();
            foreach (char c in s.ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD))
                if (char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
                    b.Append(char.IsLetterOrDigit(c) ? c : ' ');
            return string.Join(' ', b.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }

        /// <summary>Tải các câu dịch của AowVN, đã kiểm mã băm.</summary>
        public async Task<JObject> TaiVietHoa(VietHoa v)
        {
            byte[] b = await this.Mang.GetByteArrayAsync(Goc + v.Tep).ConfigureAwait(false);
            if (!Convert.ToHexString(SHA256.HashData(b)).Equals(v.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Bản việt hóa tải về không khớp mã kiểm.");
            return JObject.Parse(Encoding.UTF8.GetString(b));
        }

        private async Task<HttpResponseMessage> Hoi(Uri u, bool canVe, CancellationToken dung)
        {
            for (int lan = 0; ; lan++)
            {
                using var h = new HttpRequestMessage(HttpMethod.Get, u);
                if (canVe)
                    h.Headers.Authorization = new("Ve", await this.Ve!.Lay(u.GetLeftPart(UriPartial.Authority) + "/").ConfigureAwait(false));
                HttpResponseMessage r = await this.Mang.SendAsync(h, HttpCompletionOption.ResponseHeadersRead, dung).ConfigureAwait(false);
                if (!canVe || r.StatusCode != HttpStatusCode.Unauthorized || lan > 0)
                    return r;
                r.Dispose();
                this.Ve!.Bo();      // vé hết hạn, hoặc máy vừa đổi mạng: xin vé mới một lần
            }
        }

        /// <summary>Tải tệp mà tác giả cho tải tự động, kiểm SHA-256. Sai mã băm thì xóa và báo lỗi, không cài.</summary>
        public async Task<string> TaiVe(TepTai t, string thuMuc, Action<double> tienDo, CancellationToken dung)
        {
            var u = new Uri(t.Url);
            if (u.Scheme != "https" || (!t.CanVe && u.Host != "github.com") || t.Sha256.Length != 64)
                throw new InvalidDataException("Nguồn tải không nằm trong danh sách được phép.");
            Directory.CreateDirectory(thuMuc);
            string tep = Path.Combine(thuMuc, Guid.NewGuid().ToString("N") + ".zip");
            try
            {
                using HttpResponseMessage r = await this.Hoi(u, t.CanVe, dung).ConfigureAwait(false);
                r.EnsureSuccessStatusCode();
                long tong = r.Content.Headers.ContentLength ?? t.Co, nay = 0;
                using (var bam = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
                using (Stream vao = await r.Content.ReadAsStreamAsync(dung).ConfigureAwait(false))
                using (FileStream ra = File.Create(tep))
                {
                    byte[] o = new byte[1 << 16];
                    int n;
                    while ((n = await vao.ReadAsync(o, dung).ConfigureAwait(false)) > 0)
                    {
                        if ((nay += n) > ToiDa)
                            throw new InvalidDataException("Tệp lớn bất thường.");
                        bam.AppendData(o, 0, n);
                        ra.Write(o, 0, n);
                        tienDo(tong > 0 ? Math.Min(1, (double)nay / tong) : 0);
                    }
                    if (!Convert.ToHexString(bam.GetHashAndReset()).Equals(t.Sha256, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Tệp tải về không khớp mã kiểm, có thể tác giả vừa thay tệp.");
                }
                return tep;
            }
            catch
            {
                File.Delete(tep);
                throw;
            }
        }
    }
}

#nullable enable
using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AowVN.GuiLoi
{
    /// <summary>Máy nhận log đang ra sao. CongKhai là nơi nhận có phải kho ai cũng xem được không.</summary>
    public sealed record MayNhan(Uri? Dia, bool CongKhai, string Nhac);

    public sealed record KetQuaGui(bool Duoc, string Bao, string Link = "");

    /// <summary>
    /// Gửi tệp gom tới máy nhận của AowVN (tools/nhan-loi), máy đó giữ khóa GitHub và mở issue. Trong game không có khóa nào.
    /// Địa chỉ máy nhận lấy từ trang kho mod, nên đổi máy hoặc tắt hẳn việc nhận log thì không phải xuất lại game.
    /// </summary>
    public sealed class GuiMay
    {
        public const string CauHinh = "https://sv.aow.vn/mod/api/v1/gui-loi.json";
        private const string ChuaBat = "Máy nhận log chưa bật. Hãy bấm Lưu tệp rồi gửi cho đội AowVN.", MatMang = "Không có mạng. Log vẫn được giữ trong máy, khi có mạng thì gửi lại.";
        private readonly HttpClient Mang;

        public GuiMay(HttpMessageHandler? cong = null)
        {
            this.Mang = new HttpClient(cong ?? new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(60) };
            this.Mang.DefaultRequestHeaders.UserAgent.ParseAdd("AowVN-MenuMod/1.0");
        }

        /// <summary>Chỉ nhận địa chỉ của AowVN: tệp cấu hình có bị sửa thì log cũng không đi nơi khác.</summary>
        public static bool DuocPhep(Uri u) => u.Scheme == "https" && u.IsDefaultPort && u.UserInfo == "" && (u.Host.EndsWith(".aow.vn", StringComparison.OrdinalIgnoreCase) || u.Host.EndsWith(".aowvn-system.workers.dev", StringComparison.OrdinalIgnoreCase));

        private async Task<JObject> LayJson(Uri u)
        {
            using var het = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            using HttpResponseMessage r = await this.Mang.GetAsync(u, het.Token).ConfigureAwait(false);
            r.EnsureSuccessStatusCode();
            return JObject.Parse(await r.Content.ReadAsStringAsync().ConfigureAwait(false));
        }

        public async Task<MayNhan> Hoi(Action<string> nhatKy)
        {
            try
            {
                string dia = (string?)(await this.LayJson(new Uri(CauHinh)).ConfigureAwait(false))["may"] ?? "";
                if (!Uri.TryCreate(dia, UriKind.Absolute, out Uri? u) || !DuocPhep(u)) return new(null, true, ChuaBat);
                JObject t = await this.LayJson(u).ConfigureAwait(false);
                return (bool?)t["mo"] == true ? new(u, (bool?)t["cong_khai"] != false, "") : new(null, true, ChuaBat);
            }
            catch (Exception e)
            {
                nhatKy("Không hỏi được máy nhận log: " + e.Message);
                return new(null, true, e is HttpRequestException { StatusCode: not null } ? ChuaBat : MatMang);
            }
        }

        public async Task<KetQuaGui> Gui(MayNhan m, BanGui g, Action<string> nhatKy)
        {
            if (m.Dia == null) return new(false, m.Nhac);
            try
            {
                string s = JsonConvert.SerializeObject(new
                {
                    ban_dinh_dang = 1, kieu = g.Lay("kieu"), he_may = g.Lay("he_may"), game = g.Lay("game"), smapi = g.Lay("smapi"), menu = g.Lay("menu"), loi = DocNhatKy.Ngan(g.Loi, 7000), noi_dung = g.NoiDung,
                });
                using var c = new StringContent(s, Encoding.UTF8, "application/json");
                using HttpResponseMessage r = await this.Mang.PostAsync(new Uri(m.Dia, "/gui"), c).ConfigureAwait(false);
                string tra = await r.Content.ReadAsStringAsync().ConfigureAwait(false);
                JObject o;
                try { o = JObject.Parse(tra); } catch (JsonException) { o = new JObject(); }
                if (r.IsSuccessStatusCode && (int?)o["so"] is { } so)
                    return new(true, (bool?)o["trung"] == true ? $"Đã gửi. Lỗi này đã có người báo, mã #{so}." : $"Đã gửi, mã #{so}. Cảm ơn bạn!", (string?)o["link"] ?? "");
                nhatKy($"Máy nhận log trả {(int)r.StatusCode}: {(tra.Length > 300 ? tra[..300] : tra)}");
                return new(false, (string?)o["loi"] ?? "Máy nhận log đang lỗi. Log vẫn được giữ trong máy, hãy gửi lại sau.");
            }
            catch (Exception e)
            {
                nhatKy("Không gửi được log: " + e.Message);
                return new(false, MatMang);
            }
        }
    }
}

#nullable enable
using System;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace AowVN.KhoMod
{
    /// <summary>Trả lời đề của máy phát để chứng minh đây là game của AowVN. PC ký bằng khóa của bản phát hành, Android nộp chứng thư phần cứng.</summary>
    public delegate Task<JObject> LamBai(string de);

    /// <summary>Lấy vé tải ở máy phát mod nền (kho-mod/may-phat trong repo). Mỗi vé sống 30 phút nên giữ lại dùng cho cả lượt cài.</summary>
    internal sealed class Ve
    {
        private readonly HttpClient Mang;
        private readonly LamBai Bai;
        private string Nay = "", MayPhat = "";
        private DateTime Han;

        public Ve(HttpClient mang, LamBai bai) => (this.Mang, this.Bai) = (mang, bai);

        public void Bo() => this.Nay = "";

        /// <param name="mayPhat">Địa chỉ gốc của máy phát, ví dụ https://kho.vi-du/</param>
        public async Task<string> Lay(string mayPhat)
        {
            if (this.Nay != "" && this.MayPhat == mayPhat && DateTime.UtcNow < this.Han)
                return this.Nay;
            var de = JObject.Parse(await this.Mang.GetStringAsync(mayPhat + "de").ConfigureAwait(false));
            JObject bai = await this.Bai((string)de["de"]!).ConfigureAwait(false);
            using var gui = new StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(bai), Encoding.UTF8, "application/json");
            using HttpResponseMessage r = await this.Mang.PostAsync(mayPhat + "ve", gui).ConfigureAwait(false);
            string s = await r.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!r.IsSuccessStatusCode)
                throw new HttpRequestException($"Máy phát không cấp vé ({(int)r.StatusCode}): {s}");
            var o = JObject.Parse(s);
            this.Han = DateTime.UtcNow.AddSeconds((int)o["song"]! - 60);
            this.MayPhat = mayPhat;
            return this.Nay = (string)o["ve"]!;
        }

        /// <summary>
        /// Khóa của bản phát hành PC, gắn vào DLL lúc đóng gói (dạng "tên bản:khóa hex"), không nằm trong mã nguồn. Không có thì trả null.
        /// Khóa nằm trên máy người chơi nên người biết nghề vẫn moi ra được; lộ thì xóa tên bản đó ở máy phát.
        /// </summary>
        public static LamBai? KhoaPc(Assembly dll)
        {
            using Stream? t = dll.GetManifestResourceStream("khoa-ban");
            if (t == null)
                return null;
            string[] x = new StreamReader(t).ReadToEnd().Trim().Split(':');
            return x.Length == 2 && x[1].Length == 64 ? KyPc(x[0], Convert.FromHexString(x[1])) : null;
        }

        internal static LamBai KyPc(string ban, byte[] khoa) => de =>
        {
            using var h = new HMACSHA256(khoa);
            string ky = Convert.ToBase64String(h.ComputeHash(Encoding.UTF8.GetBytes(de))).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            return Task.FromResult(new JObject { ["may"] = "pc", ["ban"] = ban, ["de"] = de, ["ky"] = ky });
        };
    }
}

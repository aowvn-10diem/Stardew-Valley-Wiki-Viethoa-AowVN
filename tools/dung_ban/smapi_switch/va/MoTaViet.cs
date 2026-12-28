#nullable enable
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace AowVN.MenuMod
{
    /// <summary>Mô tả tiếng Việt của mod đã cài, lấy từ kho mod lúc dựng (chuan_bi.py). Manifest của mod chỉ có tiếng Anh.</summary>
    internal static class MoTaViet
    {
        private static Dictionary<string, string>? Bang;

        public static string Cua(string ma, string goc)
        {
            if (Bang == null)
                using (Stream s = typeof(MoTaViet).Assembly.GetManifestResourceStream("mo-ta-viet")!)
                using (var d = new StreamReader(s))
                    Bang = JsonConvert.DeserializeObject<Dictionary<string, string>>(d.ReadToEnd())!;
            return Bang.TryGetValue(ma.Trim().ToLowerInvariant(), out string? v) ? v : goc;
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Newtonsoft.Json.Linq;

namespace AowVN.KhoMod
{
    /// <summary>
    /// Nhãn "chạy được trên Android hay chưa chắc", lấy từ bảng android-mod.json đi kèm bản này (kiem_android.py quét mã từng mod bằng đúng SMAPI trong APK).
    /// Bảng chỉ kiểm mã, không phải kết quả chơi thử, nên mod không có trong bảng thì nói là chưa chắc.
    /// </summary>
    public static class NhanAndroid
    {
        public const string Chay = "chay", MotPhan = "mot_phan", Khong = "khong", Cu = "cu", ChuaRo = "";

        private static readonly Dictionary<string, (string Loai, string Ban)> TheoMa = new(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> TheoTrang = new(StringComparer.Ordinal);

        static NhanAndroid()
        {
            using Stream? s = Assembly.GetExecutingAssembly().GetManifestResourceStream("android-mod");
            if (s == null) return;      // chỉ bản Android mới nhúng bảng
            using var doc = new StreamReader(s);
            Nap(doc.ReadToEnd());
        }

        /// <summary>Đọc bảng {"mod": {"mã mod": [nhãn, bản đã kiểm, khóa trang trong kho]}}.</summary>
        internal static void Nap(string json)
        {
            TheoMa.Clear();
            TheoTrang.Clear();
            foreach ((string ma, JToken? x) in (JObject)JObject.Parse(json)["mod"]!)
            {
                TheoMa[ma] = ((string)x![0]!, (string)x[1]!);
                if (((JArray)x).Count > 2) TheoTrang[(string)x[2]!] = (string)x[0]!;
            }
        }

        /// <summary>Nhãn của một mod đã cài.</summary>
        /// <param name="coDll">Mod có mã riêng. Gói nội dung thì không, nên không có gì để hỏng trên Android.</param>
        /// <param name="daNap">SMAPI đang chạy mod này, tức là mã của nó đã qua được bước kiểm lúc nạp.</param>
        public static string Cua(string ma, string ban, bool coDll, bool daNap)
        {
            if (!coDll) return Chay;
            if (!TheoMa.TryGetValue(ma, out var x)) return daNap ? Chay : ChuaRo;
            if (x.Loai is Khong or Cu)
                return daNap ? Chay : SoBan.So(ban, x.Ban) > 0 ? ChuaRo : x.Loai;       // bản mới hơn có thể đã sửa
            return SoBan.So(ban, x.Ban) < 0 && !daNap ? ChuaRo : x.Loai;                // bản cũ hơn bản đã kiểm có thể còn lỗi
        }

        /// <summary>Câu ngắn cho người chơi.</summary>
        public static string Chu(string loai) => loai switch
        {
            Chay => "Chạy được trên Android",
            MotPhan => "Chưa chắc: chạy được trên Android nhưng vài phần có thể lỗi",
            Khong => "Không chạy trên Android",
            Cu => "Mod viết cho bản game cũ, không chạy",
            _ => "Chưa chắc: mod này chưa kiểm trên Android",
        };

        /// <summary>Thay nhận định của kho mod (đoán theo manifest) bằng kết quả kiểm mã, nếu có.</summary>
        internal static void GhiDe(IEnumerable<MucTim> ds)
        {
            foreach (MucTim m in ds)
                if (TheoTrang.TryGetValue(m.K, out string? loai))
                    m.Android = loai == Khong ? "chua_duoc" : loai;
        }

        /// <summary>Nhãn đặt trước mô tả ở danh sách tải mod. Rỗng là mod vốn hỏng hoặc có cảnh báo riêng.</summary>
        internal static string ChuTim(MucTim m) => m.Android switch
        {
            // gói nội dung không có mã; "có tệp" là tác giả ghi rõ có hỗ trợ Android
            Chay or "de_chay" or "co_tep" => "Chạy được trên Android. ",
            MotPhan or "can_thu" or "chua_ro" => "Chưa chắc trên Android. ",
            "chua_duoc" => "Không chạy trên Android. ",
            Cu => "Mod cũ, chưa chắc chạy trên Android. ",
            "xnb" => "Thay tệp game, ghi đè bản Việt hóa. ",
            _ => "",
        };

        /// <summary>Nhãn tốt thì không cần dấu chấm than ở danh sách.</summary>
        internal static bool Tot(MucTim m) => m.Android is Chay or "de_chay" or "co_tep";
    }
}

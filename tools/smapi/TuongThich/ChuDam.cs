using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace AowVN.TuongThich
{
    /// <summary>
    /// Phần tính toán cho phông đậm (LooseSprites/font_bold, font_colored) và chữ có dấu tách rời. Không đụng tới game nên kiểm thử được riêng.
    /// Game tìm chữ trong tấm phông đậm theo số thứ tự (mã chữ - 32), mỗi ô 8x16, đếm ngang rồi xuống hàng. Tấm gốc rộng 128 chỉ tới chữ Tây Âu,
    /// tấm Việt hóa rộng 2048 để đủ chỗ cho chữ có dấu.
    /// </summary>
    public static class ChuDam
    {
        private const int RongO = 8, CaoO = 16, Junimo = 14; // chữ Junimo nằm dưới chữ thường 14 hàng
        private const int SoChu = 224; // số ô có chữ trong 14 hàng đầu của tấm gốc: mã 32 đến 255

        /// <summary>
        /// Mod thay cả tấm phông bằng tấm cỡ gốc thì chữ có dấu biến mất hoặc ra hình lạ. Xếp lại chữ của mod theo tấm Việt hóa, giữ chữ có dấu.
        /// Trả null khi tấm của mod vẫn dùng được.
        /// </summary>
        /// <param name="mod">Tấm sau khi mod sửa.</param>
        /// <param name="viet">Tấm Việt hóa.</param>
        public static uint[] XepLai(uint[] mod, int rong, int cao, uint[] viet, int rongViet, int caoViet)
        {
            if (rongViet <= rong && !DeLen(mod, rong, cao, viet, rongViet, caoViet))
                return null;
            int rongMod = rongViet <= rong ? 128 : rong; // mod vẽ đè tấm rộng 128 vào góc tấm Việt hóa
            if (rongMod < RongO || cao < CaoO)
                return null;
            uint[] ra = (uint[])viet.Clone();
            var mau = new Dictionary<uint, Dictionary<uint, int>>();
            var cuaMod = new HashSet<int>();
            foreach (int hang in new[] { 0, Junimo })
            {
                if (hang > 0 && !CoChu(mod, rong, cao, rongMod, hang, rongViet <= rong))
                    continue;
                for (int i = 1; i < SoChu; i++)
                {
                    int x = i * RongO % rongMod, y = (i * RongO / rongMod + hang) * CaoO, x2 = i * RongO % rongViet, y2 = (i * RongO / rongViet + hang) * CaoO;
                    if (y + CaoO > cao || y2 + CaoO > caoViet || Trong(mod, rong, x, y))
                        continue;
                    cuaMod.Add(y2 * rongViet + x2);
                    for (int dy = 0; dy < CaoO; dy++)
                        for (int dx = 0; dx < RongO; dx++)
                        {
                            uint cu = viet[(y2 + dy) * rongViet + x2 + dx], moi = mod[(y + dy) * rong + x + dx];
                            ra[(y2 + dy) * rongViet + x2 + dx] = moi;
                            if (hang > 0 || cu >> 24 == 0 || moi >> 24 == 0)
                                continue;
                            if (!mau.TryGetValue(cu, out var dem))
                                mau[cu] = dem = new Dictionary<uint, int>();
                            dem[moi] = dem.GetValueOrDefault(moi) + 1;
                        }
                }
            }
            // chữ có dấu lấy của tấm Việt hóa, tô theo màu chữ của mod
            var doi = mau.ToDictionary(p => p.Key, p => p.Value.OrderByDescending(d => d.Value).ThenByDescending(d => d.Key == p.Key).First().Key);
            for (int y = 0; y + CaoO <= caoViet; y += CaoO)
                for (int x = 0; x + RongO <= rongViet; x += RongO)
                    if (!cuaMod.Contains(y * rongViet + x))
                        for (int dy = 0; dy < CaoO; dy++)
                            for (int dx = 0; dx < RongO; dx++)
                                if (doi.TryGetValue(ra[(y + dy) * rongViet + x + dx], out uint m))
                                    ra[(y + dy) * rongViet + x + dx] = m;
            return ra;
        }

        /// <summary>Hàng 3 đến 13 của tấm Việt hóa để trống. Có hình ở 16 ô đầu là mod đã đè tấm cỡ gốc vào đó.</summary>
        private static bool DeLen(uint[] mod, int rong, int cao, uint[] viet, int rongViet, int caoViet)
        {
            for (int y = 3 * CaoO; y < Math.Min(Junimo * CaoO, Math.Min(cao, caoViet)); y++)
                for (int x = 0; x < 128; x++)
                    if (mod[y * rong + x] >> 24 != 0 && viet[y * rongViet + x] >> 24 == 0)
                        return true;
            return false;
        }

        /// <summary>Tấm của mod có chữ Junimo không. Tấm bị đè thì hàng đầu của Junimo lẫn với tấm Việt hóa nên xét từ hàng sau.</summary>
        private static bool CoChu(uint[] mod, int rong, int cao, int rongMod, int hang, bool de)
        {
            for (int y = (hang + (de ? 1 : 0)) * CaoO; y < Math.Min(cao, (hang + SoChu * RongO / rongMod) * CaoO); y++)
                for (int x = 0; x < rongMod; x++)
                    if (mod[y * rong + x] >> 24 != 0)
                        return true;
            return false;
        }

        private static bool Trong(uint[] t, int rong, int x, int y)
        {
            for (int dy = 0; dy < CaoO; dy++)
                for (int dx = 0; dx < RongO; dx++)
                    if (t[(y + dy) * rong + x + dx] >> 24 != 0)
                        return false;
            return true;
        }

        // chữ cái, rồi chữ đó với huyền, hỏi, ngã, sắc, nặng
        private static readonly string[] CoThanh = { "aàảãáạ", "ăằẳẵắặ", "âầẩẫấậ", "eèẻẽéẹ", "êềểễếệ", "iìỉĩíị", "oòỏõóọ", "ôồổỗốộ", "ơờởỡớợ", "uùủũúụ", "ưừửữứự", "yỳỷỹýỵ", "AÀẢÃÁẠ", "ĂẰẲẴẮẶ", "ÂẦẨẪẤẬ", "EÈẺẼÉẸ", "ÊỀỂỄẾỆ", "IÌỈĨÍỊ", "OÒỎÕÓỌ", "ÔỒỔỖỐỘ", "ƠỜỞỠỚỢ", "UÙỦŨÚỤ", "ƯỪỬỮỨỰ", "YỲỶỸÝỴ" };
        private const string Thanh = "\u0300\u0309\u0303\u0301\u0323";
        private static readonly (char Dau, string Tu, string Den)[] Mu = { ('\u0302', "aeoAEO", "âêôÂÊÔ"), ('\u0306', "aA", "ăĂ"), ('\u031b', "ouOU", "ơưƠƯ") };

        /// <summary>
        /// Bản dịch gõ trên máy Mac hay chép từ PDF có thể lưu "à" thành hai ký tự "a" và dấu huyền. Game không có ô cho dấu rời nên hiện khoảng trống
        /// hoặc ngôi sao. Ghép lại thành một chữ. Câu bình thường trả về chính nó, không tạo chuỗi mới.
        /// Không dùng string.Normalize vì trên máy không có dữ liệu ngôn ngữ (Android, Switch) nó có thể không ghép gì.
        /// </summary>
        public static string GhepDau(string s)
        {
            if (s == null)
                return s;
            int i = 0;
            while (i < s.Length && !LaDau(s[i]))
                i++;
            if (i == s.Length)
                return s;
            var ra = new StringBuilder(s, 0, i, s.Length);
            for (; i < s.Length; i++)
                if (!LaDau(s[i]) || ra.Length == 0 || Ghep(ra[^1], s[i]) is not { } chu)
                    ra.Append(s[i]);
                else
                    ra[^1] = chu;
            return ra.ToString();
        }

        private static bool LaDau(char c) => c >= '\u0300' && c <= '\u036f';

        /// <summary>Thêm một dấu vào chữ đã có thể mang dấu khác, dấu nào trước cũng được.</summary>
        private static char? Ghep(char chu, char dau)
        {
            foreach (string h in CoThanh)
            {
                int thanh = h.IndexOf(chu);
                if (thanh < 0)
                    continue;
                int moi = Thanh.IndexOf(dau);
                if (moi >= 0)
                    return thanh == 0 ? h[moi + 1] : null;
                foreach (var (d, tu, den) in Mu)
                    if (d == dau && tu.IndexOf(h[0]) is >= 0 and var k)
                        return CoThanh.First(x => x[0] == den[k])[thanh];
                return null;
            }
            return null;
        }
    }
}

using System;
using System.Collections.Generic;

namespace AowVN.TuongThich
{
    /// <summary>Phần tính toán thuần, không đụng tới game, để kiểm thử được trên CI (KiemTuongThich).</summary>
    public static class SoSanh
    {
        /// <summary>Chữ sau khi mod sửa: chỗ nào mod để nguyên tiếng Anh gốc thì trả lại tiếng Việt, chỗ mod viết mới thì giữ của mod.</summary>
        /// <param name="tachO">Dữ liệu nhiều ô ngăn bằng dấu / (Data/hats, Data/Boots...): xét từng ô, để mod đổi chỉ số mà tên vẫn tiếng Việt.</param>
        public static string Chu(string mod, string anh, string viet, bool tachO)
        {
            if (mod == null || mod == viet)
                return mod;
            if (mod == anh)
                return viet;
            if (!tachO)
                return mod;
            string[] m = mod.Split('/'), a = anh.Split('/'), v = viet.Split('/');
            if (a.Length != v.Length || m.Length != a.Length || a.Length == 1)
                return mod;
            for (int i = 0; i < m.Length; i++)
                if (m[i] == a[i])
                    m[i] = v[i];
            return string.Join("/", m);
        }

        /// <summary>Sự kiện (Data/Events) có dấu / nằm trong lời thoại và lệnh phụ thuộc nhau, nên chỉ xét nguyên câu.</summary>
        public static bool TachO(string ten)
        {
            return ten.StartsWith("Data/", StringComparison.OrdinalIgnoreCase)
                && !ten.StartsWith("Data/Events/", StringComparison.OrdinalIgnoreCase)
                && !ten.StartsWith("Data/Festivals/", StringComparison.OrdinalIgnoreCase)
                && !ten.Equals("Data/mail", StringComparison.OrdinalIgnoreCase)
                && !ten.Equals("Data/ExtraDialogue", StringComparison.OrdinalIgnoreCase)
                && !ten.Equals("Data/EngagementDialogue", StringComparison.OrdinalIgnoreCase)
                && !ten.Equals("Data/SecretNotes", StringComparison.OrdinalIgnoreCase)
                && !ten.StartsWith("Data/TV/", StringComparison.OrdinalIgnoreCase);
        }

        public struct O { public int X, Y, W, H; }

        /// <summary>Các vùng ảnh có chữ tiếng Việt: gom điểm ảnh khác nhau giữa bản Anh và bản Việt thành từng khối, cách nhau quá <paramref name="ho"/> điểm thì tách.</summary>
        public static List<O> Vung(uint[] anh, uint[] viet, int rong, int cao, int ho = 4)
        {
            int cw = (rong + ho - 1) / ho, ch = (cao + ho - 1) / ho;
            var o = new bool[cw * ch];
            for (int y = 0; y < cao; y++)
                for (int x = 0; x < rong; x++)
                    if (anh[y * rong + x] != viet[y * rong + x])
                        o[y / ho * cw + x / ho] = true;
            var ra = new List<O>();
            var cho = new Stack<int>();
            for (int s = 0; s < o.Length; s++)
            {
                if (!o[s])
                    continue;
                int x0 = cw, y0 = ch, x1 = 0, y1 = 0;
                o[s] = false;
                cho.Push(s);
                while (cho.Count > 0)
                {
                    int k = cho.Pop(), x = k % cw, y = k / cw;
                    x0 = Math.Min(x0, x); y0 = Math.Min(y0, y); x1 = Math.Max(x1, x); y1 = Math.Max(y1, y);
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = x + dx, ny = y + dy;
                            if (nx >= 0 && ny >= 0 && nx < cw && ny < ch && o[ny * cw + nx])
                            {
                                o[ny * cw + nx] = false;
                                cho.Push(ny * cw + nx);
                            }
                        }
                }
                int px = x0 * ho, py = y0 * ho;
                ra.Add(new O { X = px, Y = py, W = Math.Min(rong, (x1 + 1) * ho) - px, H = Math.Min(cao, (y1 + 1) * ho) - py });
            }
            return ra;
        }

        /// <summary>Trả chữ Việt vào ảnh mod: vùng nào mod để y nguyên bản Anh thì thay cả vùng, vùng mod đã vẽ lại thì giữ của mod. Trả về số vùng đã thay.</summary>
        public static int Anh(uint[] mod, int rongMod, int caoMod, uint[] anh, uint[] viet, int rong, List<O> vung)
        {
            int n = 0;
            foreach (O o in vung)
            {
                if (o.X + o.W > rongMod || o.Y + o.H > caoMod)
                    continue;
                bool y_nguyen = true, da_viet = true;
                for (int y = o.Y; y < o.Y + o.H && y_nguyen; y++)
                    for (int x = o.X; x < o.X + o.W; x++)
                    {
                        uint m = mod[y * rongMod + x];
                        if (m != viet[y * rong + x])
                            da_viet = false;
                        if (m != anh[y * rong + x])
                        {
                            y_nguyen = false;
                            break;
                        }
                    }
                if (!y_nguyen || da_viet)
                    continue;
                for (int y = o.Y; y < o.Y + o.H; y++)
                    Array.Copy(viet, y * rong + o.X, mod, y * rongMod + o.X, o.W);
                n++;
            }
            return n;
        }

        /// <summary>Mod XNB kiểu cũ thay cả tấm ảnh: chỉ lấy điểm ảnh mod thật sự đổi so với bản Anh gốc, phần còn lại giữ của game (đã Việt hóa).</summary>
        public static int ChongAnh(uint[] dich, int rongDich, int caoDich, uint[] mod, int rongMod, int caoMod, uint[] anh, int rongAnh, int caoAnh)
        {
            int n = 0;
            for (int y = 0; y < Math.Min(caoDich, caoMod); y++)
                for (int x = 0; x < Math.Min(rongDich, rongMod); x++)
                {
                    uint m = mod[y * rongMod + x];
                    if (x < rongAnh && y < caoAnh && m == anh[y * rongAnh + x])
                        continue;
                    dich[y * rongDich + x] = m;
                    n++;
                }
            return n;
        }

        /// <summary>Tên tài nguyên game có thể ứng với một tệp trong mod XNB, từ đầy đủ tới ngắn: "Mod/Content/Characters/Abigail.xnb" -> Characters/Abigail...</summary>
        public static IEnumerable<string> TenUngVien(string duongDan)
        {
            string s = duongDan.Replace('\\', '/').Trim('/');
            foreach (string duoi in new[] { ".xnb", ".png", ".tmx", ".tbin" })
                if (s.EndsWith(duoi, StringComparison.OrdinalIgnoreCase))
                    s = s.Substring(0, s.Length - duoi.Length);
            int c = s.LastIndexOf("Content/", StringComparison.OrdinalIgnoreCase);
            if (c == 0 || (c > 0 && s[c - 1] == '/'))
                s = s.Substring(c + 8);
            while (s.Contains("/"))
            {
                yield return s;
                s = s.Substring(s.IndexOf('/') + 1);
            }
        }
    }
}

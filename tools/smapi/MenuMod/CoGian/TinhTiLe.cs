#nullable enable
using System;

namespace AowVN.MenuMod.CoGian
{
    /// <summary>Phép tính của cơ chế co giãn, không đụng tới game để kiểm được trên máy không có game (KiemCoGian).</summary>
    internal static class TinhTiLe
    {
        /// <summary>Cỡ nhỏ nhất (điểm giao diện) mà menu của game còn xếp vừa. Màn gần vuông cần rộng hơn vì menu chia cột theo bề ngang.</summary>
        public static (int Rong, int Cao) ToiThieu(int w, int h) => w < h * 1.5f ? (1024, 540) : (960, 540);

        /// <summary>Cách game gốc chọn cỡ theo kích thước thật của máy (MobileDisplay.CalculateZoomAndMenuScale): nút cao 0,225 inch.</summary>
        public static (float GiaoDien, float KhungCanh) Goc(int w, int h, int matDo)
        {
            float cao = Math.Min(w, h), inch = cao / matDo, he = inch > 5f ? 1.5f : inch > 4f ? 1.25f : 1f;
            float o = matDo * 0.3f * he;
            if (cao / o < 10f) o = matDo * 0.225f * he;
            return (Kep(matDo * 0.225f * he / 64f), Kep(o / 64f));
        }

        private static float Kep(float t) => Math.Max(0.5f, Math.Min(t, 5f));

        /// <summary>Thu nhỏ vừa đủ để còn ít nhất rong x cao điểm; không bao giờ phóng to hơn cỡ gốc.</summary>
        public static float Vua(float goc, int w, int h, int rong, int cao) => Math.Max(0.3f, Math.Min(goc, Math.Min((float)w / rong, (float)h / cao)));

        /// <summary>Độ phóng của khung cảnh lúc đầu và trong đoạn mở đầu: thấy được ít nhất 16 ô bề ngang, nhưng không cao quá 800 điểm và không nhỏ hơn 1 vì cảnh mở đầu chỉ vẽ trời tới đó.</summary>
        public static float Canh(float goc, int w, int h)
        {
            var it = ToiThieu(w, h);
            return Math.Min(goc, Math.Max(1f, Math.Max(Vua(goc, w, h, it.Rong, it.Cao), h / 800f)));
        }

        /// <summary>
        /// Dời một nút cảm ứng khi khung giao diện đổi cỡ: nút gần mép nào thì giữ nguyên khoảng cách tới mép đó, rồi kéo vào trong màn hình.
        /// </summary>
        public static (int X, int Y) DoiCho(int x, int y, int co, (int W, int H) cu, (int W, int H) moi)
        {
            if (x + co / 2 > cu.W / 2) x += moi.W - cu.W;
            if (y + co / 2 > cu.H / 2) y += moi.H - cu.H;
            return (Math.Max(0, Math.Min(x, moi.W - co)), Math.Max(0, Math.Min(y, moi.H - co)));
        }

        /// <summary>Tách câu quá dài thành hai dòng ở khoảng trắng gần giữa nhất.</summary>
        public static string HaiDong(string s)
        {
            int giua = s.Length / 2, chon = -1;
            for (int i = 0; i < s.Length; i++)
                if (s[i] == ' ' && (chon < 0 || Math.Abs(i - giua) < Math.Abs(chon - giua))) chon = i;
            return chon < 0 ? s : s[..chon] + "\n" + s[(chon + 1)..];
        }
    }
}

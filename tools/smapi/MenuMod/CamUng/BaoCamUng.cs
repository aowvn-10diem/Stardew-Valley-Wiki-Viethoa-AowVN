#nullable enable
using System.Collections.Generic;

namespace AowVN.MenuMod.CamUng
{
    /// <summary>
    /// Thông báo của mod cảm ứng SDViOSTouchControls viết cứng tiếng Anh. Trình khởi chạy tự chép lại DLL đó mỗi lần mở nên không vá được,
    /// vì vậy đổi chữ ngay khi thông báo hiện lên.
    /// </summary>
    internal static class BaoCamUng
    {
        private static readonly (string Anh, string Viet)[] Cau =
        {
            ("Quick Save Complete! (", "Đã lưu nhanh! ("),
            ("Quick Save Failed: ", "Lưu nhanh thất bại: "),
            ("Quick Load Failed: ", "Tải nhanh thất bại: "),
            ("Quick Load: ", "Tải nhanh: "),
            ("No Quick Save found for this farm!", "Nông trại này chưa có bản lưu nhanh!"),
            ("Cannot load while save is in progress.", "Đang lưu nên chưa tải được."),
            ("Cannot identify save folder name.", "Không tìm thấy thư mục lưu."),
            ("World is not ready yet.", "Game chưa sẵn sàng."),
            ("Save or reload is already in progress.", "Đang lưu hoặc tải rồi."),
            ("Cannot save during an active event or cutscene.", "Không thể lưu trong lúc có sự kiện."),
            ("Cannot save during a festival.", "Không thể lưu trong lễ hội."),
            ("Please close open dialogs or minigames before saving.", "Hãy đóng hội thoại hoặc trò chơi nhỏ trước khi lưu."),
            ("Only host can perform quick save in multiplayer.", "Chơi chung thì chỉ chủ phòng lưu nhanh được."),
            ("The forest spirits prevent saving here.", "Tinh linh rừng không cho lưu ở đây."),
        };

        public static string Dich(string chu)
        {
            foreach ((string anh, string viet) in Cau)
                if (chu.StartsWith(anh, System.StringComparison.Ordinal))
                    return viet + chu.Substring(anh.Length);
            return chu;
        }

#if IOS
        private static readonly HashSet<StardewValley.HUDMessage> DaXem = new();

        public static void Nhip()
        {
            var ds = StardewValley.Game1.hudMessages;
            if (ds.Count == 0) { if (DaXem.Count > 0) DaXem.Clear(); return; }
            foreach (var m in ds)
                if (DaXem.Add(m) && m.message is { } chu)
                    m.message = Dich(chu);
        }
#endif
    }
}

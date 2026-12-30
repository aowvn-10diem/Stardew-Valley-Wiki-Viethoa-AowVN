#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace AowVN.KhoMod
{
    /// <summary>Tìm nơi trình duyệt để tệp vừa tải. Bản PC cũng có người chơi trên điện thoại Android qua trình khởi chạy khác, ở đó thư mục người dùng không phải chỗ trình duyệt lưu tệp.</summary>
    public static class NoiTaiVe
    {
        public const string BoNhoAndroid = "/storage/emulated/0";

        public static bool LaDienThoai { get; } = OperatingSystem.IsAndroid() || Directory.Exists(BoNhoAndroid);

        /// <param name="nha">Thư mục Tải về của hệ máy, nếu có.</param>
        /// <param name="boNho">Bộ nhớ chung của điện thoại, null nếu là máy tính.</param>
        public static string[] Tim(string? nha, string? boNho)
        {
            var ra = new List<string>();
            if (boNho != null)
                foreach (string d in new[] { "Download", "Downloads" }.Select(t => Path.Combine(boNho, t)).Where(Directory.Exists))
                {
                    ra.Add(d);
                    // vài trình duyệt để tệp trong thư mục con mang tên mình
                    try { ra.AddRange(Directory.EnumerateDirectories(d).Where(c => !Path.GetFileName(c).StartsWith('.')).Take(50)); }
                    catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
                }
            if (nha != null && Directory.Exists(nha))
                ra.Add(nha);
            return ra.Distinct().ToArray();
        }
    }
}

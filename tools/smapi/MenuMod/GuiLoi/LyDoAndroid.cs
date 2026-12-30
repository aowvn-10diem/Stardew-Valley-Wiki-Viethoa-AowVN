#if ANDROID
#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Android.App;
using Android.Content;

namespace AowVN.GuiLoi
{
    /// <summary>Từ Android 11, máy nhớ vì sao app dừng: văng, treo, thiếu bộ nhớ hay người chơi tự tắt. Treo và văng ở mã máy còn kèm vết lỗi.</summary>
    internal static class LyDoAndroid
    {
        public static (int LyDo, string Chu)? Lay(DateTime tu)
        {
            if (!OperatingSystem.IsAndroidVersionAtLeast(30)) return null;
            try
            {
                Context c = Application.Context;
                var ds = ((ActivityManager)c.GetSystemService(Context.ActivityService)!).GetHistoricalProcessExitReasons(c.PackageName, 0, 5);
                long moc = new DateTimeOffset(tu).ToUnixTimeMilliseconds();
                ApplicationExitInfo? i = ds.Where(x => x.Timestamp >= moc).OrderBy(x => x.Timestamp).FirstOrDefault();    // lần dừng đầu tiên sau khi phiên đó mở
                if (i == null) return null;
                var b = new StringBuilder($"{i.Reason} ({(int)i.Reason}), mã {i.Status}, lúc {DateTimeOffset.FromUnixTimeMilliseconds(i.Timestamp).LocalDateTime:yyyy-MM-dd HH:mm:ss}\n{i.Description}\nBộ nhớ: {i.Pss / 1024} MB\n");
                using Stream? s = i.TraceInputStream;
                if (s != null)
                {
                    using var m = new MemoryStream();
                    s.CopyTo(m);
                    string chu = Encoding.UTF8.GetString(m.GetBuffer(), 0, (int)Math.Min(m.Length, 2 << 20));
                    // văng ở mã máy thì vết lỗi là dữ liệu nhị phân: nhặt các đoạn chữ đọc được
                    b.Append(chu.Contains('\0') ? string.Join("\n", Regex.Matches(chu, @"[\x20-\x7e]{6,}").Select(x => x.Value).Take(400)) : chu.Length > 40_000 ? chu[..40_000] : chu);
                }
                return ((int)i.Reason, b.ToString());
            }
            catch (Exception e) { BaoLoi.GhiNhatKy("Không hỏi được Android lý do game dừng: " + e.Message); return null; }
        }
    }
}
#endif

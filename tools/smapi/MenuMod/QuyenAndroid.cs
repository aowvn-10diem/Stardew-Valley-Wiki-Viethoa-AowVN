#if ANDROID
#nullable enable
using System;
using Android.App;
using Android.Content;
using Android.OS;
using Android.Provider;

namespace AowVN.MenuMod
{
    /// <summary>Quyền đọc thư mục Download để game tự nhận tệp mod. Người chơi bật một lần; không bật thì vẫn dùng nút Thêm mod như cũ.</summary>
    internal static class QuyenAndroid
    {
        private const string QuyenCu = "android.permission.WRITE_EXTERNAL_STORAGE";     // từ Android 10 trở xuống
        private static bool DaXin;

        public static bool Co
        {
            get
            {
                try
                {
                    return OperatingSystem.IsAndroidVersionAtLeast(30)
                        ? global::Android.OS.Environment.IsExternalStorageManager
                        : Application.Context.CheckSelfPermission(QuyenCu) == global::Android.Content.PM.Permission.Granted;
                }
                catch { return false; }
            }
        }

        /// <summary>Mở chỗ bật quyền, mỗi lần chạy game chỉ một lần. Trả về false nếu đã có quyền, đã hỏi rồi, hoặc máy không mở được.</summary>
        /// <param name="luon">Người chơi tự bấm nút xin quyền thì lần nào cũng mở.</param>
        public static bool Xin(Action<string> nhatKy, bool luon = false)
        {
            if (Co || (DaXin && !luon)) return false;
            DaXin = true;
            Context c = Application.Context;
            if (!OperatingSystem.IsAndroidVersionAtLeast(30))
            {
                if (Microsoft.Xna.Framework.Game.Activity is not { } a) return false;
                a.RunOnUiThread(() => a.RequestPermissions([QuyenCu], 8119));
                return true;
            }
            // vài máy không có trang riêng cho từng app, chỉ có danh sách chung
            foreach (Intent y in new[]
            {
                new Intent(Settings.ActionManageAppAllFilesAccessPermission, global::Android.Net.Uri.Parse("package:" + c.PackageName)),
                new Intent(Settings.ActionManageAllFilesAccessPermission),
            })
                try
                {
                    c.StartActivity(y.AddFlags(ActivityFlags.NewTask));
                    return true;
                }
                catch (Exception e) { nhatKy("Không mở được trang quyền tệp: " + e.Message); }
            return false;
        }
    }
}
#endif

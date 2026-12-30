#if IOS
#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace AowVN.MenuMod
{
    /// <summary>
    /// Bản iOS chạy trong vỏ Garden Launcher. Vỏ tắt mod bằng dấu chấm ở tên thư mục và đổi tên ngay, nên menu làm y vậy để hai bên thấy cùng một trạng thái.
    /// Hàm của iOS gọi qua reflection vì menu được dựng bằng DLL của bản PC.
    /// </summary>
    internal static class CauIos
    {
        private static readonly Assembly? May = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "Microsoft.iOS");
        private static Type Lop(string ten) => May?.GetType(ten) ?? throw new PlatformNotSupportedException("Không thấy " + ten);

        /// <summary>Thư mục của app, người chơi thấy trong Tệp, mục Trên iPhone.</summary>
        public static string TaiLieu => Environment.GetFolderPath(Environment.SpecialFolder.Personal);

        /// <summary>Bản gốc của dữ liệu game, nằm trong app nên người chơi không sửa được.</summary>
        public static string ContentGoc()
        {
            Type t = Lop("Foundation.NSBundle");
            object? app = t.GetProperty("MainBundle")!.GetValue(null);
            return Path.Combine((string)t.GetProperty("BundlePath")!.GetValue(app)!, "BundledGame", "StardewValley", "Content");
        }

        public static string? BoNhoTam()
        {
            Type t = Lop("UIKit.UIPasteboard");
            object? chung = t.GetProperty("General")!.GetValue(null);
            return (string?)t.GetProperty("String")!.GetValue(chung);
        }

        public static void MoTrang(string dia)
        {
            Type url = Lop("Foundation.NSUrl"), app = Lop("UIKit.UIApplication"), chon = Lop("UIKit.UIApplicationOpenUrlOptions");
            object u = url.GetMethod("FromString", new[] { typeof(string) })!.Invoke(null, new object[] { dia })!;
            MethodInfo mo = app.GetMethod("OpenUrl", new[] { url, chon, typeof(Action<bool>) })!;
            mo.Invoke(app.GetProperty("SharedApplication")!.GetValue(null), new[] { u, Activator.CreateInstance(chon), null });
        }

        /// <summary>Đang chạy là theo lúc mở game, còn tên thư mục cho biết lần mở sau có chạy không.</summary>
        public static void DocTrangThai(MucMod m)
        {
            string cha = Path.GetDirectoryName(m.ThuMuc)!, ten = Path.GetFileName(m.ThuMuc);
            string bat = Path.Combine(cha, ten.TrimStart('.')), tat = Path.Combine(cha, "." + ten.TrimStart('.'));
            m.MuonBat = !ten.StartsWith('.');
            bool moi = !Mod.LucMo.Contains(bat) && !Mod.LucMo.Contains(tat);
            m.DangBat = moi ? m.MuonBat : Mod.LucMo.Contains(bat);
            m.MoiCai = moi && m.MuonBat;
        }

        public static void Luu(List<MucMod> ds)
        {
            foreach (MucMod m in ds)
            {
                string ten = Path.GetFileName(m.ThuMuc);
                if (m.MuonBat != ten.StartsWith('.'))
                    continue;
                string moi = Path.Combine(Path.GetDirectoryName(m.ThuMuc)!, (m.MuonBat ? "" : ".") + ten.TrimStart('.'));
                if (Directory.Exists(moi)) { m.MuonBat = !m.MuonBat; continue; }
                Directory.Move(m.ThuMuc, moi);
                m.ThuMuc = moi;
            }
        }
    }
}
#endif

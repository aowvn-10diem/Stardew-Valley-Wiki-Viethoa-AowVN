#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace AowVN.KhoMod
{
    /// <summary>
    /// Mở .rar và .7z bằng SharpCompress (MIT). Tách riêng để máy nào không kèm thư viện này vẫn cài được .zip.
    /// Gọi qua reflection, thư viện để trong thu-vien/: SMAPI soát từng lệnh của mọi DLL mà mod tham chiếu ở MỖI lần mở game, thư viện 2,5 MB này
    /// làm iPhone và Switch chờ thêm khoảng 5 giây dù người chơi không mở tệp .rar nào. Đừng thêm lại "using SharpCompress".
    /// </summary>
    public static class GoiNenKhac
    {
        private const BindingFlags GOI = BindingFlags.DoNotWrapExceptions;

        /// <summary>Thư mục của mod, đặt lúc mod khởi động.</summary>
        public static string? ThuMucMod;

        private static Assembly? ThuVien;

        public static IDisposable Mo(string tep, out IEnumerable<(string Ten, long Co, Func<Stream> Mo)> muc)
        {
            Assembly tv = ThuVien ??= Nap();
            MethodInfo mo = tv.GetType("SharpCompress.Archives.ArchiveFactory", true)!.GetMethods()
                .Single(m => m.Name == "OpenArchive" && m.GetParameters() is { Length: > 0 } p && p[0].ParameterType == typeof(string) && p.Skip(1).All(x => x.IsOptional));
            Type goi = tv.GetType("SharpCompress.Archives.IArchive", true)!, mucGoi = tv.GetType("SharpCompress.Archives.IArchiveEntry", true)!, mucChung = tv.GetType("SharpCompress.Common.IEntry", true)!;
            MethodInfo ds = goi.GetProperty("Entries")!.GetMethod!, laThuMuc = mucChung.GetProperty("IsDirectory")!.GetMethod!, ten = mucChung.GetProperty("Key")!.GetMethod!,
                co = mucChung.GetProperty("Size")!.GetMethod!, moMuc = mucGoi.GetMethod("OpenEntryStream", Type.EmptyTypes)!;
            object? Goi(MethodInfo m, object? o, params object?[] a) => m.Invoke(o, GOI, null, a, null);

            object a = Goi(mo, null, mo.GetParameters().Select((p, i) => i == 0 ? tep : p.DefaultValue).ToArray())!;
            muc = ((IEnumerable)Goi(ds, a)!).Cast<object>()
                .Where(e => !(bool)Goi(laThuMuc, e)! && Goi(ten, e) != null)
                .Select(e => ((string)Goi(ten, e)!, (long)Goi(co, e)!, (Func<Stream>)(() => (Stream)Goi(moMuc, e)!)));
            return (IDisposable)a;
        }

        private static Assembly Nap()
        {
            string? tep = ThuMucMod == null ? null : Path.Combine(ThuMucMod, "thu-vien", "SharpCompress.dll");
            return tep != null && File.Exists(tep) ? Assembly.LoadFrom(tep) : Assembly.Load("SharpCompress");
        }
    }
}

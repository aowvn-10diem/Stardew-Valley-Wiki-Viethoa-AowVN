#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace AowVN.MenuMod
{
    /// <summary>Một nơi có bản nguyên vẹn của dữ liệu game, để chép lại tệp hỏng.</summary>
    internal abstract class NguonGoc : IDisposable
    {
        /// <summary>Mở bản gốc của một tệp (đường dẫn tính từ Content), null nếu nơi này không có.</summary>
        public abstract Stream? Mo(string ten);

        /// <summary>Giờ sửa ghi ở bản gốc (theo giờ của nơi đó), null nếu không có.</summary>
        public abstract DateTime? Gio(string ten);

        public virtual void Dispose() { }

        /// <summary>Thư mục Content nguyên bản.</summary>
        public sealed class ThuMuc : NguonGoc
        {
            private readonly string Content;
            public ThuMuc(string content) => this.Content = content;
            public override Stream? Mo(string ten) => Path.Combine(this.Content, ten) is var p && File.Exists(p) ? File.OpenRead(p) : null;
            public override DateTime? Gio(string ten) => new FileInfo(Path.Combine(this.Content, ten)) is { Exists: true } f ? f.LastWriteTime : null;
        }

        /// <summary>Tệp zip có thư mục Content bên trong: bản dự phòng kèm gói, gói game người chơi đã tải, hay chính tệp APK. Chỉ đọc mục lục khi cần tới.</summary>
        public sealed class Zip : NguonGoc
        {
            private const string Moc = "XACT/FarmerSounds.xgs";     // bản nào của game cũng có, dùng để biết Content nằm ở đâu trong zip
            private readonly string Tep;
            private ZipArchive? Mo_;
            private Dictionary<string, ZipArchiveEntry>? Muc;

            public Zip(string tep) => this.Tep = tep;

            private Dictionary<string, ZipArchiveEntry> MucLuc()
            {
                if (this.Muc != null)
                    return this.Muc;
                this.Muc = new(StringComparer.Ordinal);
                try
                {
                    this.Mo_ = new ZipArchive(File.OpenRead(this.Tep), ZipArchiveMode.Read);
                    string? dau = null;
                    foreach (ZipArchiveEntry e in this.Mo_.Entries)
                        if (e.FullName.Replace('\\', '/') is var t && t.EndsWith("Content/" + Moc, StringComparison.Ordinal))
                            dau = t[..^Moc.Length];
                    if (dau != null)
                        foreach (ZipArchiveEntry e in this.Mo_.Entries)
                            if (e.FullName.Replace('\\', '/') is var t && t.StartsWith(dau, StringComparison.Ordinal))
                                this.Muc[t[dau.Length..]] = e;
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException) { }     // zip tải dở, không phải zip
                return this.Muc;
            }

            public override Stream? Mo(string ten) => this.MucLuc().TryGetValue(ten, out var e) ? e.Open() : null;
            public override DateTime? Gio(string ten) => this.MucLuc().TryGetValue(ten, out var e) ? e.LastWriteTime.DateTime : null;
            public override void Dispose() => this.Mo_?.Dispose();
        }
    }
}

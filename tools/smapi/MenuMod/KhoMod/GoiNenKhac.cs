#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SharpCompress.Archives;

namespace AowVN.KhoMod
{
    /// <summary>Mở .rar và .7z bằng SharpCompress (MIT). Tách riêng để máy nào không kèm thư viện này vẫn cài được .zip.</summary>
    public static class GoiNenKhac
    {
        public static IDisposable Mo(string tep, out IEnumerable<(string Ten, long Co, Func<Stream> Mo)> muc)
        {
            IArchive a = ArchiveFactory.OpenArchive(tep);
            muc = a.Entries.Where(e => !e.IsDirectory && e.Key != null).Select(e => (e.Key!, e.Size, (Func<Stream>)e.OpenEntryStream));
            return a;
        }
    }
}

#nullable enable
using System;
using System.Collections.Generic;

namespace AowVN.MenuMod.CamUng
{
    /// <summary>Đọc nut-cam-ung.txt: dòng "= k 4A2010" đặt màu cho một chữ, dòng "@ Tên nút" mở một hình, 16 dòng sau là 16x16 điểm.</summary>
    internal static class DocHinh
    {
        public const int Co = 16;

        public static IEnumerable<(string Ten, (byte R, byte G, byte B, byte A)[][] Diem)> Doc(string chu)
        {
            var mau = new Dictionary<char, (byte, byte, byte, byte)> { ['.'] = default };
            string? ten = null;
            var hang = new List<(byte, byte, byte, byte)[]>();
            foreach (string d in chu.Replace("\r", "").Split('\n'))
            {
                if (d.Length == 0 || d[0] == '#') continue;
                if (d.StartsWith("= ", StringComparison.Ordinal))
                {
                    int so = Convert.ToInt32(d[4..].Trim(), 16);
                    mau[d[2]] = ((byte)(so >> 16), (byte)(so >> 8), (byte)so, 255);
                }
                else if (d.StartsWith("@ ", StringComparison.Ordinal))
                {
                    if (ten != null) throw new FormatException($"Hình \"{ten}\" có {hang.Count} dòng, phải đủ {Co}.");
                    ten = d[2..];
                }
                else
                {
                    if (ten is null || d.Length != Co) throw new FormatException($"Hình \"{ten}\", dòng {hang.Count + 1} dài {d.Length}, phải đúng {Co}: {d}");
                    var o = new (byte, byte, byte, byte)[Co];
                    for (int i = 0; i < Co; i++)
                        o[i] = mau.TryGetValue(d[i], out var m) ? m : throw new FormatException($"Hình \"{ten}\" dùng màu chưa đặt: {d[i]}");
                    hang.Add(o);
                    if (hang.Count < Co) continue;
                    yield return (ten, hang.ToArray());
                    ten = null;
                    hang.Clear();
                }
            }
            if (ten != null) throw new FormatException($"Hình \"{ten}\" thiếu dòng.");
        }
    }
}

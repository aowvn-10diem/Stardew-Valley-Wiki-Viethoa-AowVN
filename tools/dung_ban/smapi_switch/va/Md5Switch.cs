#nullable enable
using System;
using System.IO;
using System.Numerics;
using System.Runtime.InteropServices;

namespace AowVN.MenuMod
{
    /// <summary>MD5 (RFC 1321) viết bằng C#: bộ chạy .NET của SMAPI-NX không có OpenSSL nên MD5.Create() báo lỗi. Chỉ dùng để tìm tệp game hỏng (SoatTep.cs).</summary>
    internal static class Md5Switch
    {
        private static readonly uint[] K = new uint[64];
        private static readonly int[] R = { 7, 12, 17, 22, 5, 9, 14, 20, 4, 11, 16, 23, 6, 10, 15, 21 };

        static Md5Switch()
        {
            for (int i = 0; i < 64; i++) K[i] = (uint)(Math.Abs(Math.Sin(i + 1)) * 4294967296.0);
        }

        public static byte[] Bam(Stream s)
        {
            uint a = 0x67452301, b = 0xefcdab89, c = 0x98badcfe, d = 0x10325476;
            var dem = new byte[(1 << 16) + 72];
            long tong = 0;
            for (bool het = false; !het;)
            {
                int n = 0;
                for (int k; n < 1 << 16 && (k = s.Read(dem, n, (1 << 16) - n)) > 0;) n += k;
                tong += n;
                if (het = n < 1 << 16)
                {
                    int co = (n + 8) / 64 * 64 + 64;
                    Array.Clear(dem, n, co - n);
                    dem[n] = 0x80;
                    BitConverter.TryWriteBytes(dem.AsSpan(co - 8), tong * 8);
                    n = co;
                }
                Khoi(MemoryMarshal.Cast<byte, uint>(dem.AsSpan(0, n)), ref a, ref b, ref c, ref d);
            }
            var ra = new byte[16];
            MemoryMarshal.Cast<byte, uint>(ra.AsSpan())[0] = a;
            MemoryMarshal.Cast<byte, uint>(ra.AsSpan())[1] = b;
            MemoryMarshal.Cast<byte, uint>(ra.AsSpan())[2] = c;
            MemoryMarshal.Cast<byte, uint>(ra.AsSpan())[3] = d;
            return ra;
        }

        private static void Khoi(ReadOnlySpan<uint> m, ref uint a0, ref uint b0, ref uint c0, ref uint d0)
        {
            uint[] k = K;
            int[] r = R;
            for (; m.Length >= 16; m = m[16..])
            {
                uint a = a0, b = b0, c = c0, d = d0;
                for (int i = 0; i < 64; i++)
                {
                    uint f;
                    int g;
                    if (i < 16) (f, g) = ((b & c) | (~b & d), i);
                    else if (i < 32) (f, g) = ((d & b) | (~d & c), (5 * i + 1) & 15);
                    else if (i < 48) (f, g) = (b ^ c ^ d, (3 * i + 5) & 15);
                    else (f, g) = (c ^ (b | ~d), (7 * i) & 15);
                    f += a + k[i] + m[g];
                    a = d;
                    d = c;
                    c = b;
                    b += BitOperations.RotateLeft(f, r[(i >> 4) * 4 + (i & 3)]);
                }
                a0 += a; b0 += b; c0 += c; d0 += d;
            }
        }
    }
}

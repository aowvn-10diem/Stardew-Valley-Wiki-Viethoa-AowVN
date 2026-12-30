#nullable enable
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

// Chỉ có trong menu MOD của bản Switch (chuan_bi.py chép vào lúc dựng). Phần C: aowvn_mang.c
namespace AowVN.KhoMod
{
    internal static class MangSwitch
    {
        private const string Tv = "aowvn_mang";
        [DllImport(Tv)] private static extern int aowvn_goc(byte[] pem, int len);
        [DllImport(Tv)] internal static extern IntPtr aowvn_mo(byte[] may, byte[] cong, int cho, out int loi, out uint co);
        [DllImport(Tv)] internal static extern unsafe int aowvn_doc(IntPtr n, byte* b, int len);
        [DllImport(Tv)] internal static extern unsafe int aowvn_ghi(IntPtr n, byte* b, int len);
        [DllImport(Tv)] internal static extern void aowvn_dong(IntPtr n);
        [DllImport(Tv)] internal static extern int aowvn_sha1(byte[] d, int len, byte[] ra);
        [DllImport(Tv)] internal static extern IntPtr aowvn_sha256_moi();
        [DllImport(Tv)] internal static extern unsafe int aowvn_sha256_them(IntPtr c, byte* d, int len);
        [DllImport(Tv)] internal static extern int aowvn_sha256_xong(IntPtr c, byte[]? ra);

        private static readonly Lazy<bool> Goc = new(() =>
        {
            using Stream t = typeof(MangSwitch).Assembly.GetManifestResourceStream("chung-chi-goc") ?? throw new IOException("Thiếu danh sách chứng chỉ gốc.");
            byte[] b = new byte[t.Length + 1];
            for (int o = 0, n; (n = t.Read(b, o, b.Length - 1 - o)) > 0;) o += n;
            int r = aowvn_goc(b, b.Length);
            return r >= 0 ? true : throw new IOException($"Không đọc được danh sách chứng chỉ gốc (-0x{-r:x}).");
        });

        /// <summary>switch/smapi-nx/tai-ve trên thẻ nhớ: chỗ người chơi chép tệp mod tải bằng máy khác.</summary>
        internal static string ThuMucTaiVe(string game) => Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(game.TrimEnd('/'))!, "tai-ve")).FullName;

        internal static string CachTaiTay(string may) => $"Tải ở {(may.Contains("curseforge") ? "CurseForge" : may.Contains("nexus") ? "Nexus" : may)}, chép tệp vào switch/smapi-nx/tai-ve";

        internal static IntPtr Mo(string may, int cong)
        {
            _ = Goc.Value;
            static byte[] C(string s) => Encoding.ASCII.GetBytes(s + "\0");
            IntPtr n = aowvn_mo(C(may), C(cong.ToString()), 30000, out int loi, out uint co);
            if (n != IntPtr.Zero) return n;
            const uint hetHan = 1, chuaToi = 0x200;
            throw new HttpRequestException((co & (hetHan | chuaToi)) != 0
                ? "Ngày giờ của máy Switch đang sai nên không mở được kết nối an toàn. Hãy chỉnh lại giờ trong Cài đặt hệ thống."
                : $"Không nối được tới {may} (mã -0x{-loi:x}, chứng chỉ 0x{co:x}). Hãy kiểm tra Wi-Fi.");
        }
    }

    /// <summary>
    /// Cổng mạng cho HttpClient: HttpClient nói HTTP thường, luồng bên dưới bọc TLS bằng mbedTLS. Đưa "https" thẳng cho SocketsHttpHandler thì nó gọi OpenSSL, thứ không có trên Switch.
    /// Mỗi yêu cầu một kết nối, vì mbedTLS không cho đọc và ghi cùng lúc trên một kết nối như cách SocketsHttpHandler canh kết nối để dành.
    /// </summary>
    internal sealed class CongSwitch : DelegatingHandler
    {
        public CongSwitch() : base(new SocketsHttpHandler
        {
            UseProxy = false, UseCookies = false, AllowAutoRedirect = false, AutomaticDecompression = DecompressionMethods.GZip, PooledConnectionLifetime = TimeSpan.Zero,
            ConnectCallback = async (c, dung) =>
            {
                Task<LuongTls> mo = Task.Run(() => new LuongTls(MangSwitch.Mo(c.DnsEndPoint.Host, c.DnsEndPoint.Port)));
                try { return await mo.WaitAsync(dung).ConfigureAwait(false); }
                catch { _ = mo.ContinueWith(t => t.Result.Dispose(), TaskContinuationOptions.OnlyOnRanToCompletion); throw; }
            },
        }) { }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage h, CancellationToken dung)
        {
            Uri u = h.RequestUri!;
            for (int lan = 0; ; lan++)
            {
                if (u.Scheme != "https") throw new HttpRequestException("Chỉ tải qua https: " + u.Host);
                h.RequestUri = new UriBuilder(u) { Scheme = "http", Port = u.Port }.Uri;
                h.Headers.Host = u.IsDefaultPort ? u.Host : u.Authority;
                HttpResponseMessage r = await base.SendAsync(h, dung).ConfigureAwait(false);
                if ((int)r.StatusCode is not (301 or 302 or 303 or 307 or 308) || r.Headers.Location is not { } toi || h.Method != HttpMethod.Get || lan >= 8)
                    return r;
                r.Dispose();
                var moi = new Uri(u, toi);
                if (moi.Host != u.Host) h.Headers.Authorization = null;   // vé của máy phát không đi theo sang máy khác
                u = moi;
            }
        }
    }

    internal sealed class LuongTls : Stream
    {
        private readonly object Khoa = new();
        private IntPtr N;
        private int Bo;

        public LuongTls(IntPtr n) => this.N = n;

        public override unsafe int Read(Span<byte> b)
        {
            if (b.Length == 0) return 0;
            lock (this.Khoa)
            {
                if (this.N == IntPtr.Zero) throw new ObjectDisposedException(nameof(LuongTls));
                int r;
                fixed (byte* p = b) r = MangSwitch.aowvn_doc(this.N, p, b.Length);
                return r >= 0 ? r : throw new IOException($"Mất kết nối khi đang tải (-0x{-r:x}).");
            }
        }

        public override unsafe void Write(ReadOnlySpan<byte> b)
        {
            if (b.Length == 0) return;
            lock (this.Khoa)
            {
                if (this.N == IntPtr.Zero) throw new ObjectDisposedException(nameof(LuongTls));
                int r;
                fixed (byte* p = b) r = MangSwitch.aowvn_ghi(this.N, p, b.Length);
                if (r < 0) throw new IOException($"Mất kết nối khi đang gửi (-0x{-r:x}).");
            }
        }

        public override int Read(byte[] b, int o, int n) => this.Read(b.AsSpan(o, n));
        public override void Write(byte[] b, int o, int n) => this.Write(b.AsSpan(o, n));
        public override Task<int> ReadAsync(byte[] b, int o, int n, CancellationToken dung) => this.ReadAsync(b.AsMemory(o, n), dung).AsTask();
        public override Task WriteAsync(byte[] b, int o, int n, CancellationToken dung) => this.WriteAsync(b.AsMemory(o, n), dung).AsTask();
        // Không WaitAsync ở đây: bộ nhớ đệm là của người gọi, lệnh đọc phải xong hẳn mới được trả. Chờ tối đa 30 giây (giới hạn đọc của phần C).
        public override ValueTask<int> ReadAsync(Memory<byte> b, CancellationToken dung = default) => new(Task.Run(() => this.Read(b.Span), dung));
        public override ValueTask WriteAsync(ReadOnlyMemory<byte> b, CancellationToken dung = default) => new(Task.Run(() => this.Write(b.Span), dung));
        public override void Flush() { }
        public override Task FlushAsync(CancellationToken dung) => Task.CompletedTask;

        protected override void Dispose(bool tay)
        {
            // đóng ở luồng khác: nếu đang có lệnh đọc dở thì phải chờ nó, không để màn hình đứng
            if (tay && Interlocked.Exchange(ref this.Bo, 1) == 0)
                Task.Run(() => { lock (this.Khoa) { MangSwitch.aowvn_dong(this.N); this.N = IntPtr.Zero; } });
            base.Dispose(tay);
        }

        public override bool CanRead => true;
        public override bool CanWrite => true;
        public override bool CanSeek => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override long Seek(long o, SeekOrigin g) => throw new NotSupportedException();
        public override void SetLength(long n) => throw new NotSupportedException();
    }

    // Bốn lớp dưới trùng tên lớp của .NET. Mã trong namespace này gặp chúng trước nên không phải sửa chỗ nào đang gọi SHA1, SHA256, HMACSHA256, IncrementalHash.
    internal static class SHA1
    {
        public static byte[] HashData(byte[] d)
        {
            byte[] ra = new byte[20];
            return MangSwitch.aowvn_sha1(d, d.Length, ra) == 0 ? ra : throw new CryptographicException("SHA-1");
        }
    }

    internal static class SHA256
    {
        public static byte[] HashData(params byte[][] cac)
        {
            using IncrementalHash h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            foreach (byte[] d in cac) h.AppendData(d, 0, d.Length);
            return h.GetHashAndReset();
        }
    }

    internal sealed class IncrementalHash : IDisposable
    {
        private IntPtr C = MangSwitch.aowvn_sha256_moi();

        public static IncrementalHash CreateHash(HashAlgorithmName ten) => ten == HashAlgorithmName.SHA256 ? new() : throw new NotSupportedException(ten.Name);

        public unsafe void AppendData(byte[] d, int o, int n)
        {
            if (this.C == IntPtr.Zero) throw new CryptographicException("SHA-256");
            fixed (byte* p = d.AsSpan(o, n)) if (n > 0 && MangSwitch.aowvn_sha256_them(this.C, p, n) != 0) throw new CryptographicException("SHA-256");
        }

        public byte[] GetHashAndReset()
        {
            byte[] ra = new byte[32];
            IntPtr c = this.C;
            this.C = IntPtr.Zero;
            int r = c == IntPtr.Zero ? -1 : MangSwitch.aowvn_sha256_xong(c, ra);
            this.C = MangSwitch.aowvn_sha256_moi();
            return r == 0 ? ra : throw new CryptographicException("SHA-256");
        }

        public void Dispose()
        {
            if (this.C != IntPtr.Zero) MangSwitch.aowvn_sha256_xong(this.C, null);
            this.C = IntPtr.Zero;
        }
    }

    internal sealed class HMACSHA256 : IDisposable
    {
        private readonly byte[] Trong = new byte[64], Ngoai = new byte[64];

        public HMACSHA256(byte[] khoa)
        {
            byte[] k = khoa.Length > 64 ? SHA256.HashData(khoa) : khoa;
            for (int i = 0; i < 64; i++)
            {
                byte x = i < k.Length ? k[i] : (byte)0;
                this.Trong[i] = (byte)(x ^ 0x36);
                this.Ngoai[i] = (byte)(x ^ 0x5c);
            }
        }

        public byte[] ComputeHash(byte[] d) => SHA256.HashData(this.Ngoai, SHA256.HashData(this.Trong, d));
        public void Dispose() { }
    }
}

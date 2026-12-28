using System.Diagnostics;
using System.Text;
using AowVN.KhoMod;
using N = System.Security.Cryptography;

int hong = 0;
void Kiem(string ten, bool dung) { Console.WriteLine((dung ? "ĐẠT   " : "HỎNG  ") + ten); if (!dung) hong++; }

byte[] d = new byte[200_003]; new Random(1).NextBytes(d);
Kiem("SHA-1", SHA1.HashData(d).SequenceEqual(N.SHA1.HashData(d)));
Kiem("SHA-256", SHA256.HashData(d).SequenceEqual(N.SHA256.HashData(d)) && SHA256.HashData(Array.Empty<byte>()).SequenceEqual(N.SHA256.HashData(Array.Empty<byte>())));
using (IncrementalHash h = IncrementalHash.CreateHash(N.HashAlgorithmName.SHA256))
{
    for (int o = 0; o < d.Length; o += 777) h.AppendData(d, o, Math.Min(777, d.Length - o));
    Kiem("SHA-256 từng khúc", h.GetHashAndReset().SequenceEqual(N.SHA256.HashData(d)));
}
foreach (int n in new[] { 32, 64, 100 })
    using (var a = new HMACSHA256(d[..n])) Kiem($"HMAC-SHA256, khóa {n} byte", a.ComputeHash(d).SequenceEqual(new N.HMACSHA256(d[..n]).ComputeHash(d)));

string tam = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "kiem-mang-" + Guid.NewGuid().ToString("N"))).FullName;
string khoa = Environment.GetEnvironmentVariable("KHOA_BAN") is { Length: > 0 } t ? File.ReadAllText(t).Trim() : "";
var kho = new Kho(tam, false, new CongSwitch(), khoa == "" ? null : Ve.KyPc(khoa.Split(':')[0], Convert.FromHexString(khoa.Split(':')[1])));
var dem = Stopwatch.StartNew();
List<MucTim> ds = await kho.MucLuc();
Kiem($"mục lục kho mod: {ds.Count} mod, {dem.ElapsedMilliseconds} ms", ds.Count > 1000);
Kiem("mã không có trong kho trả về rỗng", await kho.Tra("khong.co.mod.nay") == null);

using var http = new HttpClient(new CongSwitch());
using (HttpResponseMessage r = await http.GetAsync("https://github.com/Pathoschild/SMAPI/releases/download/4.5.2/SMAPI-4.5.2-installer.zip", HttpCompletionOption.ResponseHeadersRead))
    Kiem($"GitHub chuyển hướng sang máy tệp: {(int)r.StatusCode} {r.RequestMessage!.RequestUri!.Host}", r.IsSuccessStatusCode && r.RequestMessage.RequestUri.Host != "github.com");
Kiem("máy phát mod nền trả đề", (await http.GetStringAsync("https://aowvn-kho-mod.aowvn-system.workers.dev/de")).Contains("\"de\""));
async Task Chan(string ten, string url)
{
    try { (await http.GetAsync(url)).Dispose(); Kiem(ten, false); }
    catch (HttpRequestException e) { Kiem(ten + ": " + e.Message, true); }
}
await Chan("chặn http thường", "http://sv.aow.vn/");
if (Environment.GetEnvironmentVariable("QUA_PROXY") != "1")
{
    await Chan("chặn chứng chỉ sai tên", "https://wrong.host.badssl.com/");
    await Chan("chặn chứng chỉ tự ký", "https://self-signed.badssl.com/");
    await Chan("chặn chứng chỉ hết hạn", "https://expired.badssl.com/");
}

if (khoa != "")
{
    MucTai m = (await kho.Tra("Pathoschild.ContentPatcher"))!;
    foreach (TepTai x in m.TuDong.Take(1))
    {
        dem.Restart();
        string p = await kho.TaiVe(x, tam, _ => { }, default);
        Kiem($"tải Content Patcher có vé: {new FileInfo(p).Length} byte, {dem.ElapsedMilliseconds} ms", true);
    }
}
Directory.Delete(tam, true);
Console.WriteLine(hong == 0 ? "Tất cả đạt." : $"{hong} mục hỏng.");
return hong;

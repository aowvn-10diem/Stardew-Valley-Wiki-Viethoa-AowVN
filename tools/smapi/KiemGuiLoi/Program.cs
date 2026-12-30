#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AowVN.GuiLoi;
using Newtonsoft.Json.Linq;

int hong = 0, so = 0;
void Kiem(string ten, bool dung) { so++; if (!dung) { hong++; Console.WriteLine("HỎNG: " + ten); } }
string thu = Directory.CreateTempSubdirectory("gui-loi").FullName;

// ---- che thông tin riêng ----
var che = new CheLog(new[] { (@"D:\Game\Stardew Valley", "<thu-muc-game>"), ("/", "<goc>") }, "minhvb", "PC-CUA-MINH");
string C(string s) => che.Che(s);
foreach (var (vao, cam) in new[]
{
    (@"C:\Users\Nguyễn Văn A\AppData\x.dll", "Nguyễn"), (@"C:\\Users\\Lan\\a", "Lan"), ("/home/nguoia/Mods", "nguoia"), ("/Users/lan/Library", "lan/"), ("/run/media/lan/THE", "lan"),
    ("Đăng nhập với MinhVB lúc 10:44", "MinhVB"), ("host pc-cua-minh đã nối", "pc-cua-minh"), ("nối tới 192.168.1.20", "192.168"), ("nối tới 10.0.0.5:24642", "10.0.0.5"), ("từ 113.161.72.9 tới", "113.161"),
    ("lỗi ở 2402:800:61b1:1:2:3:4:5 đó", "2402"), ("lỗi ở fe80::1ff:fe23:4567:890a", "fe80"), ("mail a.b+c@mail.com.vn", "mail.com"), ("ghp_abcdefghijklmnopqrstuvwxyz0123456789", "ghp_"),
    ("Authorization: Bearer abc.def-ghi_123", "abc.def"), ("\"password\": \"matkhau123\"", "matkhau123"), ("api_key=0123456789abcdef", "0123456789"), ("token eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxMjM0.abcdefgh", "eyJ"),
    ("Context: loaded save 'Minh_352918374', starting spring 1 Y1", "Minh_"), (@"StardewValley\Saves\Minh_352918374\SaveGameInfo", "Minh_"), ("steam 76561198012345678 vào", "7656119"), ("người chơi -1234567890123456789 rời", "123456789012"),
})
    Kiem("che: " + vao, !C(vao).Contains(cam, StringComparison.OrdinalIgnoreCase));
foreach (string s in new[]
{
    "SMAPI 4.5.2.5 với Stardew Valley 1.6.15 build 24356", "Newtonsoft.Json, Version=13.0.0.0, Culture=neutral", "Loaded mod 1.2.3.4 by X", "[12:30:45 TRACE SMAPI] xong", "   at StardewValley.Farmer.draw(SpriteBatch b)",
    "System.Net.Http 10.0.0.0", "CancellationToken token)", "lỗi ở Game1.cs:line 1234", "Unknown token 'Season'", "127.0.0.1", "Characters/Dialogue/Abigail", "a::b", "std::string",
})
    Kiem("giữ nguyên: " + s, C(s) == s);
Kiem("thay thư mục game, không thay gốc /", C(@"D:\Game\Stardew Valley\Mods\a/b") == @"<thu-muc-game>\Mods\a/b");
Kiem("đường dẫn không trọn thì không thay, khỏi nuốt tên lớp", new CheLog(new[] { ("StardewValley", "<du-lieu-game>") }, "", "").Che("   at StardewValley.Farmer.draw()") == "   at StardewValley.Farmer.draw()");
Kiem("tên quá thường thì không thay", new CheLog(Array.Empty<(string, string)>(), "user", "android").Che("user mở android") == "user mở android");
Kiem("bỏ ký tự đảo chiều, tàng hình, màu console", CheLog.Sach("a\u202eb\u200bc\x1b[31md\0e\r\nf") == "abcde\nf");
Kiem("che hai lần không đổi thêm", C(C(@"C:\Users\Lan\a 192.168.1.2 password: matkhau123")) == C(@"C:\Users\Lan\a 192.168.1.2 password: matkhau123"));

// ---- chép song song ----
var tt = new[] { ("he_may", "Windows"), ("game", "1.6.15"), ("smapi", "4.5.2"), ("menu", "0.9.0") };
string NhatKy(string d) => TepXoay.Doc(d, GhiPhien.NhatKy);
string g1 = Path.Combine(thu, "g1");
var p = new GhiPhien(g1, tt, false, new DateTime(2026, 12, 30, 10, 0, 0), 1);
p.Ghi("[10:00:00 INFO  SMAPI] mở\r\n");
Kiem("ghi ngay, đọc được khi đang mở", NhatKy(p.ThuMuc).Contains("mở"));
Kiem("phiên đang chạy không bị coi là phiên cũ", GhiPhien.ConLai(g1).Length == 0);
Thread.Sleep(2600);
Kiem("đứng quá lâu thì ghi là treo", GomLoi.DocTrangThai(p.ThuMuc) == TrangThai.Treo && NhatKy(p.ThuMuc).Contains("đứng yên"));
for (int i = 0; i < 25; i++) { p.Nhip(); Thread.Sleep(100); }
Kiem("chạy lại thì hết treo", GomLoi.DocTrangThai(p.ThuMuc) == TrangThai.Chay);
p.DatTrangThai(TrangThai.Nen);
Thread.Sleep(2300);
Kiem("nằm nền thì không gọi là treo", GomLoi.DocTrangThai(p.ThuMuc) == TrangThai.Nen);
string d1 = p.ThuMuc;
p.ThoatEm();
Kiem("thoát đàng hoàng thì không để lại gì", !Directory.Exists(d1) && GhiPhien.ConLai(g1).Length == 0);
p.Ghi("sau khi thoát");      // không được ném lỗi

var ps = new GhiPhien(Path.Combine(thu, "sw"), tt, true, new DateTime(2026, 12, 30, 10, 0, 0));
ps.Ghi("[10:00:00 TRACE SMAPI] thường\n");
bool chuaGhi = NhatKy(ps.ThuMuc) == "";
ps.Ghi("[10:00:01 ERROR SMAPI] lỗi\n");
Kiem("Switch: dòng thường chờ, dòng lỗi ghi ngay", chuaGhi && NhatKy(ps.ThuMuc).Contains("thường") && NhatKy(ps.ThuMuc).Contains("lỗi"));
string boot = Path.Combine(thu, "boot.txt");
File.WriteAllText(boot, "fps 30\n");
ps.TheoTep(boot, "smapi-nx-boot");
ps.XaHet();
File.AppendAllText(boot, "fps 12\n");
ps.XaHet();
Kiem("theo tệp nhật ký khác, chỉ chép phần mới", TepXoay.Doc(ps.ThuMuc, "kem-smapi-nx-boot") == "fps 30\nfps 12\n");
ps.Dispose();

var x = new TepXoay(thu, "xoay", false, 100, 200);
for (int i = 0; i < 100; i++) x.Ghi(System.Text.Encoding.UTF8.GetBytes($"dòng {i:000}\n"));
x.Dispose();
string xs = TepXoay.Doc(thu, "xoay");
Kiem("nhật ký dài chỉ giữ đầu và cuối", xs.Contains("dòng 000") && xs.Contains("dòng 099") && !xs.Contains("dòng 050") && Directory.GetFiles(thu, "xoay*").Sum(f => new FileInfo(f).Length) < 600);

// ---- có phải lỗi không ----
Kiem("văng và treo luôn là lỗi", TrangThai.LaLoi(TrangThai.Vang, 1, false) && TrangThai.LaLoi(TrangThai.Treo, null, false));
Kiem("đang chơi mà mất: lỗi", TrangThai.LaLoi(TrangThai.Chay, null, false));
Kiem("điện thoại tắt app nằm nền: không phải lỗi", !TrangThai.LaLoi(TrangThai.Nen, null, false) && TrangThai.LaLoi(TrangThai.Nen, null, true));
Kiem("Android báo người chơi tự tắt: không phải lỗi", !TrangThai.LaLoi(TrangThai.Chay, 10, false) && !TrangThai.LaLoi(TrangThai.Nen, 3, false));
Kiem("Android báo văng, thiếu bộ nhớ khi đang chơi: lỗi", TrangThai.LaLoi(TrangThai.Nen, 5, false) && TrangThai.LaLoi(TrangThai.Chay, 3, false));

// ---- gom ----
const string Mau = """
    [10:00:00 INFO  SMAPI] SMAPI 4.5.2 with Stardew Valley 1.6.15 build 24356 on Microsoft Windows 11
    [10:00:00 INFO  SMAPI] Mods go here: C:\Users\Lan\Mods
    [10:00:01 INFO  SMAPI] Loaded 2 mods:
    [10:00:01 INFO  SMAPI]    Content Patcher 2.8.0 by Pathoschild | Loads content packs
    [10:00:01 INFO  SMAPI]    Mod Hỏng 1.0.0 by @ai-do | mô tả
    [10:00:01 INFO  SMAPI] Launching mods...
    [10:01:00 WARN  Mod Hỏng] thiếu hình
    [10:02:00 ERROR Mod Hỏng] This mod failed in the GameLoop.UpdateTicked event. Technical details:
    System.NullReferenceException: Object reference not set to an instance of an object.
       at ModHong.ModEntry.OnUpdate(Object sender) in C:\Users\Lan\src\ModEntry.cs:line 12
    [10:03:00 ERROR SMAPI] An error occurred in the overridden update loop: System.InvalidOperationException: hỏng rồi
       at StardewValley.Farmer.Update(GameTime time)
       at StardewValley.Game1.Update(GameTime time)
    [10:03:01 ALERT SMAPI] The game crashed when updating, and SMAPI was unable to recover the game.

    """;
string goc = Path.Combine(thu, "goc");
GhiPhien Phien(string s, int phut) { var q = new GhiPhien(goc, tt, false, new DateTime(2026, 12, 30, 10, phut, 0)); q.Ghi(s.Replace("\n", "\r\n")); return q; }
var v = Phien(Mau + "[10:03:02 TRACE x] ##### giả mục\n##### giả mục nữa\n", 3);
v.DatTrangThai(TrangThai.Vang);
v.XaHet();
string tep = GomLoi.Gom(v.ThuMuc, goc, che, TrangThai.Vang, new[] { ("ATMOSPHERE 0123.log", "Exception: Data Abort\n/home/lan/x") });
string chu = File.ReadAllText(tep);
Kiem("gom được khi game còn đang ghi, một tệp duy nhất", GomLoi.ChuaGui(goc).Length == 1 && chu.StartsWith(GomLoi.Dau));
Kiem("tệp gom đã che", !chu.Contains("Lan\\") && !chu.Contains("/lan/"));
Kiem("tệp gom có đủ nhật ký của máy", chu.Contains("Data Abort") && chu.Contains("Launching mods"));
BanGui b = GomLoi.Doc(tep);
Kiem("đọc lại thông tin máy", b.Lay("he_may") == "Windows" && b.Lay("kieu") == "vang" && b.Lay("game") == "1.6.15" && b.Lay("bat_dau").StartsWith("2026-12-30 10:03"));
Kiem("lỗi chính là lỗi làm game đóng, không phải lỗi mod trước đó", b.Loi.Contains("InvalidOperationException") && b.Loi.Contains("StardewValley.Farmer.Update") && b.Loi.Contains("unable to recover") && !b.Loi.Contains("NullReference"));
Kiem("danh sách mod bỏ mô tả", b.NoiDung.Contains("Content Patcher 2.8.0 by Pathoschild\n") && !b.NoiDung.Split("NHẬT KÝ SMAPI")[0].Contains("Loads content packs"));
Kiem("nhật ký có dòng giống vạch mục không làm hỏng tệp", b.NoiDung.Contains("giả mục nữa"));
v.ThoatEm();
Kiem("đã văng thì thoát vẫn giữ nhật ký để gom thêm", GhiPhien.ConLai(goc).Length == 1);
GomLoi.Gom(GhiPhien.ConLai(goc)[0], goc, che, TrangThai.Vang);
Kiem("gom lại lần nữa thì thay đúng tệp cũ", GomLoi.ChuaGui(goc).Length == 1);

var t = Phien("[10:00:00 INFO  SMAPI] mở\n[10:00:05 TRACE AowVN] Tới Town\n", 5);
t.Dispose();        // như khi tiến trình bị tắt ngang: không kịp dọn
BanGui bt = GomLoi.Doc(GomLoi.Gom(t.ThuMuc, goc, che, "tat-ngang"));
Kiem("tắt ngang không có lời báo: nói rõ và kèm dòng cuối", bt.Loi.Contains("không có lời báo lỗi") && bt.Loi.Contains("Tới Town"));

var dai = Phien(Mau + string.Concat(Enumerable.Range(0, 30000).Select(i => $"[10:04:00 TRACE Mod Ồn] dòng rác số {i} 🐔\n")) + "[10:05:00 ERROR SMAPI] lỗi cuối System.Exception: xong\n   at A.B.C()\n", 6);
dai.Dispose();
BanGui bd = GomLoi.Doc(GomLoi.Gom(dai.ThuMuc, goc, che, TrangThai.Vang));
Kiem("log dài được rút gọn mà vẫn đủ ý: " + bd.NoiDung.Length, bd.NoiDung.Length is > 20_000 and <= GomLoi.GuiToiDa && bd.NoiDung.Contains("lỗi cuối") && bd.NoiDung.Contains("Content Patcher 2.8.0") && bd.NoiDung.Contains("dòng rác số 29999") && bd.NoiDung.Contains("Farmer.Update"));
var trong = Phien("", 7);
trong.Dispose();
Kiem("nhật ký trống vẫn gom được", GomLoi.Doc(GomLoi.Gom(trong.ThuMuc, goc, che, "tat-ngang")).NoiDung.Length > 50);

for (int i = 10; i < 20; i++) File.WriteAllText(Path.Combine(goc, $"AowVN-loi-20261230-10{i}00-1.txt"), "x");
GomLoi.Don(goc);
Kiem("chỉ giữ 5 tệp mới nhất, mới nhất đứng đầu", GomLoi.ChuaGui(goc).Length == 5 && GomLoi.ChuaGui(goc)[0].Contains("101900"));
string cat = GomLoi.DanhDauDaGui(GomLoi.ChuaGui(goc)[0]);
Kiem("gửi rồi thì cất đi, không gửi lại", File.Exists(cat) && GomLoi.ChuaGui(goc).Length == 4 && !GomLoi.ChuaGui(goc).Any(f => f.Contains("101900")));

// ---- gửi ----
Kiem("chỉ gửi tới địa chỉ của AowVN", GuiMay.DuocPhep(new("https://aowvn-nhan-loi.aowvn-system.workers.dev")) && GuiMay.DuocPhep(new("https://loi.aow.vn/")) && !GuiMay.DuocPhep(new("http://loi.aow.vn/")) && !GuiMay.DuocPhep(new("https://aow.vn.ke-xau.com/")) && !GuiMay.DuocPhep(new("https://ke-xau.workers.dev/")) && !GuiMay.DuocPhep(new("https://a@loi.aow.vn/")) && !GuiMay.DuocPhep(new("https://loi.aow.vn:8443/")));
void Im(string _) { }
string May = "https://loi.aow.vn/", tra = "{}";
var ma = HttpStatusCode.OK;
bool mo = true, matMang = false;
JObject? nhan = null;
var gia = new GuiMay(new Gia(async h =>
{
    if (matMang) throw new HttpRequestException("mất mạng");
    if (h.RequestUri!.AbsoluteUri == GuiMay.CauHinh) return new(HttpStatusCode.OK) { Content = new StringContent(new JObject { ["may"] = May }.ToString()) };
    if (h.Method == HttpMethod.Get) return new(HttpStatusCode.OK) { Content = new StringContent(new JObject { ["mo"] = mo, ["cong_khai"] = false }.ToString()) };
    nhan = JObject.Parse(await h.Content!.ReadAsStringAsync());
    return new(ma) { Content = new StringContent(tra) };
}));
MayNhan m = await gia.Hoi(Im);
Kiem("hỏi được máy nhận, biết kho riêng tư", m.Dia != null && !m.CongKhai);
tra = "{\"so\":12,\"trung\":true}";
KetQuaGui k = await gia.Gui(m, b, Im);
Kiem("gửi được, báo lỗi trùng", k.Duoc && k.Bao.Contains("#12") && k.Bao.Contains("đã có người báo") && (string?)nhan!["noi_dung"] == b.NoiDung && (string?)nhan["he_may"] == "Windows");
(ma, tra) = (HttpStatusCode.TooManyRequests, "{\"loi\":\"Hôm nay gửi nhiều rồi.\"}");
k = await gia.Gui(m, b, Im);
Kiem("bị chặn thì nói lại lời của máy nhận", !k.Duoc && k.Bao == "Hôm nay gửi nhiều rồi.");
(ma, tra) = (HttpStatusCode.BadGateway, "<html>");
Kiem("máy nhận hỏng thì vẫn giữ log", !(await gia.Gui(m, b, Im)).Duoc);
matMang = true;
Kiem("mất mạng: không ném lỗi, nói rõ log còn đó", !(await gia.Gui(m, b, Im)).Duoc && (await gia.Hoi(Im)) is { Dia: null } n0 && n0.Nhac.Contains("Không có mạng"));
(matMang, mo) = (false, false);
Kiem("máy nhận tạm đóng", (await gia.Hoi(Im)).Dia == null);
(mo, May) = (true, "");
Kiem("chưa khai máy nhận thì chỉ cho lưu tệp", (await gia.Hoi(Im)) is { Dia: null } n1 && n1.Nhac.Contains("Lưu tệp"));
May = "https://ke-xau.com/";
Kiem("cấu hình bị sửa thì không gửi đi đâu", (await gia.Hoi(Im)).Dia == null);

if (args.Length > 0)
{
    // máy nhận thật chạy bằng wrangler dev trên máy này, GitHub giả
    May = "https://loi.aow.vn/";
    var goi = new HttpClient();
    var that = new GuiMay(new Gia(async h =>
    {
        if (h.RequestUri!.AbsoluteUri == GuiMay.CauHinh) return new(HttpStatusCode.OK) { Content = new StringContent(new JObject { ["may"] = May }.ToString()) };
        var q = new HttpRequestMessage(h.Method, args[0].TrimEnd('/') + h.RequestUri.PathAndQuery) { Content = h.Content == null ? null : new StringContent(await h.Content.ReadAsStringAsync(), System.Text.Encoding.UTF8, "application/json") };
        return await goi.SendAsync(q);
    }));
    MayNhan mt = await that.Hoi(Console.WriteLine);
    Kiem("máy nhận thật trả lời", mt.Dia != null);
    foreach (BanGui g in new[] { b, bd, bt, b })
    {
        KetQuaGui r = await that.Gui(mt, g, Console.WriteLine);
        Console.WriteLine($"{g.NoiDung.Length} ký tự: {r.Bao} {r.Link}");
        Kiem("gửi trọn luồng", r.Duoc);
    }
}

Directory.Delete(thu, true);
Console.WriteLine($"{so - hong}/{so} bài đạt");
return hong == 0 ? 0 : 1;

sealed class Gia : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, Task<HttpResponseMessage>> Lam;
    public Gia(Func<HttpRequestMessage, Task<HttpResponseMessage>> lam) => this.Lam = lam;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage h, CancellationToken dung) => this.Lam(h);
}

using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using AowVN.KhoMod;
using Newtonsoft.Json.Linq;

// Kiểm thử phần tải mod với kho giả trên bộ nhớ. In từng mục, có lỗi thì mã thoát khác 0.
string goc = Path.Combine(Path.GetTempPath(), "kiem-tai-mod-" + Guid.NewGuid().ToString("N")[..8]);
int hong = 0;

async Task Muc(string ten, Func<string, Task> lam)
{
    string g = Path.Combine(goc, Guid.NewGuid().ToString("N")[..8]);
    Directory.CreateDirectory(g + "/Mods");
    Directory.CreateDirectory(g + "/Tai");
    try { await lam(g); Console.WriteLine("đạt   " + ten); }
    catch (Exception e) { hong++; Console.WriteLine("HỎNG  " + ten + "\n      " + e); }
}
static void Bang<T>(T a, T b, string gi = "") { if (!Equals(a, b)) throw new Exception($"{gi} muốn <{a}>, được <{b}>"); }
static async Task<T> Nem<T>(Func<Task> f) where T : Exception { try { await f(); } catch (T e) { return e; } throw new Exception("phải báo lỗi " + typeof(T).Name); }

static string Mf(string ma, string ban = "1.0.0", string can = "", string smapi = "4.0.0", string khac = "") =>
    "{ // ghi chú\n\"Name\": \"" + ma.Split('.')[^1] + "\", \"UniqueID\": \"" + ma + "\", \"Version\": \"" + ban + "\", \"MinimumApiVersion\": \"" + smapi + "\"" + khac +
    (can == "" ? "" : ", \"Dependencies\": [" + string.Join(",", can.Split(' ').Select(c => "{\"UniqueID\": \"" + c.Split('@')[0] + "\", \"MinimumVersion\": \"" + (c.Contains('@') ? c.Split('@')[1] : "") + "\"},"[..^1])) + "]") + ", }";
static byte[] Zip(params (string, string)[] tep)
{
    var b = new MemoryStream();
    using (var z = new ZipArchive(b, ZipArchiveMode.Create, true))
        foreach ((string t, string s) in tep)
            using (var w = new StreamWriter(z.CreateEntry(t).Open())) w.Write(s);
    return b.ToArray();
}
static KeHoach Plan(KhoGia k, string g, string smapi = "4.5.2") => new(new Kho(g + "/dem", false, k, k.Bai).Tra, () => CaiDat.Quet(g + "/Mods"), smapi);
static string Ds(KeHoach p) => string.Join(" ", p.Buoc.Select(b => b.Ma + ":" + b.Cach));
static ThoTai Tho(KhoGia k, KeHoach p, string g, bool doiNgay = true) => new(new Kho(g + "/dem", false, k, k.Bai), p, g + "/Mods", g + "/tam", () => new[] { g + "/Tai" }, "4.5.2", doiNgay, GoiNenKhac.Mo);
static void Dat(string g, string thuMuc, string mf, string cauHinh = "")
{
    Directory.CreateDirectory($"{g}/Mods/{thuMuc}");
    File.WriteAllText($"{g}/Mods/{thuMuc}/manifest.json", mf);
    if (cauHinh != "") File.WriteAllText($"{g}/Mods/{thuMuc}/config.json", cauHinh);
}

await Muc("so bản", _ =>
{
    foreach ((string a, string b, int c) in new[] { ("1.10", "1.9.9", 1), ("1.0", "1.0.0", 0), ("1.0.0-beta.1", "1.0.0", -1), ("", "0.0.1", -1), ("v2.1", "2.1.0+abc", 0), ("4.5.2.5", "4.5.2", 1) })
    {
        Bang(c, Math.Sign(SoBan.So(a, b)), a + " " + b);
        Bang(-c, Math.Sign(SoBan.So(b, a)), b + " " + a);
    }
    return Task.CompletedTask;
});

await Muc("phụ thuộc nhiều tầng, mod nền đứng trước", async g =>
{
    var k = new KhoGia();
    k.Them("A.Lon", can: "A.Giua@1.0"); k.Them("A.Giua", can: "A.Nen"); k.Them("A.Nen", tuDong: true);
    KeHoach p = Plan(k, g);
    await p.Them(new[] { new CanMod("a.lon", "") });
    Bang("A.Nen:TuDong A.Giua:BamTay a.lon:BamTay", Ds(p));
    Bang("https://www.nexusmods.com/stardewvalley/mods/1?tab=files&file_id=1", p.Buoc[2].TrangTai);
});

await Muc("hai mod cần lẫn nhau không lặp vô tận", async g =>
{
    var k = new KhoGia();
    k.Them("A.X", can: "A.Y"); k.Them("A.Y", can: "A.X");
    KeHoach p = Plan(k, g);
    await p.Them(new[] { new CanMod("A.X", "") });
    Bang(2, p.Buoc.Length);
});

await Muc("bỏ mod đã cài đủ bản, tải lại mod quá cũ, bật lại mod đang tắt", async g =>
{
    var k = new KhoGia();
    k.Them("A.Lon", can: "A.Du@1.5 A.Cu@2.0 A.Tat"); k.Them("A.Cu", "2.1"); k.Them("A.Du"); k.Them("A.Tat"); k.Them("A.NenCuaTat");
    Dat(g, "Du", Mf("A.Du", "1.5.0")); Dat(g, "Cu", Mf("A.Cu", "1.9")); Dat(g, ".Tat", Mf("A.Tat", can: "A.NenCuaTat"));
    KeHoach p = Plan(k, g);
    await p.Them(new[] { new CanMod("A.Lon", "") });
    Bang("A.NenCuaTat:BamTay A.Tat:BatLai A.Cu:BamTay A.Lon:BamTay", Ds(p));
});

await Muc("mod đã cài: nâng bản cũ, bù mod nền bị thiếu, đủ rồi thì không làm gì", async g =>
{
    var k = new KhoGia();
    k.Them("A.X", "2.0", can: "A.Nen"); k.Them("A.Nen", can: "A.Y"); k.Them("A.Y", can: "A.X");
    Dat(g, "X", Mf("A.X", "1.0", can: "A.Nen"));
    KeHoach p = Plan(k, g); await p.Chon("A.X");
    Bang("A.Y:BamTay A.Nen:BamTay A.X:BamTay", Ds(p));
    Dat(g, "X", Mf("A.X", "2.0", can: "A.Nen"));
    p = Plan(k, g); await p.Chon("A.X");
    Bang("A.Y:BamTay A.Nen:BamTay", Ds(p));
    Dat(g, "Nen", Mf("A.Nen", can: "A.Y")); Dat(g, "Y", Mf("A.Y", can: "A.X"));
    p = Plan(k, g); await p.Chon("A.X");
    Bang(0, p.Buoc.Length);
});

await Muc("mod nằm sẵn trong tệp khác thì khỏi tải riêng, dù gặp trước hay sau", async g =>
{
    var k = new KhoGia();
    k.Them("A.Lon", can: "A.Phu A.Goi"); k.Them("A.Phu"); k.Them("A.Goi", coMa: "A.Goi A.Phu");
    KeHoach p = Plan(k, g);
    await p.Them(new[] { new CanMod("A.Lon", "") });
    Bang("A.Goi:BamTay A.Lon:BamTay", Ds(p));
});

await Muc("mod không có trong kho, mod đòi SMAPI mới hơn", async g =>
{
    var k = new KhoGia();
    k.Them("A.Lon", can: "A.La A.Moi A.CaoQua@9.0"); k.Them("A.Moi", smapi: "9.0"); k.Them("A.CaoQua");
    KeHoach p = Plan(k, g);
    await p.Them(new[] { new CanMod("A.Lon", "") });
    Bang("A.CaoQua:KhongChay A.Moi:KhongChay A.La:KhongCo A.Lon:BamTay", Ds(p));
});

await Muc("Android không lấy tệp PC khi tác giả có tệp riêng", async _ =>
{
    var o = JObject.Parse("""{"ten":"X","link":"l","tep":{"ban":"2"},"tep_android":{"ban":"1"},"tu_dong":{"ban":"2"}}""");
    Bang("2", MucTai.Doc(o, false).Tep!.Ban); Bang("1", MucTai.Doc(o, true).Tep!.Ban); Bang(0, MucTai.Doc(o, true).TuDong.Length);
    Bang(null, MucTai.Doc(JObject.Parse("""{"tep":{"ban":"2"},"chua_duoc_android":true}"""), true).Tep);
    await Task.CompletedTask;
});

await Muc("tự tải, tự nhận tệp trong thư mục Tải về, cài đủ chuỗi", async g =>
{
    var k = new KhoGia();
    k.Them("A.Lon", can: "A.Nen@1.0"); k.Them("A.Nen", tuDong: true, zip: Zip(("Nen/manifest.json", Mf("A.Nen")), ("Nen/a.txt", "x")));
    KeHoach p = Plan(k, g);
    await p.Them(new[] { new CanMod("A.Lon", "") });
    // tệp cũ không liên quan và tệp tải dở không được làm hỏng việc
    File.WriteAllBytes(g + "/Tai/khac.zip", Zip(("Z/manifest.json", Mf("Z.Khac"))));
    File.WriteAllText(g + "/Tai/do.zip", "PK dở dang");
    using var het = new CancellationTokenSource(8000);
    Task t = Tho(k, p, g).Chay(het.Token, 50);
    await Task.Delay(300);
    Bang(TrangThai.Xong, p.Buoc.First(b => b.Ma == "A.Nen").TrangThai, "mod nền");
    Bang(TrangThai.Cho, p.Buoc.First(b => b.Ma == "A.Lon").TrangThai, "mod phải bấm");
    // tệp thật đòi thêm một mod mà kho không ghi
    k.Them("A.Them", tuDong: true, zip: Zip(("manifest.json", Mf("A.Them"))));
    File.WriteAllBytes(g + "/Tai/lon.zip", Zip(("Lon/manifest.json", Mf("A.Lon", can: "A.Nen A.Them")), ("Lon/assets/b.json", "{}")));
    await t;
    Bang(true, p.Xong, Ds(p));
    Bang("A.Lon A.Nen A.Them", string.Join(" ", CaiDat.Quet(g + "/Mods").Keys.OrderBy(x => x)));
    Bang(true, File.Exists(g + "/Mods/Lon/assets/b.json")); Bang(true, File.Exists(g + "/Tai/lon.zip"), "giữ tệp của người chơi");
    Bang(0, Directory.GetFiles(g + "/tam").Length, "dọn tệp tạm");
});

await Muc("nơi tải về: điện thoại xem cả Download và thư mục con, máy tính chỉ xem thư mục của máy", g =>
{
    foreach (string d in new[] { "bo/Download/Cốc Cốc", "bo/Download/.an", "nha/con" }) Directory.CreateDirectory(g + "/" + d);
    Bang($"{g}/bo/Download {g}/bo/Download/Cốc Cốc {g}/nha", string.Join(" ", NoiTaiVe.Tim(g + "/nha", g + "/bo")));
    Bang(g + "/nha", string.Join(" ", NoiTaiVe.Tim(g + "/nha", null)));
    Bang(0, NoiTaiVe.Tim(g + "/khong-co", g + "/khong-co").Length); Bang(0, NoiTaiVe.Tim(null, null).Length);
    return Task.CompletedTask;
});

await Muc("tệp Nexus tải từ trước thì nhận theo số mod trong tên, tệp cũ khác thì không", async g =>
{
    Bang(true, ThoTai.LaTepNexus("Cornucopia More Crops-19508-1-7-0-1712345678 (1).zip", "https://www.nexusmods.com/stardewvalley/mods/19508?tab=files&file_id=1"));
    Bang(false, ThoTai.LaTepNexus("Khac-119508-1-0-1.zip", "https://www.nexusmods.com/stardewvalley/mods/19508")); Bang(false, ThoTai.LaTepNexus("a-1-1.zip", "https://www.curseforge.com/x"));
    var k = new KhoGia(); k.Them("A.X"); k.Them("A.Y");
    KeHoach p = Plan(k, g); await p.Chon("A.X"); await p.Chon("A.Y");
    string so = System.Text.RegularExpressions.Regex.Match(p.Buoc.First(b => b.Ma == "A.X").TrangTai, @"mods/(\d+)").Groups[1].Value;
    File.WriteAllBytes($"{g}/Tai/Mod X-{so}-1-0-0-99.zip", Zip(("X/manifest.json", Mf("A.X"))));
    File.WriteAllBytes(g + "/Tai/ten khac.zip", Zip(("Y/manifest.json", Mf("A.Y"))));
    foreach (string f in Directory.GetFiles(g + "/Tai")) { File.SetCreationTimeUtc(f, DateTime.UtcNow.AddDays(-3)); File.SetLastWriteTimeUtc(f, DateTime.UtcNow.AddDays(-3)); }
    await Tho(k, p, g).MotLuot(default);
    Bang("A.X", string.Join(" ", CaiDat.Quet(g + "/Mods").Keys));
});

await Muc("chờ tệp ở nền: hai bộ cùng lúc, tắt game giữa chừng, tải xong lúc game tắt, mở lại thì tự cài", async g =>
{
    async Task Cho(Func<bool> dk, string gi) { for (int i = 0; i < 100 && !dk(); i++) await Task.Delay(50); Bang(true, dk(), gi); }
    var k = new KhoGia(); k.Them("A.X", can: "A.Chung"); k.Them("A.Y", can: "A.Chung"); k.Them("A.Chung");
    var bao = new List<string>(); int cai = 0;
    TrinhNhan Moi(string g, bool matMang = false) => new(g + "/kho/dang-cho.json", () => matMang ? new KeHoach(_ => throw new IOException("mất mạng"), () => new(), "4.5.2") : Plan(k, g),
        (p, luc) => new ThoTai(new Kho(g + "/dem", false, k, k.Bai), p, g + "/Mods", g + "/tam", () => new[] { g + "/Tai" }, "4.5.2", true, GoiNenKhac.Mo, luc), _ => { }, 30)
        { DaCaiXong = m => { cai++; lock (bao) bao.AddRange(m.Select(x => x.Ma)); } };
    TrinhNhan t = Moi(g);
    KeHoach x = Plan(k, g), y = Plan(k, g); await x.Chon("A.X"); await y.Chon("A.Y");
    t.Them("A.X", "Bộ X", x); t.Them("A.Y", "Bộ Y", y); t.Them("a.x", "Bộ X", Plan(k, g));
    Bang("Bộ X|Bộ Y", string.Join("|", t.DangCho)); Bang(true, ReferenceEquals(x, t.Dang("a.x")));
    File.WriteAllBytes(g + "/Tai/chung.zip", Zip(("Chung/manifest.json", Mf("A.Chung"))));
    await Cho(() => x.Buoc[0].TrangThai == TrangThai.Xong && y.Buoc[0].TrangThai == TrangThai.Xong, "cả hai bộ nhận mod chung");
    Bang(1, cai, "mod chung chỉ cài một lần");
    File.WriteAllBytes(g + "/Tai/x.zip", Zip(("X/manifest.json", Mf("A.X", can: "A.Chung"))));
    await Cho(() => t.Dang("A.X") == null, "bộ X xong thì thôi theo dõi"); Bang(true, x.Xong);
    string nho = File.ReadAllText(g + "/kho/dang-cho.json"); Bang(false, nho.Contains("A.X")); Bang(true, nho.Contains("A.Y"));
    // game tắt hẳn: kho riêng cho lần mở sau, tệp rơi xuống trong lúc tắt
    string g2 = g + "/lan2"; Directory.CreateDirectory(g2 + "/kho"); File.WriteAllText(g2 + "/kho/dang-cho.json", nho);
    foreach (string d in new[] { "/Mods", "/Tai" }) Directory.CreateDirectory(g2 + d);
    Dat(g2, "Chung", Mf("A.Chung"));
    File.WriteAllBytes(g2 + "/Tai/y.zip", Zip(("Y/manifest.json", Mf("A.Y", can: "A.Chung"))));
    g = g2; bao.Clear();
    await Moi(g2, matMang: true).NapLai(1); Bang(true, File.ReadAllText(g + "/kho/dang-cho.json").Contains("A.Y"), "mất mạng thì vẫn nhớ");
    TrinhNhan sau = Moi(g2); await sau.NapLai();
    await Cho(() => !File.Exists(g2 + "/kho/dang-cho.json"), "nhận xong thì xóa danh sách chờ");
    Bang("A.Y", string.Join(" ", bao)); Bang(true, File.Exists(g2 + "/Mods/Y/manifest.json"));
    // quá 7 ngày thì thôi chờ; tệp hỏng không làm văng
    File.WriteAllText(g + "/kho/dang-cho.json", "[{\"ma\":\"A.X\",\"ten\":\"X\",\"luc\":" + DateTime.UtcNow.AddDays(-8).Ticks + "}]");
    sau = Moi(g2); await sau.NapLai(); Bang(null, sau.Dang("A.X")); Bang(false, File.Exists(g + "/kho/dang-cho.json"));
    File.WriteAllText(g + "/kho/dang-cho.json", "hỏng"); await Moi(g2).NapLai(); Bang(false, File.Exists(g + "/kho/dang-cho.json"));
});

await Muc("quét mod trên máy: tìm đúng, bỏ thứ đã có, giữ bản mới nhất, nhập xong giữ cấu hình", async g =>
{
    void Tm(string duong, string mf, string cauHinh = "") { Directory.CreateDirectory($"{g}/may/{duong}"); File.WriteAllText($"{g}/may/{duong}/manifest.json", mf); if (cauHinh != "") File.WriteAllText($"{g}/may/{duong}/config.json", cauHinh); }
    Tm("Games/Stardew Valley/Mods/Nhom/Cu", Mf("A.Cu", "1.0", "A.Nen A.Thieu"), "{\"a\":\"của tôi\"}"); Tm("Games/Stardew Valley/Mods/Nhom/Cu/mau", Mf("A.Mau"));
    Tm("Games/Stardew Valley/Mods/ConsoleCommands", Mf("SMAPI.ConsoleCommands")); Tm("Games/Stardew Valley/Mods/.tat", Mf("A.DangTat")); Tm("Games/Stardew Valley/Mods/Nen", Mf("A.Nen"));
    Tm("Games/Stardew Valley/Mods/Nang", Mf("A.Nang", "2.0"), "{\"a\":\"nơi khác\"}"); Tm("Games/Stardew Valley/Mods/Moi", Mf("A.CaoQua", smapi: "9.0"));
    Tm("Windows/x", Mf("A.HeThong")); Tm("la/khac", "{\"name\":\"tiện ích trình duyệt\",\"version\":\"1\"}"); Tm("a/b/c/d/e/f/g", Mf("A.QuaSau"));
    Directory.CreateDirectory(g + "/may/Download");
    void Z(string ten, byte[] d) => File.WriteAllBytes($"{g}/may/Download/{ten}", d);
    Z("cu.zip", Zip(("Cu/manifest.json", Mf("A.Cu", "1.0")))); Z("cu-xua.zip", Zip(("Cu/manifest.json", Mf("A.Cu", "0.9")))); Z("hong.zip", new byte[] { 1, 2, 3 });
    Z("goi.zip", Zip(("G/A/manifest.json", Mf("G.A")), ("G/B/manifest.json", Mf("G.B")))); Z("goi-chep.zip", File.ReadAllBytes(g + "/may/Download/goi.zip")); Z("anh.zip", Zip(("a.txt", "")));
    Dat(g, "Nang", Mf("A.Nang", "1.5"), "{\"a\":\"đang dùng\"}"); Dat(g, "Co", Mf("A.Co", "3.0")); Tm("Games/Stardew Valley/Mods/Co", Mf("A.Co", "2.0"));
    try { Directory.CreateSymbolicLink(g + "/may/Games/vong", g + "/may"); } catch (IOException) { }
    var daNhap = new HashSet<string>();
    QuetMay Q() { var q = new QuetMay(new[] { g + "/may", g + "/Mods" }, g + "/Mods", "4.5.2", () => CaiDat.Quet(g + "/Mods"), GoiNenKhac.Mo, daNhap); q.Chay(TimeSpan.FromSeconds(20), default); return q; }
    QuetMay q = Q();
    string Ra(QuetMay q) => string.Join(" ", q.Ds.Select(t => t.Mod[0].Ma + (t.Chon ? "+" : "-") + (t.LaTep ? "tệp" : "")).OrderBy(x => x, StringComparer.Ordinal));
    Bang("A.CaoQua- A.Cu+ A.Nang+ A.Nen+ G.A+tệp", Ra(q)); Bang(1, q.SoDaCo); Bang("1.5", q.Ds.First(t => t.Mod[0].Ma == "A.Nang").DaCo); Bang(true, q.Xong && !q.HetGio);
    // thiếu mod nền: bộ chọn đã có A.Nen, còn A.Thieu
    var vao = new List<DaCai>();
    foreach (TimThay t in q.Ds.Where(t => t.Chon)) { vao.AddRange(CaiDat.Cai(t.Nguon, g + "/Mods", "4.5.2", true, GoiNenKhac.Mo).Mod); daNhap.Add(t.Nguon); }
    Bang("A.Thieu", string.Join(" ", QuetMay.Thieu(vao, CaiDat.Quet(g + "/Mods"))));
    Bang("{\"a\":\"của tôi\"}", File.ReadAllText(g + "/Mods/Cu/config.json"), "cấu hình cũ đi theo mod"); Bang(true, File.Exists(g + "/Mods/Cu/mau/manifest.json"));
    Bang("{\"a\":\"đang dùng\"}", File.ReadAllText(g + "/Mods/Nang/config.json"), "nâng bản thì giữ cấu hình đang dùng"); Bang("2.0", CaiDat.Quet(g + "/Mods")["A.Nang"].Ban);
    Bang(true, File.Exists(g + "/may/Games/Stardew Valley/Mods/Nhom/Cu/config.json"), "bản gốc còn nguyên");
    Bang("A.CaoQua-", Ra(Q()), "nhập rồi thì thôi hiện");
    var het = new QuetMay(new[] { g + "/may" }, g + "/Mods", "4.5.2", () => new()); het.Chay(TimeSpan.Zero, default); Bang(true, het.HetGio && het.Xong);
    await Task.CompletedTask;
});

await Muc("nơi quét trên Switch: cạnh game rồi tới gốc thẻ nhớ", _ =>
{
    Bang("/tmp /", string.Join(" ", QuetMay.NoiTim(Array.Empty<string>(), "/tmp/game/", true)));
    return Task.CompletedTask;
});

await Muc("mod nền AowVN lưu sẵn: dùng khi đủ bản, kể cả khi trang gốc có bản mới hơn", async g =>
{
    var k = new KhoGia();
    k.Them("A.Lon", can: "A.Nen@1.5"); k.Them("A.Nen", "3.0", luu: "2.0"); k.Them("A.Kho", can: "A.Nen@2.5");
    KeHoach p = Plan(k, g); await p.Them(new[] { new CanMod("A.Lon", "") });
    Bang("A.Nen:TuDong A.Lon:BamTay", Ds(p)); Bang("2.0", p.Buoc[0].Tep!.Ban);
    p = Plan(k, g); await p.Them(new[] { new CanMod("A.Kho", "") });
    Bang("A.Nen:BamTay A.Kho:BamTay", Ds(p));
    k.Bai = null;       // bản không có khóa thì coi như không có mod nền lưu sẵn
    p = Plan(k, g); await p.Them(new[] { new CanMod("A.Lon", "") });
    Bang("A.Nen:BamTay A.Lon:BamTay", Ds(p));
});

await Muc("máy phát: xin vé một lần cho nhiều tệp, vé cũ thì xin lại, không được vé thì tự bấm", async g =>
{
    var k = new KhoGia();
    k.Them("A.Mot", luu: "1.0.0", zip: Zip(("Mot/manifest.json", Mf("A.Mot")))); k.Them("A.Hai", luu: "1.0.0", zip: Zip(("Hai/manifest.json", Mf("A.Hai"))));
    KeHoach p = Plan(k, g); await p.Them(new[] { new CanMod("A.Mot", ""), new CanMod("A.Hai", "") });
    await Tho(k, p, g).Chay(new CancellationTokenSource(5000).Token, 50);
    Bang(true, p.Xong); Bang(1, k.SoVe, "số lần xin vé");
    Directory.Delete(g + "/Mods/Mot", true); Directory.Delete(g + "/Mods/Hai", true);
    k.SoVe = 0; k.HetVeSau = 1;
    p = Plan(k, g); await p.Them(new[] { new CanMod("A.Mot", ""), new CanMod("A.Hai", "") });
    await Tho(k, p, g).Chay(new CancellationTokenSource(5000).Token, 50);
    Bang(true, p.Xong); Bang(2, k.SoVe, "xin lại khi vé cũ");
    Directory.Delete(g + "/Mods/Mot", true);
    k.Bai = Ve.KyPc("pc-gia", new byte[32]);
    p = Plan(k, g); await p.Them(new[] { new CanMod("A.Mot", "") });
    await Tho(k, p, g).Chay(new CancellationTokenSource(400).Token, 50);
    Bang(CachTai.BamTay, p.Buoc[0].Cach);
});

await Muc("bản việt hóa AowVN: ghép khi cài mới, ghép cho mod đã có, thay bản dịch cũ", async g =>
{
    string Doc(string thuMuc, string khoa) => (string?)JObject.Parse(File.ReadAllText($"{g}/Mods/{thuMuc}/i18n/default.json"))[khoa] ?? "";
    var k = new KhoGia();
    k.Them("A.X", tuDong: true, zip: Zip(("X/manifest.json", Mf("A.X")), ("X/i18n/default.json", "{ // ghi chú\n\"Hi\": \"Hello\", \"bye\": \"Bye\", \"moi\": \"New\", }")));
    k.Viet("A.X", """{"hi":"Chào","bye":"Tạm biệt","da_bo":"Thừa"}""");
    KeHoach p = Plan(k, g); await p.Chon("A.X");
    using var het = new CancellationTokenSource(5000);
    await Tho(k, p, g).Chay(het.Token, 50);
    Bang("Chào|Tạm biệt|New|", Doc("X", "Hi") + "|" + Doc("X", "bye") + "|" + Doc("X", "moi") + "|" + Doc("X", "da_bo"));
    p = Plan(k, g); await p.Chon("A.X");
    Bang(0, p.Buoc.Length, "đã có bản mới nhất");
    // AowVN sửa bản dịch và bỏ câu "bye": câu đó phải về tiếng Anh gốc, không kẹt ở bản dịch cũ
    k.Viet("A.X", """{"hi":"Xin chào"}""");
    p = Plan(k, g); await p.Chon("A.X");
    Bang("A.X:VietHoa", Ds(p));
    await Tho(k, p, g).Chay(het.Token, 50);
    Bang(true, p.Xong); Bang("Xin chào|Bye", Doc("X", "Hi") + "|" + Doc("X", "bye"));
    // bản dịch bị tráo: không ghép, mod còn nguyên
    k.Viet("A.X", """{"hi":"Bậy"}""", trao: true);
    p = Plan(k, g); await p.Chon("A.X");
    await Tho(k, p, g).Chay(new CancellationTokenSource(400).Token, 50);
    Bang(TrangThai.Loi, p.Buoc[0].TrangThai); Bang("Xin chào", Doc("X", "Hi"));
});

await Muc("bản việt hóa lấy không được thì mod vẫn cài", async g =>
{
    var k = new KhoGia();
    k.Them("A.X", tuDong: true, zip: Zip(("X/manifest.json", Mf("A.X")), ("X/i18n/default.json", "{\"hi\":\"Hello\"}")));
    k.Viet("A.X", """{"hi":"Bậy"}""", trao: true);
    KeHoach p = Plan(k, g); await p.Chon("A.X");
    await Tho(k, p, g).Chay(new CancellationTokenSource(5000).Token, 50);
    Bang(true, p.Xong); Bang(true, File.ReadAllText(g + "/Mods/X/i18n/default.json").Contains("Hello"));
});

await Muc("tệp tải về sai mã kiểm thì không cài, chuyển sang tự bấm", async g =>
{
    var k = new KhoGia();
    k.Them("A.X", tuDong: true, zip: Zip(("X/manifest.json", Mf("A.X"))));
    k.Tep["https://github.com/a/x/releases/download/1/A.X.zip"] = Zip(("X/manifest.json", Mf("A.X")), ("X/ma-doc.dll", "x"));
    KeHoach p = Plan(k, g);
    await p.Them(new[] { new CanMod("A.X", "") });
    using var het = new CancellationTokenSource(500);
    await Tho(k, p, g).Chay(het.Token, 50);
    Bang(CachTai.BamTay, p.Buoc[0].Cach); Bang(true, p.Buoc[0].Loi.Contains("mã kiểm")); Bang(0, CaiDat.Quet(g + "/Mods").Count);
});

await Muc("chỉ tải từ github.com", async g =>
{
    var k = new Kho(g, false, new KhoGia());
    foreach (string u in new[] { "https://github.com.ke-gian.vn/x.zip", "http://github.com/x.zip" })
        await Nem<InvalidDataException>(() => k.TaiVe(new TepTai { Url = u, Sha256 = new string('a', 64) }, g, _ => { }, default));
});

await Muc("cập nhật giữ cấu hình và bản cũ, Windows chờ mở lại game", async g =>
{
    Dat(g, "nhom/X cu", Mf("A.X"), "{\"a\":1}");
    File.WriteAllBytes(g + "/x.zip", Zip(("X/manifest.json", Mf("A.X", "2.0"))));
    KetQuaCai kq = CaiDat.Cai(g + "/x.zip", g + "/Mods", "4.5.2", false);
    Bang("1.0.0", CaiDat.Quet(g + "/Mods")["A.X"].Ban, "chưa đổi khi game đang chạy");
    foreach ((string tu, string den) in kq.Cho)     // việc của SmapiViet/Dich.cs
        if (Directory.Exists(tu) && !Directory.Exists(den)) Directory.Move(tu, den);
    DaCai m = CaiDat.Quet(g + "/Mods")["A.X"];
    Bang("2.0", m.Ban); Bang("X cu", Path.GetFileName(m.ThuMuc)); Bang("{\"a\":1}", File.ReadAllText(m.ThuMuc + "/config.json"));
    Bang(true, File.Exists(g + "/Mods/.aowvn-cu/A.X-1.0.0/manifest.json"));
    File.WriteAllBytes(g + "/x.zip", Zip(("X/manifest.json", Mf("A.X", "3.0"))));
    CaiDat.Cai(g + "/x.zip", g + "/Mods", "4.5.2", true);
    Bang("3.0", CaiDat.Quet(g + "/Mods")["A.X"].Ban);
    await Task.CompletedTask;
});

await Muc("gói nhiều mod, manifest nằm sâu trong mod không bị coi là mod riêng", async g =>
{
    File.WriteAllBytes(g + "/g.zip", Zip(("Goi/[CP] A/manifest.json", Mf("G.A")), ("Goi/[CP] A/mau/manifest.json", Mf("G.Mau")), ("Goi/B\\manifest.json".Replace('\\', '/'), Mf("G.B")), ("Goi/doc.txt", "")));
    CaiDat.Cai(g + "/g.zip", g + "/Mods", "4.5.2", true);
    Bang("G.A G.B", string.Join(" ", CaiDat.Quet(g + "/Mods").Keys.OrderBy(x => x)));
    Bang(true, File.Exists(g + "/Mods/Goi/[CP] A/mau/manifest.json"));
    await Task.CompletedTask;
});

await Muc("chặn tệp nén trỏ ra ngoài, tệp nhiều lựa chọn, tệp đòi SMAPI mới, tệp không phải mod", async g =>
{
    foreach ((string ten, (string, string)[] t) in new (string, (string, string)[])[] {
        ("thoát thư mục", new[] { ("X/manifest.json", Mf("A.X")), ("X/../../../thoat.txt", "x") }),
        ("lựa chọn", new[] { ("Do/manifest.json", Mf("A.X")), ("Xanh/manifest.json", Mf("A.X")) }),
        ("smapi", new[] { ("X/manifest.json", Mf("A.X", smapi: "9.0")) }),
        ("không phải mod", new[] { ("doc.txt", "") }) })
    {
        File.WriteAllBytes(g + "/x.zip", Zip(t));
        await Nem<LoiCai>(() => Task.FromResult(CaiDat.Cai(g + "/x.zip", g + "/Mods", "4.5.2", true)));
        Bang(0, CaiDat.Quet(g + "/Mods").Count, ten);
        Bang(false, File.Exists(g + "/thoat.txt"), ten);
        Bang(false, Directory.Exists(g + "/Mods/.aowvn-moi") && Directory.GetDirectories(g + "/Mods/.aowvn-moi").Length > 0, ten + " dọn");
    }
});

await Muc("mở được tệp .7z", async g =>
{
    // 7z tạo sẵn: X/manifest.json của mod A.Bay
    File.Copy(Path.Combine(AppContext.BaseDirectory, "mau.7z"), g + "/mau.7z");
    CaiDat.Cai(g + "/mau.7z", g + "/Mods", "4.5.2", true, GoiNenKhac.Mo);
    Bang("A.Bay", CaiDat.Quet(g + "/Mods").Keys.Single());
    await Nem<LoiCai>(() => Task.FromResult(CaiDat.Cai(g + "/mau.7z", g + "/Mods", "4.5.2", true)));
});

await Muc("nhãn Android", async _ =>
{
    NhanAndroid.Nap("""{"mod":{"a.chay":["chay","1.2.0","nexus-1"],"a.hong":["khong","1.0.0","nexus-2"],"a.phan":["mot_phan","2.0.0"]}}""");
    Bang("chay", NhanAndroid.Cua("A.Chay", "1.2.0", true, false)); Bang("chay", NhanAndroid.Cua("a.chay", "1.3.0", true, false));
    Bang("", NhanAndroid.Cua("a.chay", "1.1.0", true, false), "bản cũ hơn bản đã kiểm");
    Bang("khong", NhanAndroid.Cua("a.hong", "1.0.0", true, false)); Bang("", NhanAndroid.Cua("a.hong", "1.0.1", true, false), "bản mới có thể đã sửa");
    Bang("mot_phan", NhanAndroid.Cua("a.phan", "2.0.0", true, true), "đang chạy vẫn báo phần có thể lỗi");
    Bang("chay", NhanAndroid.Cua("la", "1.0", false, false), "gói nội dung"); Bang("", NhanAndroid.Cua("la", "1.0", true, false)); Bang("chay", NhanAndroid.Cua("la", "1.0", true, true), "SMAPI đã nạp");
    var ds = Kho.DocMucLuc("""{"cot":["k","ten","tac_gia","loai","danh_muc","ngay","duoc_can","pc","android","so_ban_dich","ten_vi","mo_ta_vi"],"mod":[["nexus-1","A","P","smapi",0,"2026",5,"","can_thu",0,"",""],["nexus-2","B","P","smapi",0,"2026",0,"","can_thu",0,"",""],["nexus-3","C","P","smapi",0,"2026",9,"","can_thu",0,"",""]]}""");
    NhanAndroid.GhiDe(ds);
    Bang("chay|chua_duoc|can_thu", string.Join("|", ds.Select(m => m.Android))); Bang(true, ds[1].Xau(true), "mod không chạy thì xuống cuối");
    Bang("Chưa chắc trên Android. ", NhanAndroid.ChuTim(ds[2])); Bang(true, NhanAndroid.Tot(ds[0]));
});

await Muc("nhận link dán vào", async _ =>
{
    foreach (var (chu, khoa) in new (string, string?)[]
    {
        ("https://www.nexusmods.com/stardewvalley/mods/1915", "nexus-1915"),
        ("https://www.nexusmods.com/stardewvalley/mods/1915?tab=files&file_id=160463", "nexus-1915"),
        ("https://www.nexusmods.com/games/stardewvalley/mods/1915/", "nexus-1915"),
        ("nexusmods.com/stardewvalley/mods/1915", "nexus-1915"),
        ("Cài mod này nhé: https://www.nexusmods.com/stardewvalley/mods/1915.", "nexus-1915"),
        ("nxm://stardewvalley/mods/1915/files/160463?key=x", "nexus-1915"),
        ("https://www.curseforge.com/stardewvalley/mods/Loved-Labels-Redux/files/123", "curseforge/loved-labels-redux"),
        ("https://www.moddrop.com/stardew-valley/mods/833545-ten-mod", "moddrop-833545"),
        ("https://github.com/Pathoschild/StardewMods/releases/tag/x", "github/pathoschild/stardewmods"),
        ("https://github.com/A_b/Mod.Ten.git", "github/a_b/mod.ten"),
        ("https://sv.aow.vn/mod/#nexus-10", "nexus-10"),
        ("https://www.nexusmods.com/skyrim/mods/1915", ""),
        ("https://vi-du.com/nexusmods", ""),
        ("https://sv.aow.vn/abigail.html", ""),
        ("tractor mod", null), ("1.6/pc", null), ("", null),
    })
    {
        Bang(khoa, LienKet.Doc(chu), chu);
        Bang(khoa, LienKet.Doc(LienKet.Gon(chu)), chu + " (rút gọn)");
    }
    Bang("nexusmods.com/stardewvalley/mods/1915", LienKet.Gon("Cài https://www.nexusmods.com/stardewvalley/mods/1915?tab=files nhé"));
    var ds = Kho.DocMucLuc("""{"cot":["k","ten","tac_gia","loai","danh_muc","ngay","duoc_can","pc","android","so_ban_dich","ten_vi","mo_ta_vi"],"mod":[["nexus-1","A","P","smapi",0,"2026",5,"","",0,"",""],["nexus-2","B","P","goi",0,"2026",0,"","",1,"",""],["nexus-3","C","P","goi",0,"2026",9,"","",0,"",""]]}""");
    var k = new KhoGia();
    async Task<string> Ra(string khoa) => string.Join(" ", (await LienKet.Tim(new Kho("/khong-dung", false, k), ds, khoa, false)).Select(m => m.K));
    Bang("nexus-3", await Ra("nexus-3"), "có sẵn trong mục lục"); Bang("", await Ra("nexus-9"), "kho chưa có bảng link");
    k.Tep[Kho.Goc + "link.json"] = Encoding.UTF8.GetBytes("""{"nexus-9":["nexus-2"],"github/a/b":["nexus-1","nexus-2","nexus-3","nexus-77"]}""");
    Bang("nexus-2", await Ra("nexus-9"), "link bản dịch ra mod gốc");
    Bang("nexus-2 nexus-3 nexus-1", await Ra("github/a/b"), "repo nhiều mod, có tiếng Việt đứng đầu");
    Bang("", await Ra("nexus-404"), "không có trong kho"); Bang("", await Ra(""));
});

await Muc("danh mục mod để chọn hình", async _ =>
{
    var ds = Kho.DocMucLuc("""{"danh_muc":["Trang phục","Bản đồ"],"cot":["k","ten","tac_gia","loai","danh_muc","ngay","duoc_can","pc","android","so_ban_dich","ten_vi","mo_ta_vi"],"mod":[["nexus-1","A","P","goi",1,"2026",0,"","",0,"",""],["nexus-2","A","P","goi",0,"2026",0,"","",0,"",""],["nexus-3","A","P","goi",9,"2026",0,"","",0,"",""],["nexus-4","A","P","goi",null,"2026",0,"","",0,"",""]]}""");
    Bang("Bản đồ|Trang phục||", string.Join("|", ds.OrderBy(m => m.K).Select(m => m.DanhMuc)));
    Bang("", Kho.DocMucLuc("""{"cot":["k","ten","tac_gia","loai","danh_muc","ngay","duoc_can","pc","android","so_ban_dich","ten_vi","mo_ta_vi"],"mod":[["nexus-1","A","P","goi",0,"2026",0,"","",0,"",""]]}""")[0].DanhMuc, "kho cũ không có danh mục");
});

await Muc("tìm không dấu", async _ =>
{
    var ds = Kho.DocMucLuc("""{"cot":["k","ten","tac_gia","loai","danh_muc","ngay","duoc_can","pc","android","so_ban_dich","ten_vi","mo_ta_vi"],"mod":[["nexus-1","Tractor Mod","P","smapi",0,"2026",5,"","",0,"Máy kéo",""],["nexus-2","Big Tractor","P","goi",0,"2026",90,"","",0,"",""],["nexus-3","Viet","P","dich_game",0,"2026",0,"","",0,"",""]]}""");
    var co = Kho.DocMucLuc("""{"cot":["k","ten","tac_gia","loai","danh_muc","ngay","duoc_can","pc","android","so_ban_dich","ten_vi","mo_ta_vi","aowvn"],"mod":[["nexus-1","Farm","P","goi",0,"2026",900,"","",9,"","",0],["nexus-2","Big Farm","P","goi",0,"2026",1,"","",0,"","",1]]}""");
    Bang("nexus-2", Kho.Tim(co, "farm")[0].K, "AowVN việt hóa đứng đầu"); Bang("nexus-2", Kho.Tim(co, "")[0].K, "gợi ý");
    var viet = Kho.DocMucLuc("""{"cot":["k","ten","tac_gia","loai","danh_muc","ngay","duoc_can","pc","android","so_ban_dich","ten_vi","mo_ta_vi","aowvn"],"mod":[["nexus-1","Farm","P","goi",0,"2026",900,"","",0,"Trại","",0],["nexus-2","Big Farm","P","goi",0,"2020",0,"","",1,"","",0],["nexus-3","Old Farm","P","goi",0,"2019",0,"","",0,"","",1]]}""");
    Bang("nexus-3 nexus-2 nexus-1", string.Join(" ", Kho.Tim(viet, "farm").Select(m => m.K)), "có tiếng Việt đứng trước dù tên khớp kém hơn");
    viet[1].Pc = "cu"; viet[2].Android = "chua_duoc";
    Bang("nexus-3 nexus-1 nexus-2", string.Join(" ", Kho.Tim(viet, "farm").Select(m => m.K)), "mod quá cũ trên PC xuống cuối");
    Bang("nexus-2 nexus-1 nexus-3", string.Join(" ", Kho.Tim(viet, "farm", true).Select(m => m.K)), "mod không chạy trên Android xuống cuối");
    Bang(2, ds.Count); Bang("nexus-1", Kho.Tim(ds, "tractor")[0].K); Bang("nexus-1", Kho.Tim(ds, "MÁY keo").Single().K);
    // ô tìm trong danh sách mod đã cài
    string caiDat = Kho.BoDau("Máy Cày Kéo Pathoschild Pathoschild.TractorMod");
    Bang(true, Kho.Khop(Kho.BoDau(""), caiDat), "chưa gõ thì hiện hết"); Bang(true, Kho.Khop(Kho.BoDau("KEO may "), caiDat), "không dấu, không cần đúng thứ tự");
    Bang(true, Kho.Khop(Kho.BoDau("pathoschild.tractor"), caiDat), "tìm theo mã mod"); Bang(false, Kho.Khop(Kho.BoDau("máy bay"), caiDat), "thiếu một từ là không khớp");
    await Task.CompletedTask;
});

await Muc("sao lưu ván: đủ tệp, khôi phục đúng, giữ ván mới, bản vừa thay cũng được lưu", async g =>
{
    string sv = g + "/Saves", kho = g + "/kho"; var luc = new DateTime(2026, 12, 25, 19, 0, 0);
    Bang(SaoLuu.Tao(sv, kho, luc), null, "chưa có ván");
    Directory.CreateDirectory(sv + "/A_1"); File.WriteAllText(sv + "/A_1/A_1", "cũ"); File.WriteAllText(sv + "/A_1/SaveGameInfo", "x");
    string zip = SaoLuu.Tao(sv, kho, luc)!;
    File.WriteAllText(sv + "/A_1/A_1", "hỏng"); Directory.CreateDirectory(sv + "/B_2"); File.WriteAllText(sv + "/B_2/B_2", "mới");
    Bang(SaoLuu.KhoiPhuc(zip, sv, kho, luc.AddHours(1)), 1);
    Bang(File.ReadAllText(sv + "/A_1/A_1"), "cũ"); Bang(File.ReadAllText(sv + "/B_2/B_2"), "mới");
    using var z = ZipFile.OpenRead(SaoLuu.MoiNhat(kho)!);
    using var r = new StreamReader(z.GetEntry("A_1/A_1")!.Open()); Bang(r.ReadToEnd(), "hỏng", "bản vừa thay");
    for (int i = 0; i < 15; i++) SaoLuu.Tao(sv, kho, luc.AddDays(1));
    Bang(Directory.GetFileSystemEntries(kho).Length, 10, "giữ 10 bản, không sót tệp tạm");
});

await Muc("sao lưu ván: tệp đang bị khóa thì báo lỗi, không để lại bản dở", async g =>
{
    Directory.CreateDirectory(g + "/Saves/A"); File.WriteAllText(g + "/Saves/A/A", "x");
    using (new FileStream(g + "/Saves/A/A", FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        await Nem<IOException>(async () => { await Task.Yield(); SaoLuu.Tao(g + "/Saves", g + "/kho", DateTime.Now); });
    Bang(Directory.GetFileSystemEntries(g + "/kho").Length, 0);
});

await Muc("chạy thử mod cũ: văng giữa chừng thì lần sau tự chặn", async g =>
{
    string a = g + "/Mods/A", b = g + "/Mods/B"; Directory.CreateDirectory(a); Directory.CreateDirectory(b);
    void Mo(string d, bool thu) => AppDomain.CurrentDomain.SetData(ChayThu.DaNap + d, thu ? "2" : "1"); // SMAPI đã vá làm việc này
    ChayThu.Dat(a, true); Bang(ChayThu.CoPhep(a), true);
    File.Move(a + "/" + ChayThu.Phep, a + "/" + ChayThu.DangMo); Mo(a, true); Mo(b, false);
    ChayThu.QuaDoanKho(new[] { a, b }, true); Bang(ChayThu.CoPhep(a), true, "qua màn hình chính"); Bang(ChayThu.CoPhep(b), false);
    ChayThu.QuaDoanKho(new[] { a, b }, false); Bang(ChayThu.CoPhep(a), false, "đang vào ván");
    Mo(a, false); Bang(ChayThu.TungVang(a), true, "lần mở sau khi văng");
    ChayThu.QuaDoanKho(new[] { a }, true); Bang(ChayThu.CoPhep(a), false, "không tự bật lại");
    ChayThu.Dat(a, true); Bang(ChayThu.TungVang(a), false); ChayThu.Dat(a, false); Bang(Directory.GetFiles(a).Length, 0);
    await Task.CompletedTask;
});

// ===== Bật, tắt, xóa mod =====

// như Dich.BatTatMod ở đầu lần mở game: đích đã có thì bỏ qua
static void MoLai(IEnumerable<(string Tu, string Den)> ds) { foreach (var (tu, den) in ds) if (Directory.Exists(tu) && !Directory.Exists(den)) Directory.Move(tu, den); }
static List<MucThu> Tui(string g) => Directory.GetFiles(g + "/Mods", "manifest.json", SearchOption.AllDirectories).Where(f => !f.Contains("/.aowvn-")).Select(f =>
{
    DaCai m = DaCai.DocManifest(File.ReadAllText(f))!; string d = Path.GetDirectoryName(f)!;
    return new MucThu { Ma = m.Ma, Ban = m.Ban, Can = m.Can, ThuMuc = d, MuonBat = !Path.GetFileName(d).StartsWith('.') };
}).OrderBy(m => m.ThuMuc, StringComparer.Ordinal).ToList();
static string Bat(string g) => string.Join(" ", Tui(g).Where(m => m.MuonBat).Select(m => m.Ma + ":" + m.Ban).OrderBy(x => x));
static void Luu(List<MucThu> ds) => MoLai(BatTat.DoiTen(ds.Select(m => (m.ThuMuc, m.MuonBat))));

await Muc("bật mod cài sẵn trên Switch: mod nền đang tắt được bật theo, qua nhiều tầng", async g =>
{
    Dat(g, ".ShopTileFramework", Mf("Cherry.Shop", can: "Cherry.EPU")); Dat(g, ".ExpandedPreconditionsUtility", Mf("Cherry.EPU", can: "A.Goc")); Dat(g, "Goc", Mf("A.Goc")); Dat(g, ".Khac", Mf("A.Khac"));
    List<MucThu> ds = Tui(g);
    var kq = BatTat.Bat(ds.Single(m => m.Ma == "Cherry.Shop"), ds);
    Bang("Cherry.EPU", string.Join(" ", kq.Theo.Select(m => m.Ma))); Bang(0, kq.Trung.Length); Bang(0, kq.Thieu.Length);
    Luu(ds);
    Bang("A.Goc:1.0.0 Cherry.EPU:1.0.0 Cherry.Shop:1.0.0", Bat(g));
    // mod đã bật nhưng mod nền của nó đang tắt; mod nền chưa cài thì báo
    ds = Tui(g); ds.Single(m => m.Ma == "Cherry.EPU").MuonBat = false; ds.Single(m => m.Ma == "A.Khac").Can = new[] { new CanMod("cherry.shop", ""), new CanMod("X.Thieu", "") };
    kq = BatTat.Bat(ds.Single(m => m.Ma == "A.Khac"), ds);
    Bang("Cherry.EPU", string.Join(" ", kq.Theo.Select(m => m.Ma))); Bang("X.Thieu", string.Join(" ", kq.Thieu));
    await Task.CompletedTask;
});

await Muc("bật mod khi đã có thư mục cùng tên: bản kia nhường chỗ, không kẹt mãi", async g =>
{
    Dat(g, ".GMCM", Mf("A.G", "2.0.0")); Dat(g, "GMCM", Mf("A.G", "1.0.0"));
    Bang(2, CaiDat.TatCa(g + "/Mods").Count); Bang("1.0.0", CaiDat.Quet(g + "/Mods")["a.g"].Ban, "lấy bản đang bật");
    List<MucThu> ds = Tui(g);
    Bang(1, BatTat.Bat(ds.Single(m => m.Ban == "2.0.0"), ds).Trung.Length);
    Luu(ds); Bang("A.G:2.0.0", Bat(g)); Bang(2, Tui(g).Count);
    // cùng tên thư mục mà là mod khác: thêm số
    Dat(g, ".Ten", Mf("A.Mot")); Dat(g, "Ten", Mf("A.Hai"));
    ds = Tui(g); BatTat.Bat(ds.Single(m => m.Ma == "A.Mot"), ds); Luu(ds);
    Bang("A.G:2.0.0 A.Hai:1.0.0 A.Mot:1.0.0", Bat(g));
    await Task.CompletedTask;
});

await Muc("mod nền cài trùng thì bật bản mới nhất", async g =>
{
    Dat(g, ".Cu", Mf("A.Nen", "1.9.0")); Dat(g, ".Moi", Mf("A.Nen", "1.10.0")); Dat(g, ".Con", Mf("A.Con", can: "A.Nen"));
    List<MucThu> ds = Tui(g); BatTat.Bat(ds.Single(m => m.Ma == "A.Con"), ds); Luu(ds);
    Bang("A.Con:1.0.0 A.Nen:1.10.0", Bat(g));
    await Task.CompletedTask;
});

await Muc("xóa mod: chỉ xóa đúng thư mục đó, dọn gói trống, không ra ngoài Mods", async g =>
{
    Dat(g, "Goi/A", Mf("A.A"), "{}"); Dat(g, "Goi/B", Mf("A.B")); Dat(g, "A", Mf("A.A", "2.0.0"));
    File.SetAttributes(g + "/Mods/Goi/A/config.json", FileAttributes.ReadOnly);
    List<MucThu> ds = Tui(g);
    Bang(0, BatTat.DangCan(ds.First(m => m.Ma == "A.A"), ds).Length);
    BatTat.Xoa(g + "/Mods/Goi/A", g + "/Mods"); Bang("A.A:2.0.0 A.B:1.0.0", Bat(g)); Bang(0, Directory.GetFileSystemEntries(g + "/Mods/" + BatTat.ThuMucXoa).Length);
    BatTat.Xoa(g + "/Mods/Goi/B", g + "/Mods"); Bang(false, Directory.Exists(g + "/Mods/Goi"), "gói trống");
    foreach (string d in new[] { g + "/Mods", g + "/Tai", g + "/Mods/../Tai", g + "/ModsKhac" }) await Nem<InvalidOperationException>(() => { BatTat.Xoa(d, g + "/Mods"); return Task.CompletedTask; });
    Bang(true, Directory.Exists(g + "/Tai"));
});

await Muc("xóa mod đang chạy: chờ lần mở sau, mod chờ xóa không còn tính là đã cài", async g =>
{
    Dat(g, "A", Mf("A.A")); Dat(g, "B", Mf("A.B", can: "a.a"));
    List<MucThu> ds = Tui(g); Bang("A.B", string.Join(" ", BatTat.DangCan(ds[0], ds).Select(m => m.Ma)));
    var hen = (g + "/Mods/A", BatTat.ChoXoa(g + "/Mods"));
    Dat(g, "C", Mf("A.C")); BatTat.Xoa(g + "/Mods/C", g + "/Mods");      // xóa ngay mod khác sau khi đã hẹn
    MoLai(new[] { hen });
    Bang("A.B", string.Join(" ", CaiDat.Quet(g + "/Mods").Keys));
    BatTat.DonXoa(g + "/Mods"); Bang("B", string.Join(" ", Directory.GetDirectories(g + "/Mods").Select(Path.GetFileName)));
    await Task.CompletedTask;
});

Directory.Delete(goc, true);
Console.WriteLine(hong == 0 ? "Tất cả đạt." : hong + " mục hỏng.");
return hong;

/// <summary>Kho và GitHub giả: trả lời theo đúng đường dẫn thật.</summary>
internal sealed class KhoGia : HttpMessageHandler
{
    private readonly Dictionary<string, JObject> Tai = new();
    public readonly Dictionary<string, byte[]> Tep = new();
    private readonly Dictionary<string, byte[]> Luu = new();
    private int So, DaPhat;
    /// <summary>Máy phát giả, làm theo kho-mod/may-phat/may-phat.js.</summary>
    public LamBai? Bai = Ve.KyPc("pc-thu", Convert.FromHexString(Khoa));
    private const string Khoa = "00112233445566778899aabbccddeeff00112233445566778899aabbccddeeff";
    public int SoVe, HetVeSau = int.MaxValue;

    public void Them(string ma, string ban = "1.0.0", string can = "", string smapi = "4.0.0", bool tuDong = false, string coMa = "", byte[]? zip = null, string luu = "")
    {
        this.So++;
        JObject T() => new() { ["ten"] = ma + ".zip", ["ban"] = ban, ["smapi"] = smapi, ["co_ma"] = new JArray((coMa == "" ? ma : coMa).Split(' ')), ["can"] = new JArray(can.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(c => new JArray(c.Split('@')[0], c.Contains('@') ? c.Split('@')[1] : ""))) };
        JObject t = T(); t["noi"] = "nexus"; t["mod"] = this.So; t["tep"] = this.So;
        var o = new JObject { ["ten"] = ma.Split('.')[^1], ["link"] = "https://www.nexusmods.com/stardewvalley/mods/" + this.So, ["tep"] = t };
        if (tuDong)
        {
            string u = $"https://github.com/a/x/releases/download/1/{ma}.zip";
            this.Tep[u] = zip ?? Array.Empty<byte>();
            JObject d = T(); d["url"] = u; d["sha256"] = Convert.ToHexString(SHA256.HashData(this.Tep[u])).ToLowerInvariant();
            o["tu_dong"] = d;
        }
        if (luu != "") { JObject d = T(); d["ban"] = luu; d["sha256"] = Convert.ToHexString(SHA256.HashData(zip ?? Array.Empty<byte>())).ToLowerInvariant(); d["url"] = $"https://kho.vi-du/tep/{d["sha256"]}.zip"; this.Luu[(string)d["url"]!] = zip ?? Array.Empty<byte>(); o["luu"] = d; }
        string n = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(ma.ToLowerInvariant())))[..2].ToLowerInvariant();
        if (!this.Tai.TryGetValue(n, out JObject? g)) this.Tai[n] = g = new JObject();
        g[ma.ToLowerInvariant()] = o;
    }

    /// <summary>Đăng bản việt hóa của AowVN cho mod đã có. trao: nội dung không khớp mã băm đã ghi.</summary>
    public void Viet(string ma, string cau, bool trao = false)
    {
        byte[] b = Encoding.UTF8.GetBytes(cau);
        this.Tep[Kho.Goc + "aowvn/x.json"] = trao ? Encoding.UTF8.GetBytes(cau + " ") : b;
        this.Tai.Values.Select(g => g[ma.ToLowerInvariant()]).OfType<JObject>().Single()["aowvn"] =
            new JObject { ["tep"] = "aowvn/x.json", ["sha256"] = Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant(), ["vao"] = "default.json", ["so_cau"] = 1 };
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken _)
    {
        string u = r.RequestUri!.ToString();
        if (u == "https://kho.vi-du/de")
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"de\":\"1.a.b\"}") };
        if (u == "https://kho.vi-du/ve")
        {
            // chữ ký tính sẵn bằng Node: createHmac("sha256", khoa).update("1.a.b").digest("base64url")
            bool dung = (string?)JObject.Parse(await r.Content!.ReadAsStringAsync(_))["ky"] == "9ghpmiCxVM1rXHlvjn9hanORvDYnCxswd1FfIsi7AHE";
            this.DaPhat = 0;
            return new HttpResponseMessage(dung ? HttpStatusCode.OK : HttpStatusCode.Forbidden) { Content = new StringContent(dung ? "{\"ve\":\"ve" + ++this.SoVe + "\",\"song\":1800}" : "{\"loi\":\"x\"}") };
        }
        if (this.Luu.TryGetValue(u, out byte[]? l))
            return r.Headers.Authorization?.ToString() == "Ve ve" + this.SoVe && this.DaPhat++ < this.HetVeSau
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(l) } : new HttpResponseMessage(HttpStatusCode.Unauthorized);
        return await this.Tra(u);
    }

    private Task<HttpResponseMessage> Tra(string u)
    {
        if (this.Tep.TryGetValue(u, out byte[]? b))
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(b) });
        if (u.StartsWith(Kho.Goc + "tai/") && this.Tai.TryGetValue(u[^7..^5], out JObject? o))
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(o.ToString()) });
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
    }
}

internal sealed class MucThu : IMuc
{
    public string Ma { get; set; } = "";
    public string ThuMuc { get; set; } = "";
    public string Ban { get; set; } = "";
    public bool MuonBat { get; set; }
    public CanMod[] Can { get; set; } = Array.Empty<CanMod>();
}

#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using AowVN.MenuMod;

int hong = 0, so = 0;
void Kiem(string ten, bool dung) { so++; if (!dung) { hong++; Console.WriteLine("HỎNG: " + ten); } }

string thu = Directory.CreateTempSubdirectory("soat-tep").FullName;
string goc = Path.Combine(thu, "goc"), game = Path.Combine(thu, "game"), bang = Path.Combine(thu, "tep-game.txt"), nho = Path.Combine(thu, "kho", "nho.txt");
var luc = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
byte[] Xnb(int co, byte hat)
{
    var b = Enumerable.Range(0, co).Select(i => (byte)(i * 7 + hat)).ToArray();
    new byte[] { (byte)'X', (byte)'N', (byte)'B', (byte)'w', 5, 0 }.CopyTo(b, 0);
    BitConverter.GetBytes(co).CopyTo(b, 6);
    return b;
}
string G(string t) => Path.Combine(game, t);
string[] ten = { "Data/a.xnb", "Data/b.xnb", "Maps/c.xnb", "XACT/Wave Bank.xwb", "d.xnb" };
for (int i = 0; i < ten.Length; i++)
    foreach (string g in new[] { goc, game })
    {
        string p = Path.Combine(g, ten[i]);
        Directory.CreateDirectory(Path.GetDirectoryName(p)!);
        File.WriteAllBytes(p, Xnb(100000 + i, (byte)i));
        File.SetLastWriteTimeUtc(p, luc);
    }
File.WriteAllLines(bang, ten.Select(t => new FileInfo(G(t)).Length + "\t" + Convert.ToHexString(MD5.HashData(File.ReadAllBytes(G(t)))) + "\t" + t));
bool NhuGoc(string t) => File.ReadAllBytes(G(t)).AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(goc, t)));
NguonGoc[] Tm(string? g) => g == null ? Array.Empty<NguonGoc>() : new NguonGoc[] { g.EndsWith(".zip") ? new NguonGoc.Zip(g) : new NguonGoc.ThuMuc(g) };
SoatTep Mo(string? g, long doc = long.MaxValue, Func<IEnumerable<NguonGoc>>? xa = null) { using var s = new SoatTep(game, SoatTep.DocBang(bang), nho, Tm(g), xa); s.XemDanhSach(); if (doc > 0) s.DocNoiDung(doc); return s; }
bool Sach(SoatTep s) => s.DaSua.Count + s.Hong.Count + s.BiDoi.Count == 0;

// chia nhiều lần mở, soát xong thì không đọc nữa
{
    var s = Mo(goc, 150000);
    Kiem("lần đầu chỉ đọc một phần", Sach(s) && s.ConLai == 3);
    s = Mo(goc, 0);
    Kiem("lần sau nhớ phần đã đọc", Sach(s) && s.ConLai == 3);
    Mo(goc);
    Kiem("soát xong thì không còn gì phải đọc", Mo(goc, 0) is var x && Sach(x) && x.ConLai == 0);
}
// thiếu, chép dở, rỗng: sửa ngay ở phần nhanh
{
    File.Delete(G(ten[0]));
    File.WriteAllBytes(G(ten[1]), File.ReadAllBytes(G(ten[1]))[..5000]);
    File.WriteAllBytes(G(ten[3]), File.ReadAllBytes(G(ten[3]))[..70000]);
    File.WriteAllBytes(G(ten[4]), Array.Empty<byte>());
    var s = Mo(null, 0);
    Kiem("không có bản gốc thì chỉ báo", s.Hong.Count == 4 && s.DaSua.Count == 0 && !File.Exists(G(ten[0])));
    s = Mo(goc, 0);
    Kiem("sửa đủ 4 tệp", s.DaSua.Count == 4 && s.Hong.Count == 0 && ten.All(NhuGoc));
    Kiem("sửa xong thì sạch", Mo(goc, 0) is var x && Sach(x) && x.ConLai == 0);
}
// người chơi tự thay tệp: giữ nguyên, chỉ ghi nhận
{
    File.WriteAllBytes(G(ten[0]), Xnb(90000, 9));       // khác cỡ
    File.WriteAllBytes(G(ten[1]), Xnb(100001, 9));      // cùng cỡ
    File.WriteAllBytes(G(ten[3]), Xnb(80000, 9));       // tệp không phải XNB, ngắn hơn nhưng không phải chép dở
    for (int i = 0; i < 2; i++)
    {
        var s = Mo(goc);
        Kiem("giữ tệp tự thay, lần " + i, s.BiDoi.Count == 3 && s.DaSua.Count + s.Hong.Count == 0 && !NhuGoc(ten[0]) && !NhuGoc(ten[1]) && !NhuGoc(ten[3]));
        Kiem("không đọc lại tệp tự thay", Mo(goc, 0).ConLai == 0);
    }
    foreach (int i in new[] { 0, 1, 3 }) { File.Copy(Path.Combine(goc, ten[i]), G(ten[i]), true); File.SetLastWriteTimeUtc(G(ten[i]), luc); }
    Kiem("trả lại bản gốc thì sạch", Sach(Mo(goc)));
}
// hỏng ngầm: cùng cỡ, cùng giờ, khác nội dung
{
    File.Delete(nho);
    byte[] b = File.ReadAllBytes(G(ten[2]));
    b[5000] ^= 1;
    File.WriteAllBytes(G(ten[2]), b);
    File.SetLastWriteTimeUtc(G(ten[2]), luc);
    var s = Mo(goc);
    Kiem("sửa tệp hỏng ngầm", s.DaSua.SequenceEqual(new[] { ten[2] }) && NhuGoc(ten[2]));
}
// bản gốc trong app cũng hỏng: không chép đè, báo hỏng, không để lại tệp tạm
{
    File.WriteAllBytes(Path.Combine(goc, ten[2]), new byte[10]);
    File.Delete(G(ten[2]));
    Kiem("bản gốc hỏng thì báo", Mo(goc, 0).Hong.SequenceEqual(new[] { ten[2] }) && Directory.GetFiles(game, "*.aowvn-tam", SearchOption.AllDirectories).Length == 0);
}
// bản gốc nằm trong zip (APK, bản dự phòng, gói game đã tải)
{
    File.WriteAllBytes(Path.Combine(goc, ten[2]), Xnb(100002, 2));
    File.SetLastWriteTimeUtc(Path.Combine(goc, ten[2]), luc);
    File.WriteAllText(Path.Combine(goc, "XACT", "FarmerSounds.xgs"), "x");
    string Zip(string t, string dau, Func<string, bool> lay)
    {
        string p = Path.Combine(thu, t);
        using var z = ZipFile.Open(p, ZipArchiveMode.Create);
        foreach (string f in Directory.GetFiles(goc, "*", SearchOption.AllDirectories))
            if (Path.GetRelativePath(goc, f).Replace('\\', '/') is var q && lay(q))
                z.CreateEntryFromFile(f, dau + q);
        return p;
    }
    string duPhong = Zip("du-phong.zip", "Content/", t => !t.EndsWith(".xwb")), goi = Zip("goi.zip", "Stardew Valley/Content/", t => true), dom = Path.Combine(thu, "dom.zip");
    File.WriteAllText(dom, "không phải zip");
    void Tra() { foreach (string t in ten) { File.Copy(Path.Combine(goc, t), G(t), true); File.SetLastWriteTimeUtc(G(t), luc); } File.Delete(nho); }
    int goi_ = 0;
    IEnumerable<NguonGoc> Xa() { goi_++; return new NguonGoc[] { new NguonGoc.Zip(dom), new NguonGoc.Zip(goi) }; }

    Tra();
    Kiem("lành thì không đi tìm gói game", Sach(Mo(duPhong, xa: Xa)) && goi_ == 0);
    File.Delete(G(ten[0]));
    File.WriteAllBytes(G(ten[2]), File.ReadAllBytes(G(ten[2]))[..300]);
    var s = Mo(duPhong, xa: Xa);
    Kiem("sửa từ zip dự phòng", s.DaSua.Count == 2 && s.Hong.Count == 0 && ten.All(NhuGoc) && goi_ == 0);

    File.WriteAllBytes(G(ten[3]), File.ReadAllBytes(G(ten[3]))[..70000]);
    s = Mo(duPhong);
    Kiem("nhạc không có trong bản dự phòng thì báo", s.Hong.SequenceEqual(new[] { ten[3] }));
    s = Mo(duPhong, xa: Xa);
    Kiem("nhạc sửa từ gói game đã tải, bỏ qua zip hỏng", s.DaSua.SequenceEqual(new[] { ten[3] }) && NhuGoc(ten[3]) && goi_ == 1);
    File.WriteAllBytes(G(ten[3]), Xnb(80000, 9));
    s = Mo(duPhong, xa: Xa);
    Kiem("nhạc tự thay thì giữ", s.BiDoi.SequenceEqual(new[] { ten[3] }) && !NhuGoc(ten[3]));

    // máy tắt ngang lúc ghi: đủ cỡ nhưng cuối tệp toàn số 0
    Tra();
    byte[] b = File.ReadAllBytes(G(ten[3]));
    Array.Clear(b, 60000, b.Length - 60000);
    File.WriteAllBytes(G(ten[3]), b);
    s = Mo(goi);
    Kiem("sửa tệp có đuôi rỗng", s.DaSua.SequenceEqual(new[] { ten[3] }) && NhuGoc(ten[3]));

    // tệp giữ nguyên giờ ghi trong zip mà nội dung khác: hỏng ngầm
    Tra();
    b = File.ReadAllBytes(G(ten[1]));
    b[5000] ^= 1;
    File.WriteAllBytes(G(ten[1]), b);
    using (var z = new NguonGoc.Zip(duPhong)) File.SetLastWriteTime(G(ten[1]), z.Gio(ten[1])!.Value);
    s = Mo(duPhong);
    Kiem("hỏng ngầm, so giờ với zip", s.DaSua.SequenceEqual(new[] { ten[1] }) && NhuGoc(ten[1]));

    // bảng không ghi cỡ (ContentHashes.json của game mua ở cửa hàng)
    Tra();
    SoatTep MoBang(long doc = long.MaxValue) { using var x = new SoatTep(game, SoatTep.DocBang(bang).Select(m => m with { Co = -1 }).ToList(), nho, Tm(null)); x.XemDanhSach(); if (doc > 0) x.DocNoiDung(doc); return x; }
    Kiem("không có cỡ: soát xong thì thôi", Sach(MoBang()) && MoBang(0).ConLai == 0);
    File.WriteAllBytes(G(ten[0]), File.ReadAllBytes(G(ten[0]))[..5000]);
    File.Delete(G(ten[1]));
    s = MoBang();
    Kiem("không có cỡ: vẫn thấy tệp thiếu, tệp cụt", s.Hong.OrderBy(x => x).SequenceEqual(new[] { ten[0], ten[1] }) && s.BiDoi.Count == 0);
}
Directory.Delete(thu, true);
Console.WriteLine(hong == 0 ? $"Đạt {so}/{so}" : $"Hỏng {hong}/{so}");
return hong == 0 ? 0 : 1;

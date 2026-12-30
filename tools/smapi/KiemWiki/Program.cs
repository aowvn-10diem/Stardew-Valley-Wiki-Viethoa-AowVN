#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using AowVN.MenuMod.Wiki;

int hong = 0, so = 0;
void Kiem(string ten, bool dung) { so++; if (!dung) { hong++; Console.WriteLine("HỎNG: " + ten); } }

// ===== Gói mẫu nhỏ, đúng định dạng wiki_goi.py =====
string mau = Path.Combine(Path.GetTempPath(), "kiem-wiki-" + Environment.ProcessId + ".zip");
(string Khoa, string Ten, string En, string Tom, string Tim, string Bai)[] trang =
{
    ("Abigail", "Abigail", "Abigail", "Dân làng.", "sinh nhat 13 mua thu | song o tiem tap hoa", "kSinh nhật\t13 \u0001Fall\u0002Mùa Thu\u0003"),
    ("Fall", "Mùa Thu", "Fall", "Mùa thứ ba.", "mua thu co bi ngo. sinh nhat cua abigail", "pMùa Thu có bí ngô."),
    ("Pumpkin", "Bí Ngô", "Pumpkin", "Quả to.", "trong vao mua thu", "pTrồng vào \u0001Fall#Crops\u0002Mùa Thu\u0003."),
    ("Pumpkin_Soup", "Súp Bí Ngô", "Pumpkin Soup", "Món ăn.", "nau tu bi ngo", "pNấu từ bí ngô."),
    ("Stone", "Đá", "Stone", "Đá.", "da o ham mo", "pĐá ở hầm mỏ."),
    ("Pierre~27s_General_Store", "Tiệm Tạp Hóa Pierre", "Pierre's General Store", "Cửa hàng.", "ban hat giong", "pBán hạt giống."),
};
using (ZipArchive z = ZipFile.Open(mau, ZipArchiveMode.Create))
{
    void Ghi(string t, string s) { using var w = new StreamWriter(z.CreateEntry(t).Open()); w.Write(s); }
    Ghi("ban.txt", "2026-12-29");
    Ghi("muc-luc.tsv", string.Join('\n', trang.Select(t => $"{t.Khoa}\t{t.Ten}\t{t.En}\t{t.Tom}")));
    Ghi("tim.txt", string.Join('\n', trang.Select(t => t.Tim)));
    for (int i = 0; i < trang.Length; i++) Ghi($"bai/{i}.txt", trang[i].Bai);
}
var kho = new KhoWiki(mau);
string Dau(string q) => kho.Tim(q).FirstOrDefault()?.Trang.En ?? "";
Kiem("gõ có dấu", Dau("bí ngô") == "Pumpkin");
Kiem("gõ không dấu", Dau("bi ngo") == "Pumpkin");
Kiem("gõ tiếng Anh", Dau("pumpkin so") == "Pumpkin Soup");
Kiem("gõ dở chữ", Dau("tiem tap") == "Pierre's General Store");
Kiem("gõ sai một chữ", Dau("pumkin") == "Pumpkin" && Dau("bi nggo") == "Pumpkin");
Kiem("hỏi về một người", kho.Tim("sinh nhật abigail")[0] is { Trang.En: "Abigail", Doan: "sinh nhat" });
Kiem("trang cuối trong gói vẫn tìm được chữ", Dau("hat giong") == "Pierre's General Store");
Kiem("đầu và giữa từ khác nhau", kho.Tim("gong").Count == 0);
Kiem("chữ rỗng, ký tự lạ không lỗi", kho.Tim("").Count == 0 && kho.Tim("???").Count == 0 && kho.Tim("你好 wiki").Count == 0);
Kiem("tìm theo tên món của game", kho.TheoEn("PUMPKIN soup")?.Khoa == "Pumpkin_Soup" && kho.TheoEn("Pierres General Store") != null && kho.TheoEn("") == null && kho.TheoEn("Lạ") == null);
string Nhac(string s) => string.Join("/", kho.Nhac(s).Select(t => t.En));
Kiem("thoại: tên người, tên món nhiều từ", Nhac("Hôm nay Abigail nấu súp bí ngô đấy.") == "Abigail/Pumpkin Soup");
Kiem("thoại: từ thường một chữ thì bỏ", Nhac("Đá ở đây nhiều quá, toàn đá!") == "");
Kiem("thoại: tên riêng đầu câu vẫn nhận", Nhac("Abigail! Đi thôi.") == "Abigail");
Kiem("đọc nội dung", kho.NoiDung(kho.Theo("Pumpkin")!) is [['p', ..]]);

// ===== Xếp trang: mỗi chữ rộng 10 điểm =====
XepTrang Xep(int rong, params string[] bai) => new(bai, rong, (_, s) => s.Length * 10, t => t != "Lạ");
string Chu(DongDoc d) => string.Concat(d.Manh.Select(m => m.Chu));
bool Vua(XepTrang x, int rong) => x.Dong.All(d => d.Manh.All(m => m.X >= 0 && m.X + m.Rong <= rong)) && x.Dong.All(d => d.Y + d.Cao <= x.Cao);
{
    XepTrang x = Xep(200, "pmột hai ba bốn năm sáu bảy tám chín mười");
    Kiem("xuống dòng vừa khung", x.Dong.Count == 3 && Vua(x, 200) && string.Join(" ", x.Dong.Select(Chu)) == "một hai ba bốn năm sáu bảy tám chín mười");
    x = Xep(200, "p" + new string('a', 55));
    Kiem("từ dài hơn khung bị ngắt, không mất chữ", Vua(x, 200) && string.Concat(x.Dong.Select(Chu)).Length == 55);
    x = Xep(400, "pxem \u0001Fall#Crops\u0002Mùa Thu\u0003, và \u0004Pumpkin\u0005 \u0004Lạ\u0005 hết");
    List<ManhDoc> m = x.Dong[0].Manh;
    Kiem("liên kết và hình", m.Single(k => k.Lien != null) is { Chu: "Mùa Thu", Lien: "Fall#Crops" } && m.Count(k => k.LaHinh) == 1 && Chu(x.Dong[0]).Contains(", và"));
    Kiem("dấu phẩy dính liền liên kết", m[2].X == m[1].X + m[1].Rong);
    x = Xep(200, "pmột hai ba \u0004Pumpkin\u0005 bốnnăm sáu");
    Kiem("hình xuống dòng cùng chữ của nó", x.Dong.Count == 2 && !x.Dong[0].Manh[^1].LaHinh && x.Dong[1].Manh[0] is { LaHinh: true, X: 0 } && Vua(x, 200));
    x = Xep(300, "1Mùa vụ\u0007Mùa_vụ\u0007Crops", "pchữ", "2Con\u0007Con", "pchữ");
    Kiem("mục lục và neo", x.Muc.Count == 2 && x.Muc[0].Ten == "Mùa vụ" && x.CuaNeo("Con") == x.Muc[1].Y && x.CuaNeo("Crops") == 0 && x.CuaNeo("không có") == 0 && x.Muc[1].Y > 0);
    string[] bang = { "t", "hTên\tGiá\tNơi bán", "rBí Ngô\t320g\tTiệm Tạp Hóa Pierre ở thị trấn", "rĐá\t2g\tHầm mỏ" };
    x = Xep(700, bang);
    Kiem("bảng đủ chỗ thì thành cột thẳng", Vua(x, 700) && x.Dong.Count(d => d.Y == 0) == 3 && x.Dong.Where(d => Chu(d) is "320g" or "2g" or "Giá").Select(d => d.Manh[0].X).Distinct().Count() == 1);
    x = Xep(200, bang);
    Kiem("bảng hẹp thành thẻ có tên cột", Vua(x, 200) && x.Dong.Any(d => Chu(d) == "Giá: 320g") && x.Dong.Any(d => Chu(d) == "Bí Ngô"));
    Kiem("ô rỗng, bảng rỗng không lỗi", Vua(Xep(200, "t", "h\t", "r\t\t", "t", "pxong"), 200));
    x = Xep(600, "kGiá\t\u0004Vàng\u0005\u0004_\u0005 5\u000b\u0004Máu\u0005\u0004_\u0005 2\u0006\u0004Vàng\u0005\u0004Bạc\u0005 117\u000b\u0004Máu\u0005\u0004Bạc\u0005 52");
    List<DongDoc> gia = x.Dong.Where(d => d.Manh.Any(m => m.LaHinh)).ToList();
    Kiem("bốn mức canh thẳng cột", gia.Count == 2 && Vua(x, 600) && gia.All(d => d.Manh.Count == 6) && Enumerable.Range(0, 6).All(c => gia[0].Manh[c].X == gia[1].Manh[c].X));
    Kiem("hẹp quá thì bỏ canh cột, vẫn đủ chữ", Xep(130, "k\ta 5\u000bb 2\u0006dài dài 117\u000bdài 52") is { } hepQua && Vua(hepQua, 130) && string.Join(" ", hepQua.Dong.Select(Chu)) == "a 5 b 2 dài dài 117 dài 52");
    x = Xep(600, "aHạt\tHạt giống\tCrop X\tKhi chín", "pchữ");
    Kiem("hàng hình lớn", x.Dong.Count == 2 && x.Dong[0].Cao > 3 && Vua(x, 600) && x.Dong[1].Y >= x.Dong[0].Cao);
    Kiem("hàng hình: hẹp thì xuống hàng, thiếu hình thì bỏ cả chữ", Vua(Xep(200, "aHạt\tHạt giống\tCrop X\tKhi chín", "aFarm 1\t"), 200) && Xep(600, "aLạ\tHạt giống", "pchữ").Dong.Count == 1);
    Kiem("hộp thông tin", Vua(Xep(600, "sGiá", "kMùa\tThu\u0006Đông", "k\tCơ bản"), 600) && Vua(Xep(150, "kNhãn dài dài dài dài\tgiá trị"), 150));
}
File.Delete(mau);

// ===== Gói thật, nếu có =====
if (args.Length > 0)
{
    var that = new KhoWiki(args[0]);
    that.Nap();
    (string Go, string En)[] hoi =
    {
        ("cải vàng", "Parsnip"), ("cai vang", "Parsnip"), ("parsnip", "Parsnip"), ("abigail", "Abigail"), ("abigial", "Abigail"), ("ham mo", "The Mines"), ("hầm mỏ", "The Mines"), ("sinh nhat abigail", "Abigail"),
        ("dâu tây", "Strawberry"), ("starfruit", "Starfruit"), ("gói vật phẩm", "Bundles"), ("câu cá", "Fishing"), ("skull cavern", "Skull Cavern"), ("pierre", "Pierre"),
    };
    foreach (var (go, en) in hoi) Kiem($"gói thật: \"{go}\" ra {that.Tim(go).FirstOrDefault()?.Trang.En}, cần {en}", that.Tim(go).FirstOrDefault()?.Trang.En == en);
    var dem = Stopwatch.StartNew();
    foreach (var (go, _) in hoi) that.Tim(go);
    Console.WriteLine($"Tìm trung bình {dem.ElapsedMilliseconds / (double)hoi.Length:0.0} ms");
    int lien = 0;
    foreach (int rong in new[] { 330, 560, 1130 })
        foreach (TrangWiki t in that.Trang)
        {
            var x = new XepTrang(that.NoiDung(t), rong, (_, s) => s.Length * 11, _ => true);
            if (!Vua(x, rong)) Kiem($"xếp trang {t.Khoa} ở bề ngang {rong}", false);
            foreach (string l in x.Dong.SelectMany(d => d.Manh).Where(m => m.Lien != null).Select(m => m.Lien!)) { lien++; if (that.Theo(l.Split('#')[0]) == null) Kiem($"liên kết {l} trong {t.Khoa}", false); }
        }
    Kiem("đủ trang", that.Trang.Length > 1900);
    Console.WriteLine($"Gói thật: {that.Trang.Length} trang, {lien} liên kết, cập nhật {that.Ban}");
}
Console.WriteLine(hong == 0 ? $"Đạt cả {so} mục" : $"Hỏng {hong}/{so}");
return hong == 0 ? 0 : 1;

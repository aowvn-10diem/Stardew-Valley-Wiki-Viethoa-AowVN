using System;
using System.Linq;
using AowVN.TuongThich;

int loi = 0, so = 0;
void Kiem(string ten, bool dung) { so++; if (!dung) { loi++; Console.WriteLine("SAI: " + ten); } }

// chữ
Kiem("mod để nguyên tiếng Anh thì trả tiếng Việt", SoSanh.Chu("Hello", "Hello", "Chào", false) == "Chào");
Kiem("mod viết câu mới thì giữ của mod", SoSanh.Chu("Hey you", "Hello", "Chào", false) == "Hey you");
Kiem("câu đã là tiếng Việt thì thôi", SoSanh.Chu("Chào", "Hello", "Chào", false) == "Chào");
Kiem("mod đổi chỉ số, tên vẫn tiếng Việt", SoSanh.Chu("Boots/Nice./999/2/Boots", "Boots/Nice./250/2/Boots", "Boots/Đẹp./250/2/Ủng", true) == "Boots/Đẹp./999/2/Ủng");
Kiem("tên nội bộ không bao giờ bị đổi", SoSanh.Chu("Boots/Mine./999/2/Boots", "Boots/Nice./250/2/Boots", "Boots/Đẹp./250/2/Ủng", true) == "Boots/Mine./999/2/Ủng");
Kiem("mod thêm ô thì không đoán", SoSanh.Chu("a/b/c", "a/b", "a/v", true) == "a/b/c");
Kiem("lời thoại có dấu / không tách ô", SoSanh.Chu("yes/no 1", "yes/no", "có/không", false) == "yes/no 1");
Kiem("null", SoSanh.Chu(null, "a", "b", true) == null);
Kiem("chọn tệp tách ô", SoSanh.TachO("Data/hats") && !SoSanh.TachO("Data/Events/Town") && !SoSanh.TachO("Strings/UI") && !SoSanh.TachO("Data/mail"));

// ảnh 16x8: chữ ở (1..2, 1) và (12, 5)
int w = 16, h = 8;
uint[] anh = Enumerable.Repeat(1u, w * h).ToArray(), viet = (uint[])anh.Clone();
viet[w + 1] = 7; viet[w + 2] = 7; viet[5 * w + 12] = 9;
var vung = SoSanh.Vung(anh, viet, w, h);
Kiem("tách hai vùng chữ", vung.Count == 2 && vung.All(o => o.W == 4 && o.H == 4));
var mod = (uint[])anh.Clone();
mod[5 * w + 13] = 5; // mod vẽ lại vùng thứ hai
Kiem("chỉ thay vùng còn nguyên bản Anh", SoSanh.Anh(mod, w, h, anh, viet, w, vung) == 1 && mod[w + 1] == 7 && mod[5 * w + 12] == 1 && mod[5 * w + 13] == 5);
Kiem("chạy lại không đổi gì", SoSanh.Anh(mod, w, h, anh, viet, w, vung) == 0);
var rong = Enumerable.Repeat(1u, 32 * 8).ToArray(); // mod nới ảnh rộng hơn
Kiem("ảnh mod khác cỡ vẫn đúng chỗ", SoSanh.Anh(rong, 32, 8, anh, viet, w, vung) == 2 && rong[32 + 1] == 7 && rong[5 * 32 + 12] == 9);
var nho = Enumerable.Repeat(1u, 8 * 8).ToArray();
Kiem("ảnh mod nhỏ hơn thì bỏ vùng nằm ngoài", SoSanh.Anh(nho, 8, 8, anh, viet, w, vung) == 1);

// mod XNB cũ
var dich = (uint[])viet.Clone(); var xnb = (uint[])anh.Clone(); xnb[0] = 3;
Kiem("XNB chỉ chồng điểm đã đổi, giữ chữ Việt", SoSanh.ChongAnh(dich, w, h, xnb, w, h, anh, w, h) == 1 && dich[0] == 3 && dich[w + 1] == 7);
Kiem("tên tệp trong Content", SoSanh.TenUngVien("Mod A/Content/Characters/Dialogue/Abigail.xnb").First() == "Characters/Dialogue/Abigail");
Kiem("tên tệp không có Content", SoSanh.TenUngVien("Mod A\\v1\\Portraits\\Abigail.xnb").Contains("Portraits/Abigail"));
Kiem("thư mục tên có chữ content", SoSanh.TenUngVien("MyContent/Portraits/Abigail.XNB").Contains("Portraits/Abigail"));

// phông đậm: tấm Việt rộng 2048, chữ có dấu ở xa; mod thay bằng tấm cỡ gốc rộng 128
const uint nau = 0xFF102030, hong = 0xFF8080FF;
int Dat(uint[] t, int rongTam, int o, int hang, uint m) { int p = (o * 8 / rongTam * 16 + hang * 16) * rongTam + o * 8 % rongTam; t[p + 1] = m; return p + 1; }
var tamViet = new uint[2048 * 512];
int oA = 'a' - 32, oDd = 'Đ' - 32, oAhoi = 'ả' - 32;
for (int i = 1; i < 224; i++) { Dat(tamViet, 2048, i, 0, nau); Dat(tamViet, 2048, i, 14, nau); }
int pDd = Dat(tamViet, 2048, oDd, 0, nau), pAhoi = Dat(tamViet, 2048, oAhoi, 0, nau), pA = Dat(tamViet, 2048, oA, 0, nau);
Kiem("phông Việt còn nguyên thì không đụng", ChuDam.XepLai((uint[])tamViet.Clone(), 2048, 512, tamViet, 2048, 512) == null);
var tamMod = new uint[128 * 224];
for (int i = 1; i < 224; i++) Dat(tamMod, 128, i, 0, hong);
var xep = ChuDam.XepLai(tamMod, 128, 224, tamViet, 2048, 512);
Kiem("phông mod cỡ gốc: chữ mod về đúng ô, chữ có dấu còn và theo màu mod", xep != null && xep.Length == tamViet.Length && xep[pA] == hong && xep[pDd] == hong && xep[pAhoi] == hong);
var tamDe = (uint[])tamViet.Clone();
for (int y = 0; y < 224; y++) Array.Copy(tamMod, y * 128, tamDe, y * 2048, 128);
xep = ChuDam.XepLai(tamDe, 2048, 512, tamViet, 2048, 512);
Kiem("mod đè tấm cỡ gốc vào góc tấm Việt cũng xếp lại đúng", xep != null && xep[pA] == hong && xep[pDd] == hong && xep[pAhoi] == hong && xep[3 * 16 * 2048 + 1] == 0);

// chữ có dấu tách rời
string roi = "Này cháu, tiếp thêm năng lượng ở trang trại. ỄẶỢỮ Đặt".Normalize(System.Text.NormalizationForm.FormD);
Kiem("ghép dấu rời", roi.Length > 60 && ChuDam.GhepDau(roi) == roi.Normalize(System.Text.NormalizationForm.FormC));
Kiem("dấu gõ ngược thứ tự vẫn ghép", ChuDam.GhepDau("ti\u00e9\u0302p g\u1ea1\u0306p \u0301") == "tiếp gặp \u0301");
string thuong = "Bác đã gặp may"; Kiem("câu bình thường giữ nguyên, không tạo chuỗi mới", ReferenceEquals(ChuDam.GhepDau(thuong), thuong) && ChuDam.GhepDau(null) == null);

// đọc lỗi của SMAPI
Kiem("thiếu mod", DocLoi.TuSmapi("MissingDependencies", "it requires mods which aren't installed (Content Patcher).") == Loai.ThieuMod);
Kiem("mod kèm quá cũ", DocLoi.TuSmapi("MissingDependencies", "it needs newer versions of some mods: SpaceCore (needs 1.2 or later).") == Loai.ModCanCu);
Kiem("mã cũ", DocLoi.TuSmapi("Incompatible", "it's no longer compatible.") == Loai.MaCu && DocLoi.TuSmapi("Incompatible", "it needs SMAPI 5.0.0 or later.") == Loai.CanSmapiMoi);
var thieu = DocLoi.TenThieu("it requires mods which aren't installed (Content Patcher: https://www.nexusmods.com/stardewvalley/mods/1915, SpaceCore).");
Kiem("tách tên mod thiếu và địa chỉ", thieu.Length == 2 && thieu[0] == ("Content Patcher", "https://www.nexusmods.com/stardewvalley/mods/1915") && thieu[1] == ("SpaceCore", ""));
Kiem("câu khác thì không bịa mod thiếu", DocLoi.TenThieu("it's obsolete").Length == 0);
Kiem("lỗi lúc khởi động", DocLoi.TuNhatKy("X", "Mod crashed on entry and might not work correctly. Technical details:\nException") == Loai.LoiKhoiDong);
foreach (Loai l in Enum.GetValues<Loai>())
    Kiem("loại nào cũng có lời giải thích và cách sửa: " + l, DocLoi.ChuyenGi(new SuCo { Loai = l }) != "" && DocLoi.CachSua(new SuCo { Loai = l }).All(c => c.Trim() != ""));

// che thông tin riêng trước khi gửi cho AI
string che = DocLoi.Che(@"C:\Users\Nguyen Van A\Mods\x.dll /home/nguoia/Mods 10.0.0.5:24642 a.b@mail.com D:\Game\SDV\Mods", (@"D:\Game\SDV", "<thu-muc-game>"));
Kiem("che tên máy, mạng, email", !che.Contains("Nguyen") && !che.Contains("nguoia") && !che.Contains("10.0.0.5") && !che.Contains("mail.com") && che.Contains(@"<thu-muc-game>\Mods") && che.Contains("x.dll"));
Kiem("che cả đường dẫn đã thoát trong JSON", !DocLoi.Che(@"C:\\Users\\Lan\\a").Contains("Lan"));

// lỗi lặp thì gộp
for (int i = 0; i < 3; i++) Kho.Ghi(new SuCo { MaMod = "a.b", TenMod = "B", Loai = Loai.LoiLucChay, Loi = "Lỗi ở ô " + i });
Kho.Ghi(new SuCo { MaMod = "c.d", TenMod = "D", Loai = Loai.ThieuMod, Nang = true, Loi = "x" });
var gop = Kho.TheoMod();
Kiem("gộp lỗi lặp, mod nặng đứng trước", gop.Length == 2 && gop[0].Ma == "c.d" && gop[1].Ds.Length == 1 && gop[1].Ds[0].Lan == 3 && Kho.Dot == 2);

// lời gọi hỏng: SMAPI ghi hai kiểu
Kiem("tham chiếu kiểu đầy đủ", ChiDan.TachThamChieu("- reference to Netcode.NetInt StardewValley.Crop::regrowAfterHarvest (no such field);") is { Lop: "StardewValley.Crop", Ten: "regrowAfterHarvest", LyDo: "no such field" });
Kiem("tham chiếu kiểu gọn", ChiDan.TachThamChieu("reference to StardewValley.Crop.regrowAfterHarvest (no such field)") is { Lop: "StardewValley.Crop", Ten: "regrowAfterHarvest" });
Kiem("hàm tạo của lớp lồng nhau", ChiDan.TachThamChieu("reference to StardewValley.PathFindController/endBehavior..ctor (no such constructor).") is { Lop: "StardewValley.PathFindController+endBehavior", Ten: ".ctor" });
MaHong.Ghi("Broken code in A.dll: reference to StardewValley.Crop.x (no such field), reference to StardewValley.Farmer.y (field returns A, not B).");
MaHong.Ghi("Broken code in B.dll: \n - reference to System.Int32 StardewValley.Crop::x (no such field);\n - reference to System.Void StardewValley.Farmer::y(System.Int32,System.Int32) (no such method).");
Kiem("tách danh sách lời gọi hỏng", MaHong.TheoDll["A.dll"].Count == 2 && MaHong.TheoDll["B.dll"].Count == 2);
Kiem("có gợi ý thay cho hàm hay gặp", ChiDan.GoiY("Crop", "regrowAfterHarvest") != null && ChiDan.GoiY("SaveEvents", "AfterLoad") != null && ChiDan.GoiY("Crop", "khongco") == null);

Console.WriteLine($"{so - loi}/{so} đạt");
return loi == 0 ? 0 : 1;

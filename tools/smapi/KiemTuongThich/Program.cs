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

Console.WriteLine($"{so - loi}/{so} đạt");
return loi == 0 ? 0 : 1;

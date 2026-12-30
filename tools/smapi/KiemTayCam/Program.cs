#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using AowVN.MenuMod.TayCam;

int hong = 0, so = 0;
void Kiem(string ten, bool dung) { so++; if (!dung) { hong++; Console.WriteLine("HỎNG: " + ten); } }

Dictionary<string, Gan> Goc() => BoDoiPhim.Doc(new Dictionary<string, string>());
BoDoiPhim Bo(Action<Dictionary<string, Gan>>? sua = null)
{
    var b = Goc();
    sua?.Invoke(b);
    var bo = new BoDoiPhim();
    bo.Nap(BoDoiPhim.Ghi(b));
    bo.Buoc(Nut.Khong, Lop.Choi, 0);
    return bo;
}
void Gan1(Dictionary<string, Gan> b, string ma, Nut bam, Nut giu = Nut.Khong)
{
    var (duoc, bao) = BoDoiPhim.Dat(b, BoDoiPhim.Tim(ma), new Gan(bam, giu));
    if (!duoc) throw new Exception(ma + ": " + bao);
}

// mặc định: mọi nút đi thẳng, cả hai lớp
{
    var bo = Bo();
    Kiem("mặc định là như gốc", bo.NhuGoc);
    foreach (Lop l in new[] { Lop.Choi, Lop.Menu })
        foreach (Nut n in BoDoiPhim.TatCa.Where(n => n != Nut.LS))      // LS: game bản phát hành không dùng
        {
            Kiem($"{l} {n} đi thẳng", bo.Buoc(n, l, 10).Nut == n);
            Kiem($"{l} {n} thả ra", bo.Buoc(Nut.Khong, l, 20).Nut == Nut.Khong);
        }
}
// đổi chỗ hai nút
{
    var b = Goc();
    Gan1(b, "dung", Nut.RT);
    Kiem("đổi chỗ", b["dung"].Bam == Nut.RT && b["monsau"].Bam == Nut.X);
    var bo = Bo(x => Gan1(x, "dung", Nut.RT));
    Kiem("RT thành dùng công cụ", bo.Buoc(Nut.RT, Lop.Choi, 0).Nut == Nut.X);
    Kiem("giữ lâu vẫn giữ", bo.Buoc(Nut.RT, Lop.Choi, 5000).Nut == Nut.X);
    // đang giữ mà menu mở ra: vẫn là việc cũ, không thành cú bấm mới
    Kiem("giữ qua menu", bo.Buoc(Nut.RT, Lop.Menu, 5010).Nut == Nut.X);
    bo.Buoc(Nut.Khong, Lop.Menu, 5020);
    Kiem("menu dùng bảng riêng", bo.Buoc(Nut.RT, Lop.Menu, 5030).Nut == Nut.RT);
}
// phím bàn phím
{
    var bo = Bo(b => Gan1(b, "bando", Nut.Y));
    var (n, p) = bo.Buoc(Nut.Y, Lop.Choi, 0);
    Kiem("Y mở bản đồ", n == Nut.Khong && p.SequenceEqual(new[] { "mapButton" }));
    Kiem("trong menu Y như cũ", new Func<bool>(() => { bo.Buoc(Nut.Khong, Lop.Choi, 1); return bo.Buoc(Nut.Y, Lop.Menu, 2) is { Nut: Nut.Y, Phim.Count: 0 }; })());
}
// tổ hợp
{
    var bo = Bo(b => { Gan1(b, "mon1", Nut.A, Nut.LB); Gan1(b, "mon2", Nut.B, Nut.LB); });
    Kiem("LB chưa làm gì khi mới bấm", bo.Buoc(Nut.LB, Lop.Choi, 0) is { Nut: Nut.Khong, Phim.Count: 0 });
    var (n, p) = bo.Buoc(Nut.LB | Nut.A, Lop.Choi, 20);
    Kiem("LB+A cầm món 1, không kèm A", n == Nut.Khong && p.SequenceEqual(new[] { "inventorySlot1" }));
    bo.Buoc(Nut.LB, Lop.Choi, 40);
    Kiem("LB+B tiếp theo", bo.Buoc(Nut.LB | Nut.B, Lop.Choi, 60).Phim.SequenceEqual(new[] { "inventorySlot2" }));
    bo.Buoc(Nut.LB, Lop.Choi, 80);
    Kiem("đã ghép thì thả LB không đổi hàng đồ", bo.Buoc(Nut.Khong, Lop.Choi, 100).Nut == Nut.Khong);
    bo.Buoc(Nut.LB, Lop.Choi, 200);
    Kiem("chạm LB rồi thả thì đổi hàng đồ", bo.Buoc(Nut.Khong, Lop.Choi, 220).Nut == Nut.LB);
    bo.Buoc(Nut.Khong, Lop.Choi, 230); bo.Buoc(Nut.Khong, Lop.Choi, 240);
    Kiem("cú chạm giả tự hết", bo.Buoc(Nut.Khong, Lop.Choi, 400).Nut == Nut.Khong && bo.Buoc(Nut.Khong, Lop.Choi, 420).Nut == Nut.Khong);
    Kiem("A một mình vẫn là A", bo.Buoc(Nut.A, Lop.Choi, 500).Nut == Nut.A);
    bo.Buoc(Nut.Khong, Lop.Choi, 520);
    Kiem("bấm cùng khung hình vẫn ghép", bo.Buoc(Nut.LB | Nut.A, Lop.Choi, 540).Phim.SequenceEqual(new[] { "inventorySlot1" }));
    bo.Buoc(Nut.Khong, Lop.Choi, 560);
    Kiem("trong menu LB đi ngay", bo.Buoc(Nut.LB, Lop.Menu, 700).Nut == Nut.LB);
    bo.Buoc(Nut.Khong, Lop.Menu, 720);
    bo.Buoc(Nut.LB, Lop.Choi, 800); bo.Buoc(Nut.LB, Lop.Menu, 820);
    Kiem("menu mở giữa chừng thì bỏ cú chạm LB", bo.Buoc(Nut.Khong, Lop.Menu, 840).Nut == Nut.Khong);
}
// các gán không được phép
{
    var b = Goc();
    Kiem("không bỏ nút Chọn", !BoDoiPhim.Dat(b, BoDoiPhim.Tim("m.chon"), default).Duoc);
    Kiem("menu không ghép", !BoDoiPhim.Dat(b, BoDoiPhim.Tim("m.y"), new Gan(Nut.A, Nut.LB)).Duoc);
    Kiem("A không làm nút giữ", !BoDoiPhim.Dat(b, BoDoiPhim.Tim("mon1"), new Gan(Nut.X, Nut.A)).Duoc);
    BoDoiPhim.Dat(b, BoDoiPhim.Tim("m.y"), default);
    Kiem("không cướp nút Chọn cho việc chưa có nút", !BoDoiPhim.Dat(b, BoDoiPhim.Tim("m.y"), new Gan(Nut.A)).Duoc && b["m.chon"].Bam == Nut.A);
    Gan1(b, "dung", Nut.RT);
    var truoc = new Dictionary<string, Gan>(b);
    Kiem("RT đang giữ để dùng công cụ thì không ghép", !BoDoiPhim.Dat(b, BoDoiPhim.Tim("mon1"), new Gan(Nut.A, Nut.RT)).Duoc);
    Kiem("bị từ chối thì bảng y nguyên", b.All(x => truoc[x.Key] == x.Value));
    Gan1(b, "mon1", Nut.A, Nut.LB);
    Kiem("ngược lại cũng không", !BoDoiPhim.Dat(b, BoDoiPhim.Tim("lam"), new Gan(Nut.LB)).Duoc);
    Kiem("việc thêm lấy nút đang dùng thì việc cũ trống", BoDoiPhim.Dat(b, BoDoiPhim.Tim("bando"), new Gan(Nut.Y)).Duoc && b["chetao"].Trong);
}
// lưu và đọc
{
    var b = Goc();
    Kiem("mặc định không ghi gì", BoDoiPhim.Ghi(b).Count == 0);
    Gan1(b, "mon3", Nut.X, Nut.RB); Gan1(b, "bando", Nut.Y);
    var lai = BoDoiPhim.Doc(BoDoiPhim.Ghi(b));
    Kiem("đọc lại y nguyên", b.All(x => lai[x.Key] == x.Value));
    lai = BoDoiPhim.Doc(new Dictionary<string, string> { ["dung"] = "linh tinh", ["mon1"] = "A+A", ["mon2"] = "4096", ["mon4"] = "LB+Q", ["la"] = "A" });
    Kiem("tệp hỏng thì coi như chưa gán", lai["dung"].Trong && lai["mon1"].Trong && lai["mon4"].Trong);
    lai = BoDoiPhim.Doc(new Dictionary<string, string> { ["m.chon"] = "", ["m.y"] = "LT" });
    Kiem("tệp làm mất nút Chọn thì menu về gốc", lai["m.chon"].Bam == Nut.A && lai["m.y"].Bam == Nut.Y);
    lai = BoDoiPhim.Doc(new Dictionary<string, string> { ["mon1"] = "Y" });
    Kiem("hai việc không chung nút", lai["mon1"].Bam == Nut.Y && lai["chetao"].Trong);
}
// kiểu Nintendo
{
    var b = Goc();
    BoDoiPhim.KieuNintendo(b);
    Kiem("đổi A/B, X/Y ở cả hai lớp", b["lam"].Bam == Nut.B && b["m.chon"].Bam == Nut.B && b["dung"].Bam == Nut.Y && b["m.lui"].Bam == Nut.A);
    BoDoiPhim.KieuNintendo(b);
    Kiem("đổi hai lần là về cũ", b.All(x => Goc()[x.Key] == x.Value));
}
// đường thoát, và nút còn đè lúc nạp lại
{
    var bo = Bo();
    const Nut hai = Nut.Back | Nut.Start;
    Kiem("chưa đủ 3 giây", !bo.DoiVeGoc(hai, 0) && !bo.DoiVeGoc(hai, 2900));
    Kiem("đủ 3 giây, báo một lần", bo.DoiVeGoc(hai, 3000) && !bo.DoiVeGoc(hai, 9000));
    Kiem("thả rồi giữ lại thì tính lại", !bo.DoiVeGoc(Nut.Back, 9100) && !bo.DoiVeGoc(hai, 9200) && bo.DoiVeGoc(hai, 12300));
    bo.Xoa();
    Kiem("nút còn đè chưa được tính", bo.Buoc(Nut.A, Lop.Menu, 0).Nut == Nut.Khong && bo.Buoc(Nut.A, Lop.Menu, 10).Nut == Nut.Khong);
    bo.Buoc(Nut.Khong, Lop.Menu, 20);
    Kiem("thả rồi bấm lại thì được", bo.Buoc(Nut.A, Lop.Menu, 30).Nut == Nut.A);
}
// cần gạt
{
    Kiem("0% giữ nguyên", BoDoiPhim.VungChet(0.1f, 0f, 0) == (0.1f, 0f));
    Kiem("trong vùng chết là 0", BoDoiPhim.VungChet(0.1f, -0.1f, 20) == (0f, 0f));
    Kiem("đẩy hết cỡ vẫn đủ", Math.Abs(BoDoiPhim.VungChet(0f, -1f, 30).Y + 1f) < 0.001f);
}
Console.WriteLine(hong == 0 ? $"Đạt cả {so} mục" : $"Hỏng {hong}/{so}");
return hong == 0 ? 0 : 1;

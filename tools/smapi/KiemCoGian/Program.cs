#nullable enable
using System;
using AowVN.MenuMod.CoGian;

int hong = 0, so = 0;
void Kiem(string ten, bool dung) { so++; if (!dung) { hong++; Console.WriteLine("HỎNG: " + ten); } }

// tên máy, rộng, cao, mật độ, cỡ có phải giữ y như game gốc không
var may = new (string Ten, int W, int H, int D, bool NhuGoc)[]
{
    ("16:9 Full HD", 1920, 1080, 420, true), ("16:9 HD", 1280, 720, 320, true), ("20:9", 2400, 1080, 428, true), ("21:9", 2520, 1080, 420, true),
    ("máy gập đang gập", 2316, 904, 420, true), ("máy tính bảng 4:3", 2048, 1536, 326, true), ("máy tính bảng 16:10", 2560, 1600, 287, true),
    ("máy gập mở ra", 2160, 1856, 420, true), ("máy gập mở, khung dọc", 1856, 2160, 420, false),
    ("1:1 nhỏ", 720, 720, 320, false), ("1:1 nét cao", 1440, 1440, 453, false), ("1:1 rất nhỏ", 480, 480, 240, false), ("chia đôi màn hình", 1080, 1200, 420, false),
};
foreach (var m in may)
{
    var goc = TinhTiLe.Goc(m.W, m.H, m.D);
    var it = TinhTiLe.ToiThieu(m.W, m.H);
    float t = TinhTiLe.Vua(goc.GiaoDien, m.W, m.H, it.Rong, it.Cao), c = TinhTiLe.Canh(goc.KhungCanh, m.W, m.H);
    Kiem($"{m.Ten}: đủ rộng cho menu ({m.W / t:0})", m.W / t >= it.Rong - 1);
    Kiem($"{m.Ten}: đủ cao cho menu ({m.H / t:0})", m.H / t >= it.Cao - 1);
    Kiem($"{m.Ten}: không phóng to hơn gốc", t <= goc.GiaoDien && c <= goc.KhungCanh);
    Kiem($"{m.Ten}: giữ cỡ gốc = {m.NhuGoc} ({goc.GiaoDien:0.###} thành {t:0.###})", Math.Abs(t - goc.GiaoDien) < 0.001f == m.NhuGoc);
}
// số game gốc tính ra trên máy 420 dpi (MobileDisplay.CalculateZoomAndMenuScale)
Kiem("công thức như game gốc", TinhTiLe.Goc(1920, 1080, 420) == (1.4765625f, 1.4765625f));
Kiem("xoay dọc hay ngang đều đo theo cạnh ngắn", TinhTiLe.Goc(1080, 1920, 420) == TinhTiLe.Goc(1920, 1080, 420));

// nút cảm ứng: gập rồi mở ra thì về đúng chỗ cũ, và luôn nằm trong màn hình
{
    var rong = (1707, 732);
    var vuong = (1024, 1024);
    foreach (var (x, y, co) in new[] { (236, 391, 185), (1297, 391, 111), (1472, 391, 111), (1596, 621, 111) })
    {
        var a = TinhTiLe.DoiCho(x, y, co, rong, vuong);
        Kiem($"nút {x},{y} nằm trong màn vuông", a.X >= 0 && a.Y >= 0 && a.X + co <= 1024 && a.Y + co <= 1024);
        Kiem($"nút {x},{y} về chỗ cũ", TinhTiLe.DoiCho(a.X, a.Y, co, vuong, rong) == (x, y));
    }
    var b = TinhTiLe.DoiCho(1600, 700, 185, (900, 600), (900, 600));
    Kiem("nút lưu từ máy khác được kéo vào trong", b == (715, 415));
}
Kiem("tách hai dòng", TinhTiLe.HaiDong("Di chuyển Công trình") == "Di chuyển\nCông trình");
Kiem("một chữ thì để nguyên", TinhTiLe.HaiDong("Xây") == "Xây");

Console.WriteLine(hong == 0 ? $"Đạt {so} mục." : $"{hong}/{so} mục hỏng.");
return hong == 0 ? 0 : 1;

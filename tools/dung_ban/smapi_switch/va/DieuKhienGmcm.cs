#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace AowVN.MenuMod
{
    /// <summary>
    /// Điều khiển màn cấu hình của Generic Mod Config Menu bằng tay cầm. Màn đó chỉ làm cho chuột: mở thẳng từ menu MOD ở màn hình chính thì game khóa con trỏ,
    /// nút hướng không đi đâu và B không thoát ra được. Ở đây: nút hướng nhảy giữa các ô, trái phải đổi giá trị thanh trượt và ô chọn, A trên ô chữ mở bàn phím của game,
    /// B lùi một bước, về tới menu MOD thì về đúng chỗ đã mở. Cần trái vẫn rê con trỏ tự do.
    /// Các lớp của GMCM không công khai nên phải đọc qua phản chiếu; bản GMCM khác tên thì tự tắt phần này, không làm hỏng game.
    /// </summary>
    internal static class DieuKhienGmcm
    {
        private const string Lop = "GenericModConfigMenu.Framework.";
        private const BindingFlags Moi = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly Dictionary<SButton, Point> Huong = new()
        {
            [SButton.DPadUp] = new(0, -1), [SButton.DPadDown] = new(0, 1), [SButton.DPadLeft] = new(-1, 0), [SButton.DPadRight] = new(1, 0),
        };

        private static IModHelper Giup = null!;
        private static IMonitor NhatKy = null!;
        private static bool TuMenuMod;
        private static int Loi;
        private static IClickableMenu? Truoc;
        private static int Giu;                             // số khung hình đã giữ nút hướng
        private static (object? O, Point H)? ChoCuon;       // vừa cuộn, khung hình sau mới biết chỗ mới của các ô
        private static bool DatDau;
        private static object? OMo;                         // ô vừa mở danh sách xổ hoặc hộp gán phím, đóng lại thì con trỏ về đó
        private static (object O, TextBox Chu)? DangGo;

        public static void Noi(IModHelper giup, IMonitor nhatKy)
        {
            (Giup, NhatKy) = (giup, nhatKy);
            giup.Events.GameLoop.UpdateTicked += (_, _) => An(MoiKhung);
            giup.Events.Input.ButtonPressed += (_, e) => An(() => Bam(e.Button));
        }

        private static void An(Action viec)
        {
            if (Loi >= 5) return;
            try { viec(); }
            catch (Exception e)
            {
                NhatKy.Log("Lỗi khi điều khiển màn cấu hình mod bằng tay cầm: " + e, LogLevel.Warn);
                if (++Loi == 5) NhatKy.Log("Lỗi 5 lần nên tắt phần này tới lần mở game sau.", LogLevel.Warn);
            }
        }

        // ---- đọc GMCM ----
        private static object? Doc(object o, string ten)
        {
            for (Type? t = o.GetType(); t != null; t = t.BaseType)
            {
                if (t.GetField(ten, Moi | BindingFlags.DeclaredOnly) is { } f) return f.GetValue(o);
                if (t.GetProperty(ten, Moi | BindingFlags.DeclaredOnly) is { } p) return p.GetValue(o);
            }
            throw new MissingMemberException(o.GetType().FullName, ten);
        }
        private static void Ghi(object o, string ten, object? v)
        {
            for (Type? t = o.GetType(); t != null; t = t.BaseType)
            {
                if (t.GetField(ten, Moi | BindingFlags.DeclaredOnly) is { } f) { f.SetValue(o, v); return; }
                if (t.GetProperty(ten, Moi | BindingFlags.DeclaredOnly) is { CanWrite: true } p) { p.SetValue(o, v); return; }
            }
            throw new MissingMemberException(o.GetType().FullName, ten);
        }
        private static object? Goi(object o, string ten, params object?[] doi) => (AccessTools.Method(o.GetType(), ten) ?? throw new MissingMethodException(o.GetType().FullName, ten)).Invoke(o, doi);
        private static bool La(object o, string ten)
        {
            for (Type? t = o.GetType(); t != null; t = t.BaseType) if (t.Name == ten) return true;
            return false;
        }
        private static Rectangle Khung(object o) => (Rectangle)Doc(o, "Bounds")!;
        private static void Bao(object o) => (Doc(o, "Callback") as Delegate)?.DynamicInvoke(o);

        private static bool LaCauHinh(IClickableMenu? m) => m?.GetType().FullName == Lop + "SpecificModConfigMenu";
        private static bool LaDanhSach(IClickableMenu? m) => m?.GetType().FullName == Lop + "ModConfigMenu";

        private static IClickableMenu? DangMo()
        {
            if (Game1.activeClickableMenu is TitleMenu) return TitleMenu.subMenu;
            IClickableMenu? m = Game1.activeClickableMenu;
            while (m?.GetChildMenu() is { } con) m = con;
            return m;
        }

        /// <summary>Con trỏ ở màn hình chính chỉ đi được khi biển tên chưa vào chỗ; GMCM cũng dùng cách này cho màn danh sách của nó.</summary>
        private static void KhoaConTro(bool khoa)
        {
            if (Game1.activeClickableMenu is TitleMenu t) Giup.Reflection.GetField<bool>(t, "titleInPosition").SetValue(khoa);
        }

        /// <summary>Các ô bấm được đang hiện. Chữ tên mục chỉ tính khi có giải thích, để rê sang đọc.</summary>
        private static List<object> CacO(IClickableMenu m)
        {
            var ra = new List<object>();
            object bang = Doc(m, "Table")!;
            foreach (object o in (Array)Doc(Doc(m, "Ui")!, "Children")!)
                if (o != bang && !AnRoi(o) && BamDuoc(o)) ra.Add(o);
            Rectangle k = Khung(bang);
            foreach (object o in (Array)Doc(bang, "Children")!)
            {
                if (La(o, "Scrollbar") || AnRoi(o) || !(BamDuoc(o) || CoGiaiThich(m, o))) continue;
                Rectangle r = Khung(o);
                if (r.Top >= k.Top - 8 && r.Bottom <= k.Bottom + 28) ra.Add(o);
            }
            return ra;
        }
        private static bool AnRoi(object o) => (bool)Goi(o, "IsHidden", false)!;
        private static bool BamDuoc(object o) => La(o, "Label") ? Doc(o, "Callback") != null : !La(o, "Image") && !La(o, "Table");
        private static bool CoGiaiThich(IClickableMenu m, object o) => LaCauHinh(m) && La(o, "Label") && Doc(o, "UserData") is string { Length: > 0 };

        private static object? DropDangMo(IClickableMenu m) =>
            ((Array)Doc(Doc(m, "Table")!, "Children")!).Cast<object>().FirstOrDefault(o => La(o, "Dropdown") && (bool)Doc(o, "Dropped")!);

        private static Point ConTro => new(Game1.getMouseX(true), Game1.getMouseY(true));
        private static void Toi(Rectangle r) => Game1.setMousePosition(r.X + Math.Min(r.Width / 2, 120), r.Center.Y, ui_scale: true);

        // ---- mỗi khung hình ----
        private static void MoiKhung()
        {
            IClickableMenu? nay = DangMo();
            if (nay != Truoc)
            {
                IClickableMenu? cu = Truoc;
                bool chinh = Game1.activeClickableMenu is TitleMenu;
                if (cu is MenuMod && LaCauHinh(nay)) TuMenuMod = true;
                else if (TuMenuMod && LaCauHinh(cu) && LaDanhSach(nay))
                {
                    // xem xong cấu hình thì về menu MOD, không rơi vào danh sách riêng của GMCM
                    TuMenuMod = false;
                    KhoaConTro(true);
                    IClickableMenu ve = Mod.MenuMoi();
                    if (chinh) TitleMenu.subMenu = ve; else Game1.activeClickableMenu = ve;
                    nay = ve;
                }
                else if (!LaCauHinh(nay)) TuMenuMod = false;
                if (LaCauHinh(nay)) KhoaConTro(false);
                else if (LaCauHinh(cu) && !LaDanhSach(nay)) KhoaConTro(true);
                (Truoc, ChoCuon, DangGo, OMo, Giu) = (nay, null, null, null, 0);
                DatDau = LaCauHinh(nay) || LaDanhSach(nay);
            }
            if (!LaCauHinh(nay) && !LaDanhSach(nay)) return;

            if (DangGo is { } g)
            {
                if (Game1.textEntry != null) return;
                string chu = g.Chu.Text.Trim();
                bool dung = La(g.O, "Intbox") ? int.TryParse(chu, out _) : !La(g.O, "Floatbox") || float.TryParse(chu, out _);
                if (dung) { Ghi(g.O, "String", chu); Bao(g.O); }
                else Game1.playSound("cancel");
                g.Chu.Selected = false;
                DangGo = null;
                Toi(Khung(g.O));
            }
            if (!Game1.options.gamepadControls || Game1.textEntry != null) return;
            if (DatDau)
            {
                DatDau = false;
                Rectangle bang = Khung(Doc(nay!, "Table")!);
                if (CacO(nay!).Where(o => BamDuoc(o) && bang.Intersects(Khung(o))).OrderBy(o => Khung(o).Y).FirstOrDefault() is { } dau) Toi(Khung(dau));
            }
            object? mo = DropDangMo(nay!) ?? (LaCauHinh(nay) && Doc(nay!, "ActiveKeybindOverlay") != null ? OMo ?? CacO(nay!).FirstOrDefault(o => Khung(o).Contains(ConTro)) : null);
            if (mo != null) OMo = mo;
            else if (OMo != null) { if (CacO(nay!).Contains(OMo)) Toi(Khung(OMo)); OMo = null; }
            if (ChoCuon is { } c) { ChoCuon = null; SauKhiCuon(nay!, c.O, c.H); }

            // giữ nút hướng thì đi tiếp
            Point? giu = null;
            foreach (var (nut, h) in Huong) if (Giup.Input.IsDown(nut) || Giup.Input.IsSuppressed(nut)) giu = h;
            if (giu is not { } hg) Giu = 0;
            else if (++Giu > 24 && Giu % 5 == 0) Di(nay!, hg);
        }

        // ---- nút bấm ----
        private static void Bam(SButton nut)
        {
            IClickableMenu? m = DangMo();
            if (!LaCauHinh(m) && !LaDanhSach(m) || Game1.textEntry != null || !Game1.options.gamepadControls) return;
            object? gan = LaCauHinh(m) ? Doc(m!, "ActiveKeybindOverlay") : null;
            if (gan != null && Doc(gan, "KeybindEdit") != null) return;     // đang chờ bấm phím để gán, mọi nút là của ô đó
            if (Huong.TryGetValue(nut, out Point h)) { Giup.Input.Suppress(nut); Di(m!, h); }
            else if (nut == SButton.ControllerB)
            {
                if (gan != null) { Giup.Input.Suppress(nut); m!.receiveLeftClick(-9999, -9999); }     // bấm ra ngoài hộp gán phím là đóng và giữ kết quả
                else if (LaDanhSach(m))
                {
                    if (Game1.activeClickableMenu is not TitleMenu) return;     // trong ván thì game tự đóng
                    Giup.Input.Suppress(nut);
                    Game1.playSound("bigDeSelect");
                    TitleMenu.subMenu = null;
                    KhoaConTro(true);
                }
                else
                {
                    Giup.Input.Suppress(nut);
                    if (DropDangMo(m!) is { } mo) DongChon(mo);
                    else Goi(m!, "Cancel");
                }
            }
            else if (nut == SButton.ControllerA && gan == null && DropDangMo(m!) == null && CacO(m!).FirstOrDefault(o => La(o, "Textbox") && Khung(o).Contains(ConTro)) is { } chu)
            {
                Giup.Input.Suppress(nut);
                var hop = new TextBox(Game1.content.Load<Texture2D>("LooseSprites\\textBox"), null, Game1.smallFont, Game1.textColor) { limitWidth = false, Width = 640, Text = (string?)Doc(chu, "String") ?? "" };
                DangGo = (chu, hop);
                hop.Selected = true;        // bàn phím của game tự đóng nếu ô không được chọn
                Game1.showTextEntry(hop);
            }
        }

        private static void DongChon(object o)
        {
            Game1.playSound("drumkit6");
            Ghi(o, "Dropped", false);
            Ghi(Doc(o, "Parent")!, "RenderLast", null);
        }

        private static void Di(IClickableMenu m, Point h)
        {
            if (LaCauHinh(m) && Doc(m, "ActiveKeybindOverlay") is { } gan)
            {
                if (Doc(gan, "KeybindEdit") == null && TrangMod.Gan(((IEnumerable<ClickableTextureComponent>)Doc(gan, "Buttons")!).Select(b => b.bounds), new(ConTro.X, ConTro.Y, 1, 1), h) is { } n) { Toi(n); Game1.playSound("shiny4"); }
                return;
            }
            if (DropDangMo(m) is { } mo) { if (h.Y != 0) ChonDong(mo, h.Y); return; }

            List<object> ds = CacO(m);
            object? nay = ds.Where(o => Khung(o).Contains(ConTro)).OrderBy(o => Khung(o).Width).FirstOrDefault();
            if (h.X != 0 && nay != null && DoiGiaTri(nay, h.X)) return;

            object bang = Doc(m, "Table")!, cuon = Doc(bang, "Scrollbar")!;
            object? ke;
            if (h.Y == 0) ke = Ngang(ds, nay, h);
            else
            {
                // trong bảng thì đi hết các hàng đang hiện, rồi cuộn, hết bảng mới sang hàng nút ở dưới
                bool trongBang = nay == null || Doc(nay, "Parent") == bang;
                ke = trongBang ? HangKe(ds.Where(o => Doc(o, "Parent") == bang), nay, h.Y) : null;
                int dau = (int)Doc(cuon, "TopRow")!;
                if (ke == null && trongBang && (h.Y > 0 ? dau < (int)Doc(cuon, "MaxTopRow")! : dau > 0))
                {
                    Goi(cuon, "ScrollBy", h.Y);
                    ChoCuon = (nay, h);
                    return;
                }
                ke ??= HangKe(ds, nay, h.Y);
            }
            if (ke != null) { Toi(Khung(ke)); Game1.playSound("shiny4"); }
        }

        private static Rectangle Tu(object? nay) => nay != null ? Khung(nay) : new Rectangle(ConTro.X, ConTro.Y, 1, 1);

        private static object? Ngang(List<object> ds, object? nay, Point h) => TrangMod.Gan(ds.Select(Khung), Tu(nay), h) is { } r ? ds.First(o => Khung(o) == r) : null;

        /// <summary>Hàng kế tiếp theo chiều dọc, trong hàng đó lấy ô gần thẳng cột nhất.</summary>
        private static object? HangKe(IEnumerable<object> ds, object? nay, int huong)
        {
            Rectangle tu = Tu(nay);
            bool docChu = nay != null && !BamDuoc(nay);      // đang rê trên tên mục để đọc giải thích thì đi tiếp theo cột tên
            var phia = ds.Where(o => o != nay && (docChu || BamDuoc(o))).Select(o => (O: o, Xa: (Khung(o).Center.Y - tu.Center.Y) * huong)).Where(x => x.Xa > 16).ToList();
            if (phia.Count == 0) return null;
            int gan = phia.Min(x => x.Xa);
            return phia.Where(x => x.Xa <= gan + 16).OrderBy(x => Math.Abs(Khung(x.O).X - tu.X)).First().O;
        }

        private static void SauKhiCuon(IClickableMenu m, object? cu, Point h)
        {
            object bang = Doc(m, "Table")!;
            List<object> ds = CacO(m);
            if (cu == null) return;
            if (HangKe(ds.Where(o => Doc(o, "Parent") == bang), cu, h.Y) is { } ke) { Toi(Khung(ke)); Game1.playSound("shiny4"); }
            else if (ds.Contains(cu)) Toi(Khung(cu));
        }

        /// <summary>Trái phải trên thanh trượt và ô chọn là đổi giá trị. Trả về false nếu ô này không có gì để đổi.</summary>
        private static bool DoiGiaTri(object o, int huong)
        {
            if (La(o, "Dropdown"))
            {
                int moi = Math.Clamp((int)Doc(o, "ActiveChoice")! + huong, 0, ((string[])Doc(o, "Choices")!).Length - 1);
                if (moi == (int)Doc(o, "ActiveChoice")!) return true;
                Ghi(o, "ActiveChoice", moi);
            }
            else if (La(o, "Slider"))
            {
                object v = Doc(o, "Value")!;
                double dau = Convert.ToDouble(Doc(o, "Minimum")), cuoi = Convert.ToDouble(Doc(o, "Maximum")), nac = Math.Max(Convert.ToDouble(Doc(o, "Interval")), 1e-6);
                nac *= Math.Max(1, Math.Round((cuoi - dau) / nac / 50));       // thanh dài thì mỗi lần bấm đi một phần năm mươi
                double moi = Math.Clamp(Convert.ToDouble(v) + huong * nac, dau, cuoi);
                Ghi(o, "Value", v is int ? (object)(int)Math.Round(moi) : (float)Math.Round(moi, 5));
            }
            else return false;
            Game1.playSound("shwip");
            Bao(o);
            return true;
        }

        /// <summary>Danh sách của ô chọn đang xổ: con trỏ nhảy từng dòng, hết khung thì danh sách trôi.</summary>
        private static void ChonDong(object o, int huong)
        {
            int soMuc = ((string[])Doc(o, "Choices")!).Length, hien = (int)Doc(o, "MaxValuesAtOnce")!, cao = (int)Doc(o, "Height")!;
            int chon = Math.Clamp((int)Doc(o, "ActiveChoice")! + huong, 0, soMuc - 1);
            int dau = Math.Clamp((int)Doc(o, "ActivePosition")!, Math.Max(0, chon - hien + 1), chon);
            Ghi(o, "ActivePosition", dau);
            Rectangle r = Khung(o);
            int dinh = Math.Min(r.Y, Game1.uiViewport.Height - Math.Min(hien, soMuc - dau) * cao);
            Game1.setMousePosition(r.X + 40, dinh + (chon - dau) * cao + cao / 2, ui_scale: true);
            Game1.playSound("shiny4");
        }
    }
}

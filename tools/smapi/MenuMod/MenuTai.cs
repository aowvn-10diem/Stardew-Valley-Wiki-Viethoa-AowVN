#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using AowVN.KhoMod;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;

namespace AowVN.MenuMod
{
    /// <summary>Những gì màn Tải mod cần từ mod chính.</summary>
    internal sealed class MoiTruongTai
    {
        public Kho Kho = null!;
        public string Mods = "", Tam = "", Smapi = "";
        public Func<Dictionary<string, DaCai>> Quet = null!;
        public Action<DaCai> BatLai = null!;
        public Action<(string Tu, string Den)[]> GhiCho = null!;
        public Action<string> NhatKy = null!;
    }

    /// <summary>Ô tìm. Dán chữ thì thay cả ô thay vì nối vào chữ đang có, và nhớ là chữ vừa dán để mở luôn mod ở link.</summary>
    internal sealed class OTimMod : TextBox
    {
        private const int DaiNhat = 300;
        public bool VuaDan;

        private readonly string Goi;

        /// <param name="goi">Chữ mờ hiện khi ô còn trống.</param>
        public OTimMod(string goi) : base(Game1.content.Load<Texture2D>("LooseSprites\\textBox"), null, Game1.smallFont, Game1.textColor)
        {
            this.limitWidth = false;
            this.textLimit = DaiNhat;
            this.TitleText = this.Goi = goi;
            this.OnEnterPressed += _ => this.VuaDan = true;     // Enter, hoặc bấm xong ở bàn phím iOS
        }

        public Rectangle Khung => new(this.X, this.Y, this.Width, 48);

        public void Chon()
        {
            this.Selected = true;
            Game1.keyboardDispatcher.Subscriber = this;
        }

        /// <summary>Người chơi bấm vào ô. Điện thoại thì mở luôn bàn phím (iOS: vỏ app thấy ô được chọn là tự mở).</summary>
        public void Cham()
        {
            this.Chon();
#if ANDROID
            this.Update();
#endif
        }

        public void Bo()
        {
            this.Selected = false;
            if (Game1.keyboardDispatcher.Subscriber == this)
                Game1.keyboardDispatcher.Subscriber = null;
        }

        public override void RecieveTextInput(string text)
        {
            if (this.Selected) this.Dan(text);
        }

        public void Dan(string text)
        {
            // phông của game thiếu nhiều ký tự, gặp ký tự lạ là văng lúc vẽ
            text = string.Concat(LienKet.Gon(text).Trim().Where(c => !char.IsControl(c) && Game1.smallFont.Characters.Contains(c)));
            if (text == "") return;
            this.VuaDan = true;
            this.Text = text.Length > DaiNhat ? text[..DaiNhat] : text;
        }

        public override void Draw(SpriteBatch b, bool drawShadow = true)
        {
            // bản gốc quên trừ hai lề, chữ dài lòi ra ngoài khung: chỉ vẽ phần cuối vừa khung
            string du = this.Text, vua = du;
            while (vua != "" && Game1.smallFont.MeasureString(vua).X > this.Width - 40) vua = vua[1..];
            if (vua.Length < du.Length) this.Text = vua;
            base.Draw(b, drawShadow);
            if (du == "") b.DrawString(Game1.smallFont, this.Goi, new Vector2(this.X + 22, this.Y + 10), Game1.textColor * 0.45f);
            if (vua.Length < du.Length && this.Text == vua) this.Text = du;
        }
#if ANDROID
        protected override void ShowAndroidKeyboard()
        {
            // như bản gốc, thêm VuaDan: chữ nhận từ hộp gõ của máy luôn là chữ đã gõ hoặc dán xong
            KeyboardInput.Show("Tìm mod", this.Goi, this.Text).ContinueWith(s =>
            {
                if (s.Status == TaskStatus.RanToCompletion && s.Result != null) { this.VuaDan = true; this.Text = s.Result; }
            });
            this.Selected = false;
        }
#endif
    }

    /// <summary>Tìm mod trong kho AowVN, xem mod đó kéo theo những gì, rồi tải và cài cả bộ.</summary>
    internal sealed class MenuTai : IClickableMenu
    {
        private const int CaoDong = 84;
#if ANDROID
        private const int Le = 260, CoMui = 88;
#else
        private const int Le = 160, CoMui = 44;
#endif
        private readonly MoiTruongTai Mt;
        private readonly Action QuayLai;
        private readonly OTimMod OTim;
        private readonly ClickableTextureComponent Len, Xuong;
        private readonly int SoDong;
        private int Dau;
        private string Nhac = "Đang tải danh sách mod...";

        // màn tìm
        private volatile List<MucTim>? TatCa;
        private List<MucTim> KetQua = new();
        private string DaTim = "\0";
        private volatile Tuple<string, List<MucTim>, bool>? TuLink;     // chữ đã tra, mod tìm được, có mở luôn không
        private volatile string? ChoDan;                                 // chữ lấy từ bộ nhớ tạm, chờ đưa vào ô tìm
#if ANDROID
        private const bool LaAndroid = true;
#else
        private const bool LaAndroid = false;
#endif

        // màn cài
        private volatile KeHoach? Bo;
        private volatile bool DangTinh;
        private string TenBo = "", KBo = "";
        private CancellationTokenSource? Dung;
        private BuocTai? DaMo;      // bước vừa mở trang, để mỗi trang chỉ tự mở một lần

        public MenuTai(MoiTruongTai mt, Action quayLai)
            : base(0, 0, 0, 0, showUpperRightCloseButton: false)
        {
            this.Mt = mt;
            this.QuayLai = quayLai;
            this.width = Math.Min(1000, Game1.uiViewport.Width - Le);
            this.height = Math.Min(700, Game1.uiViewport.Height - 64);
            this.xPositionOnScreen = (Game1.uiViewport.Width - this.width) / 2;
            this.yPositionOnScreen = (Game1.uiViewport.Height - this.height) / 2;
            this.SoDong = Math.Max(1, (this.height - 200) / CaoDong);
            int x = this.xPositionOnScreen + this.width + 8;
            float co = CoMui / 11f;
            this.upperRightCloseButton = new ClickableTextureComponent(new Rectangle(x - 36, this.yPositionOnScreen - 16, (int)(12 * co), (int)(12 * co)), Game1.mouseCursors, new Rectangle(337, 494, 12, 12), co);
            this.Len = new ClickableTextureComponent(new Rectangle(x, this.yPositionOnScreen + 100, CoMui, (int)(12 * co)), Game1.mouseCursors, new Rectangle(421, 459, 11, 12), co);
            this.Xuong = new ClickableTextureComponent(new Rectangle(x, YXuong(this, CoMui), CoMui, (int)(12 * co)), Game1.mouseCursors, new Rectangle(421, 472, 11, 12), co);
            this.OTim = new OTimMod("Gõ tên mod hoặc dán link") { X = this.xPositionOnScreen + 250, Y = this.yPositionOnScreen + 32, Width = this.width - 300 - 132 };
#if !ANDROID && !IOS
            this.OTim.Chon();
#endif
            Task.Run(async () =>
            {
                try { this.TatCa = await mt.Kho.MucLuc(); this.Nhac = ""; }
                catch (Exception e) { mt.NhatKy("Không tải được kho mod: " + e); this.Nhac = "Không vào được kho mod. Hãy kiểm tra mạng rồi mở lại màn này."; }
            });
        }

        private Rectangle Dong(int i) => new(this.xPositionOnScreen + 32, this.yPositionOnScreen + 104 + i * CaoDong, this.width - 64, CaoDong - 8);
        private static Rectangle NutDong(Rectangle r) => new(r.Right - 170, r.Y + 8, 156, r.Height - 16);
        private Rectangle NutChinh => new(PhaiNut(this) - 230, this.yPositionOnScreen + this.height - 88, 230, 64);
        private Rectangle NutDan => new(this.OTim.X + this.OTim.Width + 12, this.OTim.Y - 6, 132, 60);
        private Rectangle NutLui => new(this.NutChinh.X - 12 - 200, this.NutChinh.Y, 200, 64);
        /// <summary>Mép phải của hàng nút dưới. Ở màn hình chính phải chừa chỗ cho nút QUAY LẠI mà game luôn vẽ đè lên góc phải.</summary>
        internal static int PhaiNut(IClickableMenu m)
        {
            int p = m.xPositionOnScreen + m.width - 32;
            return Game1.activeClickableMenu is TitleMenu ? Math.Min(p, Game1.uiViewport.Width - 260) : p;
        }
        /// <summary>Nút cuộn xuống cũng phải tránh nút QUAY LẠI đó.</summary>
        internal static int YXuong(IClickableMenu m, int coMui)
        {
            int y = m.yPositionOnScreen + m.height - 14 * coMui / 11 - 54;
            return Game1.activeClickableMenu is TitleMenu ? Math.Min(y, Game1.uiViewport.Height - 130 - coMui) : y;
        }
        private int SoMuc => this.Bo?.Buoc.Length ?? this.KetQua.Count;

        private void Cuon(int n)
        {
            int moi = Math.Clamp(this.Dau + n, 0, Math.Max(0, this.SoMuc - this.SoDong));
            if (moi == this.Dau) return;
            this.Dau = moi;
            Game1.playSound("shiny4");
        }

        public override void receiveScrollWheelAction(int direction) => this.Cuon(direction > 0 ? -1 : 1);

        public override void receiveKeyPress(Keys key)
        {
            // đang gõ chữ thì phím tắt đóng menu (E) là chữ, chỉ Esc mới lùi
            if (key == Keys.Escape) this.Lui();
        }

        public override void update(GameTime time)
        {
            base.update(time);
            if (this.ChoDan is { } dan)
            {
                this.ChoDan = null;
                if (this.Bo == null) this.OTim.Dan(dan);
            }
            if (this.Bo == null && this.TatCa is { } ds && (this.OTim.Text != this.DaTim || this.OTim.VuaDan))
            {
                bool vuaDan = this.OTim.VuaDan;
                this.OTim.VuaDan = false;
                this.DaTim = this.OTim.Text;
                this.Nhac = "";
                this.Dau = 0;
                if (LienKet.Doc(this.DaTim) is { } khoa) this.TimTheoLink(ds, khoa, vuaDan);
                else this.KetQua = Kho.Tim(ds, this.DaTim, LaAndroid);
            }
            if (this.TuLink is { } kq)
            {
                this.TuLink = null;
                if (this.Bo == null && kq.Item1 == this.DaTim)
                {
                    this.KetQua = kq.Item2;
                    this.Nhac = kq.Item2.Count switch
                    {
                        0 => "Kho chưa có mod ở link này.",
                        1 => kq.Item2[0].Xau(LaAndroid) ? "Bấm Xem nếu vẫn cài." : "",
                        _ => $"Link này có {kq.Item2.Count} mod, chọn một.",
                    };
                    if (kq.Item3 && kq.Item2.Count == 1 && !kq.Item2[0].Xau(LaAndroid) && !this.DangTinh) this.LenKeHoach(kq.Item2[0]);
                }
            }
            // mở lần lượt từng trang phải tự bấm: nhận xong tệp này mới mở trang kế
            if (this.Dung != null && this.Bo is { } bo && !bo.Buoc.Any(b => b.TrangThai == TrangThai.DangLam || (b.Cach == CachTai.TuDong && b.TrangThai == TrangThai.Cho)))
            {
                BuocTai? ke = bo.Buoc.FirstOrDefault(b => b.Cach == CachTai.BamTay && b.TrangThai == TrangThai.Cho);
                if (ke != null && ke != this.DaMo)
                    this.MoTrang(ke);
            }
        }

        public override void receiveLeftClick(int x, int y, bool playSound = true)
        {
            if (this.upperRightCloseButton.containsPoint(x, y)) { this.Dong(); return; }
            if (this.Len.containsPoint(x, y)) { this.Cuon(-1); return; }
            if (this.Xuong.containsPoint(x, y)) { this.Cuon(1); return; }
            if (this.NutLui.Contains(x, y)) { this.Lui(); return; }
            KeHoach? bo = this.Bo;
            if (bo == null && this.NutDan.Contains(x, y))
            {
                Game1.playSound("smallSelect");
                this.LayBoNhoTam();
                return;
            }
            if (bo == null && this.OTim.Khung.Contains(x, y)) { this.OTim.Cham(); return; }
            if (bo != null && this.ChuNutChinh(bo) != null && this.NutChinh.Contains(x, y))
            {
                Game1.playSound("bigSelect");
                this.BatDau(bo);
                return;
            }
            for (int i = 0; i < this.SoDong && this.Dau + i < this.SoMuc; i++)
            {
                if (!this.Dong(i).Contains(x, y))
                    continue;
                if (bo == null)
                {
                    if (!this.DangTinh) this.LenKeHoach(this.KetQua[this.Dau + i]);
                }
                else if (this.Dung != null && bo.Buoc[this.Dau + i] is { Cach: CachTai.BamTay, TrangThai: TrangThai.Cho } b && NutDong(this.Dong(i)).Contains(x, y))
                    this.MoTrang(b);
                return;
            }
        }

        /// <param name="mo">Link vừa dán xong thì mở luôn mod. Đang gõ tay từng số thì không, vì số dở dang có thể trúng mod khác.</param>
        private void TimTheoLink(List<MucTim> ds, string khoa, bool mo)
        {
            this.KetQua = new();
            if (khoa == "")
            {
                this.Nhac = "Không phải link mod game này.";
                return;
            }
            string chu = this.DaTim;
            this.Nhac = "Đang tìm mod ở link này...";
            Task.Run(async () =>
            {
                try { this.TuLink = Tuple.Create(chu, await LienKet.Tim(this.Mt.Kho, ds, khoa, LaAndroid), mo); }
                catch (Exception e)
                {
                    this.Mt.NhatKy("Không tra được link: " + e);
                    if (this.DaTim == chu) this.Nhac = "Không vào được kho mod. Hãy kiểm tra mạng rồi dán lại.";
                }
            });
        }

        /// <summary>Lấy chữ trong bộ nhớ tạm của máy. Kết quả vào ô tìm ở lần cập nhật kế tiếp.</summary>
        private void LayBoNhoTam()
        {
            try
            {
#if ANDROID
                global::Android.App.Activity? a = Microsoft.Xna.Framework.Game.Activity;
                a?.RunOnUiThread(() =>
                {
                    try
                    {
                        var b = a.GetSystemService(global::Android.Content.Context.ClipboardService) as global::Android.Content.ClipboardManager;
                        this.NhanDan(b?.PrimaryClip is { ItemCount: > 0 } c ? c.GetItemAt(0)?.CoerceToText(a) : null);
                    }
                    catch (Exception e) { this.Mt.NhatKy("Không đọc được bộ nhớ tạm: " + e.Message); this.NhanDan(null); }
                });
#elif IOS
                this.NhanDan(CauIos.BoNhoTam());
#else
                string s = "";
                DesktopClipboard.GetText(ref s);
                this.NhanDan(s);
#endif
            }
            catch (Exception e) { this.Mt.NhatKy("Không đọc được bộ nhớ tạm: " + e.Message); this.NhanDan(null); }
        }

        private void NhanDan(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) this.Nhac = "Chưa sao chép link nào.";
            else this.ChoDan = s;
        }

        private void LenKeHoach(MucTim m)
        {
            Game1.playSound("smallSelect");
            this.OTim.Selected = false;
            this.DangTinh = true;
            this.Nhac = "Đang xem " + m.Ten + " cần những mod nào...";
            Task.Run(async () =>
            {
                try
                {
                    string? ma = await this.Mt.Kho.MaCuaTrang(m.K);
                    if (string.IsNullOrEmpty(ma)) { this.Nhac = "Trang này không có mod SMAPI để cài."; return; }
                    var bo = new KeHoach(this.Mt.Kho.Tra, this.Mt.Quet, this.Mt.Smapi);
                    await bo.Chon(ma);
                    if (bo.Buoc.Length == 0) { this.Nhac = "Mod này đã cài đủ, bản mới nhất."; return; }
                    (this.TenBo, this.KBo, this.Dau, this.DaMo, this.Nhac) = (m.TenVi != "" ? m.TenVi : m.Ten, m.K, 0, null, "");
                    this.Bo = bo;
                }
                catch (Exception e)
                {
                    this.Mt.NhatKy("Không lên được danh sách tải: " + e);
                    this.Nhac = "Không vào được kho mod. Hãy kiểm tra mạng rồi bấm lại.";
                }
                finally { this.DangTinh = false; }
            });
        }

        private void BatDau(KeHoach bo)
        {
            var dung = new CancellationTokenSource();
            this.Dung = dung;
#if ANDROID
            string? taiVe = null;       // Android không cho game đọc thư mục Tải về, nhận qua nút Thêm mod
            const bool doiNgay = true;
#elif IOS
            string? taiVe = CauIos.TaiLieu;     // chỉ đọc được thư mục của chính game; cài bằng Mod Garden thì cũng nhận ra
            const bool doiNgay = true;
#else
            string? taiVe = ThuMucTaiVe();
            const bool doiNgay = false;
#endif
            var tho = new ThoTai(this.Mt.Kho, bo, this.Mt.Mods, this.Mt.Tam, taiVe, this.Mt.Smapi, doiNgay, GoiNenKhac.Mo)
            {
                Quet = this.Mt.Quet, BatLai = this.Mt.BatLai, GhiCho = this.Mt.GhiCho, NhatKy = this.Mt.NhatKy,
            };
            Task.Run(async () =>
            {
                try { await tho.Chay(dung.Token); }
                catch (Exception e) { this.Mt.NhatKy("Tải mod dừng vì lỗi: " + e); this.Nhac = "Có lỗi khi cài, xem nhật ký SMAPI."; }
            });
        }

        /// <summary>Chỉ mở trang của các trang mod quen thuộc, không mở địa chỉ lạ từ dữ liệu.</summary>
        private void MoTrang(BuocTai b)
        {
            this.DaMo = b;
            if (!Uri.TryCreate(b.TrangTai, UriKind.Absolute, out Uri? u) || u.Scheme != "https" || !new[] { "www.nexusmods.com", "www.curseforge.com", "www.moddrop.com", "moddrop.com", "github.com" }.Contains(u.Host))
            {
                b.Loi = "Không mở được trang tải của mod này.";
                return;
            }
            Game1.playSound("bigSelect");
            try
            {
#if ANDROID
                var i = new global::Android.Content.Intent(global::Android.Content.Intent.ActionView, global::Android.Net.Uri.Parse(u.AbsoluteUri));
                i.AddFlags(global::Android.Content.ActivityFlags.NewTask);
                global::Android.App.Application.Context.StartActivity(i);
#elif IOS
                CauIos.MoTrang(u.AbsoluteUri);
#else
                Process.Start(new ProcessStartInfo(u.AbsoluteUri) { UseShellExecute = true })?.Dispose();
#endif
            }
            catch (Exception e)
            {
                this.Mt.NhatKy("Không mở được trình duyệt: " + e.Message);
                b.Loi = "Không mở được trình duyệt. Địa chỉ: " + u.AbsoluteUri;
            }
        }

#if !ANDROID && !IOS
        private static string? ThuMucTaiVe()
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                try
                {
                    // người chơi có thể đã dời thư mục Tải về sang ổ khác
                    SHGetKnownFolderPath(new Guid("374DE290-123F-4565-9164-39C4925E467B"), 0, IntPtr.Zero, out IntPtr p);
                    string? s = Marshal.PtrToStringUni(p);
                    Marshal.FreeCoTaskMem(p);
                    if (Directory.Exists(s)) return s;
                }
                catch { }
            string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            return Directory.Exists(d) ? d : null;
        }

        [DllImport("shell32.dll")]
        private static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, uint co, IntPtr ai, out IntPtr duong);
#endif

        private void Lui()
        {
            Game1.playSound("bigDeSelect");
            if (this.Bo == null)
            {
                this.Tat();
                this.QuayLai();
                return;
            }
            this.Dung?.Cancel();
            this.Dung = null;
            this.Bo = null;
            this.Dau = 0;
            this.Nhac = "";
        }

        private void Tat()
        {
            this.Dung?.Cancel();
            this.OTim.Bo();
        }

        private void Dong()
        {
            this.Tat();
            Game1.playSound("bigDeSelect");
            if (Game1.activeClickableMenu is TitleMenu) TitleMenu.subMenu = null;
            else Game1.exitActiveMenu();
        }

        private string? ChuNutChinh(KeHoach bo) => this.Dung == null && bo.Buoc.Any(b => b.TrangThai == TrangThai.Cho) ? "Tải và cài" : null;

        public override void draw(SpriteBatch b)
        {
            b.Draw(Game1.fadeToBlackRect, new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height), Color.Black * 0.5f);
            drawTextureBox(b, this.xPositionOnScreen, this.yPositionOnScreen, this.width, this.height, Color.White);
            string nhac;
            if (this.Bo is { } bo) nhac = this.VeKeHoach(b, bo);
            else nhac = this.VeTim(b);
            VeNut(b, this.NutLui, this.Bo == null ? "Mod đã cài" : "Tìm mod khác");
            b.DrawString(Game1.smallFont, Cat(this.Nhac != "" ? this.Nhac : nhac, this.NutLui.X - this.xPositionOnScreen - 56), new Vector2(this.xPositionOnScreen + 40, this.yPositionOnScreen + this.height - 68), Game1.textColor);
            if (this.Dau > 0) this.Len.draw(b);
            if (this.Dau + this.SoDong < this.SoMuc) this.Xuong.draw(b);
            this.upperRightCloseButton.draw(b);
            this.drawMouse(b);
        }

        private string VeTim(SpriteBatch b)
        {
            Utility.drawTextWithShadow(b, "Tải mod", Game1.dialogueFont, new Vector2(this.xPositionOnScreen + 40, this.yPositionOnScreen + 32), Game1.textColor);
            this.OTim.Draw(b, false);
            VeNut(b, this.NutDan, "Dán link");
            for (int i = 0; i < this.SoDong && this.Dau + i < this.KetQua.Count; i++)
            {
                MucTim m = this.KetQua[this.Dau + i];
                Rectangle r = this.VeDong(b, i);
                string ten = m.TenVi != "" && !m.TenVi.Equals(m.Ten, StringComparison.OrdinalIgnoreCase) ? $"{m.TenVi} ({m.Ten})" : m.Ten;
                b.DrawString(Game1.smallFont, Cat(ten, r.Width - 200), new Vector2(r.X + 12, r.Y + 8), Game1.textColor);
#if ANDROID
                string may = m.Android switch { "chua_duoc" => "Chưa chạy trên Android. ", "xnb" => "Thay tệp game, ghi đè bản Việt hóa. ", "can_thu" => "Chưa ai thử trên Android. ", _ => "" };
#else
                string may = m.Pc switch { "loi" => "Đang lỗi trên bản game mới. ", "xnb" => "Thay tệp game, ghi đè bản Việt hóa. ", "cu" => "Mod cũ, có thể không chạy. ", "bo" or "thay_the" => "Tác giả đã ngừng, nên tìm mod khác. ", _ => "" };
#endif
                string phu = may + (m.AowVN ? "AowVN việt hóa. " : "") + (m.MoTaVi != "" ? m.MoTaVi : (m.TacGia != "" ? "Tác giả " + m.TacGia : "") + (m.BanDich > 0 && !m.AowVN ? ", có bản dịch tiếng Việt" : ""));
                b.DrawString(Game1.smallFont, Cat(phu, r.Width - 200), new Vector2(r.X + 12, r.Y + 40), may != "" ? Color.DarkRed : m.AowVN ? Color.DarkGreen : Game1.textColor * 0.7f);
                VeNut(b, NutDong(r), "Xem");
            }
            return this.TatCa == null ? "" : this.KetQua.Count == 0 ? "Không có mod nào khớp." : this.DaTim.Trim() == "" ? "Mod có tiếng Việt" : this.KetQua.Count >= 300 ? "Hơn 300 mod khớp, gõ thêm để lọc." : $"{this.KetQua.Count} mod khớp";
        }

        private string VeKeHoach(SpriteBatch b, KeHoach bo)
        {
            BuocTai[] ds = bo.Buoc;
            Utility.drawTextWithShadow(b, CatTo("Cài " + this.TenBo, this.width - 80), Game1.dialogueFont, new Vector2(this.xPositionOnScreen + 40, this.yPositionOnScreen + 32), Game1.textColor);
            for (int i = 0; i < this.SoDong && this.Dau + i < ds.Length; i++)
            {
                BuocTai x = ds[this.Dau + i];
                Rectangle r = this.VeDong(b, i);
                TrangThai t = x.TrangThai;
                // ô vuông: trống là chưa xong, dấu tích là xong, giống danh sách mod
                b.Draw(Game1.mouseCursors, new Vector2(r.X + 12, r.Y + 20), new Rectangle(t == TrangThai.Xong ? 236 : 227, 425, 9, 9), Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, 1f);
                bool nut = this.Dung != null && x.Cach == CachTai.BamTay && t == TrangThai.Cho;
                int rong = r.Width - (nut ? 260 : 90);
                b.DrawString(Game1.smallFont, Cat($"{x.Ten} {x.Tep?.Ban ?? x.CoSan?.Ban}", rong), new Vector2(r.X + 68, r.Y + 8), Game1.textColor);
                string phu = x.Loi != "" ? x.Loi : t switch
                {
                    TrangThai.Xong => "Đã xong",
                    TrangThai.DangLam => x.Cach == CachTai.TuDong ? $"Đang tải {x.TienDo:P0}" : "Đang cài",
                    _ => x.Cach switch
                    {
                        CachTai.TuDong => "Game tự tải",
                        CachTai.BatLai => "Đã có, sẽ bật lại",
                        CachTai.VietHoa => "Đã có, thêm bản việt hóa của AowVN",
                        _ when this.Dung != null && x != this.DaMo => "Chờ tới lượt",
#if ANDROID
                        _ when this.Dung != null => "Bấm tải ở trang vừa mở, rồi vào Thêm mod chọn tệp đó",
#elif IOS
                        _ when this.Dung != null => "Tải xong thì chạm 3 ngón 2 lần, vào Cài đặt chọn tệp đó",
#else
                        _ when this.Dung != null => "Bấm tải ở trang vừa mở, game tự cài khi tải xong",
#endif
                        _ => "Tải ở " + TenTrang(x.Tep?.Noi) + ", cần bạn bấm 1 lần",
                    },
                };
                if (x.Muc?.VietHoa != null && x.Cach != CachTai.VietHoa && x.Loi == "" && t is TrangThai.Cho or TrangThai.Xong)
                    phu += ", kèm bản việt hóa AowVN";
                if (x.CanBoi != "" && x.Loi == "" && t == TrangThai.Cho && this.Dung == null)
                    phu += ", vì " + x.CanBoi + " cần";
                b.DrawString(Game1.smallFont, Cat(phu, rong), new Vector2(r.X + 68, r.Y + 40), x.Loi != "" ? Color.DarkRed : t == TrangThai.Xong ? Color.DarkGreen : Game1.textColor * 0.7f);
                if (nut) VeNut(b, NutDong(r), "Mở trang");
            }
            if (this.ChuNutChinh(bo) is { } chu)
                VeNut(b, this.NutChinh, chu);
            int tay = ds.Count(x => x.Cach == CachTai.BamTay), loi = ds.Count(x => x.TrangThai == TrangThai.Loi);
            return bo.Xong ? "Xong. Hãy mở lại game."
                : loi > 0 && ds.All(x => x.TrangThai is TrangThai.Loi or TrangThai.Xong) ? $"Còn {loi} mod chưa cài được."
                : this.Dung != null ? $"Xong {ds.Count(x => x.TrangThai == TrangThai.Xong)}/{ds.Length}"
                : $"{ds.Length} mod" + (tay > 0 ? $", bạn bấm {tay} lần" : ", game tự làm hết") + (loi > 0 ? $", {loi} mod thiếu" : "");
        }

        private static string TenTrang(string? noi) => noi switch { "nexus" => "Nexus", "curseforge" => "CurseForge", "moddrop" => "ModDrop", _ => "trang mod" };

        private Rectangle VeDong(SpriteBatch b, int i)
        {
            Rectangle r = this.Dong(i);
            if (r.Contains(Game1.getMouseX(), Game1.getMouseY()))
                b.Draw(Game1.staminaRect, r, Color.Wheat * 0.6f);
            return r;
        }

        internal static void VeNut(SpriteBatch b, Rectangle c, string chu)
        {
            drawTextureBox(b, Game1.mouseCursors, new Rectangle(432, 439, 9, 9), c.X, c.Y, c.Width, c.Height, Color.White, 4f, false);
            Vector2 co = Game1.smallFont.MeasureString(chu);
            b.DrawString(Game1.smallFont, chu, new Vector2(c.Center.X - co.X / 2, c.Center.Y - co.Y / 2 + 2), Game1.textColor);
        }

        internal static string Cat(string s, int rong) => Cat(Game1.smallFont, s, rong);
        private static string CatTo(string s, int rong) => Cat(Game1.dialogueFont, s, rong);

        private static string Cat(SpriteFont f, string s, int rong)
        {
            // tên mod trên mạng có thể chứa ký tự mà phông của game không có, đo hay vẽ đều văng
            s = string.Concat(s.Replace('\n', ' ').Where(c => f.Characters.Contains(c)));
            if (f.MeasureString(s).X <= rong)
                return s;
            while (s.Length > 1 && f.MeasureString(s + "...").X > rong)
                s = s[..^1];
            return s + "...";
        }
    }
}

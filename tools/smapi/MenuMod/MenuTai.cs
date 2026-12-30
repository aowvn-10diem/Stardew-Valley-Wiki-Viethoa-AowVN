#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
        public TrinhNhan Trinh = null!;
        public string Smapi = "", Mods = "";
        public Func<Dictionary<string, DaCai>> Quet = null!;
        public Action<string> NhatKy = null!;
        /// <summary>Cài một tệp nén hoặc chép một thư mục mod vào game.</summary>
        public Func<string, IReadOnlyDictionary<string, (VietHoa, Newtonsoft.Json.Linq.JObject)>, KetQuaCai> Cai = null!;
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
#else
            if (Game1.options.gamepadControls && !Game1.lastCursorMotionWasMouse) Game1.showTextEntry(this);     // bàn phím trên màn hình của game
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
            if (du == "") b.DrawString(Game1.smallFont, GiaoDien.Cat(this.Goi, this.Width - 28), new Vector2(this.X + 22, this.Y + 10), Game1.textColor * 0.45f);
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
    internal sealed class MenuTai : TrangMod
    {
        private readonly MoiTruongTai Mt;
        private readonly Action QuayLai;
        private readonly OTimMod OTim;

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
        private volatile KeHoach? KhBo;
        private volatile bool DangTinh;
        private string TenBo = "", KBo = "", MaBo = "";
        private volatile bool DaChay;        // đã bấm Tải và cài
        private BuocTai? DaMo;      // bước vừa mở trang, để mỗi trang chỉ tự mở một lần

        public MenuTai(MoiTruongTai mt, Action quayLai)
        {
            this.Mt = mt;
            this.QuayLai = quayLai;
            this.OTim = new OTimMod("Gõ tên mod hoặc dán link");
            this.XepCho();
            this.Nhac = "Đang tải danh sách mod...";
#if !ANDROID && !IOS
            if (!Game1.options.gamepadControls) this.OTim.Chon();
#endif
            Task.Run(async () =>
            {
                try { this.TatCa = await mt.Kho.MucLuc(); this.Nhac = ""; }
                catch (Exception e) { mt.NhatKy("Không tải được kho mod: " + e); this.Nhac = "Không vào được kho mod. Hãy kiểm tra mạng rồi mở lại màn này."; }
            });
        }

        /// <summary>Mở thẳng một bộ đã tính sẵn, dùng khi mod vừa nhập còn thiếu mod nền.</summary>
        public MenuTai MoBo(string ma, KeHoach bo)
        {
            (this.TenBo, this.MaBo) = ("Mod nền còn thiếu", ma);
            this.OTim.Selected = false;
            this.KhBo = bo;
            return this;
        }

        protected override void XepCho()
        {
            base.XepCho();
            if (this.OTim == null) return;      // lớp cha gọi lần đầu khi ô tìm chưa có
            (this.OTim.X, this.OTim.Y, this.OTim.Width) = (this.xPositionOnScreen + 28, this.yPositionOnScreen + 26, this.width - 56 - 160 - this.ChoIcon);
        }

        private Rectangle NutChinh => new(this.PhaiDuoi - 220, this.YDuoi, 220, 60);
        private Rectangle NutLui => new(this.NutChinh.X - 12 - 190 - this.ChoIcon, this.YDuoi, 190 + this.ChoIcon, 60);      // đứng yên một chỗ: dời sang chỗ nút Tải và cài thì bấm đúp là hủy luôn
        private Rectangle NutQuet => new(this.PhaiDuoi - 250 - this.ChoIcon, this.YDuoi, 250 + this.ChoIcon, 60);
        private Rectangle NutDan => new(this.OTim.X + this.OTim.Width + 12, this.OTim.Y - 6, 148 + this.ChoIcon, 60);

        private Rectangle NutTrang(Rectangle r) => NutDong(r, 148 + this.ChoIcon);

        protected override int RongNut => 220 + 12 + 190 + this.ChoIcon;

        protected override string TieuDe => this.KhBo == null ? "Tải mod" : "Cài mod";
        protected override int The => 1;
        protected override int SoMuc => this.KhBo?.Buoc.Length ?? this.KetQua.Count;
        protected override string Trong => this.KhBo != null ? "" : this.Nhac != "" ? this.Nhac : this.TatCa == null ? "" : "Không có mod nào khớp.";
        protected override void MoThe(int i)
        {
            this.Bo();
            if (i == 2) Mod.MoTayCam();
            else if (i == 3) Mod.MoWiki();
#if IOS
            else if (i == 4) Mod.MoCamUng();
#endif
            else this.QuayLai();
        }

        protected override IEnumerable<Rectangle> Diem()
        {
            foreach (Rectangle r in base.Diem()) yield return r;
            if (this.KhBo is not { } bo) { yield return this.OTim.Khung; yield return this.NutDan; yield return this.NutQuet; yield break; }
            yield return this.NutLui;
            if (this.ChuNutChinh(bo) != null) yield return this.NutChinh;
        }
        protected override Rectangle DiemMuc(int i) => NutDong(this.Dong(i), this.KhBo == null ? 112 : 148);

        public override void update(GameTime time)
        {
            base.update(time);
            if (this.ChoDan is { } dan)
            {
                this.ChoDan = null;
                if (this.KhBo == null) this.OTim.Dan(dan);
            }
            if (this.KhBo == null && this.TatCa is { } ds && (this.OTim.Text != this.DaTim || this.OTim.VuaDan))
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
                if (this.KhBo == null && kq.Item1 == this.DaTim)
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
            if (this.DaChay && this.KhBo is { } bo && !bo.Buoc.Any(b => b.TrangThai == TrangThai.DangLam || (b.Cach == CachTai.TuDong && b.TrangThai == TrangThai.Cho)))
            {
                BuocTai? ke = bo.Buoc.FirstOrDefault(b => b.Cach == CachTai.BamTay && b.TrangThai == TrangThai.Cho);
                if (ke != null && ke != this.DaMo)
                    this.MoTrang(ke);
            }
        }

        protected override void Bam(int x, int y)
        {
            KeHoach? bo = this.KhBo;
            if (bo == null)
            {
                if (this.NutDan.Contains(x, y)) { Game1.playSound("smallSelect"); this.LayBoNhoTam(); return; }
                if (this.NutQuet.Contains(x, y)) { Game1.playSound("bigSelect"); this.Bo(); Mod.MoQuet(); return; }
                if (this.OTim.Khung.Contains(x, y)) { this.OTim.Cham(); return; }
            }
            else
            {
                if (this.NutLui.Contains(x, y)) { this.Lui(); return; }
                if (this.ChuNutChinh(bo) != null && this.NutChinh.Contains(x, y)) { Game1.playSound("bigSelect"); this.BatDau(bo); return; }
            }
            int i = this.MucTai(x, y);
            if (i < 0) return;
            if (bo == null)
            {
                if (!this.DangTinh) this.LenKeHoach(this.KetQua[i]);
            }
            else if (this.DaChay && bo.Buoc[i] is { Cach: CachTai.BamTay, TrangThai: TrangThai.Cho } b && this.NutTrang(this.Dong(i - this.Dau)).Contains(x, y))
                this.MoTrang(b);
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
                    KeHoach? dang = this.Mt.Trinh.Dang(ma);      // bộ này đang chạy nền thì xem tiếp
                    KeHoach bo = dang ?? new KeHoach(this.Mt.Kho.Tra, this.Mt.Quet, this.Mt.Smapi);
                    if (dang == null) await bo.Chon(ma);
                    if (bo.Buoc.Length == 0) { this.Nhac = "Mod này đã cài đủ, bản mới nhất."; return; }
                    (this.TenBo, this.KBo, this.MaBo, this.Dau, this.Nhac) = (m.TenVi != "" ? m.TenVi : m.Ten, m.K, ma, 0, "");
                    this.DaMo = dang?.Buoc.FirstOrDefault(b => b.Cach == CachTai.BamTay && b.TrangThai == TrangThai.Cho);     // xem lại thì không tự mở trang lần nữa
                    this.DaChay = dang != null;
                    this.KhBo = bo;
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
            this.DaChay = true;
            this.Mt.Trinh.Them(this.MaBo, this.TenBo, bo);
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
            b.GhiChu = "";
            try
            {
#if ANDROID
                if (QuyenAndroid.Xin(this.Mt.NhatKy))
                {
                    b.GhiChu = "Cho phép truy cập tệp để game tự nhận mod, rồi bấm Mở trang";
                    return;
                }
                var i = new global::Android.Content.Intent(global::Android.Content.Intent.ActionView, global::Android.Net.Uri.Parse(u.AbsoluteUri));
                i.AddFlags(global::Android.Content.ActivityFlags.NewTask);
                global::Android.App.Application.Context.StartActivity(i);
#elif IOS
                CauIos.MoTrang(u.AbsoluteUri);
#else
                if (!MoTrinhDuyet.Mo(u.AbsoluteUri, this.Mt.NhatKy))
                {
                    if (!MoTrinhDuyet.ChepLink(u.AbsoluteUri)) throw new InvalidOperationException("không còn cách nào khác");
                    b.GhiChu = "Đã chép link. Dán vào trình duyệt để tải, game tự cài.";
                }
#endif
            }
            catch (Exception e)
            {
                this.Mt.NhatKy("Không mở được trình duyệt: " + e.Message);
                b.Loi = "Không mở được trình duyệt. Địa chỉ: " + u.AbsoluteUri;
            }
        }

        protected override void Lui()
        {
            Game1.playSound("bigDeSelect");
            if (this.KhBo == null)
            {
                this.Bo();
                this.QuayLai();
                return;
            }
            this.KhBo = null;      // việc tải và chờ tệp vẫn chạy nền
            this.DaChay = false;
            this.Dau = 0;
            this.Nhac = "";
        }

        protected override void Bo()
        {
            this.OTim.Bo();
        }

        private string? ChuNutChinh(KeHoach bo) => !this.DaChay && bo.Buoc.Any(b => b.TrangThai == TrangThai.Cho) ? "Tải và cài" : null;

        protected override void VeTren(SpriteBatch b)
        {
            if (this.KhBo is { } bo)
            {
                Utility.drawTextWithShadow(b, GiaoDien.Cat(Game1.dialogueFont, this.TenBo, this.width - 64), Game1.dialogueFont, new Vector2(this.xPositionOnScreen + 32, this.yPositionOnScreen + 26), Game1.textColor);
                return;
            }
            this.OTim.Draw(b, false);
            GiaoDien.Nut(b, this.NutDan, "Dán link", IconNut.Dan);
        }

        protected override void VeMuc(SpriteBatch b, int i, Rectangle r)
        {
            GiaoDien.O(b, r.X + 12, r.Y + 8);
            if (this.KhBo is { } bo)
            {
                if (i < bo.Buoc.Length) this.VeBuoc(b, bo.Buoc[i], r);
            }
            else if (i < this.KetQua.Count) this.VeMod(b, this.KetQua[i], r);
        }

        /// <summary>Hình món đồ cho từng danh mục của kho mod, số ở Maps/springobjects.</summary>
        private static int Hinh(string danhMuc) => danhMuc switch
        {
            "Bản đồ" => 688, "Địa điểm" => 690, "Chân dung" => 103, "Chế tạo" => 334, "Câu cá" => 145, "Cây trồng" => 24, "Công cụ làm mod" => 787,
            "Công trình" => 388, "Gian lận" => 166, "Giao diện" => 326, "Hình ảnh" => 394, "Lối chơi" => 74, "Lời thoại" => 79, "Mở rộng lớn" => 434,
            "Người chơi" => 773, "Nhân vật" => 458, "Nhân vật mới" => 460, "Nội thất nhà" => 93, "Quần áo" => 428, "Sự kiện" => 893, "Thú cưng, ngựa" => 178,
            "Vật nuôi" => 174, "Vật phẩm" => 72, "Âm thanh" => 464, "Đồ đạc" => 709, _ => 749,
        };

        private static string TenDu(MucTim m) => m.TenVi != "" && !m.TenVi.Equals(m.Ten, StringComparison.OrdinalIgnoreCase) ? $"{m.TenVi} ({m.Ten})" : m.Ten;

        private static string CanhBao(MucTim m) =>
#if ANDROID
            NhanAndroid.ChuTim(m);
#else
            m.Pc switch { "loi" => "Đang lỗi trên bản game mới. ", "xnb" => "Thay tệp game, ghi đè bản Việt hóa. ", "cu" => "Mod cũ, có thể không chạy. ", "bo" or "thay_the" => "Tác giả đã ngừng, nên tìm mod khác. ", _ => "" };
#endif

        private static string MoTa(MucTim m) => CanhBao(m) + (m.AowVN ? "AowVN việt hóa. " : "") + (m.MoTaVi != "" ? m.MoTaVi : (m.TacGia != "" ? "Tác giả " + m.TacGia : "") + (m.BanDich > 0 && !m.AowVN ? ", có bản dịch tiếng Việt" : ""));

        /// <summary>Mô tả dài bị cắt ở hàng thì rê chuột vào xem đủ.</summary>
        protected override (string Ten, string Chu)? ChuThich(int i)
        {
            if (this.KhBo != null || i >= this.KetQua.Count) return null;
            MucTim m = this.KetQua[i];
            int rong = this.RongChu(this.Dong(0));
            return GiaoDien.Cat(TenDu(m), rong).EndsWith("...") || GiaoDien.Cat(MoTa(m), rong).EndsWith("...") ? (TenDu(m), MoTa(m)) : null;
        }

        private int RongChu(Rectangle r) => NutDong(r, 112 + this.ChoIcon / 2).X - r.X - 120;

        private void VeMod(SpriteBatch b, MucTim m, Rectangle r)
        {
            int x = r.X + 104, rong = this.RongChu(r);
            bool tot = LaAndroid && NhanAndroid.Tot(m), xau = !tot && CanhBao(m) != "";
            GiaoDien.Do(b, Hinh(m.DanhMuc), r.X + 16, r.Y + 12, m.Xau(LaAndroid) ? 0.5f : 1f);
            if (m.BacViet > 0) GiaoDien.Sao(b, r.X + 14, r.Y + 54, m.AowVN);
            if (xau) GiaoDien.ChamThan(b, r.X + 72, r.Y + 6);
            GiaoDien.Chu(b, GiaoDien.Cat(TenDu(m), rong), x, r.Y + 14);
            GiaoDien.Chu(b, GiaoDien.Cat(MoTa(m), rong), x, r.Y + 46, xau ? Color.DarkRed : m.AowVN ? Color.DarkGreen : GiaoDien.ChuPhu);
            GiaoDien.Nut(b, NutDong(r, 112 + this.ChoIcon / 2), "Xem", IconNut.Tim);
        }

        private void VeBuoc(SpriteBatch b, BuocTai x, Rectangle r)
        {
            TrangThai t = x.TrangThai;
            bool nut = this.DaChay && x.Cach == CachTai.BamTay && t == TrangThai.Cho, dangTai = t == TrangThai.DangLam && x.Cach == CachTai.TuDong && x.Loi == "";
            int tienDo = Math.Min(300, r.Width / 3), trai = r.X + 104, rong = (nut ? this.NutTrang(r).X : dangTai ? r.Right - 16 - tienDo : r.Right - 52) - trai - 16;
            GiaoDien.Do(b, x.Cach == CachTai.VietHoa ? 79 : 787, r.X + 16, r.Y + 12, t == TrangThai.Cho ? 0.5f : 1f);
            if (x.Loi != "") GiaoDien.ChamThan(b, r.X + 72, r.Y + 6);
            GiaoDien.Chu(b, GiaoDien.Cat($"{x.Ten} {x.Tep?.Ban ?? x.CoSan?.Ban}", rong), trai, r.Y + 14);
            string phu = x.Loi != "" ? x.Loi : t switch
            {
                TrangThai.Xong => "Đã xong",
                TrangThai.DangLam => dangTai ? $"Đang tải {x.TienDo:P0}" : "Đang cài",
                _ => x.Cach switch
                {
                    CachTai.TuDong => "Game tự tải",
                    CachTai.BatLai => "Đã có, sẽ bật lại",
                    CachTai.VietHoa => "Đã có, thêm bản việt hóa của AowVN",
                    _ when this.DaChay && x.GhiChu != "" => x.GhiChu,
                    _ when this.DaChay && x != this.DaMo => "Chờ tới lượt",
#if ANDROID
                    _ when this.DaChay => QuyenAndroid.Co ? "Bấm tải ở trang vừa mở, game tự cài khi tải xong" : "Bấm tải ở trang vừa mở, rồi vào Thêm mod chọn tệp đó",
#elif IOS
                    _ when this.DaChay => "Tải xong, chuyển tệp vào thư mục của game trong app Tệp",
#else
                    _ when this.DaChay => "Bấm tải ở trang vừa mở, game tự cài khi tải xong",
#endif
                    _ => "Tải ở " + TenTrang(x.Tep?.Noi) + ", cần bạn bấm 1 lần",
                },
            };
            if (x.Muc?.VietHoa != null && x.Cach != CachTai.VietHoa && x.Loi == "" && t is TrangThai.Cho or TrangThai.Xong)
                phu += ", kèm bản việt hóa AowVN";
            if (x.CanBoi != "" && x.Loi == "" && t == TrangThai.Cho && !this.DaChay)
                phu += ", vì " + x.CanBoi + " cần";
            GiaoDien.Chu(b, GiaoDien.Cat(phu, rong), trai, r.Y + 46, x.Loi != "" ? Color.DarkRed : t == TrangThai.Xong ? Color.DarkGreen : GiaoDien.ChuPhu);
            if (nut) GiaoDien.Nut(b, this.NutTrang(r), "Mở trang", IconNut.Toi);
            else if (dangTai) GiaoDien.TienDo(b, new Rectangle(r.Right - 16 - tienDo, r.Y + 20, tienDo, 48), x.TienDo);
            else GiaoDien.Tich(b, r.Right - 52, r.Y + 26, t == TrangThai.Xong);
        }

        protected override (string, Color, int) VeDuoi(SpriteBatch b)
        {
            if (this.KhBo is not { } bo)
            {
                string s = this.TatCa == null || this.KetQua.Count == 0 ? "" : this.DaTim.Trim() == "" ? $"{this.KetQua.Count} mod có tiếng Việt. Gõ tên để tìm mod khác." : this.KetQua.Count >= 300 ? "Hơn 300 mod khớp, gõ thêm để lọc." : $"{this.KetQua.Count} mod khớp";
                if (this.DaTim.Trim() == "" && this.Mt.Trinh.DangCho is { Length: > 0 } cho) s = cho.Length == 1 ? $"Đang chờ bạn tải tệp của {cho[0]}." : $"Đang chờ bạn tải tệp của {cho.Length} bộ mod.";
                GiaoDien.Nut(b, this.NutQuet, "Quét mod trên máy", IconNut.Tim);
                return (this.Nhac != "" && this.KetQua.Count > 0 ? this.Nhac : s, Game1.textColor, this.NutQuet.X);
            }
            BuocTai[] ds = bo.Buoc;
            GiaoDien.Nut(b, this.NutLui, "Tìm mod khác", IconNut.Tim);
            if (this.ChuNutChinh(bo) is { } chu) GiaoDien.Nut(b, this.NutChinh, chu, IconNut.Tai);
            int tay = ds.Count(x => x.Cach == CachTai.BamTay), loi = ds.Count(x => x.TrangThai == TrangThai.Loi);
            string nhac = this.Nhac != "" ? this.Nhac
                : bo.Xong ? "Xong. Hãy mở lại game."
                : loi > 0 && ds.All(x => x.TrangThai is TrangThai.Loi or TrangThai.Xong) ? $"Còn {loi} mod chưa cài được."
                : this.DaChay ? $"Xong {ds.Count(x => x.TrangThai == TrangThai.Xong)}/{ds.Length}"
                : $"{ds.Length} mod" + (tay > 0 ? $", bạn bấm {tay} lần" : ", game tự làm hết") + (loi > 0 ? $", {loi} mod thiếu" : "");
            return (nhac, bo.Xong ? Color.DarkGreen : Game1.textColor, this.NutLui.X);
        }

        private static string TenTrang(string? noi) => noi switch { "nexus" => "Nexus", "curseforge" => "CurseForge", "moddrop" => "ModDrop", _ => "trang mod" };
    }
}

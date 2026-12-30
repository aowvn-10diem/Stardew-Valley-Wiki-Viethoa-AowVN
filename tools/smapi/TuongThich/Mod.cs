using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using xTile;

namespace AowVN.TuongThich
{
    /// <summary>
    /// Lớp tương thích giữa bản Việt hóa và mod.
    /// 1. Bản Việt hóa thay vào ngôn ngữ mặc định, nên mod nào nạp lại cả tệp hoặc cả tấm ảnh gốc là chữ quay về tiếng Anh.
    ///    Ở đây so với bản tiếng Anh gốc: chỗ mod không đổi thì trả lại tiếng Việt, chỗ mod đổi thì giữ của mod.
    /// 2. Mod kiểu cũ thay tệp .xnb: SMAPI từ chối nạp. Ở đây lấy riêng phần mod đã đổi rồi chồng lên bản Việt hóa, không đụng thư mục Content.
    /// 3. Mod lỗi thì khoanh lại cho game chạy tiếp (ChongVang), bù hình và tiếng bị thiếu (BuHinhTieng), chỉ cho người chơi cách sửa (MenuSuCo),
    ///    gói lỗi thành tệp để gửi cho AI (GoiAi).
    /// Bản tiếng Anh gốc có sẵn trong bản Việt hóa (tệp *.ru-RU.xnb, ô ngôn ngữ ENGLISH). Lỗi ở đây chỉ ghi nhật ký, không làm hỏng mod khác.
    /// </summary>
    public sealed class Mod : StardewModdingAPI.Mod
    {
        private const string DuoiAnh = ".ru-RU";
        private static readonly string[] MoRong = { "AowVN.TuongThich", "AowVN.MenuMod", "SMAPI.ConsoleCommands", "SMAPI.SaveBackup" };
        private static readonly string[] VungXet = { "Strings/", "Data/", "Characters/Dialogue/", "LooseSprites/", "Minigames/", "Maps/", "TileSheets/" };

        private static readonly string[] ThuMucGame = { "Animals/", "Buildings/", "Characters/", "Characters/Dialogue/", "Characters/Farmer/", "Characters/Monsters/", "Data/", "Fonts/", "LooseSprites/", "Maps/", "Minigames/", "Portraits/", "Strings/", "TerrainFeatures/", "TileSheets/" };

        private sealed class ChuGoc { public Dictionary<string, (string Anh, string Viet)> Khac; public bool TachO; }
        private sealed class AnhGoc { public int Rong; public uint[] Anh, Viet; public List<SoSanh.O> Vung; }
        private sealed class TepXnb { public string Tep; public IContentPack Goi; public bool DaBao; }

        private ContentManager tho;
        private bool coModKhac;
        private readonly Dictionary<string, object> nho = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, bool> coAnh = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, List<TepXnb>> xnb = new(StringComparer.OrdinalIgnoreCase);

        private readonly HashSet<string> thuMucDaNhan = new(StringComparer.OrdinalIgnoreCase);
        private BuHinhTieng bu;

        public Mod() => ChongVang.Dung();

        public override void Entry(IModHelper helper)
        {
            DanhSachMod.So = helper.ModRegistry;
            DanhSachMod.ThuMucMods = Path.GetDirectoryName(helper.DirectoryPath);
            ChongVang.CoNhatKy(this.Monitor);
            SuKienCu.Phat.Noi(helper, this.Monitor);
            this.bu = new BuHinhTieng(helper, this.Monitor, this.Doc<Texture2D>);
            this.TimModXnb();
            BaoSuCo.Noi(helper, this.Monitor, d => this.thuMucDaNhan.Contains(Path.TrimEndingDirectorySeparator(d)));
            this.coModKhac = this.xnb.Count > 0 || helper.ModRegistry.GetAll().Any(m => !MoRong.Contains(m.Manifest.UniqueID));
            if (this.coModKhac)
            {
                helper.Events.Content.AssetRequested += this.KhiNap;
                VeChu.Noi(s => this.Monitor.Log(s, LogLevel.Trace));
            }
        }

        // ---- 1. giữ tiếng Việt ----

        [EventPriority((EventPriority)int.MinValue)]
        private void KhiNap(object sender, AssetRequestedEventArgs e)
        {
            if (LocalizedContentManager.CurrentLanguageCode != LocalizedContentManager.LanguageCode.en || e.Name.LocaleCode != null)
                return; // tên có đuôi ngôn ngữ (*.ru-RU) là bản tiếng Anh gốc, không đụng vào
            string ten = e.NameWithoutLocale.BaseName.Replace('\\', '/');
            if (this.xnb.TryGetValue(ten, out var ds))
                foreach (TepXnb t in ds)
                    this.ChongXnb(e, ten, t);
            if (e.DataType == typeof(Texture2D) && ten is "LooseSprites/font_bold" or "LooseSprites/font_colored")
                e.Edit(a => this.Thu(ten, () => this.GiuPhongDam(ten, a.AsImage())), (AssetEditPriority)((int)AssetEditPriority.Late + 100000));
            // Chỉ hỏi tệp gốc với chữ và ảnh. Hỏi cả bản đồ thì Content Patcher báo lỗi đỏ ở mỗi bản đồ mod thêm vào.
            if (e.DataType != typeof(Dictionary<string, string>) && e.DataType != typeof(Dictionary<int, string>) && e.DataType != typeof(Texture2D))
                return;
            if (!VungXet.Any(v => ten.StartsWith(v, StringComparison.OrdinalIgnoreCase)) || !this.CoBanAnh(ten))
                return;
            var cuoi = (AssetEditPriority)((int)AssetEditPriority.Late + 100000);
            if (e.DataType == typeof(Dictionary<string, string>))
                e.Edit(a => this.Thu(ten, () => this.GiuChu(ten, a.AsDictionary<string, string>().Data)), cuoi);
            else if (e.DataType == typeof(Dictionary<int, string>))
                e.Edit(a => this.Thu(ten, () => this.GiuChu(ten, a.AsDictionary<int, string>().Data)), cuoi);
            else if (e.DataType == typeof(Texture2D))
                e.Edit(a => this.Thu(ten, () => this.GiuAnh(ten, a.AsImage())), cuoi);
        }

        private void Thu(string ten, Action viec)
        {
            try { viec(); }
            catch (Exception ex) { this.Monitor.LogOnce($"Bỏ qua {ten}: {ex}", LogLevel.Trace); }
        }

        private void GiuChu<TKhoa>(string ten, IDictionary<TKhoa, string> d)
        {
            ChuGoc g = this.LayChu<TKhoa>(ten);
            if (g == null)
                return;
            int n = 0;
            foreach (TKhoa k in d.Keys.ToArray())
                if (g.Khac.TryGetValue(k.ToString(), out var c))
                {
                    string moi = SoSanh.Chu(d[k], c.Anh, c.Viet, g.TachO);
                    if (moi != d[k])
                    {
                        d[k] = moi;
                        n++;
                    }
                }
            if (n > 0)
                this.Monitor.Log($"{ten}: trả lại tiếng Việt cho {n} câu mod để nguyên tiếng Anh.", LogLevel.Trace);
        }

        private void GiuAnh(string ten, IAssetDataForImage a)
        {
            AnhGoc g = this.LayAnh(ten);
            if (g == null || g.Vung.Count == 0)
                return;
            Texture2D t = a.Data;
            uint[] m = Diem(t);
            int n = SoSanh.Anh(m, t.Width, t.Height, g.Anh, g.Viet, g.Rong, g.Vung);
            if (n == 0)
                return;
            t.SetData(m);
            this.Monitor.Log($"{ten}: trả lại {n} vùng chữ Việt mod để nguyên tiếng Anh.", LogLevel.Trace);
        }

        /// <summary>Mod giao diện hay thay cả tấm phông đậm bằng tấm không có chữ Việt.</summary>
        private void GiuPhongDam(string ten, IAssetDataForImage a)
        {
            using var tam = new ContentManager(Game1.content.ServiceProvider, Game1.content.RootDirectory);
            Texture2D viet = Doc<Texture2D>(tam, ten), t = a.Data;
            uint[] moi = viet == null ? null : ChuDam.XepLai(Diem(t), t.Width, t.Height, Diem(viet), viet.Width, viet.Height);
            if (moi == null)
                return;
            var hinh = new Texture2D(Game1.graphics.GraphicsDevice, viet.Width, viet.Height);
            hinh.SetData(moi);
            a.ReplaceWith(hinh);
            this.Monitor.Log($"{ten}: mod thay phông không có chữ Việt, đã ghép chữ có dấu vào phông của mod.", LogLevel.Trace);
        }

        // ---- bản gốc, đọc thẳng tệp game, không qua mod nào ----

        private T Doc<T>(string ten) where T : class
        {
            this.tho ??= new ContentManager(Game1.content.ServiceProvider, Game1.content.RootDirectory);
            return Doc<T>(this.tho, ten);
        }

        private static T Doc<T>(ContentManager kho, string ten) where T : class
        {
            try { return kho.Load<T>(ten); }
            catch (ContentLoadException) { return null; }
        }

        /// <summary>Tệp có bản tiếng Anh gốc riêng, tức là tệp có chữ. Tệp khác bản Việt hóa không sửa nên khỏi xét.</summary>
        private bool CoBanAnh(string ten)
        {
            if (!this.coAnh.TryGetValue(ten, out bool co))
                this.coAnh[ten] = co = Game1.content.DoesAssetExist<object>(ten + DuoiAnh);
            return co;
        }

        private ChuGoc LayChu<TKhoa>(string ten)
        {
            if (!this.nho.TryGetValue(ten, out object o))
            {
                var anh = this.Doc<Dictionary<TKhoa, string>>(ten + DuoiAnh);
                var viet = anh == null ? null : this.Doc<Dictionary<TKhoa, string>>(ten);
                ChuGoc g = null;
                if (viet != null)
                {
                    g = new ChuGoc { TachO = SoSanh.TachO(ten), Khac = new Dictionary<string, (string, string)>() };
                    foreach (var p in anh)
                        if (viet.TryGetValue(p.Key, out string v) && v != p.Value)
                            g.Khac[p.Key.ToString()] = (p.Value, v);
                }
                this.nho[ten] = o = g;
            }
            return o as ChuGoc;
        }

        private AnhGoc LayAnh(string ten)
        {
            if (!this.nho.TryGetValue(ten, out object o))
            {
                // chỉ cần điểm ảnh, đọc xong hủy hình ngay: giữ lại là tốn thêm hai bản của mỗi tấm trong bộ nhớ hình
                using var tam = new ContentManager(Game1.content.ServiceProvider, Game1.content.RootDirectory);
                Texture2D anh = Doc<Texture2D>(tam, ten + DuoiAnh), viet = anh == null ? null : Doc<Texture2D>(tam, ten);
                AnhGoc g = null;
                if (viet != null && anh.Width == viet.Width && anh.Height == viet.Height)
                {
                    g = new AnhGoc { Rong = anh.Width, Anh = Diem(anh), Viet = Diem(viet) };
                    g.Vung = SoSanh.Vung(g.Anh, g.Viet, anh.Width, anh.Height);
                }
                this.nho[ten] = o = g;
            }
            return o as AnhGoc;
        }

        private static uint[] Diem(Texture2D t)
        {
            var d = new uint[t.Width * t.Height];
            t.GetData(d);
            return d;
        }

        // ---- 2. mod thay tệp XNB ----

        private void TimModXnb()
        {
            string goc = Path.GetDirectoryName(this.Helper.DirectoryPath);
            foreach (string d in Directory.GetDirectories(goc).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                try { this.XemThuMuc(d); }
                catch (Exception ex) { this.Monitor.Log($"Không đọc được thư mục mod {Path.GetFileName(d)}: {ex.Message}", LogLevel.Warn); }
        }

        private void XemThuMuc(string d)
        {
            string tenThuMuc = Path.GetFileName(d);
            if (tenThuMuc.StartsWith(".")) // mod đang tắt
                return;
            if (Directory.EnumerateFiles(d, "manifest.json", SearchOption.AllDirectories).Any())
                return;
            string[] moiTep = Directory.GetFiles(d, "*", SearchOption.AllDirectories);
            string[] Duoi(params string[] duoi) => moiTep.Where(f => duoi.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase)).ToArray();
            // mod phát hành sau này hay kèm cả .png đã giải từ .xnb: có .xnb cùng tên rồi thì bỏ .png
            string[] tep = Duoi(".xnb", ".png", ".tmx", ".tbin").GroupBy(f => Path.ChangeExtension(f, null), StringComparer.OrdinalIgnoreCase).Select(g => g.OrderByDescending(f => f.EndsWith(".xnb", StringComparison.OrdinalIgnoreCase)).First()).ToArray();
            string[] tieng = Duoi(".wav", ".ogg"), kho = Duoi(".xwb");
            if (tep.Length + tieng.Length + kho.Length == 0)
                return;
            IContentPack goi = this.Helper.ContentPacks.CreateTemporary(d, "AowVN.TuongThich.xnb." + tenThuMuc, tenThuMuc, "Mod XNB: " + tenThuMuc, "?", new SemanticVersion(1, 0, 0));
            int duoc = 0;
            var bo = new List<string>();
            foreach (string f in tep)
            {
                string r = Path.GetRelativePath(d, f).Replace('\\', '/');
                string asset = this.TimTen(tenThuMuc + "/" + r);
                if (asset == null)
                {
                    if (!r.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) // ảnh lẻ thường là ảnh xem trước
                        bo.Add(r);
                    continue;
                }
                if (!this.xnb.TryGetValue(asset, out var ds))
                    this.xnb[asset] = ds = new List<TepXnb>();
                ds.Add(new TepXnb { Tep = r, Goi = goi });
                duoc++;
            }
            int coTieng = this.bu.NhanTieng(tenThuMuc, tieng, bo);
            foreach (string f in kho)
                try
                {
                    int n = this.bu.NhanWaveBank(f);
                    coTieng += n;
                    this.Monitor.Log($"Mod kiểu cũ \"{tenThuMuc}\": thay {n} tiếng từ {Path.GetFileName(f)}.", LogLevel.Info);
                }
                catch (Exception ex) { bo.Add(Path.GetFileName(f)); this.Monitor.Log($"Không đọc được {f}: {ex}", LogLevel.Trace); }
            if (duoc + coTieng > 0)
            {
                this.thuMucDaNhan.Add(Path.TrimEndingDirectorySeparator(d));
                this.Monitor.Log($"Mod kiểu cũ \"{tenThuMuc}\": dùng {duoc} tệp hình, chữ, bản đồ và {coTieng} tiếng, chồng lên bản Việt hóa. SMAPI vẫn báo không nạp được thư mục này, cứ bỏ qua.", LogLevel.Info);
            }
            if (bo.Count > 0 && duoc + coTieng > 0)
                Kho.Ghi(new SuCo { MaMod = "AowVN.TuongThich.xnb." + tenThuMuc, TenMod = tenThuMuc, Loai = Loai.BoSot, Loi = "Replacement files which don't match any game asset in this version.", KyThuat = string.Join("\n", bo), Can = bo.Take(60).ToList(), DaDo = $"Các tệp còn lại của mod ({duoc + coTieng}) vẫn dùng được." });
            if (bo.Count > 0)
                this.Monitor.Log($"Mod kiểu cũ \"{tenThuMuc}\": không biết đặt vào đâu {bo.Count} tệp: {string.Join(", ", bo.Take(5))}. Giữ đúng cây thư mục như trong Content (ví dụ Characters/Abigail.xnb) thì mới nhận ra.", LogLevel.Warn);
        }

        private string TimTen(string duongDan)
        {
            foreach (string t in SoSanh.TenUngVien(duongDan))
                if (Game1.content.DoesAssetExist<object>(t))
                    return t;
            // tệp để trần không có thư mục: chỉ nhận khi đúng một thư mục của game có tệp tên đó
            string ten = Path.GetFileNameWithoutExtension(duongDan);
            var trung = ThuMucGame.Select(m => m + ten).Where(t => Game1.content.DoesAssetExist<object>(t)).ToArray();
            return trung.Length == 1 ? trung[0] : null;
        }

        private void ChongXnb(AssetRequestedEventArgs e, string ten, TepXnb t)
        {
            if (e.DataType == typeof(Texture2D))
                e.Edit(a => this.ThuXnb(ten, t, () => this.ChongAnhXnb(ten, a.AsImage(), t)), AssetEditPriority.Early);
            else if (e.DataType == typeof(Dictionary<string, string>))
                e.Edit(a => this.ThuXnb(ten, t, () => this.ChongChuXnb(ten, a.AsDictionary<string, string>().Data, t)), AssetEditPriority.Early);
            else if (e.DataType == typeof(Map))
                e.Edit(a => this.ThuXnb(ten, t, () => this.ThayBanDo(a, t)), AssetEditPriority.Early);
            else if (e.DataType.IsGenericType && e.DataType.GetGenericTypeDefinition() == typeof(Dictionary<,>))
                e.Edit(a => this.ThuXnb(ten, t, () => this.ChongBang(ten, e.DataType, (IDictionary)a.Data, t)), AssetEditPriority.Early);
            else
                this.BaoXnb(ten, t, "loại dữ liệu này không chồng được, vì mod viết cho bản game cũ sẽ làm thiếu phần mới của game");
        }

        private void ThuXnb(string ten, TepXnb t, Action viec)
        {
            try { viec(); }
            catch (Exception ex)
            {
                this.BaoXnb(ten, t, "tệp không khớp bản game này");
                this.Monitor.LogOnce(ex.ToString(), LogLevel.Trace);
            }
        }

        private void BaoXnb(string ten, TepXnb t, string vi)
        {
            if (!t.DaBao)
            {
                this.Monitor.Log($"Bỏ qua {t.Tep} của mod \"{t.Goi.Manifest.Name}\" ({ten}): {vi}.", LogLevel.Warn);
                Kho.Ghi(new SuCo { MaMod = t.Goi.Manifest.UniqueID, TenMod = t.Goi.Manifest.Name, Loai = Loai.BoSot, Loi = "Replacement file has an old or unsupported data format.", KyThuat = $"{t.Tep} -> {ten}: {vi}", Can = { t.Tep }, DaDo = "Các tệp khác của mod vẫn dùng được." });
            }
            t.DaBao = true;
        }

        private void ChongAnhXnb(string ten, IAssetDataForImage a, TepXnb t)
        {
            Texture2D mod = t.Goi.ModContent.Load<Texture2D>(t.Tep);
            Texture2D anh = this.Doc<Texture2D>(ten + DuoiAnh) ?? this.Doc<Texture2D>(ten); // tệp không có bản *.ru-RU thì bản Việt hóa không sửa nó
            a.ExtendImage(mod.Width, mod.Height);
            uint[] d = Diem(a.Data);
            int n = SoSanh.ChongAnh(d, a.Data.Width, a.Data.Height, Diem(mod), mod.Width, mod.Height, Diem(anh), anh.Width, anh.Height);
            if (n > 0)
                a.Data.SetData(d);
        }

        /// <summary>Bản đồ thì dùng trọn của mod. Bản đồ cũ thiếu các mục mới của game nên giữ lại mục nào mod không có.</summary>
        private void ThayBanDo(IAssetData a, TepXnb t)
        {
            var goc = a.AsMap().Data;
            Map moi = t.Goi.ModContent.Load<Map>(t.Tep);
            foreach (var p in goc.Properties)
                if (!moi.Properties.ContainsKey(p.Key))
                    moi.Properties[p.Key] = p.Value;
            a.ReplaceWith(moi);
        }

        /// <summary>Bảng dữ liệu của bản 1.6 không phải chữ thuần: lấy các mục mod thêm hoặc đổi so với bản gốc.</summary>
        private void ChongBang(string ten, Type kieu, IDictionary d, TepXnb t)
        {
            var moi = (IDictionary)typeof(IModContentHelper).GetMethod(nameof(IModContentHelper.Load)).MakeGenericMethod(kieu).Invoke(t.Goi.ModContent, new object[] { t.Tep });
            this.tho ??= new ContentManager(Game1.content.ServiceProvider, Game1.content.RootDirectory);
            var goc = (IDictionary)typeof(ContentManager).GetMethods().First(m => m.Name == "Load" && m.IsGenericMethod).MakeGenericMethod(kieu).Invoke(this.tho, new object[] { ten });
            foreach (DictionaryEntry p in moi)
                if (!goc.Contains(p.Key) || Newtonsoft.Json.JsonConvert.SerializeObject(goc[p.Key]) != Newtonsoft.Json.JsonConvert.SerializeObject(p.Value))
                    d[p.Key] = p.Value;
        }

        private void ChongChuXnb(string ten, IDictionary<string, string> d, TepXnb t)
        {
            var mod = t.Goi.ModContent.Load<Dictionary<string, string>>(t.Tep);
            var anh = this.Doc<Dictionary<string, string>>(ten + DuoiAnh) ?? this.Doc<Dictionary<string, string>>(ten);
            foreach (var p in mod)
                if (!anh.TryGetValue(p.Key, out string goc) || goc != p.Value)
                    d[p.Key] = p.Value;
        }
    }
}

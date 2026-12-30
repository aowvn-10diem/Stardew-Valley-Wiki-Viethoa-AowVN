#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData;

namespace AowVN.TuongThich
{
    /// <summary>
    /// Bù hình ảnh, âm thanh mà mod làm thiếu:
    /// - Mod cũ thay cả tấm ảnh nhưng ảnh ngắn hơn bản game này: phần thiếu lấy từ ảnh gốc, đồ vật mới của game không bị vô hình.
    /// - Hình không có tệp mà nơi gọi không tự lo được: đưa hình dấu hỏi thay vì để game báo lỗi.
    /// - Bản đồ thiếu một tấm hình nền: vẫn nạp bản đồ, chỉ các ô dùng hình đó để trống.
    /// - Mod âm thanh kiểu cũ: tệp .wav, .ogg đặt theo tên tiếng, hoặc Wave Bank.xwb.
    /// </summary>
    internal sealed class BuHinhTieng
    {
        private const string TenTrong = "Mods/AowVN.TuongThich/Trong";
        private static readonly string[] BangHinh = { "Maps/", "TileSheets/", "LooseSprites/", "Characters/", "TerrainFeatures/", "Buildings/", "Animals/", "Minigames/" };
        private static BuHinhTieng? Toi;
        private readonly IMonitor NhatKy;
        private readonly IModHelper Giup;
        private readonly Func<string, Texture2D?> AnhGoc;
        private Texture2D? Hoi, Trong;
        /// <summary>Tên tiếng trong game, và tệp thay cho nó.</summary>
        private readonly Dictionary<string, (string Tep, string Mod)> Tieng = new(StringComparer.OrdinalIgnoreCase);
        private static readonly PropertyInfo? Nap = typeof(AssetRequestedEventArgs).GetProperty("LoadOperations", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        public BuHinhTieng(IModHelper giup, IMonitor nhatKy, Func<string, Texture2D?> anhGoc)
        {
            (this.Giup, this.NhatKy, this.AnhGoc) = (giup, nhatKy, anhGoc);
            Toi = this;
            giup.Events.Content.AssetRequested += this.KhiNap;
            try
            {
                Type t = typeof(IMod).Assembly.GetType("StardewModdingAPI.Framework.ContentManagers.ModContentManager", true)!;
                new Harmony("AowVN.TuongThich.BuHinh").Patch(AccessTools.Method(t, "TryGetTilesheetAssetName"), postfix: new HarmonyMethod(typeof(BuHinhTieng), nameof(SauTimHinhNen)));
            }
            catch (Exception e) { nhatKy.Log("Không bật được phần bù hình bản đồ: " + e, LogLevel.Trace); }
        }

        [EventPriority((EventPriority)(int.MinValue + 1))]
        private void KhiNap(object? sender, AssetRequestedEventArgs e)
        {
            if (this.Tieng.Count > 0 && e.NameWithoutLocale.IsEquivalentTo("Data/AudioChanges"))
            {
                e.Edit(this.ThemTieng, AssetEditPriority.Early);
                return;
            }
            if (e.DataType != typeof(Texture2D)) return;
            string ten = e.NameWithoutLocale.BaseName.Replace('\\', '/');
            if (ten == TenTrong) { e.LoadFrom(() => this.Trong ??= Mau(64, null), AssetLoadPriority.Low); return; }
            bool coMod = Nap?.GetValue(e) is ICollection { Count: > 0 };
            if (coMod)
            {
                if (BangHinh.Any(b => ten.StartsWith(b, StringComparison.OrdinalIgnoreCase)) && CoTep(ten))
                    e.Edit(a => this.BuDai(ten, a.AsImage()), AssetEditPriority.Early);
            }
            else if (e.Name.LocaleCode == null && !ten.StartsWith("SMAPI/", StringComparison.OrdinalIgnoreCase) && !CoTep(ten))
            {
                // Hỏi "có hình này không" thì phải trả lời thật, nơi tự bắt lỗi cũng vậy. Chỉ đỡ khi nơi gọi sẽ hỏng.
                // Hình của chính game thì để game tự lo: nó hay thử nạp rồi bỏ qua (mặt nạ sơn nhà, áo theo mùa).
                var vet = new StackTrace(false);
                StackFrame[] khung = vet.GetFrames();
                if (khung.Any(k => k.GetMethod()?.Name is { } h && (h.Contains("DoesAssetExist") || h.Contains("TryGetTilesheetAssetName"))) || ChongVang.CoAiBat(khung.SkipWhile(k => !LaNap(k)).SkipWhile(LaNap))) return;
                (string Ma, string Ten)? m = DanhSachMod.TimTaiNguyen(ten) ?? DanhSachMod.TimVet(vet);
                if (m == null && !ten.StartsWith("Mods/", StringComparison.OrdinalIgnoreCase)) return;
                e.LoadFrom(() => this.Hoi ??= Mau(256, new Rectangle(320, 496, 16, 16)), AssetLoadPriority.Low);
                Kho.Ghi(new SuCo { MaMod = m?.Ma ?? "", TenMod = m?.Ten ?? "Chưa rõ mod nào", Loai = Loai.ThieuAnh, Loi = "Missing image asset.", KyThuat = $"Asset '{ten}' has no file in Content and no mod provides it.\n{vet}", Can = { ten }, DaDo = "Chỗ thiếu hiện hình dấu hỏi, game vẫn chạy." });
            }
        }

        /// <summary>Khung gọi hàm thuộc phần nạp tài nguyên của SMAPI hay của game.</summary>
        private static bool LaNap(StackFrame k) => k.GetMethod() is { } m && (m.DeclaringType == null || m.DeclaringType.Assembly == typeof(IMod).Assembly || typeof(Microsoft.Xna.Framework.Content.ContentManager).IsAssignableFrom(m.DeclaringType));

        /// <summary>Tệp có trong Content của game không. Đọc thẳng, không hỏi qua SMAPI để khỏi gọi vòng.</summary>
        private static bool CoTep(string ten)
        {
            try { using Stream s = TitleContainer.OpenStream(Path.Combine(Game1.content.RootDirectory, ten + ".xnb").Replace('\\', '/')); return s != null; }
            catch { return false; }
        }

        private static Texture2D Mau(int co, Rectangle? hinh)
        {
            var t = new Texture2D(Game1.graphics.GraphicsDevice, co, co);
            var d = new Color[co * co];
            if (hinh is { } r && Game1.mouseCursors is { } nguon)
            {
                var o = new Color[r.Width * r.Height];
                nguon.GetData(0, r, o, 0, o.Length);
                for (int i = 0; i < d.Length; i++) d[i] = o[i / co % r.Height * r.Width + i % co % r.Width];
            }
            t.SetData(d);
            return t;
        }

        private void BuDai(string ten, IAssetDataForImage a)
        {
            try
            {
                int cao = a.Data.Height;
                if (this.AnhGoc(ten) is not { } g || g.Width != a.Data.Width || g.Height <= cao) return;
                a.ExtendImage(g.Width, g.Height);
                a.PatchImage(g, new Rectangle(0, cao, g.Width, g.Height - cao), new Rectangle(0, cao, g.Width, g.Height - cao));
                this.NhatKy.Log($"{ten}: ảnh của mod cao {cao}, bản game này cao {g.Height}. Đã lấy phần thiếu từ ảnh gốc.", LogLevel.Trace);
            }
            catch (Exception e) { this.NhatKy.LogOnce($"Không bù được phần thiếu của {ten}: {e}", LogLevel.Trace); }
        }

        private static void SauTimHinhNen(object __instance, string modRelativeMapFolder, string relativePath, ref bool __result, ref IAssetName? assetName, ref string? error)
        {
            if (__result || Toi == null || DanhSachMod.So == null) return;
            string mod = AccessTools.Property(__instance.GetType(), "ModName")?.GetValue(__instance) as string ?? AccessTools.Field(__instance.GetType(), "ModName")?.GetValue(__instance) as string ?? "";
            IModInfo? m = DanhSachMod.So.GetAll().FirstOrDefault(x => x.Manifest.Name == mod);
            Kho.Ghi(new SuCo { MaMod = m?.Manifest.UniqueID ?? mod, TenMod = mod == "" ? "Chưa rõ mod nào" : mod, Loai = Loai.ThieuAnh, Loi = "Missing map tilesheet image.", KyThuat = $"Map folder '{modRelativeMapFolder}' uses tilesheet '{relativePath}': {error}", Can = { relativePath }, DaDo = "Bản đồ vẫn nạp, các ô dùng hình này để trống." });
            assetName = Toi.Giup.GameContent.ParseAssetName(TenTrong);
            error = null;
            __result = true;
        }

        // ---- âm thanh ----

        /// <summary>Kho tiếng thật của MonoGame: lớp bọc của bản Android không cho hỏi có tiếng nào.</summary>
        private static SoundBank? KhoTieng() => Game1.soundBank == null ? null : HarmonyLib.AccessTools.Field(Game1.soundBank.GetType(), "soundBank")?.GetValue(Game1.soundBank) as SoundBank;

        /// <summary>Nhận các tệp tiếng trong thư mục mod kiểu cũ. Trả về số tệp dùng được.</summary>
        public int NhanTieng(string tenMod, IEnumerable<string> tep, List<string> bo)
        {
            int n = 0;
            foreach (string f in tep)
            {
                string cue = Path.GetFileNameWithoutExtension(f);
                bool co = false;
                try { co = KhoTieng()?.Exists(cue) == true; } catch { }
                if (!co) { bo.Add(Path.GetFileName(f)); continue; }
                this.Tieng[cue] = (f, tenMod);
                n++;
            }
            return n;
        }

        private void ThemTieng(IAssetData a)
        {
            IDictionary<string, AudioCueData> d = a.AsDictionary<string, AudioCueData>().Data;
            foreach (var (cue, (tep, mod)) in this.Tieng)
            {
                bool nhac = false;
                try { nhac = KhoTieng()!.GetCueDefinition(cue).sounds.FirstOrDefault()?.categoryID == Convert.ToUInt32(HarmonyLib.AccessTools.Method(typeof(AudioEngine), "GetCategoryIndex").Invoke(Game1.audioEngine.Engine, new object[] { "Music" })); } catch { }
                d["AowVN.TuongThich_" + cue] = new AudioCueData
                {
                    Id = cue, FilePaths = new List<string> { tep }, Category = nhac ? "Music" : "Sound", Looped = nhac,
                    StreamedVorbis = nhac && tep.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase),
                };
            }
        }

        /// <summary>Mod nhạc kiểu cũ thay cả tệp Wave Bank.xwb. Chỉ lấy những tiếng khác bản gốc, nên tiếng mới của game vẫn còn.</summary>
        public int NhanWaveBank(string tep)
        {
            string ten = Path.GetFileName(tep);
            WaveBank? kho = ten.Contains("1.4") ? Game1.waveBank1_4 : Game1.waveBank;
            if (kho == null || typeof(WaveBank).GetField("_sounds", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(kho) is not SoundEffect[] tieng)
                return 0;
            using var goc = new DocXwb(Path.Combine(Constants.ContentPath, "XACT", ten));
            using var moi = new DocXwb(tep);
            ConstructorInfo tao = typeof(SoundEffect).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic).First(c => c.GetParameters() is { Length: 7 } p && p[0].ParameterType.IsEnum);
            Type kieu = tao.GetParameters()[0].ParameterType;
            int n = 0;
            for (int i = 0; i < Math.Min(Math.Min(goc.So, moi.So), tieng.Length); i++)
            {
                if (goc.Giong(i, moi)) continue;
                DocXwb.Muc m = moi.Lay(i);
                try
                {
                    tieng[i] = (SoundEffect)tao.Invoke(new object[] { Enum.ToObject(kieu, m.Codec), moi.Doc(i), m.Kenh, m.TanSo, m.Khoi, m.LapDau, m.LapDai });
                    n++;
                }
                catch (Exception e) { this.NhatKy.LogOnce($"Tiếng số {i} trong {ten} không dùng được: {(e.InnerException ?? e).Message}", LogLevel.Trace); }
            }
            return n;
        }
    }

    /// <summary>Đọc mục lục tệp XACT Wave Bank (.xwb) bản 43 trở lên, loại chứa sẵn trong bộ nhớ như của game.</summary>
    internal sealed class DocXwb : IDisposable
    {
        internal readonly record struct Muc(int DinhDang, int Cho, int Dai, int LapDau, int LapDai)
        {
            public int Codec => this.DinhDang & 3;
            public int Kenh => (this.DinhDang >> 2) & 7;
            public int TanSo => (this.DinhDang >> 5) & 0x3FFFF;
            /// <summary>Đúng cách MonoGame đưa vào hàm tạo SoundEffect.</summary>
            public int Khoi => (this.DinhDang >> 23) & 0xFF;
        }

        private readonly FileStream Tep;
        private readonly Muc[] Ds;
        public int So => this.Ds.Length;

        public DocXwb(string tep)
        {
            this.Tep = File.OpenRead(tep);
            var r = new BinaryReader(this.Tep);
            if (new string(r.ReadChars(4)) != "WBND") throw new InvalidDataException("Không phải tệp Wave Bank.");
            int ban = r.ReadInt32();
            if (ban < 42) throw new InvalidDataException("Wave Bank bản " + ban + " chưa đọc được.");
            r.ReadInt32();
            var doan = Enumerable.Range(0, 5).Select(_ => (Cho: r.ReadInt32(), Dai: r.ReadInt32())).ToArray();
            this.Tep.Position = doan[0].Cho;
            int co = r.ReadInt32(), so = r.ReadInt32();
            this.Tep.Position += 64;
            int coMuc = r.ReadInt32();
            if ((co & 0x20000) != 0 || coMuc < 24 || so < 0 || so > 10000) throw new InvalidDataException("Wave Bank kiểu nén gọn chưa đọc được.");
            this.Ds = new Muc[so];
            for (int i = 0; i < so; i++)
            {
                this.Tep.Position = doan[1].Cho + (long)i * coMuc + 4;
                this.Ds[i] = new Muc(r.ReadInt32(), doan[4].Cho + r.ReadInt32(), r.ReadInt32(), r.ReadInt32(), r.ReadInt32());
            }
        }

        public Muc Lay(int i) => this.Ds[i];

        public byte[] Doc(int i)
        {
            var b = new byte[this.Ds[i].Dai];
            this.Tep.Position = this.Ds[i].Cho;
            int c = 0, n;
            while (c < b.Length && (n = this.Tep.Read(b, c, b.Length - c)) > 0) c += n;
            return b;
        }

        public bool Giong(int i, DocXwb k) => this.Ds[i].DinhDang == k.Ds[i].DinhDang && this.Ds[i].Dai == k.Ds[i].Dai && this.Doc(i).AsSpan().SequenceEqual(k.Doc(i));

        public void Dispose() => this.Tep.Dispose();
    }
}

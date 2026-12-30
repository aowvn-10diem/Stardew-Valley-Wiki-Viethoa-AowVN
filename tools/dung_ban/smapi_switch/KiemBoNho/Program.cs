// Nạp mọi bản đồ của một gói Content Patcher như game làm lúc tạo ván, đếm bộ nhớ hình còn giữ, trước và sau khi có VaBoNho.
//   dotnet build -p:Game=<thư mục DLL game> -p:Smapi=<thư mục SMAPI> -o /tmp/kbn
//   xvfb-run dotnet /tmp/kbn/KiemBoNho.dll "<thư mục [CP] Stardew Valley Expanded>"
// Hình của game gốc không có ở đây nên thay bằng ô trống 16x16: số đo chỉ tính hình của mod.
using System.Globalization;
using System.Reflection;
using AowVN.MenuMod;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Framework;
using StardewModdingAPI.Framework.Content;
using StardewModdingAPI.Framework.ContentManagers;
using StardewModdingAPI.Framework.ModLoading;
using StardewModdingAPI.Framework.Reflection;
using StardewModdingAPI.Toolkit.Serialization;
using StardewModdingAPI.Toolkit.Serialization.Models;
using StardewModdingAPI.Toolkit.Utilities.PathLookups;
using StardewValley;
using xTile;
using xTile.Display;

int loi = 0;
void Kiem(string ten, bool dung) { Console.WriteLine((dung ? "ĐÚNG " : "SAI  ") + ten); if (!dung) loi++; }
string goi = Path.GetFullPath(args[0]);

using var game = new TroChoi();
game.RunOneFrame();
Game1.graphics = game.May;
var may = game.GraphicsDevice;
xTile.Format.FormatManager.Instance.RegisterMapFormat(new TMXTile.TMXFormat(Game1.tileSize / Game1.pixelZoom, Game1.tileSize / Game1.pixelZoom, Game1.pixelZoom, Game1.pixelZoom));

// hình của mod, tìm theo tên như Content Patcher khai Maps/<tên>
var png = Directory.GetFiles(goi, "*.png", SearchOption.AllDirectories).GroupBy(f => Path.GetFileNameWithoutExtension(f), StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
string[] banDo = Directory.GetFiles(Path.Combine(goi, "assets/Maps/NewLocations"), "*.*", SearchOption.AllDirectories).Where(f => f.EndsWith(".tbin") || f.EndsWith(".tmx")).OrderBy(f => f, StringComparer.Ordinal).ToArray();
var hong = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

(ContentCoordinator Loi, ModContentManager Mod, XnaDisplayDevice Man) Dung()
{
    var log = new Nhat();
    ContentCoordinator c = null!;
    ModContentManager m = null!;
    var chu = new ModMetadata("SVE", goi, Path.GetDirectoryName(goi)!, new Manifest("a.b", "SVE", "x", "x", new SemanticVersion(1, 0, 0)), null, false);
    AssetOperationGroup? Xin(IAssetInfo i)
    {
        string n = i.Name.BaseName.Replace('\\', '/');
        if (!n.StartsWith("Maps/", StringComparison.OrdinalIgnoreCase) || i.DataType != typeof(Texture2D) || n.Contains("/khong-co")) return null;
        string t = n[5..];
        object Lay(IAssetInfo _)
        {
            if (hong.Contains(t)) throw new InvalidOperationException("hình hỏng (cố ý)");
            return png.TryGetValue(t, out string? f) ? m.LoadExact<Texture2D>(c.ParseAssetName(Path.GetRelativePath(goi, f).Replace('\\', '/'), false), false) : new Texture2D(may, 16, 16);
        }
        return new AssetOperationGroup(new List<AssetLoadOperation> { new(chu, null, AssetLoadPriority.Exclusive, Lay) }, new List<AssetEditOperation>());
    }
    c = new ContentCoordinator(game.Services, "Content", CultureInfo.InvariantCulture, log, null!, new Reflector(), new JsonHelper(), () => { }, (_, _) => { }, d => new MinimalFileLookup(d), _ => { }, Xin);
    m = c.CreateModContentManager("SMAPI/sve", "SVE", goi, c.CreateGameContentManager("SVE pack"));
    Game1.content = c.MainContentManager;
    var man = new XnaDisplayDevice(c.MainContentManager, may);
    Game1.mapDisplayDevice = man;
    return (c, m, man);
}

long HinhConGiu()
{
    for (int i = 0; i < 3; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); }
    long t = 0;
    foreach (WeakReference r in (System.Collections.IEnumerable)typeof(GraphicsDevice).GetField("_resources", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(may)!)
        if (r.Target is Texture2D { IsDisposed: false } x) t += 4L * x.Width * x.Height;
    return t >> 20;
}

List<Map> NapHet(ModContentManager m, XnaDisplayDevice man, ContentCoordinator c)
{
    var ra = new List<Map>();
    foreach (string f in banDo)
    {
        Map b = m.LoadExact<Map>(c.ParseAssetName(Path.GetRelativePath(goi, f).Replace('\\', '/'), false), false);
        b.LoadTileSheets(man);
        ra.Add(b);
    }
    return ra;
}

void Ve(XnaDisplayDevice man, Map b)
{
    using var s = new SpriteBatch(may);
    s.Begin();
    man.BeginScene(s);
    foreach (var l in b.Layers) l.Draw(man, new xTile.Dimensions.Rectangle(0, 0, 1280, 720), xTile.Dimensions.Location.Origin, false, 4);
    man.EndScene();
    s.End();
}

Color[] Chup(XnaDisplayDevice man, Map b)
{
    using var r = new RenderTarget2D(may, 1280, 720);
    may.SetRenderTarget(r);
    may.Clear(Color.Black);
    Ve(man, b);
    may.SetRenderTarget(null);
    var d = new Color[1280 * 720];
    r.GetData(d);
    return d;
}

long nen = HinhConGiu();
// 1. như bản đội test đang có
[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
(long, Color[][]) ChuaVa()
{
    var a = Dung();
    List<Map> cu = NapHet(a.Mod, a.Man, a.Loi);
    long mb = HinhConGiu() - nen;
    return (mb, cu.Where((_, i) => i % 7 == 0).Select(b => Chup(a.Man, b)).ToArray());
}
var (truoc, anhCu) = ChuaVa();
Console.WriteLine($"{banDo.Length} bản đồ, chưa vá: {truoc} MB hình");
Game1.content = null!; Game1.mapDisplayDevice = null;
nen = HinhConGiu();
Console.WriteLine($"dọn lượt đầu, còn {nen} MB");

// 2. có VaBoNho
var nhat = new Nhat();
VaBoNho.Noi("kiem", nhat);
Kiem("gắn được mọi chỗ vá", nhat.Dong.Count == 0);
foreach (string s in nhat.Dong) Console.WriteLine(s);
var z = Dung();
List<Map> moi = NapHet(z.Mod, z.Man, z.Loi);
long sau = HinhConGiu() - nen;
Console.WriteLine($"đã vá: {sau} MB hình");
Kiem("tạo ván không nạp hình của nơi chưa tới", sau <= 5 && truoc > 200);

Color[][] anhMoi = moi.Where((_, i) => i % 7 == 0).Select(b => Chup(z.Man, b)).ToArray();
Kiem($"{anhMoi.Length} bản đồ vẽ ra giống hệt lúc chưa vá", anhCu.Zip(anhMoi).All(p => p.First.AsSpan().SequenceEqual(p.Second)));
Kiem("ảnh vẽ ra không phải toàn màu đen", anhMoi.Count(x => x.Any(p => p != Color.Black)) > anhMoi.Length / 2);

// 3. đi hết mọi nơi: mỗi hình chỉ một bản; sắp hết bộ nhớ thì dọn
foreach (Map b in moi) VaBoNho.NapBanDo(z.Man, b);
Console.WriteLine($"nơi nặng nhất: {moi.Max(b => b.TileSheets.Select(t => t.ImageSource).Distinct().Sum(t => { var h = z.Loi.MainContentManager.Load<Texture2D>(t); return 4L * h.Width * h.Height; })) >> 20} MB");
long diHet = HinhConGiu() - nen;
Console.WriteLine($"đi hết {moi.Count} nơi: {diHet} MB");
Kiem("đi hết mọi nơi vẫn chỉ khoảng một nửa như trước", diHet < truoc * 0.6);
VaBoNho.Don(z.Man, moi[0]);
long don = HinhConGiu() - nen;
Console.WriteLine($"dọn khi sắp hết bộ nhớ: còn {don} MB");
Kiem("dọn được hình của nơi khác", don < diHet / 3);
Kiem("quay lại nơi đã dọn vẫn vẽ đúng", Chup(z.Man, moi[7]).AsSpan().SequenceEqual(anhCu[1]));

// 4. hình hỏng, hình không có
Map hu = moi.First(b => b.TileSheets.Any(t => png.ContainsKey(t.ImageSource.Replace('\\', '/').Split('/')[^1])));
hong.UnionWith(hu.TileSheets.Select(t => t.ImageSource.Replace('\\', '/').Split('/')[^1]));
VaBoNho.Don(z.Man, moi.First(b => b != hu));
bool on = true;
try { VaBoNho.NapBanDo(z.Man, hu); for (int i = 0; i < 3; i++) Ve(z.Man, hu); } catch (Exception e) { on = false; Console.WriteLine(e); }
Kiem("hình hỏng thì vẽ trống, không văng", on);

// 5. đổi mùa: hình mùa mới không có thì vẫn phải báo lỗi để game quay về hình cũ
var doi = typeof(VaBoNho).GetField("DoiMua", BindingFlags.Static | BindingFlags.NonPublic)!;
doi.SetValue(null, 1);
var mot = new xTile.Tiles.TileSheet("x", moi[0], "Maps/khong-co", new xTile.Dimensions.Size(1, 1), new xTile.Dimensions.Size(16, 16));
bool bao = false;
try { z.Man.LoadTileSheet(mot); } catch (Microsoft.Xna.Framework.Content.ContentLoadException) { bao = true; }
Kiem("mùa mới không có hình thì vẫn báo lỗi", bao);
mot.ImageSource = "Maps/spring_town";
z.Man.LoadTileSheet(mot);
doi.SetValue(null, 0);
Kiem("mùa mới có hình thì chưa nạp vội", !((Dictionary<xTile.Tiles.TileSheet, Texture2D>)typeof(XnaDisplayDevice).GetField("m_tileSheetTextures", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(z.Man)!).ContainsKey(mot));

Console.WriteLine(loi == 0 ? "ĐẠT" : $"HỎNG {loi} chỗ");
return loi;

sealed class TroChoi : Game
{
    public readonly GraphicsDeviceManager May;
    public TroChoi() => this.May = new GraphicsDeviceManager(this) { PreferredBackBufferWidth = 1280, PreferredBackBufferHeight = 720, GraphicsProfile = GraphicsProfile.HiDef };
}

sealed class Nhat : IMonitor
{
    public readonly List<string> Dong = new();
    public bool IsVerbose => false;
    public void Log(string message, LogLevel level = LogLevel.Trace) { if (level >= LogLevel.Warn) this.Dong.Add(message); }
    public void LogOnce(string message, LogLevel level = LogLevel.Trace) => this.Log(message, level);
    public void VerboseLog(string message) { }
    public void VerboseLog(ref StardewModdingAPI.Framework.Logging.VerboseLogStringHandler message) { }
}

static class NoiDll
{
    /// <summary>DLL của SMAPI ghi số bản khác DLL của game (xTile): lấy theo tên, như trình khởi chạy của game.</summary>
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Noi() => System.Runtime.Loader.AssemblyLoadContext.Default.Resolving += (c, n) =>
        c.Assemblies.FirstOrDefault(a => a.GetName().Name == n.Name) ?? (File.Exists(Path.Combine(AppContext.BaseDirectory, n.Name + ".dll")) ? c.LoadFromAssemblyPath(Path.Combine(AppContext.BaseDirectory, n.Name + ".dll")) : null);
}

// Doc XNB ban PC (LZX) bang ContentManager cua MonoGame + DLL game, xuat JSON (System.Text.Json, gom field).
// Dung: XnbDump <game_dir> <danh_sach_asset.txt> <out_dir> [thu_muc_Content]
// thu_muc_Content (tuy chon): doc XNB tu thu muc khac (vd Content trich tu APK/IPA/Switch) bang DLL cua ban PC.
using System; using System.IO; using System.Reflection; using System.Text.Json; using System.Text.Json.Serialization;
using System.Text.Encodings.Web; using System.Text.Unicode;
using Microsoft.Xna.Framework.Content; using Microsoft.Xna.Framework.Graphics;
class Svc : IServiceProvider, IGraphicsDeviceService {
  public object GetService(Type t) => t == typeof(IGraphicsDeviceService) ? this : null;
  public GraphicsDevice GraphicsDevice => null;
  public event EventHandler<EventArgs> DeviceCreated, DeviceDisposing, DeviceReset, DeviceResetting;
}
class P {
  static int Main(string[] a) {
    string game = a[0];
    AppDomain.CurrentDomain.AssemblyResolve += (s, e) => {
      var p = Path.Combine(game, new AssemblyName(e.Name).Name + ".dll");
      return File.Exists(p) ? Assembly.LoadFrom(p) : null; };
    return Run(a, game);
  }
  [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
  static int Run(string[] a, string game) {
    Assembly.LoadFrom(Path.Combine(game, "Stardew Valley.dll"));
    var cm = new ContentManager(new Svc(), a.Length > 3 ? a[3] : Path.Combine(game, "Content"));
    var opt = new JsonSerializerOptions { IncludeFields = true, WriteIndented = true,
      Encoder = JavaScriptEncoder.Create(UnicodeRanges.All), DefaultIgnoreCondition = JsonIgnoreCondition.Never,
      NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals };
    opt.Converters.Add(new JsonStringEnumConverter());
    int ok = 0, bad = 0;
    foreach (var line in File.ReadAllLines(a[1])) {
      var asset = line.Trim(); if (asset == "") continue;
      try {
        var obj = cm.Load<object>(asset);
        var o = Path.Combine(a[2], asset + ".json"); Directory.CreateDirectory(Path.GetDirectoryName(o));
        File.WriteAllText(o, JsonSerializer.Serialize(obj, obj.GetType(), opt));
        Console.WriteLine("OK\t" + asset + "\t" + obj.GetType().FullName); ok++;
      } catch (Exception ex) { Console.WriteLine("ERR\t" + asset + "\t" + ex.GetType().Name + ": " + ex.Message.Split('\n')[0]); bad++; }
    }
    Console.Error.WriteLine($"ok={ok} err={bad}"); return bad == 0 ? 0 : 1;
  }
}

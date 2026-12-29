#nullable enable
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using AowVN.MenuMod.CamUng;

int hong = 0, so = 0;
void Kiem(string ten, bool dung) { so++; if (!dung) { hong++; Console.WriteLine("HỎNG: " + ten); } }

string goc = Directory.CreateTempSubdirectory("cam-ung").FullName;
int lan = 0;
(CaiCamUng Cai, string Garden) Moi(string? cfg)
{
    string d = Path.Combine(goc, (lan++).ToString()), g = Path.Combine(d, ".garden");
    if (cfg != null) { Directory.CreateDirectory(g); File.WriteAllText(Path.Combine(g, "sdv_mobile_ctrl.cfg"), cfg); }
    return (new CaiCamUng(d), g);
}
string Doc(string g) => File.ReadAllText(Path.Combine(g, "sdv_mobile_ctrl.cfg")).Replace("\r", "");

// máy mới cài: chưa có tệp nào
{
    var (c, g) = Moi(null);
    Kiem("chưa có tệp thì là cần ẩn", c.Kieu == CaiCamUng.CanAn);
    Kiem("máy mới được đổi", c.DoiMacDinh() && c.Kieu == CaiCamUng.ChamVaCan && c.Bat("autotool2", false) && c.Bat("pinchzoom", false));
    c.DatKieu(CaiCamUng.CanAn);
    Kiem("chọn lại cần ẩn thì lần sau không đổi nữa", !c.DoiMacDinh() && c.Kieu == CaiCamUng.CanAn && !c.Bat("autotool2", true));
}
// máy đang dùng bản cũ: giữ mọi dòng khác, kể cả nút tự thêm
{
    var (c, g) = Moi("mode=1\nautotool2=0\npinchzoom=0\nvis_joy_x=0.200\nckey=1|P|80|0.5|0.1|0.05|0.05|0\nckey=2|I|73|0.6|0.1|0.05|0.05|0\nautosavemin=5\n");
    Kiem("máy cũ được đổi", c.DoiMacDinh());
    Kiem("chỉ sửa đúng dòng", Doc(g) == "mode=4\nautotool2=1\npinchzoom=1\nvis_joy_x=0.200\nckey=1|P|80|0.5|0.1|0.05|0.05|0\nckey=2|I|73|0.6|0.1|0.05|0.05|0\nautosavemin=5\n");
}
// người chơi đã tự chọn kiểu khác trong Mod Garden thì giữ nguyên
foreach (int k in new[] { 0, 2, 3, 4 })
{
    var (c, g) = Moi($"mode={k}\npinchzoom=0\n");
    Kiem($"giữ kiểu {k}", !c.DoiMacDinh() && Doc(g) == $"mode={k}\npinchzoom=0\n");
}
// tệp lạ
{
    var (c, g) = Moi("rac\n=1\nMode = 9\nMODE=2\nmode=3\n");
    Kiem("lấy dòng cuối", c.Kieu == CaiCamUng.Cham);
    c.DatKieu(CaiCamUng.CanHien);
    Kiem("gộp dòng trùng", Doc(g) == "rac\n=1\nmode=2\nautotool2=0\n" && c.Kieu == CaiCamUng.CanHien);
    Kiem("không sót tệp tạm", Directory.GetFiles(g).Length == 1);
    c.XinXepNut();
    Kiem("dịch thông báo, giữ phần đuôi", BaoCamUng.Dich("Quick Save Complete! (Ngày 1)") == "Đã lưu nhanh! (Ngày 1)" && BaoCamUng.Dich("Cannot save during a festival.") == "Không thể lưu trong lễ hội.");
    Kiem("thông báo khác để nguyên", BaoCamUng.Dich("Mục Mới trong Nhật ký") == "Mục Mới trong Nhật ký");
    Kiem("xin kéo thả nút", File.Exists(Path.Combine(g, "sdv_mobile_edit.flag")));
}

// hình pixel của nút
{
    string Tep(string ten) { using var d = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(ten)!); return d.ReadToEnd(); }
    var hinh = DocHinh.Doc(Tep("nut-cam-ung")).ToDictionary(h => h.Ten, h => h.Diem);
    Kiem("hình đủ 16x16", hinh.Count >= 28 && hinh.Values.All(d => d.Length == 16 && d.All(h => h.Length == 16)));
    var chu = System.Text.Json.JsonDocument.Parse(Tep("cam-ung-vi")).RootElement.GetProperty("ve");
    // đổi chữ trong cam-ung-vi.json mà quên đổi tên hình thì nút mất hình
    foreach (string ma in new[] { "USE", "ACT", "BAG", "MAP", "QST", "SAVE", "KEY", "HIDE", "EDIT", "CTL", "CHAT", "ROW", "ROT", "SPEC", "SKIP", "DROP", "XFER", "GOP", "XEP", "ESC", "PAUSE", "GRAB", "CAST" })
        Kiem($"nút {ma} có hình", hinh.ContainsKey(chu.GetProperty(ma).GetString()!));
    foreach (string xau in new[] { "@ A\n....", "= k 000000\n@ A\nk", "@ A\n" + string.Concat(Enumerable.Repeat("zzzzzzzzzzzzzzzz\n", 16)) })
    {
        bool bao = false;
        try { DocHinh.Doc(xau).ToList(); } catch (FormatException) { bao = true; }
        Kiem("hình viết sai thì báo", bao);
    }
}

if (args.Length >= 2)
    KiemDll(args[0], args[1..]);

Directory.Delete(goc, true);
Console.WriteLine(hong == 0 ? $"Đạt {so} mục" : $"HỎNG {hong}/{so} mục");
return hong == 0 ? 0 : 1;

// Chạy chính mã trong DLL của mod cảm ứng: đọc tệp cài đặt do menu MOD ghi, và chụm hai ngón
void KiemDll(string dll, string[] thuMuc)
{
    AssemblyLoadContext.Default.Resolving += (n, a) => thuMuc.Select(t => Path.GetFullPath(Path.Combine(t, a.Name + ".dll"))).FirstOrDefault(File.Exists) is { } f ? n.LoadFromAssemblyPath(f) : null;
    Assembly m = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(dll));
    const BindingFlags Het = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    Type tCfg = m.GetType("SDVMobileControls.MobileConfig", true)!, tMay = m.GetType("SDVMobileControls.MobileControlsEngine", true)!;

    // cài đặt: trỏ thẳng đường dẫn vào tệp vừa ghi
    var (c, g) = Moi(null);
    c.DoiMacDinh();
    object cfg = RuntimeHelpers.GetUninitializedObject(tCfg);
    void Gan(object o, string ten, object? v) => o.GetType().GetField(ten, Het)!.SetValue(o, v);
    Gan(cfg, "_path", Path.Combine(g, "sdv_mobile_ctrl.cfg"));
    Gan(cfg, "<CustomKeys>k__BackingField", Activator.CreateInstance(tCfg.GetProperty("CustomKeys")!.PropertyType));
    Gan(cfg, "_preservedNativeKeys", new System.Collections.Generic.Dictionary<string, string>());
    void DocCfg() => tCfg.GetMethod("Reload", Het)!.Invoke(cfg, new object[] { true });
    string Cua(string ten) => tCfg.GetProperty(ten)!.GetValue(cfg)!.ToString()!;
    DocCfg();
    Kiem("mod cảm ứng đọc ra chạm và cần", Cua("Mode") == "TapAndJoystick" && Cua("PinchZoom") == "True" && Cua("AutoTool") == "True");
    foreach (var (k, ten) in new[] { (0, "VirtualGamepad"), (1, "InvisibleJoystick2Btn"), (2, "VisibleJoystick2Btn"), (3, "TapToMove"), (4, "TapAndJoystick") })
    {
        c.DatKieu(k); DocCfg();
        Kiem("kiểu " + ten, Cua("Mode") == ten);
    }
    foreach (var (ma, ten) in new[] { ("pinchzoom", "PinchZoom"), ("autotool2", "AutoTool"), ("autoattack", "AutoAttack"), ("lefthanded", "LeftHandedMobile") })
        foreach (string v in new[] { "0", "1" })
        {
            c.Dat((ma, v)); DocCfg();
            Kiem($"{ma}={v}", Cua(ten) == (v == "1").ToString());
        }
    c.Dat(("buttonscale", "1.30")); DocCfg();
    Kiem("cỡ nút", Math.Abs((float)tCfg.GetProperty("ButtonScale")!.GetValue(cfg)! - 1.3f) < 0.001f);

    KiemVeNut(m, Het);

    // chụm hai ngón
    Type tGame = tMay.GetMethod("UpdateGameplay")!.GetParameters()[1].ParameterType;     // GameTime, để lấy MonoGame
    Assembly mono = tGame.Assembly, game = AssemblyLoadContext.Default.LoadFromAssemblyName(new AssemblyName("Stardew Valley"));
    Type tG1 = game.GetType("StardewValley.Game1", true)!, tOpt = game.GetType("StardewValley.Options", true)!;
    Type tTouch = mono.GetType("Microsoft.Xna.Framework.Input.Touch.TouchLocation", true)!, tTap = mono.GetType("Microsoft.Xna.Framework.Input.Touch.TouchCollection", true)!;
    Type tTrang = mono.GetType("Microsoft.Xna.Framework.Input.Touch.TouchLocationState", true)!, tV2 = mono.GetType("Microsoft.Xna.Framework.Vector2", true)!;
    object g1 = RuntimeHelpers.GetUninitializedObject(tG1), opt = RuntimeHelpers.GetUninitializedObject(tOpt);
    GC.SuppressFinalize(g1);
    tG1.GetField("game1", Het)!.SetValue(null, g1);
    tG1.GetField("instanceOptions", Het)!.SetValue(g1, opt);
    Type tChay = game.GetType("StardewValley.GameRunner", true)!;
    object chay = RuntimeHelpers.GetUninitializedObject(tChay);
    GC.SuppressFinalize(chay);
    FieldInfo ds1 = tChay.GetField("gameInstances", Het)!;
    ds1.SetValue(chay, Activator.CreateInstance(ds1.FieldType));
    tChay.GetField("instance", Het)!.SetValue(null, chay);
    c.DatKieu(4); DocCfg();
    PropertyInfo muc = tOpt.GetProperty("desiredBaseZoomLevel")!;

    float Chum(int rong, int cao, float dau, float tu, float toi)
    {
        object may = RuntimeHelpers.GetUninitializedObject(tMay);
        Gan(may, "_cfg", cfg);
        foreach (string f in new[] { "_rawW", "_vpW" }) Gan(may, f, rong);
        foreach (string f in new[] { "_rawH", "_vpH" }) Gan(may, f, cao);
        foreach (FieldInfo f in tMay.GetFields(Het).Where(f => !f.IsStatic && f.FieldType == typeof(int) && (f.Name.EndsWith("TouchId") || f.Name.StartsWith("_pinchId")))) f.SetValue(may, -1);
        foreach (FieldInfo f in tMay.GetFields(Het).Where(f => !f.IsStatic && typeof(ICollection).IsAssignableFrom(f.FieldType) && !f.FieldType.IsArray && !f.FieldType.IsAbstract)) f.SetValue(may, Activator.CreateInstance(f.FieldType));
        Gan(may, "_verticalToolbar", Activator.CreateInstance(tMay.GetField("_verticalToolbar", Het)!.FieldType, true));
        muc.SetValue(opt, dau);
        MethodInfo ham = tMay.GetMethod("HandlePinchZoom", Het)!;
        void Buoc(float cach, double luc, bool nhac = false)
        {
            Array ds = Array.CreateInstance(tTouch, nhac ? 0 : 2);
            for (int i = 0; i < ds.Length; i++)
                ds.SetValue(Activator.CreateInstance(tTouch, i + 1, Enum.Parse(tTrang, "Moved"), Activator.CreateInstance(tV2, rong / 2f + (i == 0 ? -cach : cach) / 2, cao / 2f)), i);
            ham.Invoke(may, new[] { Activator.CreateInstance(tTap, ds), luc });
        }
        for (int i = 0; i <= 60; i++) Buoc(tu + (toi - tu) * i / 60, i * 0.1);
        Buoc(0, 7, nhac: true);
        return (float)muc.GetValue(opt)!;
    }
    void Muc(string ten, float ra, float dung) { Console.WriteLine($"  {ten}: {ra:0.00}"); Kiem($"{ten}: {ra} thay vì {dung}", Math.Abs(ra - dung) < 0.03f); }
    Muc("iPhone 2556 x 1179 chụm hết cỡ", Chum(2556, 1179, 1, 1100, 60), 0.624f);
    Muc("iPhone 2556 x 1179 tách hết cỡ", Chum(2556, 1179, 1, 60, 1100), 4f);
    Muc("iPhone SE 1334 x 750 chụm hết cỡ", Chum(1334, 750, 1, 700, 45), 0.5f);
    Muc("iPad 2732 x 2048 chụm hết cỡ", Chum(2732, 2048, 1, 1900, 60), 0.667f);
    Muc("tách từ 400 tới 600", Chum(2556, 1179, 1, 400, 600), 600 / 426f);      // 26 điểm đầu dùng để nhận ra là chụm
}

// Chỗ nối cho menu MOD vẽ nút: nhận đúng thứ hàm vẽ được gọi, trả về true thì mod cảm ứng không vẽ nữa
void KiemVeNut(Assembly m, BindingFlags Het)
{
    Type ui = m.GetType("SDVMobileControls.PixelUi", true)!;
    object?[]? nhan = null;
    void Dat(string ten)
    {
        FieldInfo f = ui.GetField(ten, BindingFlags.Public | BindingFlags.Static)!;
        var ts = f.FieldType.GetMethod("Invoke")!.GetParameters().Select(p => Expression.Parameter(p.ParameterType)).ToArray();
        Func<object?[], bool> ghi = x => { nhan = x; return true; };
        f.SetValue(null, Expression.Lambda(f.FieldType, Expression.Invoke(Expression.Constant(ghi), Expression.NewArrayInit(typeof(object), ts.Select(t => Expression.Convert(t, typeof(object))))), ts).Compile());
    }
    Dat("AowVNNut"); Dat("AowVNCan");
    MethodInfo H(string ten) => ui.GetMethod(ten, Het)!;
    ParameterInfo[] ps = H("DrawPixelPill").GetParameters();
    object sb = RuntimeHelpers.GetUninitializedObject(ps[0].ParameterType), o = Activator.CreateInstance(ps[3].ParameterType, 1, 2, 70, 60)!;
    GC.SuppressFinalize(sb);
    object Vai(int v) => Enum.ToObject(ps[5].ParameterType, v);
    object?[] Goi(string ten, params object?[] doi) { nhan = null; H(ten).Invoke(null, doi); return nhan ?? Array.Empty<object?>(); }
    ui.GetProperty("HudOpacity", Het)!.SetValue(null, 0.5f);
    ui.GetProperty("GlobalOpacity", Het)!.SetValue(null, 0.8f);
    ui.GetProperty("PcKeyOpacity", Het)!.SetValue(null, 0.25f);
    Kiem("nối nút thường", Goi("DrawPixelPill", sb, null, null, o, "Lưu", Vai(4), true, 720, -1, 0.6f).Skip(1).SequenceEqual(new object[] { o, "Lưu", 4, true, 0.3f, false }));
    Kiem("nối nút tròn", Goi("DrawPixelMedallion", sb, null, null, o, "Dùng", Vai(2), false, 720).Skip(1).SequenceEqual(new object[] { o, "Dùng", 2, false, 0.8f, true }));
    Kiem("nối nút cảm xúc", Goi("DrawPixelSmileyButton", sb, null, o, false, 720, 1f).Skip(1).SequenceEqual(new object[] { o, "Cảm xúc", 0, false, 0.5f, false }));
    Kiem("nối phím tự thêm", Goi("DrawCustomKeyButton", sb, null, null, o, "P", 2, true, 720, -1, 1f).Skip(1).SequenceEqual(new object[] { o, "P", 102, true, 0.25f, false }));
    object v = Activator.CreateInstance(H("DrawPixelJoystick").GetParameters()[1].ParameterType, 5f, 6f)!;
    Kiem("nối cần", Goi("DrawPixelJoystick", sb, v, 80f, v, true, 720, 0.5f).Skip(1).SequenceEqual(new object[] { v, 80f, v, true, 0.4f }));
}

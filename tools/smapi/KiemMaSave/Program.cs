// KiemMaSave <thư mục game PC có AowVN.MaSave.dll>
// Mở game, tạo nông trại mới, nhét mọi vật phẩm, quái, cây, nhiệm vụ mà game có vào nông trại, rồi so hai cách đọc và ghi:
// XmlSerializer do .NET tự sinh (như game gốc) và AowVN.MaSave.Kho (mã làm sẵn). Khác một byte là hỏng.
using System.Reflection;
using System.Runtime.Loader;
using System.Xml.Serialization;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Monsters;
using StardewValley.Quests;
using StardewValley.TerrainFeatures;

string dir = Path.GetFullPath(args[0]);
Directory.SetCurrentDirectory(dir);
AssemblyLoadContext.Default.Resolving += (c, n) => File.Exists(Path.Combine(dir, n.Name + ".dll")) ? c.LoadFromAssemblyPath(Path.Combine(dir, n.Name + ".dll")) : null;
AssemblyLoadContext.Default.ResolvingUnmanagedDll += (_, n) =>
{
    foreach (string t in new[] { n, "lib" + n, n + ".so", "lib" + n + ".so" })
        if (File.Exists(Path.Combine(dir, t)))
            return System.Runtime.InteropServices.NativeLibrary.Load(Path.Combine(dir, t));
    return IntPtr.Zero;
};
return Chay.Game(dir);

static class Chay
{
    static readonly Type NhanVat = typeof(Character), Noi = typeof(GameLocation), Mon = typeof(Item), NhiemVu = typeof(Quest), Dat = typeof(TerrainFeature);
    static int dat, hong;

    public static int Game(string dir)
    {
        typeof(TitleContainer).GetProperty("Location", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!.SetValue(null, dir);
        new Thread(DieuKhien) { IsBackground = true }.Start();
        using var g = new GameRunner();
        GameRunner.instance = g;
        g.Run();
        return 3; // game tự thoát trước khi kiểm xong
    }

    static void DieuKhien()
    {
        while (Game1.activeClickableMenu is not TitleMenu || Game1.ticks < 10)
            Thread.Sleep(50);
        Thread.Sleep(1000);
        Farmer p = Game1.player;
        p.Name = p.displayName = "Minh";
        p.farmName.Value = "Aow";
        p.favoriteThing.Value = "Ca";
        p.isCustomized.Value = true;
        Game1.whichFarm = 0;
        ((TitleMenu)Game1.activeClickableMenu).createdNewCharacter(true);
        while (Game1.gameMode != Game1.playingGameMode || Game1.currentLocation == null)
            Thread.Sleep(50);
        Game1.delayedActions.Add(new DelayedAction(500, () => // trong luồng của game: luồng khác mà sửa danh sách là game văng
        {
            try { Kiem(); }
            catch (Exception e) { hong++; Console.WriteLine("HỎNG: " + e); }
            Console.WriteLine($"{dat} đạt, {hong} hỏng");
            Environment.Exit(hong > 0 || dat == 0 ? 1 : 0);
        }));
    }

    static byte[] Ghi(XmlSerializer x, object o)
    {
        var m = new MemoryStream();
        x.Serialize(m, o);
        return m.ToArray();
    }

    static object Doc(XmlSerializer x, byte[] b) => x.Deserialize(new MemoryStream(b))!;

    static readonly Dictionary<Type, (XmlSerializer Cu, XmlSerializer Moi)> Bo = new();

    static void So(string ten, Type kieu, Type[] kem, object o)
    {
        if (!Bo.TryGetValue(kieu, out var b))
        {
            b = Bo[kieu] = (kem.Length == 0 ? new XmlSerializer(kieu) : new XmlSerializer(kieu, kem), AowVN.MaSave.Kho.Tao(kieu, kem));
            if (b.Moi.GetType() == typeof(XmlSerializer))
                throw new Exception(ten + " không dùng mã làm sẵn");
        }
        Ghi(b.Cu, o); // lượt đầu bỏ đi: có thuộc tính tự điền giá trị khi được đọc lần đầu (tên nhiệm vụ)
        byte[] cu = Ghi(b.Cu, o), moi = Ghi(b.Moi, o), docCu = Ghi(b.Cu, Doc(b.Cu, cu)), docMoi = Ghi(b.Cu, Doc(b.Moi, cu));
        if (cu.AsSpan().SequenceEqual(moi) && docCu.AsSpan().SequenceEqual(docMoi)) { dat++; return; }
        hong++;
        Console.WriteLine($"HỎNG: {ten}: ghi {cu.Length} và {moi.Length} byte, đọc rồi ghi lại {docCu.Length} và {docMoi.Length} byte");
    }

    static void Kiem()
    {
        var gocCuaLoai = new[] { Mon, NhanVat, NhiemVu, Dat }.ToDictionary(t => t, t => new XmlSerializer(t, new[] { NhanVat, Mon }));
        var ghiDuoc = new Dictionary<Type, bool>();
        bool DuocGhi(object o, Type goc) // vài lớp game không bao giờ ghi vào file lưu (Lantern, Tent), mã gốc cũng báo lỗi
        {
            if (!ghiDuoc.TryGetValue(o.GetType(), out bool r))
            {
                try { Ghi(gocCuaLoai[goc], o); r = true; }
                catch (InvalidOperationException) { Console.WriteLine("bỏ qua " + o.GetType().Name + ": game gốc cũng không ghi được"); }
                ghiDuoc[o.GetType()] = r;
            }
            return r;
        }

        Farm f = Game1.getFarm();
        var ruong = new StardewValley.Objects.Chest(true, "130") { TileLocation = new Vector2(60, 20) };
        f.Objects[ruong.TileLocation] = ruong;
        foreach (var d in ItemRegistry.ItemTypes)
            foreach (string id in d.GetAllIds())
                if (ItemRegistry.Create(d.Identifier + id, 1, 0, true) is { } it && DuocGhi(it, Mon))
                    ruong.Items.Add(it);
        foreach (Type t in typeof(Game1).Assembly.GetTypes().Where(t => !t.IsAbstract && t.GetConstructor(Type.EmptyTypes) != null))
        {
            Type? goc = typeof(Monster).IsAssignableFrom(t) ? NhanVat : NhiemVu.IsAssignableFrom(t) ? NhiemVu : Dat.IsAssignableFrom(t) ? Dat : null;
            if (goc == null)
                continue;
            object o;
            try { o = Activator.CreateInstance(t)!; }
            catch (TargetInvocationException) { continue; }
            if (!DuocGhi(o, goc))
                continue;
            if (o is NPC n) f.characters.Add(n);
            else if (o is Quest q) Game1.player.questLog.Add(q);
            else if (o is TerrainFeature x) f.terrainFeatures[new Vector2(70 + ghiDuoc.Count, 30)] = x;
        }
        Console.WriteLine($"{ruong.Items.Count} vật phẩm, {ghiDuoc.Values.Count(v => v)} lớp");

        So("người chơi", typeof(Farmer), new[] { Mon }, Game1.player);
        foreach (GameLocation l in Game1.locations)
            So(l.Name, Noi, new[] { NhanVat, Mon, Dat }, l);
        So("tùy chọn", typeof(Options), Type.EmptyTypes, Game1.options);
        So("tùy chọn lúc mở", typeof(StartupPreferences), Type.EmptyTypes, new StartupPreferences());
        So("câu nhiệm vụ", typeof(DescriptionElement), new[] { NhanVat, Mon }, new DescriptionElement("Strings\\Quests:x", 1, "a", Game1.getCharacterFromName("Robin")));
        So("cả file lưu", typeof(SaveGame), new[] { NhanVat, Noi, Mon, NhiemVu, Dat }, new SaveGame { player = Game1.player, locations = Game1.locations.ToList(), year = 1, currentSeason = "spring" });
    }
}

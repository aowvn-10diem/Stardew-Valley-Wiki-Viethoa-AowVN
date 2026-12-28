// Chạy thật các hàm thay thế trong ModPc trên DLL game Android (máy tính, không có màn hình).
using System.Reflection;
using System.Runtime.CompilerServices;

static class ThuPc
{
    const BindingFlags B = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    // chèn lời gọi như Harmony prefix vào bản chép của game, và bỏ phần chỉ vẽ, xếp chỗ vì cần game đang chạy
    public static void Tiem(string g)
    {
        var r = new Mono.Cecil.DefaultAssemblyResolver();
        foreach (var d in new[] { g, g + "/smapi-internal", Path.GetDirectoryName(typeof(object).Assembly.Location) })
            r.AddSearchDirectory(d);
        var rp = new Mono.Cecil.ReaderParameters { AssemblyResolver = r };
        var sm = Mono.Cecil.ModuleDefinition.ReadModule(new MemoryStream(File.ReadAllBytes(g + "/StardewModdingAPI.dll")), rp);
        var game = Mono.Cecil.ModuleDefinition.ReadModule(new MemoryStream(File.ReadAllBytes(g + "/StardewValley.dll")), rp);
        var tab = sm.GetType("StardewModdingAPI.Android.ModPc.ShopMenuTabs");
        tab.IsPublic = true;
        foreach (var m in tab.Methods)
            m.IsPublic = true;
        var shop = game.GetType("StardewValley.Menus.ShopMenu");
        foreach (var n in new[] { "initialiseMobileLayout", "rebuildSaleButtons", "setCurrentItem", "setScrollBarToCurrentIndex" })
        foreach (var m in shop.Methods.Where(x => x.Name == n))
        {
            m.Body = new Mono.Cecil.Cil.MethodBody(m);
            m.Body.GetILProcessor().Emit(Mono.Cecil.Cil.OpCodes.Ret);
        }
        foreach (var (n, p) in new[] { ("repositionTabs", "BeforeRepositionTabs"), ("applyTab", "BeforeApplyTab") })
        {
            var m = shop.Methods.First(x => x.Name == n);
            var pre = tab.Methods.First(x => x.Name == p);
            var il = m.Body.GetILProcessor();
            var dau = m.Body.Instructions[0];
            il.InsertBefore(dau, il.Create(Mono.Cecil.Cil.OpCodes.Ldarg_0));
            il.InsertBefore(dau, il.Create(Mono.Cecil.Cil.OpCodes.Call, game.ImportReference(pre)));
            if (pre.ReturnType.Name == "Boolean")
            {
                il.InsertBefore(dau, il.Create(Mono.Cecil.Cil.OpCodes.Brtrue, dau));
                il.InsertBefore(dau, il.Create(Mono.Cecil.Cil.OpCodes.Ret));
            }
        }
        var ms = new MemoryStream();
        sm.Write(ms);
        File.WriteAllBytes(g + "/StardewModdingAPI.dll", ms.ToArray());
        ms = new MemoryStream();
        game.Write(ms);
        File.WriteAllBytes(g + "/StardewValley.dll", ms.ToArray());
    }

    public static void Chay(Assembly sm, byte[] dll)
    {
        int hong = 0;
        foreach (var t in sm.GetTypes().Where(t => t.Namespace == "StardewModdingAPI.Android.ModPc" && !t.ContainsGenericParameters))
        {
            try
            {
                RuntimeHelpers.RunClassConstructor(t.TypeHandle);
                foreach (var f in t.GetFields(B).Where(f => f.IsStatic && typeof(MemberInfo).IsAssignableFrom(f.FieldType)))
                    if (f.GetValue(null) == null)
                    {
                        hong++;
                        Console.WriteLine($"HONG {t.Name}.{f.Name}: không tìm thấy trong game");
                    }
            }
            catch (Exception e)
            {
                hong++;
                while (e.InnerException != null)
                    e = e.InnerException;
                Console.WriteLine($"HONG nạp {t.Name}: {e.Message}");
            }
        }
        // Harmony không chạy được trên .NET máy tính với bản Android, nên Tiem() đã chèn sẵn lời gọi; ở đây chỉ kiểm đích vá có thật
        var tabs = sm.GetType("StardewModdingAPI.Android.ModPc.ShopMenuTabs");
        int dich = 0;
        foreach (var m in tabs.GetMethods(B))
        foreach (var at in m.GetCustomAttributes().Where(x => x.GetType().Name == "HarmonyPatch"))
        {
            dynamic inf = at.GetType().GetField("info").GetValue(at);
            Type dt = inf.declaringType;
            string mn = inf.methodName;
            dich++;
            if (dt.GetMethods(B).Count(x => x.Name == mn) != 1)
            {
                hong++;
                Console.WriteLine("HONG đích vá " + mn);
            }
        }
        Console.WriteLine($"{dich} đích Harmony có thật");
        var a = Assembly.Load(dll);
        var r = (string)a.GetType("Thu").GetMethod("Chay").Invoke(null, null);
        Console.WriteLine(r);
        Console.WriteLine(hong == 0 && !r.Contains("HONG") ? "THU PC: TAT CA DAT" : "THU PC: CO LOI");
    }
}

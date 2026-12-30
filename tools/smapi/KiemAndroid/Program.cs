// KiemAndroid <thư mục SMAPI + game> <thư mục mod> <ra.json> [DLL game PC để so]. Chạy qua kiem_android.py.
// Cho chính bộ nạp của SMAPI (AssemblyLoader.RewriteAssembly) viết lại từng DLL mod rồi ghi những lời gọi không còn trong game.
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Mono.Cecil;

class May : DispatchProxy
{
    public Func<MethodInfo, object[], object> F;

    protected override object Invoke(MethodInfo m, object[] a) => F(m, a);
}

static class P
{
    static object Gia(Type t, Func<MethodInfo, object[], object> f)
    {
        var c = typeof(DispatchProxy).GetMethods().First(m => m.Name == "Create" && m.IsGenericMethod).MakeGenericMethod(t, typeof(May)).Invoke(null, null);
        ((May)c).F = f;
        return c;
    }

    static int Main(string[] a)
    {
        string g = Path.GetFullPath(a[0]);
        AppDomain.CurrentDomain.AssemblyResolve += (_, e) =>
        {
            var n = new AssemblyName(e.Name).Name;
            if (n == "Stardew Valley" && File.Exists(g + "/StardewValley.dll"))
                n = "StardewValley";
            var l = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(x => x.GetName().Name == n);
            if (l != null)
                return l;
            foreach (var d in new[] { g, g + "/smapi-internal" })
                if (File.Exists($"{d}/{n}.dll"))
                    return Assembly.LoadFrom($"{d}/{n}.dll");
            return null;
        };
        if (File.Exists(g + "/Mono.Android.dll"))
            SuaAndroid(g + "/StardewModdingAPI.dll");
        if (Environment.GetEnvironmentVariable("THU_PC") != null)
            ThuPc.Tiem(g);
        So.Nap(a.Length > 3 ? a[3] : null, g + "/StardewValley.dll");
        return Chay(g, a[1], a[2]);
    }

    // SMAPI Android hỏi hệ điều hành thư mục dữ liệu ngay lúc nạp; trên máy tính không có, nên thay bằng đường dẫn cố định (chỉ sửa bản chép để kiểm).
    static void SuaAndroid(string p)
    {
        var r0 = new DefaultAssemblyResolver();
        r0.AddSearchDirectory(Path.GetDirectoryName(p));
        r0.AddSearchDirectory(Path.GetDirectoryName(typeof(object).Assembly.Location));
        using var m = ModuleDefinition.ReadModule(new MemoryStream(File.ReadAllBytes(p)), new ReaderParameters { AssemblyResolver = r0 });
        var il = m.GetType("StardewModdingAPI.EarlyConstants").Methods.First(x => x.Name == ".cctor").Body.Instructions;
        int i = 0;
        while (i < il.Count && !(il[i].Operand is MethodReference r && r.Name == "get_Context"))
            i++;
        if (i == il.Count)
            return;
        int j = i;
        while (!(il[j].Operand is MethodReference q && q.Name == "get_AbsolutePath"))
            j++;
        il[i].OpCode = Mono.Cecil.Cil.OpCodes.Ldstr;
        il[i].Operand = "/tmp";
        for (int k = i + 1; k <= j; k++)
        {
            il[k].OpCode = Mono.Cecil.Cil.OpCodes.Nop;
            il[k].Operand = null;
        }
        m.Architecture = TargetArchitecture.AMD64;
        m.Write(p);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static int Chay(string g, string mods, string ra)
    {
        const BindingFlags B = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        var sm = Assembly.LoadFrom(g + "/StardewModdingAPI.dll");
        Type T(string n) => sm.GetType("StardewModdingAPI." + n, true);
        var log = new List<string>();
        var mon = Gia(
            T("IMonitor"),
            (m, x) =>
            {
                if (m.Name.StartsWith("Log"))
                    log.Add((string)x[0]);
                return m.ReturnType == typeof(bool) ? false : null;
            }
        );
        var al = T("Framework.ModLoading.AssemblyLoader");
        var ld = RuntimeHelpers.GetUninitializedObject(al);
        var fc = al.GetFields(B).FirstOrDefault(x => x.FieldType.Name == "RewrittenAssemblyCache");
        bool android = fc != null;
        void Dat(string f, object v) => al.GetField(f, B).SetValue(ld, v);
        foreach (var n in new[] { "Disposables", "TypeReferenceComparer" })
            if (al.GetField(n, B) is { } fi)
                fi.SetValue(ld, Activator.CreateInstance(fi.FieldType));
        Dat("Monitor", mon);
        Dat("RewriteMods", true);
        Dat("LogTechnicalDetailsForBrokenMods", true);
        // bộ phân giải
        var rt = T("Framework.ModLoading.AssemblyDefinitionResolver");
        var ro = (IAssemblyResolver)Activator.CreateInstance(rt, true);
        var rs = (DefaultAssemblyResolver)rt.GetField("Resolver", B).GetValue(ro);
        foreach (var d in rs.GetSearchDirectories())
            rs.RemoveSearchDirectory(d);
        rs.AddSearchDirectory(g);
        if (Directory.Exists(g + "/smapi-internal"))
            rs.AddSearchDirectory(g + "/smapi-internal");
        rs.AddSearchDirectory(Path.GetDirectoryName(typeof(object).Assembly.Location));
        string svp = File.Exists(g + "/Stardew Valley.dll") ? g + "/Stardew Valley.dll" : g + "/StardewValley.dll";
        var rp = new ReaderParameters { AssemblyResolver = ro };
        var them = rt.GetMethods(B).First(m => m.Name == "AddWithExplicitNames");
        them.Invoke(ro, new object[] { AssemblyDefinition.ReadAssembly(svp, rp), new[] { "StardewValley", "Stardew Valley", "Netcode" } });
        if (File.Exists(g + "/Netcode.dll"))
            them.Invoke(ro, new object[] { AssemblyDefinition.ReadAssembly(g + "/Netcode.dll", rp), new[] { "Netcode" } });
        Dat("AssemblyDefinitionResolver", ro);
        // bảng đổi thư viện
        var pf = sm.GetType("StardewModdingAPI.Constants").GetMethod("GetAssemblyMap", B);
        object map;
        var pt = pf.GetParameters()[0].ParameterType;
        map = pf.Invoke(null, new[] { Enum.Parse(pt, android ? "Android" : "Linux") });
        Dat("AssemblyMap", map);
        var ta = new Dictionary<string, Assembly>();
        foreach (var x in (Assembly[])map.GetType().GetFields(B).Where(f => f.Name.Contains("Targets")).First().GetValue(map))
        foreach (var ty in ModuleDefinition.ReadModule(x.Location, rp).GetTypes())
            if (ty.IsPublic)
                ta[ty.FullName] = x;
        Dat("TypeAssemblies", ta);
        var im = T("Metadata.InstructionMetadata");
        var hs = ((System.Collections.IEnumerable)im.GetMethod("GetHandlers", B).Invoke(Activator.CreateInstance(im, true), new object[] { false, true, true }))
            .Cast<object>()
            .ToArray();
        var ht = T("Framework.ModLoading.IInstructionHandler");
        var ha = Array.CreateInstance(ht, hs.Length);
        hs.CopyTo(ha, 0);
        Dat("InstructionHandlers", ha);
        if (android)
        {
            fc.SetValue(ld, RuntimeHelpers.GetUninitializedObject(fc.FieldType));
        }
        var mt = T("Framework.IModMetadata");
        var md = Gia(
            mt,
            (m, x) =>
                m.ReturnType == mt ? null
                : m.ReturnType.IsValueType && m.ReturnType != typeof(void) ? Activator.CreateInstance(m.ReturnType)
                : null
        );
        var rw = al.GetMethod("RewriteAssembly", B);
        foreach (var x in Directory.GetDirectories(mods))
            if (Directory.GetFiles(x, "*.dll").Length > 0)
                rs.AddSearchDirectory(x);
        var kq = new SortedDictionary<string, object>();
        foreach (var md0 in Directory.GetDirectories(mods).OrderBy(x => x))
        foreach (var f in Directory.GetFiles(md0, "*.dll", SearchOption.AllDirectories))
        {
            log.Clear();
            string loi = null;
            AssemblyDefinition d = null;
            string[] voK = new string[0];
            string[] thieu = new string[0];
            string[] may = new string[0];
            int so = 0;
            var hong = new SortedSet<string>();
            try
            {
                d = AssemblyDefinition.ReadAssembly(
                    new MemoryStream(File.ReadAllBytes(f)),
                    new ReaderParameters(ReadingMode.Immediate) { AssemblyResolver = ro, InMemory = true }
                );
                if (!d.MainModule.AssemblyReferences.Any(r => r.Name is "StardewModdingAPI" or "StardewValley" or "Stardew Valley"))
                {
                    continue;
                }
                var vo0 = So.TimVo(d.MainModule);
                string[] vo = vo0;
                rw.Invoke(ld, new object[] { md, d, new HashSet<string>(), "" });
                voK = vo;
                {
                    var ms = new MemoryStream();
                    d.Write(ms);
                    ms.Position = 0;
                    using var d2 = AssemblyDefinition.ReadAssembly(ms, new ReaderParameters { AssemblyResolver = ro });
                    thieu = So.Thieu(d2.MainModule);
                    if (Environment.GetEnvironmentVariable("THU_PC") != null)
                        ThuPc.Chay(sm, ms.ToArray());
                }
                may = So.May(d.MainModule);
                so = log.Count(x => x.Contains("to fix"));
            }
            catch (Exception e)
            {
                var i = e;
                while (i.InnerException != null)
                    i = i.InnerException;
                loi = i.GetType().Name + ": " + (i is NullReferenceException ? i.StackTrace.Split("\n")[0] + " " : "") + i.Message.Split('\n')[0];
            }

            foreach (var x in log.Where(x => x.Contains("Broken code")))
                hong.Add(x.Trim());
            kq[Path.GetRelativePath(mods, f)] = new
            {
                hong = hong.ToArray(),
                sua = log.Where(x => x.Contains("to fix")).Select(x => x.Trim()).ToArray(),
                loi,
                va = voK,
                thieu,
                may,
            };
        }
        File.WriteAllText(
            ra,
            JsonSerializer.Serialize(
                kq,
                new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }
            )
        );
        Console.WriteLine($"{kq.Count} DLL");
        return 0;
    }
}

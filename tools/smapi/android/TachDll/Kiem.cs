using Mono.Cecil;

/// <summary>Không có máy Android ở nơi dựng, nên kiểm tĩnh: mọi lớp, hàm, trường mà SMAPI, vỏ app và menu MOD gọi tới phải có thật trong bộ DLL sẽ nằm trên máy.</summary>
static class Kiem
{
    public static int Chay(string dir, string[] dll)
    {
        var r = new DefaultAssemblyResolver();
        foreach (string x in r.GetSearchDirectories())
            r.RemoveSearchDirectory(x);
        r.AddSearchDirectory(dir);
        var loi = new SortedSet<string>();
        int n = 0;
        foreach (string t in dll)
        {
            var m = ModuleDefinition.ReadModule(Path.Combine(dir, t), new ReaderParameters { AssemblyResolver = r });
            foreach (MemberReference x in m.GetMemberReferences().Concat<MemberReference>(m.GetTypeReferences()))
            {
                if (x.DeclaringType is ArrayType)
                    continue; // hàm của mảng do máy ảo tự sinh
                n++;
                try
                {
                    if (x.Resolve() is null)
                        loi.Add($"{t}: {x.FullName}");
                }
                catch (AssemblyResolutionException e) { loi.Add($"{t}: thiếu {e.AssemblyReference.Name}"); }
            }
        }

        int doi = 0;
        if (File.Exists(Path.Combine(dir, "SMAPIGameLoader.dll")))   // bản iOS không có vỏ này
        {
            // launcher đổi mọi chỗ game dùng MainActivity sang SMAPIActivity ngay trên máy; thiếu hàm nào là lần mở đầu tiên báo lỗi
            var game = ModuleDefinition.ReadModule(Path.Combine(dir, "StardewValley.dll"), new ReaderParameters { AssemblyResolver = r });
            var chu = ModuleDefinition.ReadModule(Path.Combine(dir, "SMAPIGameLoader.dll"), new ReaderParameters { AssemblyResolver = r }).GetType("Launcher.SMAPIActivity");
            const string Main = "StardewValley.MainActivity";
            foreach (var i in game.GetTypes().Where(t => t.FullName != Main && !t.FullName.StartsWith(Main + "/")).SelectMany(t => t.Methods).Where(h => h.HasBody).SelectMany(h => h.Body.Instructions))
            {
                if (i.Operand is not MemberReference { DeclaringType.FullName: Main } c || (c is FieldReference && c.Name == "instance"))
                    continue;
                doi++;
                string ten = c.FullName.Replace(Main + "::", "::");
                bool co = false;
                for (TypeDefinition? t = chu; t != null && !co; t = t.BaseType?.Resolve())
                    co = c is FieldReference
                        ? t.Fields.Any(f => f.IsPublic && f.FullName.Replace(t.FullName + "::", "::") == ten)
                        : t.Methods.Any(f => f.IsPublic && f.FullName.Replace(t.FullName + "::", "::") == ten);
                if (!co)
                    loi.Add("SMAPIActivity thiếu " + c.FullName);
            }
        }
        Console.WriteLine($"{n} lời gọi giữa các DLL, {doi} chỗ game gọi MainActivity, {loi.Count} lỗi");
        foreach (string x in loi)
            Console.WriteLine(" - " + x);
        return loi.Count == 0 ? 0 : 1;
    }
}

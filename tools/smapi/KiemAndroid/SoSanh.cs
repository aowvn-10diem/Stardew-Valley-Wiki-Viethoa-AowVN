using Mono.Cecil;
using Mono.Cecil.Cil;

// So lời gọi "bằng tên" (Harmony, AccessTools, reflection) với game PC và game Android; và lời gọi không giải được sau khi SMAPI viết lại.
static class So
{
    static ModuleDefinition pc,
        an;
    static HashSet<string> tenPc = new(),
        tenAn = new();

    public static void Nap(string p, string a)
    {
        if (p == null)
            return;
        pc = Doc(p);
        an = Doc(a);
        foreach (var (m, h) in new[] { (pc, tenPc), (an, tenAn) })
        foreach (var t in m.GetTypes())
        {
            foreach (var x in t.Fields)
                h.Add(x.Name);
            foreach (var x in t.Methods)
                h.Add(x.Name);
            foreach (var x in t.Properties)
                h.Add(x.Name);
        }
    }

    static ModuleDefinition Doc(string p)
    {
        var r = new DefaultAssemblyResolver();
        r.AddSearchDirectory(Path.GetDirectoryName(p));
        r.AddSearchDirectory(Path.GetDirectoryName(typeof(object).Assembly.Location));
        return ModuleDefinition.ReadModule(p, new ReaderParameters { AssemblyResolver = r });
    }

    static IEnumerable<TypeDefinition> Cha(TypeDefinition t)
    {
        while (t != null)
        {
            yield return t;
            try
            {
                t = t.BaseType?.Resolve();
            }
            catch
            {
                t = null;
            }
        }
    }

    static bool Co(ModuleDefinition m, string type, string ten, string[] ds)
    {
        var t = m.GetType(type);
        if (t == null)
            return false;
        foreach (var c in Cha(t))
        {
            if (ds == null)
            {
                if (c.Methods.Any(x => x.Name == ten) || c.Fields.Any(x => x.Name == ten) || c.Properties.Any(x => x.Name == ten))
                    return true;
            }
            else if (
                c.Methods.Any(x => x.Name == ten && x.Parameters.Count == ds.Length && x.Parameters.Select(q => q.ParameterType.FullName.TrimEnd('&')).SequenceEqual(ds))
            )
                return true;
        }
        return false;
    }

    static string Xet(string type, string ten, string[] ds)
    {
        if (pc == null || pc.GetType(type) == null)
            return null;
        if (!Co(pc, type, ten, ds))
            return null;
        if (Co(an, type, ten, ds))
            return null;
        return type
            + "::"
            + ten
            + (ds == null ? "" : "(" + string.Join(",", ds) + ")")
            + (
                an.GetType(type) == null ? " (không có lớp)"
                : ds != null && Co(an, type, ten, null) ? " (khác tham số)"
                : ""
            );
    }

    static readonly HashSet<string> Goi = new()
    {
        "Method",
        "DeclaredMethod",
        "Field",
        "DeclaredField",
        "Property",
        "DeclaredProperty",
        "PropertyGetter",
        "PropertySetter",
        "DeclaredPropertyGetter",
        "DeclaredPropertySetter",
        "GetMethod",
        "GetField",
        "GetProperty",
        "FieldRefAccess",
        "StaticFieldRefAccess",
        "RequireMethod",
        "Constructor",
        "DeclaredConstructor",
        "GetConstructor",
        "RequireConstructor",
        "CodeInstruction",
        "Call",
        "LoadField",
        "StoreField",
    };

    public static string[] TimVo(ModuleDefinition m)
    {
        var kq = new SortedSet<string>();
        if (pc == null)
            return kq.ToArray();
        void Them(string x)
        {
            if (x != null)
                kq.Add(x);
        }
        foreach (var t in m.GetTypes())
        {
            string lop = null;
            foreach (var at in t.CustomAttributes.Where(x => x.AttributeType.Name == "HarmonyPatch"))
                DocAt(at, ref lop, Them, null);
            foreach (var me in t.Methods)
            {
                string l2 = lop;
                foreach (var at in me.CustomAttributes.Where(x => x.AttributeType.Name == "HarmonyPatch"))
                    DocAt(at, ref l2, Them, null);
                if (!me.HasBody)
                    continue;
                var il = me.Body.Instructions;
                for (int i = 0; i < il.Count; i++)
                {
                    if (il[i].OpCode == OpCodes.Ldtoken && il[i].Operand is TypeReference tr)
                    {
                        string ten = null;
                        var ds = new List<string>();
                        bool mang = false;
                        int j = i + 1;
                        string goi = null;
                        for (; j < il.Count && j < i + 45; j++)
                        {
                            var o = il[j];
                            if (o.OpCode == OpCodes.Ldstr && ten == null)
                                ten = (string)o.Operand;
                            else if (o.OpCode == OpCodes.Newarr && o.Operand is TypeReference q && q.FullName == "System.Type")
                                mang = true;
                            else if (o.OpCode == OpCodes.Ldtoken && o.Operand is TypeReference q2)
                            {
                                if (!mang)
                                    break;
                                ds.Add(q2.FullName);
                            }
                            else if (o.Operand is MethodReference mr && (o.OpCode == OpCodes.Call || o.OpCode == OpCodes.Callvirt || o.OpCode == OpCodes.Newobj))
                            {
                                if (mr.Name is "GetTypeFromHandle" or "MakeByRefType" or "Empty")
                                {
                                    if (mr.Name == "Empty")
                                        mang = true;
                                    continue;
                                }
                                goi = mr.Name;
                                break;
                            }
                        }
                        if (goi != null && Goi.Contains(goi))
                        {
                            if (goi.Contains("Constructor"))
                            {
                                if (mang)
                                    Them(Xet(tr.FullName, ".ctor", ds.ToArray()));
                            }
                            else if (ten != null)
                                Them(Xet(tr.FullName, ten, mang ? ds.ToArray() : null));
                        }
                    }
                    else if (il[i].OpCode == OpCodes.Ldstr && il[i].Operand is string s)
                    {
                        var k = s.Split(':');
                        if (k.Length == 2 && k[0].StartsWith("StardewValley."))
                            Them(Xet(k[0], k[1], null));
                        // helper.Reflection.GetField(obj,"tên")
                        for (int j = i + 1; j < il.Count && j < i + 4; j++)
                            if (il[j].Operand is MethodReference r && r.DeclaringType.Name == "IReflectionHelper")
                            {
                                if (tenPc.Contains(s) && !tenAn.Contains(s))
                                    kq.Add("?::" + s);
                                break;
                            }
                    }
                }
            }
        }
        return kq.ToArray();
    }

    static void DocAt(CustomAttribute at, ref string lop, Action<string> them, string _)
    {
        string ten = null;
        string[] ds = null;
        bool ct = false;
        foreach (var a in at.ConstructorArguments)
        {
            if (a.Value is TypeReference t)
                lop = t.FullName;
            else if (a.Value is string s)
                ten = s;
            else if (a.Type.Name == "MethodType")
            {
                int v = Convert.ToInt32(a.Value);
                if (v == 3)
                    ct = true;
            }
            else if (a.Value is CustomAttributeArgument[] ar && a.Type.FullName == "System.Type[]")
                ds = ar.Select(x => (x.Value as TypeReference)?.FullName).ToArray();
        }
        if (lop == null)
            return;
        if (ct)
        {
            if (ds != null)
                them(Xet(lop, ".ctor", ds));
        }
        else if (ten != null)
            them(Xet(lop, ten, ds));
    }

    public static string[] Thieu(ModuleDefinition m)
    {
        var kq = new SortedSet<string>();
        foreach (var r in m.GetMemberReferences())
        {
            var s = (r.DeclaringType is TypeSpecification ts ? ts.ElementType : r.DeclaringType)?.Scope?.Name ?? "";
            if (r.DeclaringType is ArrayType)
                continue;
            try
            {
                var o = r.Resolve();
                if (o == null)
                    kq.Add(s + " | " + r.FullName);
                else if (s.StartsWith("StardewModdingAPI") || s.StartsWith("SMAPI"))
                {
                    bool ho =
                        o is MethodDefinition md && (md.IsPublic || md.IsFamily || md.IsFamilyOrAssembly)
                        || o is FieldDefinition fd && (fd.IsPublic || fd.IsFamily || fd.IsFamilyOrAssembly);
                    for (var t = ((MemberReference)o).DeclaringType.Resolve(); t != null; t = t.DeclaringType)
                        ho &= t.IsPublic || t.IsNestedPublic;
                    if (!ho)
                        kq.Add("KHONG CONG KHAI | " + r.FullName);
                }
            }
            catch (AssemblyResolutionException)
            {
                kq.Add("thư viện | " + s);
            }
            catch (Exception e)
            {
                kq.Add("? " + r.FullName + " " + e.GetType().Name);
            }
        }
        return kq.ToArray();
    }

    public static string[] May(ModuleDefinition m) =>
        m.GetTypes()
            .SelectMany(t => t.Methods)
            .Where(x => x.IsPInvokeImpl && x.PInvokeInfo != null)
            .Select(x => x.PInvokeInfo.Module.Name.ToLower())
            .Distinct()
            .OrderBy(x => x)
            .ToArray();
}

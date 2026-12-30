#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Code = Mono.Cecil.Cil.Code;
using StardewModdingAPI;

namespace AowVN.TuongThich
{
    /// <summary>Lớp cũ mà các hàm trong lớp này đóng thế. Hàm tĩnh, tham số đầu là vật đang gọi; trường cũ là cặp get_/set_; hàm tạo cũ tên TaoMoi.</summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    internal sealed class CuAttribute : Attribute
    {
        public readonly string Lop;
        public CuAttribute(string lop) => this.Lop = lop;
    }

    /// <summary>
    /// Sửa DLL của mod ngay lúc SMAPI nạp, trong bộ nhớ, tệp trên máy giữ nguyên:
    /// 1. Lời gọi tới thứ không còn trong game được trỏ sang hàm thay thế ở MaCu.cs.
    /// 2. Trường game đổi từ kiểu thường sang kiểu Net thì chèn thêm bước đọc, ghi .Value.
    /// 3. Người chơi đã bấm Chạy thử mà vẫn còn chỗ không có gì thay: chỉ đúng câu lệnh đó báo lỗi khi chạy tới. Không làm vậy thì cả hàm chứa nó không chạy được câu nào.
    /// Chỉ đụng vào lời gọi không tìm thấy trong game, nên mod đang chạy tốt không đổi gì.
    /// </summary>
    internal static class VaMaCu
    {
        [ThreadStatic] private static bool Ep;
        private static Dictionary<string, List<MethodInfo>>? Bang;
        /// <summary>Mod đã được sửa lúc nạp: mã mod, những chỗ đã thay, những chỗ còn trống.</summary>
        public static readonly Dictionary<string, (List<string> DaThay, List<string> ConTrong)> DaSua = new(StringComparer.OrdinalIgnoreCase);
        private static Action<string> Log = _ => { };

        public static void Dung(Harmony h, Action<string> log)
        {
            Log = log;
            Type nap = AccessTools.TypeByName("StardewModdingAPI.Framework.ModLoading.AssemblyLoader") ?? throw new MissingMemberException("AssemblyLoader");
            h.Patch(AccessTools.Method(nap, "Load"), prefix: new HarmonyMethod(typeof(VaMaCu), nameof(TruocNap)));
            h.Patch(AccessTools.Method(nap, "RewriteAssembly"), prefix: new HarmonyMethod(typeof(VaMaCu), nameof(TruocVa)), postfix: new HarmonyMethod(typeof(VaMaCu), nameof(SauVa)));
        }

        private static void TruocNap(bool assumeCompatible) => Ep = assumeCompatible;

        private static void TruocVa(object mod, AssemblyDefinition assembly, out bool __state)
        {
            __state = false;
            string ma = (mod as IModInfo)?.Manifest?.UniqueID ?? "?";
            try { __state = Va(assembly.MainModule, ma, false); }
            catch (Exception e) { Log($"Không đỡ được mã cũ trong {assembly.Name.Name} ({ma}): {e}"); }
        }

        private static void SauVa(object mod, AssemblyDefinition assembly, ref bool __result, bool __state)
        {
            __result |= __state;
            // tới đây SMAPI đã trỏ thành viên của lớp này sang chỗ mới, còn sót tên lớp ở lệnh ép kiểu
            foreach (TypeReference t in assembly.MainModule.GetTypeReferences().Where(t => t.FullName == "StardewValley.Locations.BuildableGameLocation" && Khong(t)).ToArray()) __result |= ThanhKieu(assembly.MainModule, t, typeof(StardewValley.GameLocation));
            // SMAPI đã thay xong phần của nó, còn sót gì thì đó là chỗ không ai đỡ được
            string ma = (mod as IModInfo)?.Manifest?.UniqueID ?? "?";
            try { __result |= Va(assembly.MainModule, ma, true, !Ep); }
            catch (Exception e) { Log($"Không khoanh được chỗ hỏng trong {assembly.Name.Name} ({ma}): {e}"); }
        }

        private static Dictionary<string, List<MethodInfo>> LapBang()
        {
            var b = new Dictionary<string, List<MethodInfo>>();
            foreach (Type t in typeof(VaMaCu).Assembly.GetTypes())
                foreach (CuAttribute cu in t.GetCustomAttributes<CuAttribute>())
                    foreach (MethodInfo m in t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly))
                    {
                        string k = cu.Lop + "::" + (m.Name == "TaoMoi" ? ".ctor" : m.Name);
                        if (!b.TryGetValue(k, out var l)) b[k] = l = new();
                        l.Add(m);
                    }
            return b;
        }

        private static bool Khong(MemberReference r)
        {
            try { return r switch { FieldReference f => f.Resolve() == null, MethodReference m => m.Resolve() == null, TypeReference t => t.Resolve() == null, _ => false }; }
            catch (AssemblyResolutionException) { return false; }     // DLL chưa nạp, không phải mã game
        }

        /// <summary>SMAPI chỉ xét lời gọi vào StardewModdingAPI, Stardew Valley và Netcode.</summary>
        private static bool NgoaiSmapi(TypeReference t) => t.GetElementType() is var g && g.Scope is AssemblyNameReference { Name: not ("StardewModdingAPI" or "Stardew Valley" or "StardewValley" or "Netcode") } a && a.Name != typeof(VaMaCu).Assembly.GetName().Name;

        private static bool CuaGame(TypeReference? t) => t != null && (t.FullName.StartsWith("StardewValley.", StringComparison.Ordinal) || t.FullName.StartsWith("Netcode.", StringComparison.Ordinal)
            || t.FullName.StartsWith("StardewModdingAPI.", StringComparison.Ordinal) || t.FullName.StartsWith("Microsoft.Xna.Framework.", StringComparison.Ordinal) || t.FullName.StartsWith("xTile.", StringComparison.Ordinal)
            || t.FullName.StartsWith("AowVN.TuongThich.LopDaMat", StringComparison.Ordinal) || t.FullName == "AowVN.TuongThich.KieuDaMat");

        /// <param name="khoanh">Có khoanh những chỗ không có gì thay hay không.</param>
        /// <param name="chiNgoaiSmapi">Chỉ khoanh lời gọi vào DLL mà SMAPI không xét (StardewValley.GameData, MonoGame). SMAPI vẫn nạp mod loại này rồi game văng, nên phải khoanh cả khi chưa bấm Chạy thử.</param>
        /// <returns>true nếu có đổi.</returns>
        internal static bool Va(ModuleDefinition m, string ma, bool khoanh, bool chiNgoaiSmapi = false)
        {
            Bang ??= LapBang();
            bool doi = false;
            doi = khoanh ? LapKieu(m, chiNgoaiSmapi) : DoiKieu(m) | StructThanhLop(m, ma);
            List<string> thay = new(), trong = new();
            foreach (MethodDefinition h in m.GetTypes().SelectMany(t => t.Methods).Where(x => x.HasBody).ToArray())
            {
                bool dai = false;
                foreach (Instruction i in h.Body.Instructions.ToArray())
                {
                    if (i.Operand is not MemberReference r || r is TypeReference || r.DeclaringType is ArrayType || !CuaGame(r.DeclaringType) || chiNgoaiSmapi && !NgoaiSmapi(r.DeclaringType) || !Khong(r)) continue;
                    if (TimThay(m, i, r) is { } moi)
                    {
                        if (i.OpCode == OpCodes.Ldflda || i.OpCode == OpCodes.Ldsflda) { LayDiaChi(h, i, m.ImportReference(moi.ReturnType)); dai = true; }
                        i.OpCode = i.OpCode == OpCodes.Ldftn || i.OpCode == OpCodes.Ldvirtftn ? OpCodes.Ldftn : OpCodes.Call;
                        i.Operand = m.ImportReference(moi);
                        thay.Add(Ngan(r));
                        doi = true;
                    }
                    else if (r is FieldReference f && QuaNet(m, h, i, f)) { thay.Add(Ngan(r)); doi = dai = true; }
                    else if (r is FieldReference g && i.OpCode == OpCodes.Stfld && NgoaiSmapi(g.DeclaringType) && g.DeclaringType.Namespace.StartsWith("StardewValley.GameData", StringComparison.Ordinal))
                    {
                        // khai thêm một mục mà bản game này chưa có: game cũng không đọc nó, bỏ qua là đủ, phần còn lại của dữ liệu vẫn dùng được
                        (i.OpCode, i.Operand) = (OpCodes.Pop, null);
                        h.Body.GetILProcessor().InsertAfter(i, Instruction.Create(OpCodes.Pop));
                        thay.Add(Ngan(r) + " (bỏ qua)"); doi = dai = true;
                    }
                    else if (khoanh && ChoTrong(m, h, i, r)) { trong.Add(Ngan(r)); doi = dai = true; }
                }
                if (dai) NoiRong(h.Body);
            }
            if (thay.Count == 0 && trong.Count == 0) return doi;
            lock (DaSua)
            {
                if (!DaSua.TryGetValue(ma, out var co)) DaSua[ma] = co = (new(), new());
                co.DaThay.AddRange(thay.Distinct().Where(s => !co.DaThay.Contains(s)));
                co.ConTrong.AddRange(trong.Distinct().Where(s => !co.ConTrong.Contains(s)));
            }
            Log($"Đỡ mã cũ trong {m.Name} ({ma}): thay {string.Join(", ", thay.Distinct())}" + (trong.Count > 0 ? $"; để trống {string.Join(", ", trong.Distinct())}" : ""));
            return doi;
        }

        /// <summary>Kiểu bị dời chỗ, đổi tên mà SMAPI không theo được: kiểu lồng nhau, kiểu nằm trong thuộc tính [HarmonyPatch(typeof(...))].</summary>
        private static bool DoiKieu(ModuleDefinition m)
        {
            bool doi = false;
            foreach (TypeReference t in m.GetTypeReferences().ToArray())
            {
                if (t.DeclaringType is { FullName: "StardewValley.PathFindController" } ngoai) { ngoai.Namespace = "StardewValley.Pathfinding"; doi = true; }
                else if (t.FullName == "LocationWeather") doi |= ThanhKieu(m, t, typeof(StardewValley.Network.LocationWeather));
                else if (t.Namespace == "StardewModdingAPI.Events" && typeof(VaMaCu).Assembly.GetType("AowVN.TuongThich.SuKienCu." + t.Name) is { } skc && Khong(t)) doi = SuKienCu.Phat.Can = ThanhKieu(m, t, skc);
                else if (t.FullName == "StardewValley.GameLocation/LocationContext") doi |= ThanhKieu(m, t, typeof(MaCu.LocationContextCu));
#if !ANDROID
                else if (t.FullName == "StardewValley.BluePrint" && Khong(t)) doi |= ThanhKieu(m, t, typeof(StardewValley.Menus.CarpenterMenu.BlueprintEntry));
#endif
                else if (t.FullName == "Netcode.NetFieldBase`2/FieldChange" && Khong(t))
                {
                    // hàm nhận báo thay đổi: trước lồng trong NetFieldBase<T, TSelf>, nay đứng riêng là FieldChange<TSelf, T>
                    foreach (GenericInstanceType g in m.GetMemberReferences().SelectMany(r => r is MethodReference h ? h.Parameters.Select(p => p.ParameterType).Append(r.DeclaringType) : new[] { r.DeclaringType }).OfType<GenericInstanceType>().Where(g => g.ElementType.FullName == t.FullName).Distinct().ToArray())
                        if (g.GenericArguments.Count == 2) (g.GenericArguments[0], g.GenericArguments[1]) = (g.GenericArguments[1], g.GenericArguments[0]);
                    doi |= ThanhKieu(m, t, typeof(Netcode.FieldChange<,>));
                }
            }
            foreach (Mono.Cecil.ICustomAttributeProvider p in m.GetTypes().SelectMany(t => t.Methods.Cast<Mono.Cecil.ICustomAttributeProvider>().Append(t)).ToArray())
                if (p.HasCustomAttributes)
                {
                    // dấu null của trình biên dịch mới, .NET trong game chưa có lớp này: Harmony đọc tới là lỗi, bỏ đi không ảnh hưởng gì
                    foreach (CustomAttribute a in p.CustomAttributes.Where(a => a.AttributeType is not TypeDefinition && a.AttributeType.FullName is "System.Runtime.CompilerServices.NullableContextAttribute" or "System.Runtime.CompilerServices.NullableAttribute").ToArray())
                        if (a.AttributeType is not TypeDefinition) { p.CustomAttributes.Remove(a); doi = true; }
                    foreach (CustomAttribute a in p.CustomAttributes.Where(a => a.AttributeType.Name.StartsWith("Harmony", StringComparison.Ordinal)))
                        for (int i = 0; i < a.ConstructorArguments.Count; i++)
                        {
                            CustomAttributeArgument c = a.ConstructorArguments[i];
                            if (KieuMoi(m, c) is { } moi) { a.ConstructorArguments[i] = moi; doi = true; }
                            else if (c.Value is CustomAttributeArgument[] ds)
                                for (int k = 0; k < ds.Length; k++) if (KieuMoi(m, ds[k]) is { } n) { ds[k] = n; doi = true; }
                        }
                }
            return doi;
        }

        /// <summary>
        /// Kiểu trước là struct, nay là class (như ItemStockInformation). Mod dịch theo loại cũ mà để nguyên thì .NET sập cả game khi dịch hàm, không bắt được lỗi.
        /// Đổi khai báo sang class và sửa các chỗ lấy địa chỉ của biến struct.
        /// </summary>
        private static bool StructThanhLop(ModuleDefinition m, string ma)
        {
            MethodDefinition[] ham = m.GetTypes().SelectMany(t => t.Methods).Where(h => h.HasBody).ToArray();
            foreach (MethodDefinition h in ham) _ = h.Body.Instructions.Count;     // Cecil chỉ biết là struct sau khi đọc chữ ký trong thân hàm
            var doi = new HashSet<TypeReference>();
            foreach (TypeReference t in m.GetTypeReferences())
                try { if (t.IsValueType && CuaGame(t) && t.Resolve() is { IsValueType: false }) doi.Add(t); } catch (AssemblyResolutionException) { }
            if (doi.Count == 0) return false;
            foreach (TypeReference t in doi) t.IsValueType = false;
            bool La(TypeReference? t) => t != null && doi.Contains(t);
            foreach (MethodDefinition h in ham)
            {
                ILProcessor il = h.Body.GetILProcessor();
                bool dai = false;
                foreach (Instruction i in h.Body.Instructions.ToArray())
                {
                    var bien = i.Operand as VariableDefinition;
                    var ts = i.Operand as ParameterDefinition;
                    bool diaChiBien = (i.OpCode.Code is Code.Ldloca or Code.Ldloca_S) && La(bien?.VariableType) || (i.OpCode.Code is Code.Ldarga or Code.Ldarga_S) && La(ts?.ParameterType);
                    bool quaRef = ThamSo(h, i) is { ParameterType: ByReferenceType br } && La(br.ElementType);
                    bool diaChiKhac = (i.OpCode == OpCodes.Ldflda || i.OpCode == OpCodes.Ldsflda) && La((i.Operand as FieldReference)?.FieldType) || i.OpCode == OpCodes.Ldelema && La(i.Operand as TypeReference);
                    if (!diaChiBien && !quaRef && !diaChiKhac) continue;
                    Instruction? dung = NoiDung(i);
                    if (dung?.Previous?.OpCode == OpCodes.Constrained) continue;     // địa chỉ của biến class cũng hợp lệ ở đây
                    bool tao = dung?.OpCode == OpCodes.Call && dung.Operand is MethodReference { Name: ".ctor" }, rong = dung?.OpCode == OpCodes.Initobj;
                    bool thanhVien = dung == null || dung.OpCode == OpCodes.Ldfld || dung.OpCode == OpCodes.Ldflda || dung.OpCode == OpCodes.Stfld
                        || !tao && (dung.OpCode == OpCodes.Call || dung.OpCode == OpCodes.Callvirt) && dung.Operand is MethodReference { HasThis: true } g && La(g.DeclaringType);
                    dai = true;
                    if (thanhVien)
                    {
                        if (diaChiBien) i.OpCode = bien != null ? OpCodes.Ldloc : OpCodes.Ldarg;
                        else if (quaRef) il.InsertAfter(i, il.Create(OpCodes.Ldind_Ref));
                        else if (i.OpCode == OpCodes.Ldelema) (i.OpCode, i.Operand) = (OpCodes.Ldelem_Ref, null);
                        else i.OpCode = i.OpCode == OpCodes.Ldflda ? OpCodes.Ldfld : OpCodes.Ldsfld;
                    }
                    else if ((tao || rong) && diaChiBien)
                    {
                        Instruction cat = bien != null ? il.Create(OpCodes.Stloc, bien) : il.Create(OpCodes.Starg, ts);
                        TypeReference kieu = bien?.VariableType ?? ts!.ParameterType;
                        (i.OpCode, i.Operand) = (OpCodes.Nop, null);
                        if (tao) dung!.OpCode = OpCodes.Newobj;
                        else if (kieu.Resolve().Methods.FirstOrDefault(x => x.IsConstructor && !x.IsStatic && x.IsPublic && x.Parameters.Count == 0) is { } c) (dung!.OpCode, dung.Operand) = (OpCodes.Newobj, m.ImportReference(c));
                        else (dung!.OpCode, dung.Operand) = (OpCodes.Ldnull, null);
                        il.InsertAfter(dung, cat);
                    }
                }
                if (dai) NoiRong(h.Body);
            }
            string[] ten = doi.Select(t => t.FullName.Split('.').Last() + " (struct thành class)").ToArray();
            lock (DaSua)
            {
                if (!DaSua.TryGetValue(ma, out var co)) DaSua[ma] = co = (new(), new());
                co.DaThay.AddRange(ten.Where(x => !co.DaThay.Contains(x)));
            }
            Log($"Đỡ mã cũ trong {m.Name} ({ma}): {string.Join(", ", ten)}");
            return true;
        }

        private static ParameterDefinition? ThamSo(MethodDefinition h, Instruction i)
        {
            if (i.OpCode.Code is Code.Ldarg or Code.Ldarg_S) return i.Operand as ParameterDefinition;
            int n = i.OpCode.Code switch { Code.Ldarg_0 => 0, Code.Ldarg_1 => 1, Code.Ldarg_2 => 2, Code.Ldarg_3 => 3, _ => -1 };
            if (h.HasThis) n--;
            return n >= 0 && n < h.Parameters.Count ? h.Parameters[n] : null;
        }

        /// <summary>Câu lệnh lấy giá trị mà i vừa đặt lên ngăn xếp. Gặp chỗ rẽ nhánh thì thôi, trả null.</summary>
        private static Instruction? NoiDung(Instruction i)
        {
            int cao = 1;
            for (Instruction? x = i.Next; x != null; x = x.Next)
            {
                if (x.OpCode.FlowControl is FlowControl.Branch or FlowControl.Cond_Branch or FlowControl.Return or FlowControl.Throw) return null;
                var g = x.Operand as MethodReference;
                bool goi = x.OpCode.FlowControl == FlowControl.Call && g != null;
                int lay = goi ? g!.Parameters.Count + (g.HasThis && x.OpCode != OpCodes.Newobj ? 1 : 0) : x.OpCode.StackBehaviourPop switch
                {
                    StackBehaviour.Pop0 => 0,
                    StackBehaviour.Pop1 or StackBehaviour.Popi or StackBehaviour.Popref => 1,
                    StackBehaviour.Pop1_pop1 or StackBehaviour.Popi_pop1 or StackBehaviour.Popi_popi or StackBehaviour.Popi_popi8 or StackBehaviour.Popi_popr4 or StackBehaviour.Popi_popr8 or StackBehaviour.Popref_pop1 or StackBehaviour.Popref_popi => 2,
                    StackBehaviour.Popi_popi_popi or StackBehaviour.Popref_popi_popi or StackBehaviour.Popref_popi_popi8 or StackBehaviour.Popref_popi_popr4 or StackBehaviour.Popref_popi_popr8 or StackBehaviour.Popref_popi_popref => 3,
                    _ => -1,
                };
                if (lay < 0) return null;
                if (lay >= cao) return x;
                int dat = goi ? x.OpCode == OpCodes.Newobj || g!.ReturnType.FullName != "System.Void" ? 1 : 0 : x.OpCode.StackBehaviourPush switch { StackBehaviour.Push0 => 0, StackBehaviour.Push1_push1 => 2, _ => 1 };
                cao += dat - lay;
            }
            return null;
        }

        /// <summary>Lớp không còn mà để nguyên thì cả hàm nhắc tới nó không dịch được, có khi sập luôn .NET. Cho lớp rỗng đứng thế, lời gọi tới thành viên của nó thì ChoTrong lo.</summary>
        private static bool LapKieu(ModuleDefinition m, bool chiNgoaiSmapi)
        {
            bool doi = false;
            foreach (TypeReference t in m.GetTypeReferences().ToArray())
            {
                if (!CuaGame(t) || chiNgoaiSmapi && !NgoaiSmapi(t) || !Khong(t)) continue;
                int so = t.Name.Split('`') is { Length: 2 } p && int.TryParse(p[1], out int n) ? n : 0;
                if (so > 2) continue;
                string cu = t.FullName;
                doi |= ThanhKieu(m, t, t.IsValueType ? typeof(KieuDaMat) : so switch { 1 => typeof(LopDaMat<>), 2 => typeof(LopDaMat<,>), _ => typeof(LopDaMat) });
                TenCu.AddOrUpdate(t, cu);
            }
            return doi;
        }

        private static CustomAttributeArgument? KieuMoi(ModuleDefinition m, CustomAttributeArgument c)
        {
            if (c.Value is not TypeReference t || t is TypeSpecification || !CuaGame(t) || !Khong(t)) return null;
            Type[] game = typeof(StardewValley.Game1).Assembly.GetExportedTypes();
            Type? moi = t.FullName == "StardewValley.Locations.BuildableGameLocation" ? typeof(StardewValley.GameLocation) : game.Where(x => x.Name == t.Name).Take(2).ToArray() is { Length: 1 } mot ? mot[0] : null;
            return moi == null ? null : new CustomAttributeArgument(c.Type, m.ImportReference(moi));
        }

        private static bool ThanhKieu(ModuleDefinition m, TypeReference t, Type moi)
        {
            TypeReference n = m.ImportReference(moi);
            (t.DeclaringType, t.Namespace, t.Name, t.Scope) = (n.DeclaringType, n.Namespace, n.Name, n.Scope);
            t.IsValueType = moi.IsValueType;
            return true;
        }

        /// <summary>Tên gốc của lớp đã cho lớp rỗng thế chỗ, để lời báo lỗi còn chỉ đúng tên mà mod gọi.</summary>
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<TypeReference, string> TenCu = new();
        private static string TenLop(TypeReference t) => TenCu.TryGetValue(t, out string? s) || TenCu.TryGetValue(t.GetElementType(), out s) ? s : t.FullName;
        private static string Ngan(MemberReference r) => TenLop(r.DeclaringType).Split('.').Last() + "." + r.Name;

        private static MethodInfo? TimThay(ModuleDefinition m, Instruction i, MemberReference r)
        {
            string lop = r.DeclaringType.GetElementType().FullName;
            if (r is FieldReference f)
            {
                bool doc = Doc(i.OpCode), ghi = i.OpCode == OpCodes.Stfld || i.OpCode == OpCodes.Stsfld;
                if (!doc && !ghi || !Bang!.TryGetValue($"{lop}::{(doc ? "get_" : "set_")}{f.Name}", out var ds)) return null;
                return ds.FirstOrDefault(x => Ten(m, doc ? x.ReturnType : x.GetParameters().Last().ParameterType) == f.FieldType.FullName);
            }
            var h = (MethodReference)r;
            if (h is GenericInstanceMethod || !Bang!.TryGetValue($"{lop}::{h.Name}", out var ham)) return null;
            string[] can = h.Parameters.Select(p => p.ParameterType.FullName).ToArray();
            bool coToi = h.HasThis && i.OpCode != OpCodes.Newobj;
            if (h.Name == ".ctor" && coToi) return null;      // gọi hàm tạo của lớp cha thì không thay được
            return ham.FirstOrDefault(x => x.GetParameters().Skip(coToi ? 1 : 0).Select(p => Ten(m, p.ParameterType)).SequenceEqual(can)
                && (h.Name == ".ctor" || Ten(m, x.ReturnType) == h.ReturnType.FullName));
        }

        private static readonly Dictionary<Type, string> TenKieu = new();
        private static string Ten(ModuleDefinition m, Type t)
        {
            lock (TenKieu) return TenKieu.TryGetValue(t, out string? s) ? s : TenKieu[t] = m.ImportReference(t).FullName;
        }

        /// <summary>Trường T cũ, nay là NetField có Value kiểu T.</summary>
        private static bool QuaNet(ModuleDefinition m, MethodDefinition h, Instruction i, FieldReference f)
        {
            FieldInfo? nay = TimKieu(f.DeclaringType)?.GetField(f.Name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static);
            PropertyInfo? v = nay?.FieldType.GetProperty("Value", BindingFlags.Public | BindingFlags.Instance);
            if (v == null || !(nay!.FieldType.Namespace ?? "").StartsWith("Netcode", StringComparison.Ordinal) || Ten(m, v.PropertyType) != f.FieldType.FullName) return false;
            ILProcessor il = h.Body.GetILProcessor();
            if (Doc(i.OpCode))
            {
                if (i.OpCode == OpCodes.Ldflda || i.OpCode == OpCodes.Ldsflda) { LayDiaChi(h, i, m.ImportReference(v.PropertyType)); i.OpCode = i.OpCode == OpCodes.Ldflda ? OpCodes.Ldfld : OpCodes.Ldsfld; }
                i.Operand = m.ImportReference(nay);
                il.InsertAfter(i, il.Create(OpCodes.Callvirt, m.ImportReference(v.GetMethod)));
                return true;
            }
            if (i.OpCode != OpCodes.Stfld && i.OpCode != OpCodes.Stsfld || v.SetMethod?.IsPublic != true) return false;
            var o = new VariableDefinition(m.ImportReference(v.PropertyType));
            h.Body.Variables.Add(o);
            Instruction doc = il.Create(i.OpCode == OpCodes.Stfld ? OpCodes.Ldfld : OpCodes.Ldsfld, m.ImportReference(nay));
            i.OpCode = OpCodes.Stloc;
            i.Operand = o;
            Chen(il, i, doc, il.Create(OpCodes.Ldloc, o), il.Create(OpCodes.Callvirt, m.ImportReference(v.SetMethod)));
            return true;
        }

        private static bool Doc(OpCode o) => o == OpCodes.Ldfld || o == OpCodes.Ldsfld || o == OpCodes.Ldflda || o == OpCodes.Ldsflda;

        /// <summary>Mã cũ lấy địa chỉ của trường (thường để gọi ToString): cất giá trị đọc được vào biến tạm rồi đưa địa chỉ biến đó.</summary>
        private static void LayDiaChi(MethodDefinition h, Instruction i, TypeReference kieu)
        {
            var o = new VariableDefinition(kieu);
            h.Body.Variables.Add(o);
            h.Body.InitLocals = true;
            ILProcessor il = h.Body.GetILProcessor();
            Chen(il, i, il.Create(OpCodes.Stloc, o), il.Create(OpCodes.Ldloca, o));
        }

        private static void Chen(ILProcessor il, Instruction sau, params Instruction[] ds)
        {
            foreach (Instruction x in ds) { il.InsertAfter(sau, x); sau = x; }
        }

        private static Type? TimKieu(TypeReference t)
        {
            string ten = t.GetElementType().FullName.Replace('/', '+');
            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
                if (a.GetName().Name is "Stardew Valley" or "StardewValley" or "StardewValley.GameData" or "Netcode" or "StardewModdingAPI" or "MonoGame.Framework" && a.GetType(ten, false) is { } k) return k;
            return null;
        }

        /// <summary>Không có gì thay: bỏ các giá trị trên ngăn xếp, báo lỗi ở đúng câu lệnh này, rồi đặt giá trị rỗng cho hợp lệ.</summary>
        private static bool ChoTrong(ModuleDefinition m, MethodDefinition h, Instruction i, MemberReference r)
        {
            int bo;
            TypeReference? tra;
            if (r is FieldReference f)
            {
                if (i.OpCode == OpCodes.Ldfld || i.OpCode == OpCodes.Ldflda) (bo, tra) = (1, f.FieldType);
                else if (i.OpCode == OpCodes.Ldsfld || i.OpCode == OpCodes.Ldsflda) (bo, tra) = (0, f.FieldType);
                else if (i.OpCode == OpCodes.Stfld) (bo, tra) = (2, null);
                else if (i.OpCode == OpCodes.Stsfld) (bo, tra) = (1, null);
                else return false;
            }
            else
            {
                var g = (MethodReference)r;
                if (i.OpCode == OpCodes.Newobj) (bo, tra) = (g.Parameters.Count, g.DeclaringType);
                else if ((i.OpCode == OpCodes.Call || i.OpCode == OpCodes.Callvirt) && g.Name != ".ctor") (bo, tra) = (g.Parameters.Count + (g.HasThis ? 1 : 0), g.ReturnType.FullName == "System.Void" ? null : g.ReturnType);
                else return false;
                if (i.Previous?.OpCode.OpCodeType == OpCodeType.Prefix) return false;
            }
            var ds = new List<Instruction>();
            ILProcessor il = h.Body.GetILProcessor();
            for (int n = 0; n < bo; n++) ds.Add(il.Create(OpCodes.Pop));
            ds.Add(il.Create(OpCodes.Ldstr, $"{TenLop(r.DeclaringType)}.{r.Name}"));
            ds.Add(il.Create(OpCodes.Call, m.ImportReference(typeof(MaDaMat).GetMethod(nameof(MaDaMat.Bao)))));
            if (tra != null)
            {
                bool giaTri = false;
                try { giaTri = tra is not GenericParameter && !tra.IsArray && tra.Resolve() is { IsValueType: true }; } catch (AssemblyResolutionException) { }
                if (tra is GenericParameter) return false;
                if (i.OpCode == OpCodes.Ldflda || i.OpCode == OpCodes.Ldsflda || giaTri || tra.IsPrimitive)
                {
                    var o = new VariableDefinition(tra);
                    h.Body.Variables.Add(o);
                    h.Body.InitLocals = true;
                    ds.Add(il.Create(i.OpCode == OpCodes.Ldflda || i.OpCode == OpCodes.Ldsflda ? OpCodes.Ldloca : OpCodes.Ldloc, o));
                }
                else ds.Add(il.Create(OpCodes.Ldnull));
            }
            i.OpCode = ds[0].OpCode;     // giữ nguyên câu lệnh gốc vì có thể có chỗ nhảy tới nó
            i.Operand = ds[0].Operand;
            Chen(il, i, ds.Skip(1).ToArray());
            return true;
        }

        private static readonly Dictionary<Code, OpCode> Rong = new()
        {
            [Code.Br_S] = OpCodes.Br, [Code.Brfalse_S] = OpCodes.Brfalse, [Code.Brtrue_S] = OpCodes.Brtrue, [Code.Beq_S] = OpCodes.Beq, [Code.Bge_S] = OpCodes.Bge, [Code.Bge_Un_S] = OpCodes.Bge_Un,
            [Code.Bgt_S] = OpCodes.Bgt, [Code.Bgt_Un_S] = OpCodes.Bgt_Un, [Code.Ble_S] = OpCodes.Ble, [Code.Ble_Un_S] = OpCodes.Ble_Un, [Code.Blt_S] = OpCodes.Blt, [Code.Blt_Un_S] = OpCodes.Blt_Un,
            [Code.Bne_Un_S] = OpCodes.Bne_Un, [Code.Leave_S] = OpCodes.Leave,
        };

        /// <summary>Hàm dài ra thì lệnh nhảy ngắn có thể không tới.</summary>
        private static void NoiRong(Mono.Cecil.Cil.MethodBody b)
        {
            foreach (Instruction i in b.Instructions) if (Rong.TryGetValue(i.OpCode.Code, out OpCode x)) i.OpCode = x;
        }
    }

    /// <summary>Công khai vì mã trong DLL của mod gọi tới.</summary>
    public static class MaDaMat
    {
        public static void Bao(string ten) => throw new MissingMemberException($"{ten} no longer exists in Stardew Valley {StardewValley.Game1.version}.");
    }

    /// <summary>Đứng thế cho lớp cũ không còn trong game.</summary>
    public class LopDaMat { }
    public class LopDaMat<T> { }
    public class LopDaMat<T1, T2> { }
    public struct KieuDaMat { }
}

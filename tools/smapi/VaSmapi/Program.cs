// VaSmapi <vào.dll> <ra.dll> <AowVN.SmapiViet.dll>   : nối bản dịch vào DLL SMAPI, in số chỗ đã nối
// VaSmapi --tuong-thich <vào.dll> <ra.dll>             : chỉ nối phần đọc i18n/vi.json và chạy thử mod cũ (SMAPI Android dựng từ mã nguồn, không qua bước nối console)
// VaSmapi --chu <tệp.dll>...                          : in mọi chuỗi chữ trong DLL (JSON), để đối chiếu bản dịch với bản SMAPI mới
// VaSmapi --thu <AowVN.SmapiViet.dll>                 : đọc JSON mảng câu tiếng Anh ở stdin, in JSON mảng câu đã dịch
using System.Reflection;
using System.Text.Json;
using dnlib.DotNet;
using dnlib.DotNet.Emit;

var json = new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
Console.OutputEncoding = new System.Text.UTF8Encoding(false);

if (args is ["--chu", ..])
{
    var chu = new SortedSet<string>(StringComparer.Ordinal);
    foreach (string f in args.Skip(1))
        using (var m = ModuleDefMD.Load(f))
            foreach (var i in m.GetTypes().SelectMany(t => t.Methods).Where(x => x.HasBody).SelectMany(x => x.Body.Instructions))
                if (i.OpCode == OpCodes.Ldstr)
                    chu.Add((string)i.Operand);
    Console.WriteLine(JsonSerializer.Serialize(chu, json));
    return 0;
}

if (args is ["--thu", var thu])
{
    var cau = Assembly.LoadFrom(Path.GetFullPath(thu)).GetType("AowVN.SmapiViet.Dich")!.GetMethod("Cau")!;
    var vao = JsonSerializer.Deserialize<string[]>(Console.In.ReadToEnd())!;
    Console.WriteLine(JsonSerializer.Serialize(vao.Select(s => (string)cau.Invoke(null, [s])!), json));
    return 0;
}

if (args is ["--du", var dll, var thuMuc])
{
    // Mọi hàm và kiểu DLL dịch gọi tới có thật trong bộ thư viện đi kèm gói không (bộ cài SMAPI mang .NET đã cắt gọn).
    var tim = new AssemblyResolver { UseGAC = false, EnableTypeDefCache = true, FindExactMatch = false };
    tim.PreSearchPaths.Add(thuMuc);
    tim.PostSearchPaths.Clear();
    var ngu = new ModuleContext(tim);
    tim.DefaultModuleContext = ngu;
    using var d = ModuleDefMD.Load(dll, ngu);
    var thieu = new List<string>();
    foreach (var t in d.GetTypeRefs())
        if (t.Resolve() is null && t.Namespace != "System.Diagnostics" && !t.Name.String.EndsWith("Attribute") && !t.Name.String.EndsWith("Attributes"))
            thieu.Add(t.FullName);
    foreach (var r in d.GetMemberRefs())
        if (r.DeclaringType is { } k && !k.Name.String.EndsWith("Attribute") && r.Resolve() is null
            && r.FullName != "System.Void System.IO.Directory::Move(System.String,System.String)") // chỉ BatTatMod dùng, bộ cài không gọi tới
            thieu.Add(r.FullName);
    foreach (string x in thieu)
        Console.WriteLine(x);
    return thieu.Count == 0 ? 0 : 5;
}

if (args is ["--tuong-thich", var vaoTt, var raTt])
{
    using var tt = ModuleDefMD.Load(File.ReadAllBytes(vaoTt));
    if (!DocViJson(tt) || !ChayThu(tt) || !BoChoPhim(tt))
        return 6;
    tt.Write(raTt, new dnlib.DotNet.Writer.ModuleWriterOptions(tt));
    Console.WriteLine("đã nối phần đọc i18n/vi.json và chạy thử mod cũ");
    return 0;
}

if (args.Length != 3)
{
    Console.Error.WriteLine("Cách dùng: VaSmapi <vào.dll> <ra.dll> <AowVN.SmapiViet.dll>");
    return 2;
}

using var dich = ModuleDefMD.Load(args[2]);
var lop = dich.Find("AowVN.SmapiViet.Dich", false);
using var mod = ModuleDefMD.Load(File.ReadAllBytes(args[0]));
if (mod.GetAssemblyRefs().Any(r => r.Name == dich.Assembly.Name))
{
    Console.Error.WriteLine("Tệp này đã được nối bản dịch rồi, hãy đưa vào bản gốc.");
    return 3;
}

var nhap = new Importer(mod);
IMethod Ham(string ten) => nhap.Import(lop.Methods.Single(m => m.Name == ten));
var thay = new Dictionary<string, IMethod>
{
    ["System.Void System.Console::WriteLine(System.String)"] = Ham("WriteLine"),
    ["System.Void System.Console::Write(System.String)"] = Ham("Write"),
    ["System.Void System.Console::set_Title(System.String)"] = Ham("SetTitle")
};

int so = 0;
foreach (var m in mod.GetTypes().SelectMany(t => t.Methods).Where(m => m.HasBody))
{
    // Hàm Main chạy trước khi SMAPI đăng ký cách tìm DLL trong smapi-internal/, nên không được đụng tới DLL dịch ở đó.
    // (Bản Android là thư viện, không có EntryPoint, nên nhận theo tên.)
    if (m == mod.EntryPoint || (m.Name == "Main" && m.DeclaringType.Name == "Program"))
        continue;
    // Hàm tìm DLL cũng vậy: nếu chính nó cần DLL dịch thì nó gọi lại chính nó tới tràn ngăn xếp.
    if (m.Name.String.Contains("AssemblyResolve"))
        continue;
    foreach (var i in m.Body.Instructions)
        if (i.Operand is IMethod { IsMethod: true } r && thay.TryGetValue(r.FullName, out var moi))
        {
            i.Operand = moi;
            so++;
        }
}

// Android: màn tải game nhận chữ qua Monitor.AndroidLogCallback thay vì qua Console.
if (mod.Find("StardewModdingAPI.Framework.Monitor", false) is { } mon && mon.Fields.Any(f => f.Name == "AndroidLogCallback"))
{
    var lenh = mon.Methods.Single(m => m.Name == "LogImpl").Body.Instructions;
    for (int i = lenh.Count - 1; i >= 0; i--)
        if (lenh[i].Operand is IMethod { IsMethod: true, Name: var ten } r && ten == "Invoke" && r.DeclaringType.FullName.StartsWith("System.Action`2<") && r.DeclaringType.FullName.EndsWith(",System.String>"))
        {
            lenh.Insert(i, OpCodes.Call.ToInstruction(Ham("Cau")));
            so++;
        }
}

// Bộ cài chỉ chép mod kèm theo có trong danh sách của nó, nên thêm các mod AowVN vào danh sách.
if (mod.GetTypes().FirstOrDefault(t => t.Name == "InteractiveInstaller") is { } boCai)
{
    var lenh = boCai.Methods.Where(m => m.HasBody && m.IsConstructor).Select(m => m.Body.Instructions).Single(l => l.Any(i => i.Operand is "SMAPI.ConsoleCommands"));
    int cuoi = -1, mang = -1;
    for (int i = 0; i < lenh.Count; i++)
    {
        if (lenh[i].OpCode == OpCodes.Newarr && mang < 0) mang = i;
        if (lenh[i].OpCode == OpCodes.Stelem_Ref) cuoi = i;
    }
    if (mang < 1 || !lenh[mang - 1].IsLdcI4() || lenh.Count(i => i.OpCode == OpCodes.Newarr) != 1)
        throw new InvalidOperationException("Danh sách mod đi kèm trong bộ cài đã đổi cấu trúc.");
    string[] kem = { "AowVN.MenuMod", "AowVN.TuongThich" };
    int n = lenh[mang - 1].GetLdcI4Value();
    lenh[mang - 1] = Instruction.CreateLdcI4(n + kem.Length);
    for (int k = 0; k < kem.Length; k++)
    {
        lenh.Insert(++cuoi, OpCodes.Dup.ToInstruction());
        lenh.Insert(++cuoi, Instruction.CreateLdcI4(n + k));
        lenh.Insert(++cuoi, OpCodes.Ldstr.ToInstruction(kem[k]));
        lenh.Insert(++cuoi, OpCodes.Stelem_Ref.ToInstruction());
    }
}

// Menu MOD trong game ghi lại lựa chọn, SMAPI áp dụng ngay đầu lần chạy sau.
if (mod.Find("StardewModdingAPI.Program", false)?.Methods.FirstOrDefault(m => m.Name == "Start" && m.HasBody) is { } batDau)
    batDau.Body.Instructions.Insert(0, OpCodes.Call.ToInstruction(Ham("BatTatMod")));

if (mod.Find("StardewModdingAPI.Framework.Translator", false) is not null && !(DocViJson(mod) && ChayThu(mod)))
    return 6;

if (so == 0)
{
    Console.Error.WriteLine("Không tìm thấy chỗ ghi console nào để nối. Đây có đúng là DLL SMAPI không?");
    return 4;
}
var ghi = new dnlib.DotNet.Writer.ModuleWriterOptions(mod);
mod.Write(args[1], ghi);
Console.WriteLine($"{Path.GetFileName(args[0])}: đã nối {so} chỗ");
return 0;

// Bản Việt hóa nằm ở ô tiếng Anh (mã ngôn ngữ rỗng), còn ô tiếng Nga là tiếng Anh gốc. Không sửa thì mod có sẵn vi.json vẫn hiện tiếng Anh,
// và người chọn ENGLISH thấy mod nói tiếng Nga. Sửa đúng hai chỗ trong Translator của SMAPI:
//   ô tiếng Anh: tìm vi-VN.json, vi.json rồi mới tới default.json;   ô tiếng Nga: tìm en.json rồi default.json.
static bool DocViJson(ModuleDefMD m)
{
    var lop = m.Find("StardewModdingAPI.Framework.Translator", false);
    var chon = lop?.NestedTypes.Where(t => t.Name.String.StartsWith("<GetRelevantLocales>")).SelectMany(t => t.Methods).FirstOrDefault(x => x.Name == "MoveNext");
    var en = chon?.Body.Instructions.Where(i => i.OpCode == OpCodes.Ldstr && (string)i.Operand == "en").ToList();
    var tho = lop?.Methods.FirstOrDefault(x => x.Name == "GetRaw" && x.HasBody);
    var maNN = tho?.Parameters.FirstOrDefault(x => x.Name == "locale");
    if (en is not { Count: 1 } || maNN is null)
    {
        Console.Error.WriteLine("Translator của SMAPI đã đổi cấu trúc, không nối được phần đọc i18n/vi.json.");
        return false;
    }
    en[0].Operand = "vi-VN";
    var chuoi = m.CorLibTypes.String;
    var sanh = new TypeRefUser(m, "System", "StringComparison", m.CorLibTypes.AssemblyRef);
    var bang = new MemberRefUser(m, "Equals", MethodSig.CreateStatic(m.CorLibTypes.Boolean, chuoi, chuoi, new ValueTypeSig(sanh)), chuoi.TypeDefOrRef);
    var l = tho!.Body.Instructions;
    var dau = l[0];
    var them = new[]
    {
        OpCodes.Ldarg.ToInstruction(maNN), OpCodes.Ldstr.ToInstruction("ru-RU"), Instruction.CreateLdcI4((int)StringComparison.OrdinalIgnoreCase),
        OpCodes.Call.ToInstruction(bang), OpCodes.Brfalse.ToInstruction(dau), OpCodes.Ldstr.ToInstruction("en"), OpCodes.Starg.ToInstruction(maNN)
    };
    for (int i = 0; i < them.Length; i++)
        l.Insert(i, them[i]);
    return true;
}

// SMAPI chặn mod có lời gọi hàm không còn trong game. Người chơi cho phép từng mod bằng nút "Chạy thử" (MenuMod/KhoMod/ChayThu.cs).
// Thêm vào SCore hàm dưới đây rồi cho kết quả của nó làm tham số assumeCompatible của AssemblyLoader.Load:
//   static bool AowVnChayThu(bool san, IModMetadata mod) {
//     try {
//       AppDomain.CurrentDomain.SetData("AowVN.DaNap:" + mod.DirectoryPath, "1");
//       string f = Path.Combine(mod.DirectoryPath, "aowvn-chay-thu");
//       if (File.Exists(f)) { File.Move(f, f + "-dang-mo", true); AppDomain.CurrentDomain.SetData("AowVN.DaNap:" + mod.DirectoryPath, "2"); san = true; }
//     } catch { }
//     return san; }
static bool ChayThu(ModuleDefMD m)
{
    var lop = m.Find("StardewModdingAPI.Framework.SCore", false);
    var nap = lop?.Methods.FirstOrDefault(x => x.Name == "TryLoadMod" && x.HasBody);
    var goi = nap?.Body.Instructions.Where(i => i.Operand is IMethod { Name: var t } r && t == "Load" && r.DeclaringType.Name == "AssemblyLoader").ToList();
    var mod = nap?.Parameters.FirstOrDefault(p => p.Name == "mod");
    var lay = m.Find("StardewModdingAPI.Framework.IModMetadata", false)?.FindProperty("DirectoryPath")?.GetMethod;
    if (goi is not { Count: 1 } || mod is null || lay is null)
    {
        Console.Error.WriteLine("SCore.TryLoadMod của SMAPI đã đổi cấu trúc, không nối được phần chạy thử mod cũ.");
        return false;
    }
    var c = m.CorLibTypes;
    // lấy đúng assembly mà SMAPI đang dùng cho từng lớp (System.Runtime, System.Runtime.Extensions, System.IO.FileSystem tùy bản dựng)
    ITypeDefOrRef Lop(string ns, string ten) => m.GetTypeRefs().FirstOrDefault(r => r.Namespace == ns && r.Name == ten) ?? new TypeRefUser(m, ns, ten, c.AssemblyRef);
    ITypeDefOrRef mien = Lop("System", "AppDomain"), duong = Lop("System.IO", "Path"), tep = Lop("System.IO", "File");
    MemberRefUser Tinh(ITypeDefOrRef l, string ten, TypeSig ra, params TypeSig[] vao) => new(m, ten, MethodSig.CreateStatic(ra, vao), l);
    var hienTai = Tinh(mien, "get_CurrentDomain", mien.ToTypeSig());
    var dat = new MemberRefUser(m, "SetData", MethodSig.CreateInstance(c.Void, c.String, c.Object), mien);
    var noi = Tinh(c.String.TypeDefOrRef, "Concat", c.String, c.String, c.String);
    var ghep = Tinh(duong, "Combine", c.String, c.String, c.String);
    var co = Tinh(tep, "Exists", c.Boolean, c.String);
    var doi = Tinh(tep, "Move", c.Void, c.String, c.String, c.Boolean);

    var ham = new MethodDefUser("AowVnChayThu", MethodSig.CreateStatic(c.Boolean, c.Boolean, mod.Type), dnlib.DotNet.MethodImplAttributes.IL | dnlib.DotNet.MethodImplAttributes.Managed, dnlib.DotNet.MethodAttributes.Private | dnlib.DotNet.MethodAttributes.Static | dnlib.DotNet.MethodAttributes.HideBySig);
    lop!.Methods.Add(ham);
    var than = ham.Body = new CilBody { InitLocals = true };
    var f = than.Variables.Add(new Local(c.String));
    var l = than.Instructions;
    Parameter san = ham.Parameters[0], x = ham.Parameters[1];
    void Dat(string so)
    {
        l.Add(OpCodes.Call.ToInstruction(hienTai));
        l.Add(OpCodes.Ldstr.ToInstruction("AowVN.DaNap:"));
        l.Add(OpCodes.Ldarg.ToInstruction(x));
        l.Add(OpCodes.Callvirt.ToInstruction(lay));
        l.Add(OpCodes.Call.ToInstruction(noi));
        l.Add(OpCodes.Ldstr.ToInstruction(so));
        l.Add(OpCodes.Callvirt.ToInstruction(dat));
    }
    var het = OpCodes.Ldarg.ToInstruction(san);
    var ra = OpCodes.Leave.ToInstruction(het);
    Dat("1");
    l.Add(OpCodes.Ldarg.ToInstruction(x));
    l.Add(OpCodes.Callvirt.ToInstruction(lay));
    l.Add(OpCodes.Ldstr.ToInstruction("aowvn-chay-thu"));
    l.Add(OpCodes.Call.ToInstruction(ghep));
    l.Add(OpCodes.Stloc.ToInstruction(f));
    l.Add(OpCodes.Ldloc.ToInstruction(f));
    l.Add(OpCodes.Call.ToInstruction(co));
    l.Add(OpCodes.Brfalse.ToInstruction(ra));
    l.Add(OpCodes.Ldloc.ToInstruction(f));
    l.Add(OpCodes.Ldloc.ToInstruction(f));
    l.Add(OpCodes.Ldstr.ToInstruction("-dang-mo"));
    l.Add(OpCodes.Call.ToInstruction(noi));
    l.Add(OpCodes.Ldc_I4_1.ToInstruction());
    l.Add(OpCodes.Call.ToInstruction(doi));
    Dat("2");
    l.Add(OpCodes.Ldc_I4_1.ToInstruction());
    l.Add(OpCodes.Starg.ToInstruction(san));
    l.Add(ra);
    var bat = OpCodes.Pop.ToInstruction();
    l.Add(bat);
    l.Add(OpCodes.Leave.ToInstruction(het));
    l.Add(het);
    l.Add(OpCodes.Ret.ToInstruction());
    than.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Catch) { TryStart = l[0], TryEnd = bat, HandlerStart = bat, HandlerEnd = het, CatchType = c.Object.TypeDefOrRef });

    var g = nap!.Body.Instructions;
    int cho = g.IndexOf(goi[0]);
    // mod không có trong metadata.json thì mã gốc nhảy thẳng tới lệnh gọi Load, nên biến chính lệnh đó thành lệnh đầu của phần thêm
    var load = new Instruction(goi[0].OpCode, goi[0].Operand);
    var dau = OpCodes.Ldarg.ToInstruction(mod);
    (goi[0].OpCode, goi[0].Operand) = (dau.OpCode, dau.Operand);
    g.Insert(cho + 1, OpCodes.Call.ToInstruction(ham));
    g.Insert(cho + 2, load);
    return BoDanhSachHong(m, lay, Lop);
}

// Mod nằm trong danh sách "đã hỏng" của SMAPI bị loại từ trước bước nạp. Người chơi đã bấm Chạy thử thì coi như danh sách không nhắc tới nó.
// Thêm vào ModResolver hàm dưới đây rồi cho ValidateManifests hỏi hàm này thay vì hỏi thẳng mod.DataRecord:
//   static ModDataRecordVersionedFields AowVnDuLieu(IModMetadata mod) {
//     var r = mod.DataRecord;
//     if (r == null || r.Status != ModStatus.AssumeBroken) return r;
//     if (File.Exists(Path.Combine(mod.DirectoryPath, "aowvn-chay-thu"))) return null;
//     AppDomain.CurrentDomain.SetData("AowVN.DaNap:" + mod.DirectoryPath, "1");      // để menu MOD hiện nút Chạy thử
//     return r; }
static bool BoDanhSachHong(ModuleDefMD m, MethodDef lay, Func<string, string, ITypeDefOrRef> Lop)
{
    var lop = m.Find("StardewModdingAPI.Framework.ModLoading.ModResolver", false);
    var xet = lop?.Methods.FirstOrDefault(x => x.Name == "ValidateManifests" && x.HasBody)?.Body.Instructions;
    var hoi = xet?.FirstOrDefault(i => i.Operand is IMethod { Name: var t } && t == "get_DataRecord");
    var trangThai = xet?.FirstOrDefault(i => i.Operand is IMethod { Name: var t } r && t == "get_Status" && r.DeclaringType.Name == "ModDataRecordVersionedFields")?.Operand as IMethod;
    if (hoi?.Operand is not IMethod { MethodSig: var kieu } goc || trangThai is null)
    {
        Console.Error.WriteLine("ModResolver.ValidateManifests của SMAPI đã đổi cấu trúc, không nối được phần chạy thử mod trong danh sách hỏng.");
        return false;
    }
    var c = m.CorLibTypes;
    MemberRefUser Tinh(ITypeDefOrRef l, string ten, TypeSig ra, params TypeSig[] vao) => new(m, ten, MethodSig.CreateStatic(ra, vao), l);
    ITypeDefOrRef mien = Lop("System", "AppDomain");
    var ham = new MethodDefUser("AowVnDuLieu", MethodSig.CreateStatic(kieu.RetType, goc.DeclaringType.ToTypeSig()), dnlib.DotNet.MethodImplAttributes.IL | dnlib.DotNet.MethodImplAttributes.Managed, dnlib.DotNet.MethodAttributes.Private | dnlib.DotNet.MethodAttributes.Static | dnlib.DotNet.MethodAttributes.HideBySig);
    lop!.Methods.Add(ham);
    var than = ham.Body = new CilBody { InitLocals = true };
    var r = than.Variables.Add(new Local(kieu.RetType));
    var het = OpCodes.Ldloc.ToInstruction(r);
    var chan = OpCodes.Call.ToInstruction(Tinh(mien, "get_CurrentDomain", mien.ToTypeSig()));
    foreach (var i in new[]
    {
        OpCodes.Ldarg_0.ToInstruction(), OpCodes.Callvirt.ToInstruction(goc), OpCodes.Stloc.ToInstruction(r),
        OpCodes.Ldloc.ToInstruction(r), OpCodes.Brfalse.ToInstruction(het),
        OpCodes.Ldloc.ToInstruction(r), OpCodes.Callvirt.ToInstruction(trangThai), OpCodes.Ldc_I4_2.ToInstruction(), OpCodes.Bne_Un.ToInstruction(het),
        OpCodes.Ldarg_0.ToInstruction(), OpCodes.Callvirt.ToInstruction(lay), OpCodes.Ldstr.ToInstruction("aowvn-chay-thu"),
        OpCodes.Call.ToInstruction(Tinh(Lop("System.IO", "Path"), "Combine", c.String, c.String, c.String)), OpCodes.Call.ToInstruction(Tinh(Lop("System.IO", "File"), "Exists", c.Boolean, c.String)),
        OpCodes.Brfalse.ToInstruction(chan), OpCodes.Ldnull.ToInstruction(), OpCodes.Ret.ToInstruction(),
        chan, OpCodes.Ldstr.ToInstruction("AowVN.DaNap:"), OpCodes.Ldarg_0.ToInstruction(), OpCodes.Callvirt.ToInstruction(lay),
        OpCodes.Call.ToInstruction(Tinh(c.String.TypeDefOrRef, "Concat", c.String, c.String, c.String)), OpCodes.Ldstr.ToInstruction("1"),
        OpCodes.Callvirt.ToInstruction(new MemberRefUser(m, "SetData", MethodSig.CreateInstance(c.Void, c.String, c.Object), mien)),
        het, OpCodes.Ret.ToInstruction(),
    }) than.Instructions.Add(i);
    (hoi.OpCode, hoi.Operand) = (OpCodes.Call, ham);
    return true;
}

// Lần trước game văng thì SMAPI đứng chờ bấm phím ở console. Điện thoại không có console: Console.ReadKey báo lỗi và game không mở được nữa.
static bool BoChoPhim(ModuleDefMD m)
{
    int so = 0;
    foreach (var h in m.Find("StardewModdingAPI.Framework.Logging.LogManager", false)?.Methods.Where(h => h.HasBody) ?? [])
    {
        var l = h.Body.Instructions;
        if (!l.Any(i => i.Operand is IMethod { Name: var t } && t == "get_FatalCrashMarker"))
            continue;
        for (int i = 0; i + 1 < l.Count; i++)
            if (l[i].Operand is IMethod { Name: var t } && t == "ReadKey" && l[i + 1].OpCode == OpCodes.Pop)
            {
                (l[i].OpCode, l[i].Operand, l[i + 1].OpCode) = (OpCodes.Nop, null, OpCodes.Nop);
                so++;
            }
    }
    if (so == 0)
        Console.Error.WriteLine("Không thấy chỗ SMAPI chờ bấm phím sau khi game văng.");
    return so > 0;
}

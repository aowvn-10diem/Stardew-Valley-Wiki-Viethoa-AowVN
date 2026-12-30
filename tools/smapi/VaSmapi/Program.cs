// VaSmapi <vào.dll> <ra.dll> <AowVN.SmapiViet.dll>   : nối bản dịch vào DLL SMAPI, in số chỗ đã nối
// VaSmapi --tuong-thich <vào.dll> <ra.dll>             : chỉ nối phần đọc i18n/vi.json và chạy thử mod cũ (SMAPI Android dựng từ mã nguồn, không qua bước nối console)
// VaSmapi --cam-ung <vào.dll> <ra.dll>                 : Việt hóa nút và thông báo của mod cảm ứng iOS (SDVMobileControls.dll) theo cam-ung-vi.json, nới mức thu phóng như bản Android
// VaSmapi --ma-save <vào.dll> <ra.dll>                 : cho "Stardew Valley.dll" dùng mã đọc, ghi file lưu làm sẵn (AowVN.MaSave.dll) thay vì tự sinh ở mỗi lần mở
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

if (args is ["--cam-ung", var vaoCu, var raCu])
{
    using var cu = ModuleDefMD.Load(File.ReadAllBytes(vaoCu));
    if (!NoiThuPhong(cu) || !VietHoaCamUng(cu) || !NoiVeNut(cu))
        return 7;
    cu.Write(raCu, new dnlib.DotNet.Writer.ModuleWriterOptions(cu));
    Console.WriteLine("đã nới mức thu phóng bằng hai ngón, Việt hóa nút và thông báo, mở chỗ vẽ nút pixel");
    return 0;
}

if (args is ["--ma-save", var vaoG, var raG])
{
    using var g = ModuleDefMD.Load(File.ReadAllBytes(vaoG));
    if (!NoiMaSave(g))
        return 8;
    g.Write(raG, new dnlib.DotNet.Writer.ModuleWriterOptions(g) { MetadataOptions = { Flags = dnlib.DotNet.Writer.MetadataFlags.PreserveAll } });
    Console.WriteLine("đã dùng mã đọc, ghi file lưu làm sẵn");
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

// new XmlSerializer(kiểu, kiểu kèm) ở hàm dựng tĩnh của SaveGame (5 chỗ) và new XmlSerializer(kiểu) ở SaveSerializer.GetSerializer
// thành AowVN.MaSave.Kho.Tao(...). Chỗ khác trong game giữ nguyên.
static bool NoiMaSave(ModuleDefMD m)
{
    var kho = new TypeRefUser(m, "AowVN.MaSave", "Kho", new AssemblyRefUser("AowVN.MaSave", new Version(1, 0, 0, 0), new PublicKeyToken()));
    int Noi(string lop, string ham, int soThamSo)
    {
        int so = 0;
        foreach (var h in m.Find(lop, false)?.Methods.Where(h => h.Name == ham && h.HasBody) ?? [])
            foreach (var i in h.Body.Instructions)
                if (i.OpCode == OpCodes.Newobj && i.Operand is IMethod { Name: var t } x && t == ".ctor" && x.DeclaringType.FullName == "System.Xml.Serialization.XmlSerializer"
                    && x.MethodSig.Params.Count == soThamSo)
                {
                    i.OpCode = OpCodes.Call;
                    i.Operand = new MemberRefUser(m, "Tao", MethodSig.CreateStatic(x.DeclaringType.ToTypeSig(), x.MethodSig.Params.ToArray()), kho);
                    so++;
                }
        return so;
    }
    int a = Noi("StardewValley.SaveGame", ".cctor", 2), b = Noi("StardewValley.SaveSerialization.SaveSerializer", "GetSerializer", 1);
    if (a == 5 && b == 1)
        return true;
    Console.Error.WriteLine($"Phần file lưu của game đã đổi cấu trúc (hoặc đã nối rồi): thấy {a}/5 và {b}/1 chỗ. Xem lại danh sách trong SinhMaSave.");
    return false;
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

// Mod cảm ứng iOS chỉ cho thu phóng từ 0,75 tới 2 lần. Bản Android (StardewValley.Mobile.PinchZoom): nhỏ nhất là cạnh dài màn hình / 4096, lớn nhất 4 lần.
// Ở đây chặn thêm mức 0,5: máy màn hình nhỏ mà nhìn xa hơn nữa thì vẽ quá nhiều ô. Trong HandlePinchZoom:
//   Math.Clamp(x, 0.75f, 2f)  thành  Math.Clamp(x, Math.Max(0.5f, Math.Max(_rawW, _rawH) / 4096f), 4f)
//   và điều kiện lưu mức cuối cùng khi nhấc tay (>= 0.7f) thành >= 0.3f, không thì mức nhỏ hơn 0,7 không được lưu.
static bool NoiThuPhong(ModuleDefMD m)
{
    var lop = m.Find("SDVMobileControls.MobileControlsEngine", false);
    var ham = lop?.Methods.Where(x => x.Name == "HandlePinchZoom" && x.HasBody).ToList();
    FieldDef? rong = lop?.FindField("_rawW"), cao = lop?.FindField("_rawH");
    var l = ham is { Count: 1 } ? ham[0].Body.Instructions : null;
    List<Instruction> So(float v) => l!.Where(i => i.OpCode == OpCodes.Ldc_R4 && (float)i.Operand == v).ToList();
    if (l is null || rong is null || cao is null || So(0.75f) is not [var nho] || So(2f) is not [var lon] || So(0.7f) is not [var luu]
        || l.IndexOf(lon) != l.IndexOf(nho) + 1 || l[l.IndexOf(lon) + 1].Operand is not IMethod { Name: var kep } || kep != "Clamp")
    {
        Console.Error.WriteLine("Mod cảm ứng iOS đã đổi cấu trúc (hoặc đã nới rồi), không nới được mức thu phóng.");
        return false;
    }
    lon.Operand = 4f;
    luu.Operand = 0.3f;
    var toan = ((IMethod)l[l.IndexOf(lon) + 1].Operand).DeclaringType;
    var c = m.CorLibTypes;
    var lonHonI = new MemberRefUser(m, "Max", MethodSig.CreateStatic(c.Int32, c.Int32, c.Int32), toan);
    var lonHonF = new MemberRefUser(m, "Max", MethodSig.CreateStatic(c.Single, c.Single, c.Single), toan);
    nho.Operand = 0.5f;
    int cho = l.IndexOf(nho);
    foreach (var i in new[]
    {
        OpCodes.Ldarg_0.ToInstruction(), OpCodes.Ldfld.ToInstruction(rong), OpCodes.Ldarg_0.ToInstruction(), OpCodes.Ldfld.ToInstruction(cao),
        OpCodes.Call.ToInstruction(lonHonI), OpCodes.Conv_R4.ToInstruction(), OpCodes.Ldc_R4.ToInstruction(4096f), OpCodes.Div.ToInstruction(),
        OpCodes.Call.ToInstruction(lonHonF)
    })
        l.Insert(++cho, i);
    return true;
}

// Nút của mod cảm ứng viết cứng tiếng Anh, thông báo tiếng Việt có sẵn thì không dấu vì phông 5x7 của nó chỉ có chữ không dấu.
// Thay chữ theo cam-ung-vi.json, chữ có dấu thì vẽ bằng Game1.smallFont.
static bool VietHoaCamUng(ModuleDefMD m)
{
    bool Hong(string s) { Console.Error.WriteLine("Mod cảm ứng iOS đã đổi cấu trúc, không Việt hóa được: " + s); return false; }
    var bang = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(Assembly.GetExecutingAssembly().GetManifestResourceStream("cam-ung-vi.json")!)!;
    // "ve" chỉ thay trong hàm vẽ: những chữ như KEY, ESC, MAP còn là tên phím người chơi tự đặt.
    // "luu" chỉ thay trong dòng tả bản lưu nhanh.
    var chua = bang.SelectMany(x => x.Value.Keys.Select(k => x.Key + " " + k)).ToHashSet();
    foreach (var h in m.GetTypes().SelectMany(t => t.Methods).Where(h => h.HasBody))
        foreach (var i in h.Body.Instructions.Where(i => i.OpCode == OpCodes.Ldstr))
        {
            string s = (string)i.Operand;
            if (bang["chung"].TryGetValue(s, out var v)) chua.Remove("chung " + s);
            else if (h.DeclaringType.Name == "SaveSlotInfo" && bang["luu"].TryGetValue(s, out v)) chua.Remove("luu " + s);
            else if (h.Name.StartsWith("Draw") && bang["ve"].TryGetValue(s, out v)) chua.Remove("ve " + s);
            else continue;
            i.Operand = v;
        }
    if (chua.Count > 0)
        return Hong("không thấy chữ " + string.Join(", ", chua));

    // Luôn dùng tiếng Việt, không phụ thuộc cài đặt ngôn ngữ của trình khởi chạy.
    var laViet = m.Find("SDVMobileControls.GardenLang", false)?.FindMethod("get_IsVi");
    var cau = m.Find("SDVMobileControls.PadBridge", false);
    var ve = cau?.Methods.SingleOrDefault(x => x.Name == "DrawCenteredString" && x.MethodSig.Params.Count == 6);
    if (laViet is null || ve is null)
        return Hong("GardenLang.IsVi, PadBridge.DrawCenteredString");
    laViet.Body = new CilBody();
    laViet.Body.Instructions.Add(OpCodes.Ldc_I4_1.ToInstruction());
    laViet.Body.Instructions.Add(OpCodes.Ret.ToInstruction());

    // Ô chữ nhỏ ở màn kéo thả nút tự bỏ dấu trước khi vẽ.
    int bo = 0;
    foreach (var h in m.Find("SDVMobileControls.MobileControlsEngine", false).Methods.Where(h => h.HasBody))
        for (int k = 1; k < h.Body.Instructions.Count; k++)
            if (h.Body.Instructions[k].Operand is IMethod { Name: var t } && t == "ToAsciiSafe" && h.Body.Instructions[k - 1].Operand is IField { Name: var f } && f == "_editLiveBadgeText")
            {
                h.Body.Instructions[k].OpCode = OpCodes.Nop;
                h.Body.Instructions[k].Operand = null;
                bo++;
            }
    if (bo != 1)
        return Hong("_editLiveBadgeText");

    var goi = m.GetMemberRefs().ToList();
    MemberRef? Lay(string kieu, string ten, int so = -1) => goi.FirstOrDefault(r => r.DeclaringType?.Name == kieu && r.Name == ten && (so < 0 || r.MethodSig?.Params.Count == so));
    var c = m.CorLibTypes;
    MemberRef? phong = Lay("Game1", "smallFont"), doChu = Lay("SpriteFont", "MeasureString", 1), vx = Lay("Vector2", "X"), vy = Lay("Vector2", "Y"), taoV = Lay("Vector2", ".ctor", 2), khong = Lay("Vector2", "get_Zero", 0),
        rx = Lay("Rectangle", "X"), ry = Lay("Rectangle", "Y"), rw = Lay("Rectangle", "Width"), rh = Lay("Rectangle", "Height"),
        veChu = goi.FirstOrDefault(r => r.DeclaringType?.Name == "SpriteBatch" && r.Name == "DrawString" && r.MethodSig is { Params: { Count: 9 } p } && p[0].TypeName == "SpriteFont" && p[1].ElementType == ElementType.String && p[6].ElementType == ElementType.R4);
    var toan = m.GetTypeRefs().FirstOrDefault(t => t.FullName == "System.Math");
    if (phong is null || doChu is null || vx is null || vy is null || taoV is null || khong is null || rx is null || ry is null || rw is null || rh is null || veChu is null || toan is null)
        return Hong("hàm vẽ chữ của game");
    var nho = new MemberRefUser(m, "Min", MethodSig.CreateStatic(c.Single, c.Single, c.Single), toan);
    var o = ve.MethodSig.Params;

    // static bool AowVNVeCoDau(SpriteBatch sb, string text, Rectangle rect, Color color, int scale)
    var ham = new MethodDefUser("AowVNVeCoDau", MethodSig.CreateStatic(c.Boolean, o[0], o[2], o[3], o[4], o[5]), dnlib.DotNet.MethodImplAttributes.IL, dnlib.DotNet.MethodAttributes.Assembly | dnlib.DotNet.MethodAttributes.Static | dnlib.DotNet.MethodAttributes.HideBySig);
    cau!.Methods.Add(ham);
    ham.Parameters.UpdateParameterTypes();
    var b = ham.Body = new CilBody { InitLocals = true };
    Local so = b.Variables.Add(new Local(c.Int32)), co = b.Variables.Add(new Local(doChu.MethodSig.RetType)), tyLe = b.Variables.Add(new Local(c.Single)), xong = b.Variables.Add(new Local(c.Boolean));
    var l = b.Instructions;
    Parameter sb = ham.Parameters[0], chu = ham.Parameters[1], khung = ham.Parameters[2], mau = ham.Parameters[3], cap = ham.Parameters[4];
    void T(Instruction i) => l.Add(i);
    void Khung(MemberRef r) { T(OpCodes.Ldarga.ToInstruction(khung)); T(OpCodes.Ldfld.ToInstruction(r)); T(OpCodes.Conv_R4.ToInstruction()); }
    void Co(MemberRef r) { T(OpCodes.Ldloca.ToInstruction(co)); T(OpCodes.Ldfld.ToInstruction(r)); }
    Instruction khongVe = OpCodes.Ldc_I4_0.ToInstruction(), dau = OpCodes.Ldloc.ToInstruction(so), batDau = OpCodes.Ldsfld.ToInstruction(phong), tra = OpCodes.Ldloc.ToInstruction(xong), thu = OpCodes.Ldsfld.ToInstruction(phong);
    var tang = OpCodes.Ldloc.ToInstruction(so);
    T(OpCodes.Ldarg.ToInstruction(chu)); T(OpCodes.Brfalse.ToInstruction(khongVe));
    // chữ không dấu thì để phông gốc vẽ
    T(dau); T(OpCodes.Ldarg.ToInstruction(chu)); T(OpCodes.Callvirt.ToInstruction(new MemberRefUser(m, "get_Length", MethodSig.CreateInstance(c.Int32), c.String.TypeDefOrRef))); T(OpCodes.Bge.ToInstruction(khongVe));
    T(OpCodes.Ldarg.ToInstruction(chu)); T(OpCodes.Ldloc.ToInstruction(so)); T(OpCodes.Callvirt.ToInstruction(new MemberRefUser(m, "get_Chars", MethodSig.CreateInstance(c.Char, c.Int32), c.String.TypeDefOrRef)));
    T(OpCodes.Ldc_I4.ToInstruction(127)); T(OpCodes.Bgt.ToInstruction(batDau));
    T(tang); T(OpCodes.Ldc_I4_1.ToInstruction()); T(OpCodes.Add.ToInstruction()); T(OpCodes.Stloc.ToInstruction(so)); T(OpCodes.Br.ToInstruction(dau));
    T(batDau); T(OpCodes.Brfalse.ToInstruction(khongVe));
    T(thu); T(OpCodes.Ldarg.ToInstruction(chu)); T(OpCodes.Callvirt.ToInstruction(doChu)); T(OpCodes.Stloc.ToInstruction(co));
    // phông gốc cao 7 điểm nhân cap; dòng của smallFont cao gần gấp đôi chữ hoa
    T(OpCodes.Ldarg.ToInstruction(cap)); T(OpCodes.Conv_R4.ToInstruction()); T(OpCodes.Ldc_R4.ToInstruction(14f)); T(OpCodes.Mul.ToInstruction());
    Khung(rh); T(OpCodes.Ldc_R4.ToInstruction(0.9f)); T(OpCodes.Mul.ToInstruction()); T(OpCodes.Call.ToInstruction(nho)); Co(vy); T(OpCodes.Div.ToInstruction());
    Khung(rw); T(OpCodes.Ldc_R4.ToInstruction(0.9f)); T(OpCodes.Mul.ToInstruction()); Co(vx); T(OpCodes.Div.ToInstruction()); T(OpCodes.Call.ToInstruction(nho)); T(OpCodes.Stloc.ToInstruction(tyLe));
    void Giua(MemberRef goc, MemberRef dai, MemberRef cChu)
    {
        Khung(goc); Khung(dai); Co(cChu); T(OpCodes.Ldloc.ToInstruction(tyLe)); T(OpCodes.Mul.ToInstruction()); T(OpCodes.Sub.ToInstruction());
        T(OpCodes.Ldc_R4.ToInstruction(0.5f)); T(OpCodes.Mul.ToInstruction()); T(OpCodes.Add.ToInstruction());
    }
    T(OpCodes.Ldarg.ToInstruction(sb)); T(OpCodes.Ldsfld.ToInstruction(phong)); T(OpCodes.Ldarg.ToInstruction(chu));
    Giua(rx, rw, vx); Giua(ry, rh, vy); T(OpCodes.Newobj.ToInstruction(taoV));
    T(OpCodes.Ldarg.ToInstruction(mau)); T(OpCodes.Ldc_R4.ToInstruction(0f)); T(OpCodes.Call.ToInstruction(khong)); T(OpCodes.Ldloc.ToInstruction(tyLe)); T(OpCodes.Ldc_I4_0.ToInstruction()); T(OpCodes.Ldc_R4.ToInstruction(0f));
    T(OpCodes.Callvirt.ToInstruction(veChu)); T(OpCodes.Ldc_I4_1.ToInstruction()); T(OpCodes.Stloc.ToInstruction(xong)); T(OpCodes.Leave.ToInstruction(tra));
    var bat = OpCodes.Pop.ToInstruction(); // chữ có ký tự lạ (tên nông trại): để phông gốc vẽ
    T(bat); T(OpCodes.Leave.ToInstruction(tra));
    T(tra); T(OpCodes.Ret.ToInstruction());
    T(khongVe); T(OpCodes.Ret.ToInstruction());
    b.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Catch) { TryStart = thu, TryEnd = bat, HandlerStart = bat, HandlerEnd = tra, CatchType = c.Object.TypeDefOrRef });

    // Dòng tả bản lưu: "SPR 5 Y1 6:00AM - FARM" thành "Ngày 5 Mùa Xuân, Năm thứ 1, 6:00 sa - Nông trại"
    var luu = m.Find("SDVMobileControls.SaveSlotInfo", false);
    var tenBan = luu?.FindMethod("FormatHeaderLine");
    MethodDef? L(string ten) => luu?.FindMethod(ten);
    if (tenBan is null || L("get_IsAutoSave") is not { } tuLuu || L("get_DayOfMonth") is not { } ngay || L("get_Year") is not { } nam || L("get_Season") is not { } mua || L("get_LocationName") is not { } noi || L("get_MineLevel") is not { } tang2 || L("FormatGameTime") is not { } gio)
        return Hong("SaveSlotInfo");
    var tienIch = new TypeRefUser(m, "StardewValley", "Utility", phong.DeclaringType.Scope as IResolutionScope ?? ((TypeRef)phong.DeclaringType).ResolutionScope);
    // tên nơi lưu cũng bị bỏ dấu trước khi ghi
    var boDau = m.Find("SDVMobileControls.MobileSaveSlotManager", false)?.FindMethod("StripNonAsciiForOverlay");
    if (boDau is not { IsStatic: true, MethodSig.Params.Count: 1 })
        return Hong("StripNonAsciiForOverlay");
    boDau.Body = new CilBody();
    boDau.Body.Instructions.Add(OpCodes.Ldarg_0.ToInstruction());
    boDau.Body.Instructions.Add(OpCodes.Ret.ToInstruction());
    var bn = tenBan.Body = new CilBody { InitLocals = true };
    var nn = bn.Instructions;
    void N(Instruction i) => nn.Add(i);
    void Tu(IMethod h) { N(OpCodes.Ldarg_0.ToInstruction()); N(OpCodes.Call.ToInstruction(h)); }
    var gop = new MemberRefUser(m, "Concat", MethodSig.CreateStatic(c.String, new SZArraySig(c.Object)), c.String.TypeDefOrRef);
    int thuTu = 0;
    void Phan(Action a) { N(OpCodes.Dup.ToInstruction()); N(OpCodes.Ldc_I4.ToInstruction(thuTu++)); a(); N(OpCodes.Stelem_Ref.ToInstruction()); }
    void Cau(string s) => Phan(() => N(OpCodes.Ldstr.ToInstruction(s)));
    void SoNguyen(IMethod h) { Tu(h); N(OpCodes.Box.ToInstruction(c.Int32.TypeDefOrRef)); }
    N(OpCodes.Ldc_I4.ToInstruction(11)); N(OpCodes.Newarr.ToInstruction(c.Object.TypeDefOrRef));
    Phan(() =>
    {
        Instruction thuong = OpCodes.Ldstr.ToInstruction(""), het = OpCodes.Nop.ToInstruction();
        Tu(tuLuu); N(OpCodes.Brfalse.ToInstruction(thuong)); N(OpCodes.Ldstr.ToInstruction("[Tự lưu] ")); N(OpCodes.Br.ToInstruction(het)); N(thuong); N(het);
    });
    Cau("Ngày "); Phan(() => SoNguyen(ngay)); Cau(" ");
    Phan(() =>
    {
        var co2 = OpCodes.Nop.ToInstruction();
        Tu(mua); N(OpCodes.Dup.ToInstruction()); N(OpCodes.Brtrue.ToInstruction(co2)); N(OpCodes.Pop.ToInstruction()); N(OpCodes.Ldstr.ToInstruction("spring")); N(co2);
        N(OpCodes.Call.ToInstruction(new MemberRefUser(m, "getSeasonNumber", MethodSig.CreateStatic(c.Int32, c.String), tienIch)));
        N(OpCodes.Call.ToInstruction(new MemberRefUser(m, "getSeasonNameFromNumber", MethodSig.CreateStatic(c.String, c.Int32), tienIch)));
    });
    Cau(", Năm thứ "); Phan(() => SoNguyen(nam)); Cau(", "); Phan(() => Tu(gio)); Cau(" - ");
    Phan(() =>
    {
        Instruction thuong = OpCodes.Nop.ToInstruction(), het = OpCodes.Nop.ToInstruction();
        Tu(tang2); N(OpCodes.Ldc_I4_0.ToInstruction()); N(OpCodes.Ble.ToInstruction(thuong));
        N(OpCodes.Ldstr.ToInstruction("Hầm mỏ tầng ")); SoNguyen(tang2); N(OpCodes.Call.ToInstruction(new MemberRefUser(m, "Concat", MethodSig.CreateStatic(c.String, c.Object, c.Object), c.String.TypeDefOrRef))); N(OpCodes.Br.ToInstruction(het));
        N(thuong); Tu(noi); N(het);
    });
    N(OpCodes.Call.ToInstruction(gop)); N(OpCodes.Ret.ToInstruction());

    var g = ve.Body.Instructions;
    var goc0 = g[0];
    var p2 = ve.Parameters; // [0] là this
    foreach (var i in new[] { OpCodes.Ldarg.ToInstruction(p2[1]), OpCodes.Ldarg.ToInstruction(p2[3]), OpCodes.Ldarg.ToInstruction(p2[4]), OpCodes.Ldarg.ToInstruction(p2[5]), OpCodes.Ldarg.ToInstruction(p2[6]),
                 OpCodes.Call.ToInstruction(ham), OpCodes.Brfalse.ToInstruction(goc0), OpCodes.Ret.ToInstruction() }.Reverse())
        g.Insert(0, i);
    return true;
}

// Cho menu MOD vẽ nút và cần (MenuMod/CamUng/VeNut.cs). Đầu ba hàm vẽ của PixelUi thêm:
//   if (AowVNNut != null && AowVNNut(sb, r, label, role, pressed, độ rõ, tròn)) return;
// Không có menu MOD thì hai trường này là null và mọi thứ vẽ như cũ. Thanh nút trên cũng cao lên: mức gốc 5,6% màn hình là khoảng 22 pt trên iPhone,
// bằng nửa cỡ nút tối thiểu 44 pt Apple khuyên, và không đủ chỗ cho cả hình lẫn chữ.
static bool NoiVeNut(ModuleDefMD m)
{
    bool Hong(string s) { Console.Error.WriteLine("Mod cảm ứng iOS đã đổi cấu trúc, không nối được phần vẽ nút: " + s); return false; }
    var ui = m.Find("SDVMobileControls.PixelUi", false);
    MethodDef? H(string ten, int so) => ui?.Methods.SingleOrDefault(x => x.Name == ten && x.HasBody && x.MethodSig.Params.Count == so);
    if (H("DrawPixelPill", 10) is not { } vuong || H("DrawPixelMedallion", 8) is not { } tron || H("DrawPixelSmileyButton", 6) is not { } cuoi || H("DrawPixelJoystick", 7) is not { } can || H("DrawCustomKeyButton", 10) is not { } phim || ui!.FindMethod("get_PcKeyOpacity") is not { } roPhim
        || ui.FindMethod("get_HudOpacity") is not { } roNut || ui.FindMethod("get_GlobalOpacity") is not { } roTron)
        return Hong("PixelUi");
    var c = m.CorLibTypes;
    TypeSig sb = vuong.MethodSig.Params[0], khung = vuong.MethodSig.Params[3], v2 = can.MethodSig.Params[1];
    (FieldDef Truong, MemberRef Goi) Mo(string ten, params TypeSig[] kieu)
    {
        var func = new ClassSig(new TypeRefUser(m, "System", "Func`" + (kieu.Length + 1), c.AssemblyRef));
        var day = new GenericInstSig(func, kieu.Append(c.Boolean).ToList());
        var f = new FieldDefUser(ten, new FieldSig(day), dnlib.DotNet.FieldAttributes.Public | dnlib.DotNet.FieldAttributes.Static);
        ui.Fields.Add(f);
        return (f, new MemberRefUser(m, "Invoke", MethodSig.CreateInstance(new GenericVar(kieu.Length), Enumerable.Range(0, kieu.Length).Select(i => (TypeSig)new GenericVar(i)).ToArray()), new TypeSpecUser(day)));
    }
    var nut = Mo("AowVNNut", sb, khung, c.String, c.Int32, c.Boolean, c.Single, c.Boolean);
    var canMoi = Mo("AowVNCan", sb, v2, c.Single, v2, c.Boolean, c.Single);
    void Chen(MethodDef h, (FieldDef Truong, MemberRef Goi) cho, params object[] doi)
    {
        var l = h.Body.Instructions;
        Instruction dau = l[0];
        int k = 0;
        void T(Instruction i) => l.Insert(k++, i);
        T(OpCodes.Ldsfld.ToInstruction(cho.Truong)); T(OpCodes.Brfalse.ToInstruction(dau));
        T(OpCodes.Ldarg_0.ToInstruction()); T(OpCodes.Brfalse.ToInstruction(dau));
        T(OpCodes.Ldsfld.ToInstruction(cho.Truong));
        foreach (object o in doi)
            T(o switch
            {
                string ten => OpCodes.Ldarg.ToInstruction(h.Parameters.Single(p => p.Name == ten)),
                bool dung => OpCodes.Ldc_I4.ToInstruction(dung ? 1 : 0),
                int so => OpCodes.Ldc_I4.ToInstruction(so),
                char chu => OpCodes.Ldstr.ToInstruction("Cảm xúc"),
                MethodDef lay => OpCodes.Call.ToInstruction(lay),
                OpCode ma => ma.ToInstruction(),
                _ => throw new InvalidOperationException()
            });
        T(OpCodes.Callvirt.ToInstruction(cho.Goi)); T(OpCodes.Brfalse.ToInstruction(dau)); T(OpCodes.Ret.ToInstruction());
        h.Body.SimplifyBranches();
        h.Body.OptimizeBranches();
    }
    Chen(vuong, nut, "sb", "r", "label", "role", "pressed", "alphaScale", roNut, OpCodes.Mul, false);
    Chen(cuoi, nut, "sb", "r", '☺', 0, "pressed", "alphaScale", roNut, OpCodes.Mul, false);
    Chen(tron, nut, "sb", "r", "label", "role", "pressed", roTron, true);
    // phím người chơi tự thêm: vai là 100 + dáng nút (2 là tròn)
    Chen(phim, nut, "sb", "r", "label", "shape", 100, OpCodes.Add, "pressed", "alphaScale", roPhim, OpCodes.Mul, false);
    Chen(can, canMoi, "sb", "center", "radius", "knob", "active", "opacityScale", roTron, OpCodes.Mul);

    // Cỡ thanh nút trên: cao 9,2% màn hình (trần 15%), nút gần vuông thay cho dẹt
    var cao = m.Find("SDVMobileControls.MobileControlsEngine", false)?.FindMethod("ComputeLayout")?.Body.Instructions;
    if (cao is null) return Hong("ComputeLayout");
    var so2 = cao.Where(i => i.OpCode == OpCodes.Ldc_R4).ToList();
    // đoạn tính thanh nút: từ "0,056 x cạnh màn hình, ít nhất 22" tới hệ số 1,18 của nút Xoay
    int tu = Enumerable.Range(0, so2.Count - 2).FirstOrDefault(i => (float)so2[i].Operand == 0.056f && (float)so2[i + 1].Operand == 22f && (float)so2[i + 2].Operand == 0.115f, -1);
    int toi = tu < 0 ? -1 : so2.FindIndex(tu, i => (float)i.Operand == 1.18f);
    if (toi < 0) return Hong("cỡ thanh nút");
    Instruction goc = so2[tu], tran = so2[tu + 2], caoPhu = so2[toi], lePhu = so2[toi + 1];
    if ((float)lePhu.Operand != 0.025f) return Hong("chỗ của nút Xoay, Đặc biệt");
    so2 = so2.GetRange(tu, toi - tu);
    foreach (var (cu, moi, lan) in new[] { (1.85f, 1.25f, 6), (2.15f, 1.25f, 6), (1.1f, 0.85f, 2) })
    {
        var ds = so2.Where(i => (float)i.Operand == cu).ToList();
        if (ds.Count != lan) return Hong($"cỡ thanh nút, {cu} có {ds.Count} chỗ");
        ds.ForEach(i => i.Operand = moi);
    }
    goc.Operand = 0.092f;
    tran.Operand = 0.15f;
    // Xoay, Đặt, Đặc biệt vốn nằm đè lên sổ nhiệm vụ: dời sang trái một nút
    caoPhu.Operand = 1f;
    lePhu.Operand = 0.12f;

    // Nút trong túi đồ và rương: xếp dọc ở lề trái, vì nút cao lên mà vẫn nằm ngang thì che mất các thẻ của menu.
    // Đổi mọi "x += rộng + kẽ" thành "y += cao + kẽ"; hàm này dùng chung cho cả vẽ lẫn nhận chạm.
    var hamXep = m.Find("SDVMobileControls.MobileControlsEngine", false).FindMethod("GetMobileInvCtxRects");
    if (hamXep?.Body is not { } xep || xep.Variables.Count < 6 || xep.Variables.Take(6).Any(v => v.Type.ElementType != ElementType.I4)) return Hong("GetMobileInvCtxRects");
    xep.SimplifyMacros(hamXep.Parameters);
    var lx = xep.Instructions;
    Local ngang = xep.Variables[0], doc = xep.Variables[1], caoNut = xep.Variables[3];
    int doi2 = 0;
    for (int i = 5; i < lx.Count; i++)
        if (lx[i].OpCode == OpCodes.Stloc && lx[i].Operand == ngang && lx[i - 1].OpCode == OpCodes.Add && lx[i - 2].OpCode == OpCodes.Add && lx[i - 5].OpCode == OpCodes.Ldloc && lx[i - 5].Operand == ngang)
        {
            lx[i].Operand = lx[i - 5].Operand = doc;
            lx[i - 4].Operand = caoNut;
            doi2++;
        }
    if (doi2 != 7) return Hong($"GetMobileInvCtxRects có {doi2} chỗ xếp nút");
    xep.OptimizeMacros();
    return true;
}

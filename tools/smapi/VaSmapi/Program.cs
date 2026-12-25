// VaSmapi <vào.dll> <ra.dll> <AowVN.SmapiViet.dll>   : nối bản dịch vào DLL SMAPI, in số chỗ đã nối
// VaSmapi --tuong-thich <vào.dll> <ra.dll>             : chỉ nối phần đọc i18n/vi.json (SMAPI Android dựng từ mã nguồn, không qua bước nối console)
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
    if (!DocViJson(tt))
        return 6;
    tt.Write(raTt, new dnlib.DotNet.Writer.ModuleWriterOptions(tt));
    Console.WriteLine("đã nối phần đọc i18n/vi.json");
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

if (mod.Find("StardewModdingAPI.Framework.Translator", false) is not null && !DocViJson(mod))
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

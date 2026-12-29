// Sinh sẵn mã C# đọc, ghi file lưu của game (MaSave/) để game không phải tự sinh lại ở mỗi lần mở.
// SinhMaSave <thư mục DLL của game> <thư mục ghi *.cs>
//
// Game tạo XmlSerializer cho SaveGame, Farmer, GameLocation... ngay khi mở. Mỗi cái, .NET dò hàng nghìn trường rồi sinh mã tại chỗ.
// Máy PC làm mất dưới nửa giây, còn iPhone chạy .NET bằng trình thông dịch nên mất cả chục giây.
// Dùng đúng bộ sinh mã của .NET (thứ dotnet-sgen dùng), với đúng danh sách kiểu kèm theo như trong SaveGame.
using System.Reflection;
using System.Runtime.Loader;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Serialization;

if (args is not [var thuMuc, var ra])
{
    Console.Error.WriteLine("Cách dùng: SinhMaSave <thư mục DLL của game> <thư mục ghi mã>");
    return 2;
}
thuMuc = Path.GetFullPath(thuMuc);
AssemblyLoadContext.Default.Resolving += (c, n) =>
{
    string p = Path.Combine(thuMuc, n.Name + ".dll");
    return File.Exists(p) ? c.LoadFromAssemblyPath(p) : null;
};
Assembly game = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(thuMuc, "Stardew Valley.dll"));
Type K(string ten) => game.GetType(ten, true)!;
MethodInfo sinh = typeof(XmlSerializer).GetMethod("GenerateSerializer", BindingFlags.Static | BindingFlags.NonPublic, new[] { typeof(Type[]), typeof(XmlMapping[]), typeof(Stream) })
    ?? throw new MissingMethodException("XmlSerializer.GenerateSerializer: bản .NET này đã đổi, dùng .NET 8.");

Type nhanVat = K("StardewValley.Character"), noi = K("StardewValley.GameLocation"), mon = K("StardewValley.Item"), nhiemVu = K("StardewValley.Quests.Quest"),
    dat = K("StardewValley.TerrainFeatures.TerrainFeature"), moTa = K("StardewValley.Quests.DescriptionElement");
// như các dòng new XmlSerializer(kiểu, kiểu kèm) trong SaveGame; VaSmapi --ma-save đối chiếu lại với DLL lúc vá
var viec = new List<(Type kieu, Type[] kem)>
{
    (K("StardewValley.SaveGame"), new[] { nhanVat, noi, mon, nhiemVu, dat }),
    (K("StardewValley.Farmer"), new[] { mon }),
    (noi, new[] { nhanVat, mon, dat }),
    (moTa, new[] { nhanVat, mon }),
    (K("StardewValley.SaveMigrations.SaveMigrator_1_6+LegacyDescriptionElement"), new[] { moTa, nhanVat, mon }),
    (K("StardewValley.StartupPreferences"), Type.EmptyTypes),
    (K("StardewValley.Options"), Type.EmptyTypes),
};
// SaveSerializer.GetSerializer(kiểu) cho khóa và giá trị của mọi SerializableDictionary trong game
Type tuDien = K("StardewValley.SerializableDictionary`2");
var them = new HashSet<Type>();
void Xet(Type? t, int sau)
{
    if (t == null || sau > 6)
        return;
    if (t.HasElementType)
        Xet(t.GetElementType(), sau + 1);
    for (Type? b = t; b != null; b = b.BaseType)
    {
        if (!b.IsGenericType)
            continue;
        if (b.GetGenericTypeDefinition() == tuDien)
            foreach (Type a in b.GetGenericArguments())
                if (!a.IsGenericParameter && !a.ContainsGenericParameters)
                    them.Add(a);
        foreach (Type a in b.GetGenericArguments())
            Xet(a, sau + 1);
    }
}
const BindingFlags MOI = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
foreach (Type t in game.GetTypes())
{
    Xet(t, 0);
    foreach (FieldInfo f in t.GetFields(MOI))
        Xet(f.FieldType, 0);
    foreach (PropertyInfo p in t.GetProperties(MOI))
        Xet(p.PropertyType, 0);
}
foreach (Type t in them.OrderBy(t => t.FullName, StringComparer.Ordinal))
    if (viec.All(v => v.kieu != t))
        viec.Add((t, Type.EmptyTypes));

const int batBuoc = 7; // bảy kiểu khai ở trên; các kiểu dò thêm thì được phép bỏ
Directory.CreateDirectory(ra);
var bang = new StringBuilder();
int so = 0;
foreach (var (kieu, kem) in viec)
{
    if (!kieu.IsVisible || (kieu.Namespace == "System" && kieu.IsValueType) || kieu == typeof(string))
        continue; // kiểu có sẵn của .NET: XmlSerializer không sinh mã
    var nhap = new XmlReflectionImporter();
    foreach (Type k in kem)
        nhap.IncludeType(k);
    XmlTypeMapping anhXa;
    try
    {
        anhXa = nhap.ImportTypeMapping(kieu);
    }
    catch (InvalidOperationException) when (viec.FindIndex(v => v.kieu == kieu) >= batBuoc)
    {
        continue; // từ điển [XmlIgnore], chính game cũng không ghi được kiểu này
    }
    anhXa.SetKey(kieu.FullName);
    using var o = new MemoryStream();
    if (!(bool)sinh.Invoke(null, new object[] { new[] { kieu }, new XmlMapping[] { anhXa }, o })!)
        throw new InvalidOperationException("Không sinh được mã cho " + kieu);
    string ma = Encoding.UTF8.GetString(o.ToArray()).TrimStart('\uFEFF');
    string ten = "K" + so++ + "_" + Regex.Replace(kieu.Name, "[^A-Za-z0-9]", "_");
    ma = Regex.Replace(ma, @"^\[assembly:.*\]\s*$", "", RegexOptions.Multiline);
    ma = ma.Replace("Microsoft.Xml.Serialization.GeneratedAssembly", "AowVN.MaSave." + ten);
    MatchCollection lop = Regex.Matches(ma, @"public sealed class (\w+) : XmlSerializer1");
    if (lop.Count != 1)
        throw new InvalidOperationException("Mã sinh ra cho " + kieu + " có cấu trúc lạ.");
    File.WriteAllText(Path.Combine(ra, ten + ".cs"), "#pragma warning disable\n" + ma);
    string Goi(Type t) => "global::" + t.FullName!.Replace('+', '.');
    bang.Append("            { typeof(").Append(TenMa(kieu)).Append("), (new System.Type[] { ").Append(string.Join(", ", kem.Select(k => "typeof(" + Goi(k) + ")")))
        .Append(" }, () => new global::AowVN.MaSave.").Append(ten).Append('.').Append(lop[0].Groups[1].Value).Append("()) },\n");
}
static string TenMa(Type t)
{
    if (t.IsArray)
        return TenMa(t.GetElementType()!) + "[]";
    string goc = "global::" + (t.IsGenericType ? t.GetGenericTypeDefinition().FullName! : t.FullName!).Replace('+', '.');
    return t.IsGenericType ? Regex.Replace(goc, "`.*", "") + "<" + string.Join(", ", t.GetGenericArguments().Select(TenMa)) + ">" : goc;
}
File.WriteAllText(Path.Combine(ra, "Bang.cs"), "namespace AowVN.MaSave\n{\n    public static partial class Kho\n    {\n        private static readonly System.Collections.Generic.Dictionary<System.Type, (System.Type[] Kem, System.Func<System.Xml.Serialization.XmlSerializer> Tao)> Bang = new()\n        {\n" + bang + "        };\n    }\n}\n");
Console.WriteLine($"{so} bộ đọc, ghi file lưu");
return 0;

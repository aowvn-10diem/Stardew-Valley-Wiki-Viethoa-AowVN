using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using Xamarin.Android.AssemblyStore;

// TachDll <apk> <thư mục ra>
// TachDll --kiem <thư mục gộp như trên máy> <dll>...
if (args[0] == "--kiem")
    return Kiem.Chay(args[1], args[2..]);
Directory.CreateDirectory(args[1]);
var kho = new AssemblyStoreExplorer(args[0], keepStoreInMemory: true);
foreach (var a in kho.Assemblies)
    a.ExtractImage(args[1]);
int n = 0;
foreach (string f in Directory.GetFiles(args[1]))
{
    using var pe = new PEReader(File.OpenRead(f));
    string ten = pe.GetMetadataReader().GetString(pe.GetMetadataReader().GetAssemblyDefinition().Name); // đọc được nghĩa là giải nén đúng
    if (Path.GetFileName(f) != ten + ".dll")
        throw new Exception($"{f} thực ra là {ten}");
    n++;
}
if (n == 0 || n != kho.Assemblies.Count)
    throw new Exception($"Tách được {n}/{kho.Assemblies.Count} DLL");
Console.WriteLine($"Tách {n} DLL");
return 0;

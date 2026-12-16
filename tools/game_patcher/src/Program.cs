using System.Security.Cryptography;
using System.Text.Json;
using Mono.Cecil;

namespace AowVN.GamePatcher;

/// Công cụ vá Stardew Valley cho đội test nội bộ AowVN.
/// Lệnh:
///   kiem      <Stardew Valley.dll> <patches.json> [thư mục Content]   chỉ kiểm, không ghi
///   va        <Stardew Valley.dll> <patches.json> [thư mục Content]   sao lưu rồi vá
///   khoi-phuc <Stardew Valley.dll> [thư mục Content]                  trả lại bản gốc
public static class Program
{
    private const string BackupSuffix = ".aowvn-goc";
    private const string AssetBackupDir = "_aowvn_saoluu";

    public static int Main(string[] args)
    {
        if (args.Length < 2) return Usage();
        var cmd = args[0];
        var dll = Path.GetFullPath(args[1]);
        if (!File.Exists(dll)) { Console.WriteLine($"[LỖI] Không thấy tệp {dll}"); return 2; }
        using var log = new Log(Path.Combine(Path.GetDirectoryName(dll)!, "aowvn_va.log"));
        try
        {
            return cmd switch
            {
                "kiem" when args.Length >= 3 => Run(dll, args[2], args.ElementAtOrDefault(3), write: false, log),
                "va" when args.Length >= 3 => Run(dll, args[2], args.ElementAtOrDefault(3), write: true, log),
                "khoi-phuc" => Restore(dll, args.ElementAtOrDefault(2), log),
                _ => Usage(),
            };
        }
        catch (Exception e)
        {
            log.Error($"Dừng vì lỗi không lường trước: {e.Message}. Tệp game chưa bị ghi đè.");
            return 1;
        }
    }

    private static int Usage()
    {
        Console.WriteLine("Cách dùng:\n  GamePatcher kiem <Stardew Valley.dll> <patches.json> [Content]\n  GamePatcher va <Stardew Valley.dll> <patches.json> [Content]\n  GamePatcher khoi-phuc <Stardew Valley.dll> [Content]");
        return 64;
    }

    private static string Sha256(string path)
    {
        using var s = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(s)).ToLowerInvariant();
    }

    private static int Run(string dll, string specPath, string? contentDir, bool write, Log log)
    {
        var specs = PatchSpec.Load(specPath);
        var backup = dll + BackupSuffix;
        // Luôn vá từ bản gốc để chạy lại nhiều lần vẫn ra cùng kết quả.
        var source = File.Exists(backup) ? backup : dll;
        log.Info($"{(write ? "Vá" : "Kiểm")} {Path.GetFileName(dll)} từ {(source == backup ? "bản sao lưu gốc" : "tệp hiện tại")}, SHA256 {Sha256(source)}");

        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(Path.GetDirectoryName(dll)!);
        var bytes = File.ReadAllBytes(source);
        using var asm = AssemblyDefinition.ReadAssembly(new MemoryStream(bytes),
            new ReaderParameters { AssemblyResolver = resolver });
        var module = asm.MainModule;

        // Bước 1: kiểm hết trước, chưa sửa gì.
        var toApply = new List<PatchSpec>();
        foreach (var p in specs)
        {
            string? problem = p.Kind switch
            {
                "chep_tai_nguyen" => CheckAsset(p, contentDir),
                "chep_ngon_ngu" => CheckLanguageCopy(p, contentDir),
                _ => IlPatches.Check(module, p),
            };
            var tag = p.Verified ? "" : " (đích chưa xác minh trên file thật)";
            if (problem == null) { log.Ok($"{p.Id}: tìm thấy đích{tag}"); toApply.Add(p); }
            else if (p.Required) log.Error($"{p.Id}: {problem}{tag}");
            else log.Warn($"{p.Id}: bỏ qua, {problem}{tag}");
        }
        if (log.Errors > 0) { log.Error("Có mục bắt buộc không khớp. Không ghi gì."); return 3; }
        if (!write) { log.Info($"Kiểm xong: {toApply.Count}/{specs.Count} mục áp được."); return 0; }

        // Bước 2: sao lưu một lần, rồi áp.
        if (!File.Exists(backup)) { File.Copy(dll, backup); log.Info($"Đã sao lưu bản gốc: {Path.GetFileName(backup)}"); }
        foreach (var p in toApply.Where(p => !IsAsset(p))) IlPatches.Apply(module, p);

        var tmp = dll + ".aowvn-tmp";
        asm.Write(tmp);
        // Đọc lại để chắc tệp ghi ra hợp lệ trước khi thay.
        using (AssemblyDefinition.ReadAssembly(tmp)) { }
        File.Move(tmp, dll, overwrite: true);
        log.Ok($"Đã ghi {Path.GetFileName(dll)}, SHA256 mới {Sha256(dll)}");

        foreach (var p in toApply.Where(IsAsset))
        {
            if (p.Kind == "chep_tai_nguyen") ApplyAsset(p, contentDir!, log);
            else foreach (var (from, to) in LanguagePairs(p, contentDir!)) ApplyAsset(new PatchSpec { Id = p.Id, From = from, To = to }, contentDir!, log);
        }
        log.Ok($"Vá xong {toApply.Count} mục.");
        return 0;
    }

    private static bool IsAsset(PatchSpec p) => p.Kind is "chep_tai_nguyen" or "chep_ngon_ngu";

    /// Mọi cặp (X.xnb → X.<den>.xnb) có sẵn trong Content, ví dụ den = "de-DE".
    private static List<(string, string)> LanguagePairs(PatchSpec p, string contentDir)
    {
        var suffix = "." + p.To + ".xnb";
        var pairs = new List<(string, string)>();
        foreach (var f in Directory.EnumerateFiles(contentDir, "*" + suffix, SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(contentDir, f);
            if (rel.StartsWith(AssetBackupDir)) continue;
            var baseRel = rel[..^suffix.Length] + ".xnb";
            if (File.Exists(Path.Combine(contentDir, baseRel)) || File.Exists(Path.Combine(contentDir, AssetBackupDir, baseRel)))
                pairs.Add((baseRel, rel));
        }
        return pairs;
    }

    private static string? CheckLanguageCopy(PatchSpec p, string? contentDir)
    {
        if (contentDir == null) return "chưa truyền thư mục Content";
        if (string.IsNullOrEmpty(p.To)) return "thiếu 'den' (mã ngôn ngữ, ví dụ de-DE)";
        var n = LanguagePairs(p, contentDir).Count;
        return n == 0 ? $"không thấy tệp *.{p.To}.xnb nào" : null;
    }

    private static string? CheckAsset(PatchSpec p, string? contentDir)
    {
        if (contentDir == null) return "chưa truyền thư mục Content";
        if (p.From == null || p.To == null) return "thiếu 'tu' hoặc 'den'";
        var from = Path.Combine(contentDir, p.From);
        var saved = Path.Combine(contentDir, AssetBackupDir, p.From);
        return File.Exists(saved) || File.Exists(from) ? null : $"không thấy {p.From}";
    }

    /// Chép tài nguyên trên máy người chơi (ví dụ chép bản tiếng Anh gốc sang tên *.de-DE.xnb).
    /// Không phát tán tệp game: tệp nguồn là của chính bản game đang vá.
    private static void ApplyAsset(PatchSpec p, string contentDir, Log log)
    {
        var src = Path.Combine(contentDir, p.From!);
        var dst = Path.Combine(contentDir, p.To!);
        var savedSrc = Path.Combine(contentDir, AssetBackupDir, p.From!);
        var savedDst = Path.Combine(contentDir, AssetBackupDir, p.To!);
        // Giữ bản gốc của cả nguồn lẫn đích trước lần ghi đầu tiên.
        if (!File.Exists(savedSrc)) { Directory.CreateDirectory(Path.GetDirectoryName(savedSrc)!); File.Copy(src, savedSrc); }
        if (File.Exists(dst) && !File.Exists(savedDst)) { Directory.CreateDirectory(Path.GetDirectoryName(savedDst)!); File.Copy(dst, savedDst); }
        Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
        File.Copy(savedSrc, dst, overwrite: true);
        log.Ok($"{p.Id}: chép {p.From} → {p.To}");
    }

    private static int Restore(string dll, string? contentDir, Log log)
    {
        var backup = dll + BackupSuffix;
        if (File.Exists(backup)) { File.Copy(backup, dll, overwrite: true); log.Ok($"Đã trả {Path.GetFileName(dll)} về bản gốc."); }
        else log.Warn("Không có bản sao lưu DLL, bỏ qua.");
        if (contentDir != null)
        {
            var root = Path.Combine(contentDir, AssetBackupDir);
            if (Directory.Exists(root))
            {
                foreach (var f in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
                {
                    var rel = Path.GetRelativePath(root, f);
                    File.Copy(f, Path.Combine(contentDir, rel), overwrite: true);
                }
                log.Ok("Đã trả các tài nguyên đã chép về bản gốc.");
            }
        }
        return 0;
    }
}

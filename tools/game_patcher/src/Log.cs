namespace AowVN.GamePatcher;

/// Nhật ký tiếng Việt: in ra màn hình và ghi vào tệp cạnh tệp game.
public sealed class Log : IDisposable
{
    private readonly StreamWriter? _file;
    public int Errors { get; private set; }

    public Log(string? path)
    {
        if (path != null) _file = new StreamWriter(path, append: true) { AutoFlush = true };
    }

    private void Write(string level, string msg)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {msg}";
        Console.WriteLine(line);
        _file?.WriteLine(line);
    }

    public void Info(string m) => Write("TIN", m);
    public void Ok(string m) => Write("ĐẠT", m);
    public void Warn(string m) => Write("CẢNH BÁO", m);
    public void Error(string m) { Errors++; Write("LỖI", m); }
    public void Dispose() => _file?.Dispose();
}

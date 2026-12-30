# AowVN: làm bảng cỡ + MD5 (tep-game.txt) và bản dự phòng (du-phong.zip) để menu MOD tự tìm, tự sửa tệp game hỏng. Zip không nén, nhờ vậy 7z nhận ra phần trùng với Content và gói tải nhẹ đi khoảng 50 MB.
# Đọc từ bản gốc trên máy tính chứ không đọc lại thẻ nhớ: chép lỗi thì game sẽ phát hiện ra.
# Kết quả phải giống lệnh "tich_hop.py soat-tep".
param([string]$Game, [string]$Viet, [string]$Menu)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
# tên tệp trên thẻ là tên của game, gói Việt hóa chỉ đè nội dung
$ds = New-Object 'Collections.Generic.Dictionary[string,string]' ([StringComparer]::OrdinalIgnoreCase)
foreach ($la in @(@($Game, ''), @($Viet, '.xnb'))) {
  $goc = (Resolve-Path -LiteralPath $la[0]).ProviderPath.TrimEnd('\', '/')
  foreach ($f in [IO.Directory]::GetFiles($goc, '*', [IO.SearchOption]::AllDirectories)) {
    if (-not $f.EndsWith($la[1], [StringComparison]::OrdinalIgnoreCase)) { continue }
    $ds[$f.Substring($goc.Length + 1).Replace('\', '/')] = $f
  }
}
$ten = [string[]]@($ds.Keys); [Array]::Sort($ten, [StringComparer]::Ordinal)
$bang = New-Object Text.StringBuilder
$md5 = [Security.Cryptography.MD5]::Create()
$zip = [IO.Path]::Combine($Menu, 'du-phong.zip')
if ([IO.File]::Exists($zip)) { [IO.File]::Delete($zip) }
$z = [IO.Compression.ZipFile]::Open($zip, 'Create')
try {
  foreach ($t in $ten) {
    $p = $ds[$t]; $co = (New-Object IO.FileInfo $p).Length
    $s = [IO.File]::OpenRead($p)
    try { $h = [BitConverter]::ToString($md5.ComputeHash($s)).Replace('-', '') } finally { $s.Dispose() }
    [void]$bang.Append("$co`t$h`t$t`n")
    # hai tệp nhạc nặng gần 500 MB: hỏng thì chép lại gói
    if ($co -le 30MB) { [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z, $p, "Content/$t", 'NoCompression') }
  }
} finally { $z.Dispose() }
[IO.File]::WriteAllText([IO.Path]::Combine($Menu, 'tep-game.txt'), $bang.ToString(), (New-Object Text.UTF8Encoding $false))
"  Bảng $($ten.Length) tệp, bản dự phòng $([int]((New-Object IO.FileInfo $zip).Length / 1MB)) MB"

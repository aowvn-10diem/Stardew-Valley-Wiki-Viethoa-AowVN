#PS1#START
# Tai anh wiki Stardew Valley ve thu muc "stardew-anh" canh file .bat. Chay lai duoc (anh co roi thi bo qua).
# Neu web doi xac thuc (Cloudflare...): mo cua so trinh duyet de nguoi dung xac thuc, lay cookie roi tai tiep.
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
try { [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12 } catch {}
Add-Type -AssemblyName System.Net.Http
$Base = if ($env:SDV_BASE) { $env:SDV_BASE } else { 'https://stardewvalleywiki.com/mediawiki/images/' }
$Site = ([Uri]$Base).Host
$Root = Join-Path $env:BATDIR 'stardew-anh'
$Out  = Join-Path $Root 'anh'
New-Item -ItemType Directory -Force -Path $Out | Out-Null

# --- danh sach anh nhung san trong file nay ---
$txt = [IO.File]::ReadAllText($env:BATFILE, [Text.Encoding]::UTF8)
$k = $txt.LastIndexOf('#PS1#' + 'DATA')
$blob = ($txt.Substring($k).Split("`n") | Select-Object -Skip 1) -join ''
$blob = $blob -replace '\s', ''
$ms = New-Object IO.MemoryStream(, [Convert]::FromBase64String($blob))
$ds = New-Object IO.Compression.DeflateStream($ms, [IO.Compression.CompressionMode]::Decompress)
$sr = New-Object IO.StreamReader($ds, [Text.Encoding]::UTF8)
$paths = @($sr.ReadToEnd().Split("`n") | Where-Object { $_.Trim() } | ForEach-Object { $_.Trim() })
if ($env:SDV_LIMIT) { $paths = $paths[0..([int]$env:SDV_LIMIT - 1)] }
Write-Host ("Danh sach: {0} anh. Thu muc luu: {1}" -f $paths.Count, $Out)

function Get-SafeName($p) {
  # Windows cam " * : < > ? | \ trong ten file: ma hoa thanh %XX (nhan lai bang cach giai ma %XX khi dung)
  $n = [Uri]::UnescapeDataString($p)
  $sb = New-Object Text.StringBuilder
  foreach ($ch in $n.ToCharArray()) {
    if ('"*:<>?|\'.IndexOf($ch) -ge 0) { [void]$sb.Append('%' + ([int]$ch).ToString('X2')) } else { [void]$sb.Append($ch) }
  }
  return $sb.ToString().Replace('/', [string][IO.Path]::DirectorySeparatorChar)
}
function Get-Dst($p) { Join-Path $Out (Get-SafeName $p) }
function Test-Have($d) { $f = New-Object IO.FileInfo($d); return ($f.Exists -and $f.Length -gt 0) }

function New-Client($ua, $cookie) {
  $h = New-Object Net.Http.HttpClientHandler
  $h.AutomaticDecompression = [Net.DecompressionMethods]'GZip,Deflate'
  $c = New-Object Net.Http.HttpClient($h)
  $c.Timeout = [TimeSpan]::FromSeconds(60)
  [void]$c.DefaultRequestHeaders.TryAddWithoutValidation('User-Agent', $ua)
  if ($cookie) { [void]$c.DefaultRequestHeaders.TryAddWithoutValidation('Cookie', $cookie) }
  return $c
}

$script:lastDiag = ''
function Test-Access($client) {
  $script:lastDiag = ''
  foreach ($p in ($paths | Select-Object -First 3)) {
    try {
      $r = $client.GetAsync($Base + $p).GetAwaiter().GetResult()
      $ct = $r.Content.Headers.ContentType
      if ($r.IsSuccessStatusCode -and $ct -and $ct.MediaType -like 'image/*') { return $true }
      $script:lastDiag = ('HTTP {0} {1}' -f [int]$r.StatusCode, $(if ($ct) { $ct.MediaType } else { '' }))
    } catch { $script:lastDiag = $_.Exception.Message }
  }
  return $false
}

function Invoke-Cdp($wsUrl, $method, $params) {
  $c = New-Object Net.WebSockets.ClientWebSocket
  $none = [Threading.CancellationToken]::None
  $c.ConnectAsync([Uri]$wsUrl, $none).GetAwaiter().GetResult()
  $msg = @{ id = 1; method = $method; params = $params } | ConvertTo-Json -Depth 6 -Compress
  $buf = [Text.Encoding]::UTF8.GetBytes($msg)
  $c.SendAsync((New-Object 'ArraySegment[byte]' -ArgumentList (, $buf)), [Net.WebSockets.WebSocketMessageType]::Text, $true, $none).GetAwaiter().GetResult()
  $acc = New-Object IO.MemoryStream
  $rb = New-Object byte[] 65536
  do {
    $res = $c.ReceiveAsync((New-Object 'ArraySegment[byte]' -ArgumentList (, $rb)), $none).GetAwaiter().GetResult()
    $acc.Write($rb, 0, $res.Count)
  } while (-not $res.EndOfMessage)
  try { $c.CloseAsync([Net.WebSockets.WebSocketCloseStatus]::NormalClosure, '', $none).GetAwaiter().GetResult() } catch {}
  return ([Text.Encoding]::UTF8.GetString($acc.ToArray()) | ConvertFrom-Json)
}

function Get-BrowserAuth {
  $exe = $env:SDV_BROWSER
  if (-not $exe) {
    $exe = @(
      "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe",
      "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe",
      "$env:ProgramFiles\Google\Chrome\Application\chrome.exe",
      "${env:ProgramFiles(x86)}\Google\Chrome\Application\chrome.exe",
      "$env:LOCALAPPDATA\Google\Chrome\Application\chrome.exe"
    ) | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
  }
  if (-not $exe) { Write-Host 'Khong tim thay Edge/Chrome tren may.' -ForegroundColor Red; return $null }
  $prof = Join-Path $env:TEMP 'sdv-xacthuc'
  $port = 9333
  $args2 = @("--remote-debugging-port=$port", "--remote-allow-origins=*", "--user-data-dir=`"$prof`"", '--no-first-run', '--no-default-browser-check')
  if ($env:SDV_BROWSER_ARGS) { $args2 += $env:SDV_BROWSER_ARGS.Split(' ') }
  $args2 += ('"' + $Base + $paths[0] + '"')
  Write-Host ''
  Write-Host '>>> Web yeu cau xac thuc. Dang mo cua so trinh duyet.' -ForegroundColor Yellow
  Write-Host '>>> Hay xac thuc (tick "toi la nguoi that"...) cho toi khi THAY HINH ANH hien ra, roi quay lai day.' -ForegroundColor Yellow
  $proc = Start-Process -FilePath $exe -ArgumentList $args2 -PassThru
  if ($env:SDV_AUTOCONT) { Start-Sleep -Seconds ([int]$env:SDV_AUTOCONT) } else { [void](Read-Host 'Xac thuc xong va thay hinh -> bam ENTER o day') }
  $auth = $null
  try {
    $tabs = Invoke-RestMethod -Uri "http://127.0.0.1:$port/json" -TimeoutSec 15
    $pg = $tabs | Where-Object { $_.type -eq 'page' } | Select-Object -First 1
    $ck = Invoke-Cdp $pg.webSocketDebuggerUrl 'Network.getAllCookies' @{}
    $ua = Invoke-Cdp $pg.webSocketDebuggerUrl 'Runtime.evaluate' @{ expression = 'navigator.userAgent' }
    $site = $ck.result.cookies | Where-Object { $_.domain -like ('*' + $Site) }
    $cookie = ($site | ForEach-Object { $_.name + '=' + $_.value }) -join '; '
    $auth = @{ ua = $ua.result.result.value; cookie = $cookie }
    Write-Host ("Da lay {0} cookie va thong tin trinh duyet." -f @($site).Count)
  } catch {
    Write-Host ('Khong doc duoc cookie: ' + $_.Exception.Message) -ForegroundColor Red
  }
  try { Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue } catch {}
  return $auth
}

$worker = {
  param($q, $st, $Base, $Out, $ua, $cookie)
  Add-Type -AssemblyName System.Net.Http
  $h = New-Object Net.Http.HttpClientHandler
  $h.AutomaticDecompression = [Net.DecompressionMethods]'GZip,Deflate'
  $c = New-Object Net.Http.HttpClient($h)
  $c.Timeout = [TimeSpan]::FromSeconds(60)
  [void]$c.DefaultRequestHeaders.TryAddWithoutValidation('User-Agent', $ua)
  if ($cookie) { [void]$c.DefaultRequestHeaders.TryAddWithoutValidation('Cookie', $cookie) }
  $p = $null
  while (-not $st.stop -and $q.TryDequeue([ref]$p)) {
    $n = [Uri]::UnescapeDataString($p)
    $sb = New-Object Text.StringBuilder
    foreach ($ch in $n.ToCharArray()) { if ('"*:<>?|\'.IndexOf($ch) -ge 0) { [void]$sb.Append('%' + ([int]$ch).ToString('X2')) } else { [void]$sb.Append($ch) } }
    $dst = Join-Path $Out ($sb.ToString().Replace('/', [string][IO.Path]::DirectorySeparatorChar))
    $dir = Split-Path $dst
    [void][IO.Directory]::CreateDirectory($dir)
    $done = $false; $err = ''
    for ($t = 0; $t -lt 3 -and -not $done; $t++) {
      try {
        $r = $c.GetAsync($Base + $p).GetAwaiter().GetResult()
        $code = [int]$r.StatusCode
        $ct = $r.Content.Headers.ContentType
        if ($r.IsSuccessStatusCode -and $ct -and $ct.MediaType -like 'image/*') {
          [IO.File]::WriteAllBytes($dst, $r.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult())
          $st.ok++; $st.chan = 0; $done = $true
          Start-Sleep -Milliseconds 150
        } elseif ($code -eq 404) { $err = '404'; break }
        elseif ($code -in 403, 429, 503 -or ($r.IsSuccessStatusCode -and $ct -and $ct.MediaType -like 'text/html')) {
          $err = "$code"; $st.chan++
          if ($st.chan -ge 8) { $st.stop = $true; break }
          Start-Sleep -Seconds (2 * ($t + 1))
        } else { $err = "$code"; Start-Sleep -Seconds (2 * ($t + 1)) }
      } catch { $err = $_.Exception.Message; Start-Sleep -Seconds (2 * ($t + 1)) }
    }
    if (-not $done) {
      if ($st.stop) { $q.Enqueue($p) } else { [void]$st.errs.Add("$p # $err") }
    }
  }
}

function Start-Download($ua, $cookie) {
  $q = New-Object 'System.Collections.Concurrent.ConcurrentQueue[string]'
  foreach ($p in $paths) { if (-not (Test-Have (Get-Dst $p))) { $q.Enqueue($p) } }
  $total = $q.Count
  $st = [hashtable]::Synchronized(@{ ok = 0; chan = 0; stop = $false; errs = (New-Object System.Collections.ArrayList) })
  if ($total -eq 0) { return $st }
  $pool = [RunspaceFactory]::CreateRunspacePool(1, 4); $pool.Open()
  $jobs = @()
  1..4 | ForEach-Object {
    $ps = [PowerShell]::Create(); $ps.RunspacePool = $pool
    [void]$ps.AddScript($worker).AddArgument($q).AddArgument($st).AddArgument($Base).AddArgument($Out).AddArgument($ua).AddArgument($cookie)
    $jobs += [pscustomobject]@{ ps = $ps; h = $ps.BeginInvoke() }
  }
  while ($jobs | Where-Object { -not $_.h.IsCompleted }) {
    Start-Sleep -Seconds 3
    Write-Host ("`rDa tai {0}/{1}  loi {2}   " -f $st.ok, $total, $st.errs.Count) -NoNewline
  }
  Write-Host ''
  foreach ($j in $jobs) { try { $j.ps.EndInvoke($j.h) } catch {} ; $j.ps.Dispose() }
  $pool.Close()
  return $st
}

$ua = 'AowVN-wiki-viet-hoa (phi loi nhuan)'; $cookie = $null; $st = $null
for ($round = 0; $round -lt 4; $round++) {
  $client = New-Client $ua $cookie
  if (-not (Test-Access $client)) {
    Write-Host ('Truy cap bi tu choi: ' + $lastDiag) -ForegroundColor Yellow
    $a = Get-BrowserAuth
    if (-not $a -or -not $a.ua) { Write-Host 'Khong lay duoc thong tin trinh duyet, dung.' -ForegroundColor Red; break }
    $ua = $a.ua; $cookie = $a.cookie
    if (-not (Test-Access (New-Client $ua $cookie))) {
      Write-Host ('Van bi tu choi sau khi xac thuc: ' + $lastDiag + ' -> chup man hinh nay gui Claude.') -ForegroundColor Red; break
    }
    continue
  }
  $st = Start-Download $ua $cookie
  if (-not $st.stop) { break }
  Write-Host 'Bi chan giua chung, can xac thuc lai.' -ForegroundColor Yellow
  $ua = 'AowVN-wiki-viet-hoa (phi loi nhuan)'; $cookie = $null
}

$have = @($paths | Where-Object { Test-Have (Get-Dst $_) }).Count
Write-Host ("`nCo {0}/{1} anh trong {2}" -f $have, $paths.Count, $Out)
if ($st -and $st.errs.Count) { $st.errs | Set-Content -Encoding UTF8 (Join-Path $Root 'anh_loi.txt'); Write-Host ("{0} anh loi/khong ton tai, chi tiet: {1}" -f $st.errs.Count, (Join-Path $Root 'anh_loi.txt')) }
if ($have -eq $paths.Count -or $have -ge ($paths.Count - 50)) {
  Write-Host 'Dang nen zip...'
  $zip = Join-Path $Root 'stardew-anh.zip'
  if ([IO.File]::Exists($zip)) { Remove-Item -LiteralPath $zip -Force }
  Compress-Archive -LiteralPath @(Get-ChildItem -LiteralPath $Out -Directory | ForEach-Object { $_.FullName }) -DestinationPath $zip -CompressionLevel NoCompression
  Write-Host ("XONG. File zip: {0} ({1:N0} MB). Gui file nay cho Claude." -f $zip, ((Get-Item $zip).Length / 1MB)) -ForegroundColor Green
  if (-not $env:SDV_NOOPEN) { Start-Process explorer.exe $Root }
} else {
  Write-Host 'Chua tai du. Chay lai file .bat de tai tiep (anh da co se duoc bo qua).' -ForegroundColor Yellow
}

#!/usr/bin/env bash
# Kiểm đầu-cuối công cụ vá trên DLL giả và thư mục Content giả.
set -euo pipefail
HERE="$(cd "$(dirname "$0")" && pwd)"
W="$(mktemp -d)"
dotnet build -c Release -v q -o "$W/fake" "$HERE/FakeGame/FakeGame.csproj" >/dev/null
dotnet build -c Release -v q -o "$W/tool" "$HERE/../src/GamePatcher.csproj" >/dev/null
DLL="$W/fake/Stardew Valley.dll"
C="$W/Content"; mkdir -p "$C/Strings"
echo EN-UI > "$C/Strings/UI.xnb"; echo DE-UI > "$C/Strings/UI.de-DE.xnb"
cat > "$W/p.json" <<'J'
[
 {"ma":"coop","loai":"tra_ve_bool","lop":"StardewValley.Menus.TitleMenu","ham":"ShouldShowCoopButton","gia_tri":true,"bat_buoc":true},
 {"ma":"chuoi","loai":"thay_chuoi","lop":"StardewValley.Menus.TitleMenu","ham":"FarmLabel","chuoi_cu":"Farm","chuoi_moi":"Nông Trại","bat_buoc":true},
 {"ma":"de","loai":"chep_ngon_ngu","den":"de-DE","bat_buoc":true},
 {"ma":"khong-co","loai":"tra_ve_bool","lop":"StardewValley.Menus.TitleMenu","ham":"KhongTonTai","gia_tri":true,"bat_buoc":false}
]
J
T="$W/tool/GamePatcher"
orig=$(sha256sum "$DLL" | cut -d' ' -f1)
"$T" kiem "$DLL" "$W/p.json" "$C"
[ "$(sha256sum "$DLL" | cut -d' ' -f1)" = "$orig" ] || { echo "SAI: kiem đã ghi tệp"; exit 1; }
"$T" va "$DLL" "$W/p.json" "$C"
"$T" va "$DLL" "$W/p.json" "$C"   # chạy lại lần 2 phải ra cùng kết quả
# Gọi thử hàm đã vá
dotnet new console -o "$W/run" -n run >/dev/null 2>&1
cat > "$W/run/Program.cs" <<J
var a = System.Reflection.Assembly.LoadFrom(@"$DLL");
var t = a.GetType("StardewValley.Menus.TitleMenu")!;
var o = System.Activator.CreateInstance(t);
var coop = (bool)t.GetMethod("ShouldShowCoopButton")!.Invoke(o, null)!;
var lbl = (string)t.GetMethod("FarmLabel")!.Invoke(o, null)!;
System.Console.WriteLine(\$"coop={coop} label={lbl}");
if (!coop || lbl != "Nông Trại") System.Environment.Exit(1);
J
dotnet run --project "$W/run" -v q
[ "$(cat "$C/Strings/UI.de-DE.xnb")" = "EN-UI" ] || { echo "SAI: de-DE chưa thành tiếng Anh"; exit 1; }
"$T" khoi-phuc "$DLL" "$C"
[ "$(sha256sum "$DLL" | cut -d' ' -f1)" = "$orig" ] || { echo "SAI: khôi phục DLL"; exit 1; }
[ "$(cat "$C/Strings/UI.de-DE.xnb")" = "DE-UI" ] || { echo "SAI: khôi phục de-DE"; exit 1; }
# Mục bắt buộc không khớp phải dừng, không ghi
echo '[{"ma":"x","loai":"tra_ve_bool","lop":"A.B","ham":"C","gia_tri":true,"bat_buoc":true}]' > "$W/bad.json"
if "$T" va "$DLL" "$W/bad.json" "$C"; then echo "SAI: lẽ ra phải dừng"; exit 1; fi
[ "$(sha256sum "$DLL" | cut -d' ' -f1)" = "$orig" ] || { echo "SAI: ghi khi lỗi"; exit 1; }
echo "TẤT CẢ ĐẠT"

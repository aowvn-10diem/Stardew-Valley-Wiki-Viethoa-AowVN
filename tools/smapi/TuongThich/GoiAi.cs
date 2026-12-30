#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Mono.Cecil;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using StardewModdingAPI;
using StardewValley;

namespace AowVN.TuongThich
{
    /// <summary>
    /// Gói mọi thứ cần để sửa mod vào một tệp .json tự đọc được: chỉ dẫn, bản game, lỗi, tệp của mod, hàm nào không còn và nay có gì thay.
    /// Người chơi gửi tệp này cho AI bất kỳ. Tên người dùng trên máy, địa chỉ mạng, email được che.
    /// </summary>
    internal static class GoiAi
    {
        private const int MoiTep = 60_000, MoiMod = 180_000, TatCaTep = 400_000;
        private static readonly string[] DuoiChu = { ".json", ".txt", ".md", ".cs", ".csproj", ".tmx", ".ini", ".yaml", ".yml" };

        public static string Tao(IEnumerable<string> maMod)
        {
            var chon = new HashSet<string>(maMod, StringComparer.OrdinalIgnoreCase);
            var nhom = Kho.TheoMod().Where(g => chon.Contains(g.Ma)).ToArray();
            int con = TatCaTep;
            var mod = new JArray();
            foreach (var g in nhom)
                try { mod.Add(MotMod(g.Ma, g.Ten, g.Ds, ref con)); }
                catch (Exception e) { mod.Add(new JObject { ["ma"] = g.Ma, ["ten"] = g.Ten, ["van_de"] = VanDe(g.Ds), ["ghi_chu"] = "Không đọc được thư mục mod: " + e.Message }); }

            var goc = new JObject
            {
                ["loai_tep"] = "aowvn-goi-loi-mod",
                ["ban_dinh_dang"] = 1,
                ["chi_dan_cho_ai"] = new JObject
                {
                    ["vai_tro"] = ChiDan.VaiTro, ["muc_tieu"] = ChiDan.MucTieu, ["cach_doc_tep_nay"] = new JArray(ChiDan.CachDoc), ["quy_trinh"] = new JArray(ChiDan.QuyTrinh),
                    ["quy_tac"] = new JArray(ChiDan.QuyTac), ["dinh_dang_tra_loi"] = new JArray(ChiDan.DinhDangTraLoi), ["kien_thuc_ban_1_6"] = new JArray(ChiDan.KienThuc), ["tai_lieu"] = new JArray(ChiDan.TaiLieu),
                },
                ["moi_truong"] = MoiTruong(),
                ["mod_can_sua"] = mod,
                ["mod_khac"] = new JArray(DanhSachMod.So!.GetAll().Where(m => !chon.Contains(m.Manifest.UniqueID)).OrderBy(m => m.Manifest.UniqueID, StringComparer.OrdinalIgnoreCase).Take(400).Select(m => $"{m.Manifest.UniqueID} {m.Manifest.Version}" + (m.IsContentPack ? $" (gói cho {m.Manifest.ContentPackFor?.UniqueID})" : ""))),
                ["mod_khong_chay"] = new JArray(DanhSachMod.CacBiBo.Where(b => !chon.Contains(b.Manifest?.UniqueID ?? "")).Take(100).Select(b => $"{b.Manifest?.UniqueID ?? b.Ten}: {b.Loi}")),
                ["nhat_ky"] = NhatKy(nhom.Select(g => g.Ten).ToArray()),
            };
            return Che(goc.ToString());     // mặc định đã xuống dòng; vỏ app Android kèm Newtonsoft.Json cũ, không có ToString(Formatting)
        }

        private static JObject MoiTruong() => new()
        {
            ["game"] = "Stardew Valley " + Game1.version, ["smapi"] = Constants.ApiVersion.ToString(), ["he_may"] = OperatingSystem.IsIOS() ? "iOS" : Constants.TargetPlatform.ToString(),
            ["dotnet"] = Environment.Version.ToString(), ["ngon_ngu"] = "Tiếng Việt (bản việt hóa AowVN, nằm ở ô tiếng Anh nên mã ngôn ngữ là en)",
            ["dang_o"] = Context.IsWorldReady ? "đang trong ván" : "màn hình chính",
        };

        private static JArray VanDe(SuCo[] ds) => new(ds.Select(s => new JObject
        {
            ["loai"] = s.Loai.ToString(), ["muc"] = s.Nang ? "nặng" : "nhẹ", ["tom_tat"] = DocLoi.ChuyenGi(s), ["loi_goc"] = s.Loi, ["chi_tiet"] = s.KyThuat, ["lien_quan"] = new JArray(s.Can),
            ["so_lan"] = s.Lan, ["da_xu_ly_tam"] = s.DaDo, ["da_khuyen_nguoi_choi"] = new JArray(DocLoi.CachSua(s)),
        }));

        private static JObject MotMod(string ma, string ten, SuCo[] ds, ref int con)
        {
            var bo = DanhSachMod.CacBiBo.FirstOrDefault(b => string.Equals(b.Manifest?.UniqueID ?? Path.GetFileName(b.ThuMuc), ma, StringComparison.OrdinalIgnoreCase));
            IModInfo? chay = DanhSachMod.So!.Get(ma);
            IManifest? mf = chay?.Manifest ?? bo?.Manifest;
            string? d = chay != null ? DanhSachMod.ThuMuc(chay) : bo?.ThuMuc;
            const string xnb = "AowVN.TuongThich.xnb.";
            if (d == null && ma.StartsWith(xnb, StringComparison.Ordinal)) d = Path.Combine(DanhSachMod.ThuMucMods, ma[xnb.Length..]);
            var o = new JObject
            {
                ["ma"] = ma, ["ten"] = ten, ["ban"] = mf?.Version?.ToString(), ["tac_gia"] = mf?.Author, ["mo_ta"] = mf?.Description,
                ["kieu"] = mf == null ? "thư mục không có manifest.json" : mf.ContentPackFor != null ? "gói nội dung cho " + mf.ContentPackFor.UniqueID : "mod có mã (dll)",
                ["tinh_trang"] = chay != null ? "đã nạp" : ma.StartsWith(xnb, StringComparison.Ordinal) ? "mod kiểu cũ thay tệp game, lớp tương thích AowVN đang dùng phần hợp lệ" : bo != null ? "SMAPI không nạp" : "chưa rõ",
                ["trang_mod"] = new JArray((mf?.UpdateKeys ?? Array.Empty<string>()).Select(Trang)),
                ["van_de"] = VanDe(ds),
            };
            if (mf != null)
                o["mod_phu_thuoc"] = new JArray(mf.Dependencies.Select(p => (p.UniqueID, p.MinimumVersion, p.IsRequired)).Concat(mf.ContentPackFor is { } c ? new[] { (c.UniqueID, c.MinimumVersion, true) } : Array.Empty<(string, ISemanticVersion?, bool)>())
                    .Select(p => new JObject { ["ma"] = p.Item1, ["ban_toi_thieu"] = p.Item2?.ToString(), ["bat_buoc"] = p.Item3, ["dang_co"] = DanhSachMod.So.Get(p.Item1)?.Manifest.Version.ToString() ?? "không có hoặc không chạy" }));
            if (d == null || !Directory.Exists(d)) return o;

            string[] tep = Directory.GetFiles(d, "*", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToArray();
            string Ngan(string f) => Path.GetRelativePath(d, f).Replace('\\', '/');
            o["cay_thu_muc"] = new JArray(tep.Take(600).Select(f => $"{Ngan(f)} ({new FileInfo(f).Length} byte)"));
            if (tep.Length > 600) o["cay_thu_muc_con_thieu"] = tep.Length - 600;

            // tệp được nhắc tới trong lỗi đứng trước, rồi manifest, content.json; bản dịch thì chỉ cần bản gốc và tiếng Việt
            string loi = string.Join("\n", ds.Select(s => s.Loi + s.KyThuat));
            var chu = new JObject();
            int conMod = MoiMod;
            foreach (string f in tep.Where(f => DuoiChu.Contains(Path.GetExtension(f).ToLowerInvariant()) && !Regex.IsMatch(Ngan(f), @"(^|/)i18n/(?!default|vi)[^/]+$", RegexOptions.IgnoreCase))
                .OrderBy(f => Path.GetFileName(f).ToLowerInvariant() switch { "manifest.json" => 0, "content.json" => 1, _ => loi.Contains(Path.GetFileName(f), StringComparison.OrdinalIgnoreCase) ? 2 : 3 }).ThenBy(f => new FileInfo(f).Length))
            {
                if (Math.Min(conMod, con) < 200) { chu["(ghi chú)"] = "Còn tệp chữ khác chưa đưa vào vì gói đã dài, xem tên trong cay_thu_muc và hỏi người gửi khi cần."; break; }
                string s = File.ReadAllText(f);
                int dai = Math.Min(MoiTep, Math.Min(conMod, con));
                if (s.Length > dai) s = s[..dai] + $"\n/* ĐÃ CẮT: tệp dài {s.Length} ký tự, đây là {dai} ký tự đầu */";
                chu[Ngan(f)] = s;
                conMod -= s.Length;
                con -= s.Length;
            }
            o["tep"] = chu;
            var dll = new JArray();
            foreach (string f in tep.Where(f => f.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)))
                try { if (Dll(f, Ngan(f), loi, ma) is { } x) dll.Add(x); }
                catch (Exception e) { dll.Add(new JObject { ["tep"] = Ngan(f), ["ghi_chu"] = "Không đọc được: " + DocLoi.Dong(e.Message) }); }
            o["dll"] = dll;
            return o;
        }

        private static string Trang(string k)
        {
            string[] p = k.Split(':', 2);
            if (p.Length < 2) return k;
            string id = p[1].Split('@')[0].Trim();
            return p[0].Trim().ToLowerInvariant() switch
            {
                "nexus" => $"https://www.nexusmods.com/stardewvalley/mods/{id}", "github" => $"https://github.com/{id} (mã nguồn)", "moddrop" => $"https://www.moddrop.com/stardew-valley/mods/{id}",
                "curseforge" => $"https://www.curseforge.com/projects/{id}", _ => k,
            };
        }

        // ---- DLL ----

        /// <summary>Bộ chạy .NET trên Switch không có OpenSSL nên không tính được mã băm: thiếu mã băm vẫn hơn mất cả gói.</summary>
        private static string Sha(byte[] b)
        {
            try { return Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant(); }
            catch { return ""; }
        }

        private static JObject? Dll(string f, string ngan, string loi, string maMod)
        {
            byte[] b = File.ReadAllBytes(f);
            using AssemblyDefinition a = AssemblyDefinition.ReadAssembly(new MemoryStream(b));
            string[] hong;
            MaHong.DocTep(Path.Combine(Constants.LogDir, "SMAPI-latest.txt"));
            lock (MaHong.TheoDll) hong = MaHong.TheoDll.TryGetValue(Path.GetFileName(f), out var l) ? l.ToArray() : Array.Empty<string>();
            var o = new JObject
            {
                ["tep"] = ngan, ["byte"] = b.Length, ["sha256"] = Sha(b), ["ten"] = a.FullName,
                ["dung_thu_vien"] = new JArray(a.MainModule.AssemblyReferences.Where(r => !r.Name.StartsWith("System", StringComparison.Ordinal)).Select(r => $"{r.Name} {r.Version}")),
            };
            MethodDefinition[] ham = a.MainModule.GetTypes().SelectMany(t => t.Methods).Where(m => m.HasBody).ToArray();
            var can = new List<MethodDefinition>();
            var ds = new JArray();
            foreach (string s in hong)
            {
                if (ChiDan.TachThamChieu(s) is not { } t) continue;
                MethodDefinition[] o1 = ham.Where(m => m.Body.Instructions.Any(i => i.Operand is MemberReference r && (r.FullName == t.ThamChieu || r.DeclaringType?.FullName.Replace('/', '+') == t.Lop && r.Name == t.Ten || t.Ten == "" && t.Lop.Contains(r.FullName)))).ToArray();
                can.AddRange(o1);
                string lop = t.Lop.Split('.', '+').Last();
                ds.Add(new JObject { ["tham_chieu"] = t.ThamChieu, ["ly_do"] = t.LyDo, ["dung_o"] = new JArray(o1.Take(8).Select(m => m.FullName)), ["goi_y"] = ChiDan.GoiY(lop, t.Ten), ["co_trong_game_nay"] = new JArray(UngVien(t.Lop, t.Ten)) });
            }
            if (ds.Count > 0) o["tham_chieu_hong"] = ds;
            if (VaMaCu.DaSua.TryGetValue(maMod, out var va))
            {
                if (va.DaThay.Count > 0) o["aowvn_da_do_bang_ham_thay_the"] = new JArray(va.DaThay);
                if (va.ConTrong.Count > 0) o["aowvn_khong_do_duoc_se_bao_loi_khi_chay_toi"] = new JArray(va.ConTrong);
            }
            // hàm có mặt trong vết lỗi cũng đáng xem
            can.AddRange(ham.Where(m => loi.Contains($"{m.DeclaringType.FullName.Replace('/', '+')}.{m.Name}", StringComparison.Ordinal)));
            if (can.Count == 0) return ngan.Contains('/') || a.MainModule.AssemblyReferences.All(r => r.Name != "StardewModdingAPI") ? null : o;
            var il = new JObject();
            int con = 60_000;
            foreach (MethodDefinition m in can.Distinct().OrderBy(m => m.Body.Instructions.Count).Take(40))
            {
                string s = string.Join("\n", m.Body.Instructions.Select(i => i.ToString()));
                if (s.Length > 8000) s = s[..8000] + "\n... (hàm dài, đã cắt)";
                if ((con -= s.Length) < 0) break;
                il[m.FullName] = s;
            }
            o["ma_il"] = il;
            return o;
        }

        /// <summary>Thành viên có thật trong game này, gần tên cần tìm nhất.</summary>
        private static IEnumerable<string> UngVien(string lop, string ten)
        {
            Type? t = AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name is "Stardew Valley" or "StardewValley" or "StardewValley.GameData" or "StardewModdingAPI" or "MonoGame.Framework" or "Netcode").Select(a => a.GetType(lop.Split('`')[0], false)).FirstOrDefault(x => x != null);
            if (t == null)
            {
                string g = lop.Split('.', '+').Last();
                return typeof(Game1).Assembly.GetExportedTypes().Where(x => Gan(x.Name, g) < 0.45).OrderBy(x => Gan(x.Name, g)).Take(6).Select(x => "lớp " + x.FullName).DefaultIfEmpty($"không còn lớp {lop}");
            }
            string goc = Regex.Replace(ten, "^(get|set|add|remove)_", "");
            return t.GetMembers(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.FlattenHierarchy)
                .Where(m => m is not System.Reflection.MethodInfo { IsSpecialName: true } && (ten == ".ctor") == (m is System.Reflection.ConstructorInfo))
                .Select(m => (m, d: ten == ".ctor" ? 0 : Gan(m.Name, goc))).Where(x => x.d < 0.6).OrderBy(x => x.d).Take(12).Select(x => $"{Mo(x.m)}");
        }

        private static string Mo(System.Reflection.MemberInfo m) => m switch
        {
            System.Reflection.FieldInfo f => $"{Kieu(f.FieldType)} {f.Name}",
            System.Reflection.PropertyInfo p => $"{Kieu(p.PropertyType)} {p.Name} {{ {(p.CanRead ? "get; " : "")}{(p.SetMethod?.IsPublic == true ? "set; " : "")}}}",
            System.Reflection.MethodBase h => $"{(h is System.Reflection.MethodInfo i ? Kieu(i.ReturnType) + " " : "new ")}{(h.IsConstructor ? h.DeclaringType!.Name : h.Name)}({string.Join(", ", h.GetParameters().Select(p => Kieu(p.ParameterType) + " " + p.Name + (p.IsOptional ? " = mặc định" : "")))})",
            _ => m.ToString()!,
        };

        private static string Kieu(Type t) => t.IsGenericType ? $"{t.Name.Split('`')[0]}<{string.Join(", ", t.GetGenericArguments().Select(Kieu))}>" : t.Name;

        /// <summary>0 là trùng tên, 1 là không liên quan.</summary>
        private static double Gan(string a, string b)
        {
            (a, b) = (a.ToLowerInvariant(), b.ToLowerInvariant());
            if (a == b) return 0;
            if (a.Length > 3 && b.Length > 3 && (a.Contains(b) || b.Contains(a))) return 0.2;
            var d = new int[a.Length + 1, b.Length + 1];
            for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
            for (int j = 0; j <= b.Length; j++) d[0, j] = j;
            for (int i = 1; i <= a.Length; i++)
                for (int j = 1; j <= b.Length; j++)
                    d[i, j] = Math.Min(Math.Min(d[i - 1, j], d[i, j - 1]) + 1, d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            return 0.2 + (double)d[a.Length, b.Length] / Math.Max(a.Length, b.Length);
        }

        // ---- nhật ký, lưu ----

        private static JArray NhatKy(string[] ten)
        {
            try
            {
                using var f = new FileStream(Path.Combine(Constants.LogDir, "SMAPI-latest.txt"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                f.Position = Math.Max(0, f.Length - 6_000_000);
                string[] d = new StreamReader(f).ReadToEnd().Split('\n').Select(x => x.TrimEnd()).ToArray();
                var ra = new List<string>(d.Take(6));
                foreach (string x in d.Skip(6))
                    if (Regex.IsMatch(x, @"^\[[^\]]*(ERROR|ALERT|WARN)") || ten.Any(t => t.Length > 2 && x.Contains(t, StringComparison.OrdinalIgnoreCase)))
                        ra.Add(x.Length > 400 ? x[..400] + "..." : x);
                return new JArray(ra.Count > 220 ? ra.Take(60).Append("... (bỏ bớt ở giữa)").Concat(ra.Skip(ra.Count - 160)) : ra);
            }
            catch (Exception e) { return new JArray("Không đọc được nhật ký: " + e.Message); }
        }

        private static string Che(string s) => DocLoi.Che(s, (Constants.GamePath, "<thu-muc-game>"), (Constants.DataPath, "<du-lieu-game>"), (Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "<thu-muc-nguoi-dung>"));

        /// <summary>Lưu ra chỗ người chơi dễ tìm. Trả về câu báo và đường dẫn (rỗng nếu không mở được bằng tệp thường).</summary>
        public static (string Bao, string Tep) Luu(string noiDung, string ten)
        {
            ten = Regex.Replace(ten, @"[^\w.-]+", "-").Trim('-', '.');
            string tepTen = $"AowVN-loi-mod-{(ten.Length > 40 ? ten[..40] : ten)}-{DateTime.Now:yyyyMMdd-HHmm}.json";
#if ANDROID
            if (LuuAndroid(noiDung, tepTen)) return ($"Đã lưu {tepTen} vào thư mục Tải về (Download). Gửi tệp đó cho AI bạn hay dùng.", "");
#endif
            string d = OperatingSystem.IsIOS() ? Environment.GetFolderPath(Environment.SpecialFolder.Personal) : Path.Combine(Constants.DataPath, "AowVN-loi-mod");
            Directory.CreateDirectory(d);
            string f = Path.Combine(d, tepTen);
            File.WriteAllText(f, noiDung, new UTF8Encoding(false));
            bool chep = false;
            try { chep = noiDung.Length < 400_000 && DesktopClipboard.SetText(noiDung); } catch { }
            return (OperatingSystem.IsIOS() ? $"Đã lưu {tepTen}. Mở app Tệp, vào thư mục của game để lấy và gửi cho AI."
                : $"Đã lưu {tepTen}. Kéo tệp vào khung chat của AI" + (chep ? ", hoặc bấm Ctrl+V vì nội dung đã được chép sẵn." : "."), f);
        }

#if ANDROID
        private static bool LuuAndroid(string noiDung, string ten)
        {
            try
            {
                var r = global::Android.App.Application.Context.ContentResolver!;
                var v = new global::Android.Content.ContentValues();
                v.Put("_display_name", ten);
                v.Put("mime_type", "application/json");
                v.Put("relative_path", "Download/");
                var u = r.Insert(global::Android.Provider.MediaStore.Downloads.ExternalContentUri, v);
                if (u == null) return false;
                using Stream s = r.OpenOutputStream(u)!;
                s.Write(new UTF8Encoding(false).GetBytes(noiDung));
                return true;
            }
            catch { return false; }
        }
#endif

        /// <summary>Mở thư mục có tệp vừa lưu, chỉ trên máy tính.</summary>
        public static void MoThuMuc(string tep)
        {
            if (tep == "" || OperatingSystem.IsIOS() || OperatingSystem.IsAndroid()) return;
            try
            {
                if (OperatingSystem.IsWindows()) System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{tep}\"");
                else System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(OperatingSystem.IsMacOS() ? "open" : "xdg-open", $"\"{Path.GetDirectoryName(tep)}\"") { UseShellExecute = false });
            }
            catch { }
        }
    }
}

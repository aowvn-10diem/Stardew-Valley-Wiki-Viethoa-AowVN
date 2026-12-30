// NoiBatTat <SMAPI vào.dll> <SMAPI ra.dll> <AowVN.SmapiViet.dll>
// Chỉ thêm một lời gọi Dich.BatTatMod() ở đầu Program.Start để nút bật, tắt mod trong menu MOD có tác dụng.
// Không đụng console: SMAPI-NX tự ghi console ra tệp, giữ nguyên tiếng Anh để tra lỗi.
using dnlib.DotNet;
using dnlib.DotNet.Emit;
using dnlib.DotNet.Writer;

using var dich = ModuleDefMD.Load(args[2]);
using var mod = ModuleDefMD.Load(File.ReadAllBytes(args[0]));
if (mod.GetAssemblyRefs().Any(r => r.Name == dich.Assembly.Name)) { Console.Error.WriteLine("DLL này đã nối rồi."); return 3; }
var ham = dich.Find("AowVN.SmapiViet.Dich", false).Methods.Single(m => m.Name == "BatTatMod");
var dau = mod.Find("StardewModdingAPI.Program", false)?.Methods.SingleOrDefault(m => m.Name == "Start" && m.HasBody);
if (dau is null) { Console.Error.WriteLine("Không thấy Program.Start, SMAPI-NX đã đổi cấu trúc."); return 4; }
dau.Body.Instructions.Insert(0, OpCodes.Call.ToInstruction(new Importer(mod).Import(ham)));
mod.Write(args[1], new ModuleWriterOptions(mod));
return 0;

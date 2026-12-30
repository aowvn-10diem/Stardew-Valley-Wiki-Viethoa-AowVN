using Mono.Cecil;
using Mono.Cecil.Cil;

namespace AowVN.GamePatcher;

/// Các thao tác vá IL trên Stardew Valley.dll (hoặc DLL tương ứng trong APK).
public static class IlPatches
{
    public static MethodDefinition? FindMethod(ModuleDefinition module, string typeName, string methodName)
    {
        var type = module.GetType(typeName) ?? module.GetTypes().FirstOrDefault(t => t.FullName == typeName);
        if (type == null) return null;
        // Hỗ trợ cả thuộc tính: "get_IsCoopVisible"
        var matches = type.Methods.Where(m => m.Name == methodName && m.HasBody).ToList();
        return matches.Count == 1 ? matches[0] : null;
    }

    /// Kiểm đích có tồn tại và đúng dạng không, không sửa gì.
    public static string? Check(ModuleDefinition module, PatchSpec p)
    {
        if (p.Kind is "tra_ve_bool" or "thay_chuoi")
        {
            if (p.Type == null || p.Method == null) return "thiếu 'lop' hoặc 'ham'";
            var m = FindMethod(module, p.Type, p.Method);
            if (m == null) return $"không tìm thấy đúng một hàm {p.Type}.{p.Method}";
            if (p.Kind == "tra_ve_bool")
            {
                if (m.ReturnType.FullName != "System.Boolean") return $"{p.Method} không trả về bool";
                if (p.BoolValue == null) return "thiếu 'gia_tri'";
            }
            else
            {
                if (p.OldString == null || p.NewString == null) return "thiếu 'chuoi_cu' hoặc 'chuoi_moi'";
                int n = m.Body.Instructions.Count(i => i.OpCode == OpCodes.Ldstr && (string)i.Operand == p.OldString);
                if (n == 0) return $"không thấy chuỗi \"{p.OldString}\" trong {p.Method}";
            }
            return null;
        }
        return $"loại vá IL không hỗ trợ: {p.Kind}";
    }

    public static void Apply(ModuleDefinition module, PatchSpec p)
    {
        var m = FindMethod(module, p.Type!, p.Method!)!;
        if (p.Kind == "tra_ve_bool")
        {
            // Thay toàn bộ thân hàm bằng: return <gia_tri>;
            var body = m.Body;
            body.Instructions.Clear();
            body.ExceptionHandlers.Clear();
            body.Variables.Clear();
            var il = body.GetILProcessor();
            il.Emit(p.BoolValue!.Value ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Ret);
        }
        else if (p.Kind == "thay_chuoi")
        {
            foreach (var ins in m.Body.Instructions)
                if (ins.OpCode == OpCodes.Ldstr && (string)ins.Operand == p.OldString)
                    ins.Operand = p.NewString;
        }
    }
}

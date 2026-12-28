#if SMAPI_FOR_ANDROID
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Mono.Cecil;
using Mono.Cecil.Cil;
using StardewModdingAPI.Framework.ModLoading.Framework;

namespace StardewModdingAPI.Android.ModPc;

/// <summary>Marks a static class whose public methods stand in for members which exist in the desktop game but not on Android.</summary>
/// <remarks>
///   Members are matched by full signature, so nothing here is used unless the mod refers to exactly that member:
///   <list type="bullet">
///     <item><c>get_X(T self)</c> / <c>set_X(T self, V value)</c>: field or property X;</item>
///     <item><c>M(T self, ...)</c>: instance method M;</item>
///     <item><c>New(...)</c>: constructor (only for <c>new T(...)</c>, never for a base constructor call);</item>
///     <item>any method with <see cref="PcStaticAttribute"/>: static member, without the self argument.</item>
///   </list>
///   These must stay static and must never keep state in a facade instance: the object is a real game object, so a
///   field on a facade subclass would read and write memory which belongs to something else. Use <see cref="ExtraState{T}"/>.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public sealed class PcMembersOfAttribute : Attribute
{
    public string TypeName { get; }
    public PcMembersOfAttribute(Type type) { this.TypeName = RewriteHelper.GetFullCecilName(type); }
}

/// <summary>Marks a replacement for a static member.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class PcStaticAttribute : Attribute { }

/// <summary>Keeps a value for a game object which has no such field on Android. The value is released along with the object.</summary>
public sealed class ExtraState<T>
{
    private readonly ConditionalWeakTable<object, StrongBox<T>> Values = new();

    public T Get(object owner, T defaultValue)
    {
        return this.Values.TryGetValue(owner, out StrongBox<T>? box) ? box.Value! : defaultValue;
    }

    public bool TryGet(object owner, out T value)
    {
        bool found = this.Values.TryGetValue(owner, out StrongBox<T>? box);
        value = found ? box!.Value! : default!;
        return found;
    }

    public void Set(object owner, T value)
    {
        this.Values.GetOrCreateValue(owner).Value = value;
    }
}

/// <summary>Redirects references to desktop-only members to the static methods marked with <see cref="PcMembersOfAttribute"/>.</summary>
internal sealed class ModPcRewriter : BaseInstructionHandler
{
    private readonly Dictionary<string, MethodInfo> Fields = new();
    private readonly Dictionary<string, MethodInfo> Methods = new();

    public ModPcRewriter()
        : base("desktop-only member")
    {
        foreach (Type type in typeof(ModPcRewriter).Assembly.GetTypes())
        {
            if (type.GetCustomAttribute<PcMembersOfAttribute>() is not { } target)
                continue;

            foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
                this.Add(target.TypeName, method);
        }

        // the regular facade can't build this one, since the type arguments are in the game assembly
        this.Methods["!0 Netcode.NetFieldBase`2<System.String,Netcode.NetString>::op_Implicit(Netcode.NetFieldBase`2<!0,!1>)"] = typeof(NetStringPc).GetMethod(nameof(NetStringPc.ToValue))!;
    }

    /// <inheritdoc />
    public override bool Handle(ModuleDefinition module, ILProcessor cil, Instruction instruction)
    {
        OpCode code = instruction.OpCode;

        switch (instruction.Operand)
        {
            case FieldReference field:
                {
                    bool isRead = code == OpCodes.Ldfld || code == OpCodes.Ldsfld;
                    if (!isRead && code != OpCodes.Stfld && code != OpCodes.Stsfld)
                        return false;
                    if (!this.Fields.TryGetValue((isRead ? "get " : "set ") + field.FullName, out MethodInfo? method))
                        return false;

                    this.Phrases.Add($"{field.DeclaringType.Name}.{field.Name} (desktop-only)");
                    instruction.OpCode = OpCodes.Call;
                    instruction.Operand = module.ImportReference(method);
                    return this.MarkRewritten();
                }

            case MethodReference reference when code == OpCodes.Call || code == OpCodes.Callvirt || code == OpCodes.Newobj:
                {
                    MethodReference lookup = reference is GenericInstanceMethod generic ? generic.ElementMethod : reference;
                    if (!this.Methods.TryGetValue(lookup.FullName, out MethodInfo? method))
                        return false;
                    if (lookup.Name == ".ctor" && code != OpCodes.Newobj)
                        return false; // a subclass calling its base constructor

                    MethodReference target = module.ImportReference(method);
                    if (reference is GenericInstanceMethod from)
                    {
                        GenericInstanceMethod to = new(target);
                        foreach (TypeReference argument in from.GenericArguments)
                            to.GenericArguments.Add(argument);
                        target = to;
                    }

                    this.Phrases.Add($"{lookup.DeclaringType.Name}.{lookup.Name} (desktop-only)");
                    instruction.OpCode = OpCodes.Call;
                    instruction.Operand = target;
                    return this.MarkRewritten();
                }

            default:
                return false;
        }
    }

    private void Add(string typeName, MethodInfo method)
    {
        bool isStatic = method.GetCustomAttribute<PcStaticAttribute>() != null;
        string[] parameters = method.GetParameters().Skip(isStatic || method.Name == "New" ? 0 : 1).Select(p => Name(p.ParameterType)).ToArray();
        string returns = Name(method.ReturnType);

        if (method.Name == "New")
        {
            this.Methods[$"System.Void {typeName}::.ctor({string.Join(",", parameters)})"] = method;
            return;
        }

        this.Methods[$"{returns} {typeName}::{method.Name}({string.Join(",", parameters)})"] = method;
        if (method.Name.StartsWith("get_"))
            this.Fields[$"get {returns} {typeName}::{method.Name[4..]}"] = method;
        else if (method.Name.StartsWith("set_"))
            this.Fields[$"set {parameters[0]} {typeName}::{method.Name[4..]}"] = method;
    }

    private static string Name(Type type)
    {
        return type.IsGenericMethodParameter
            ? $"!!{type.GenericParameterPosition}"
            : RewriteHelper.GetFullCecilName(type);
    }
}
#endif

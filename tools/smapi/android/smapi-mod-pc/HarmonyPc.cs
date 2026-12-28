#if SMAPI_FOR_ANDROID
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Mono.Cecil;
using Mono.Cecil.Rocks;
using StardewModdingAPI.Framework;
using StardewModdingAPI.Framework.ModLoading.Framework;
using StardewValley;

namespace StardewModdingAPI.Android.ModPc;

/// <summary>Stands in for the Harmony lookups which don't find a method because Android has an extra optional parameter.</summary>
[PcMembersOf(typeof(AccessTools))]
public static class AccessToolsPc
{
    private const BindingFlags AllDeclared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>Some Android methods have an extra optional parameter. Find the method which takes the desktop parameters followed by only optional ones.</summary>
    internal static MethodBase? FindWithExtraOptional(IEnumerable<MethodBase> methods, IReadOnlyList<string?> parameterTypes)
    {
        MethodBase[] found = methods
            .Where(method =>
            {
                ParameterInfo[] parameters = method.GetParameters();
                return
                    parameters.Length > parameterTypes.Count
                    && parameters.Take(parameterTypes.Count).Select(p => RewriteHelper.GetFullCecilName(p.ParameterType)).SequenceEqual(parameterTypes)
                    && parameters.Skip(parameterTypes.Count).All(p => p.IsOptional);
            })
            .ToArray();
        return found.Length == 1 ? found[0] : null;
    }

    [PcStatic]
    public static MethodInfo? Method(Type type, string name, Type[]? parameters, Type[]? generics)
    {
        MethodInfo? method = AccessTools.Method(type, name, parameters, generics);
        for (Type? cur = type; method is null && parameters != null && generics is null && cur != null; cur = cur.BaseType)
            method = FindWithExtraOptional(cur.GetMethods(AllDeclared).Where(p => p.Name == name), Names(parameters)) as MethodInfo;
        return method;
    }

    [PcStatic]
    public static MethodInfo? DeclaredMethod(Type type, string name, Type[]? parameters, Type[]? generics)
    {
        return AccessTools.DeclaredMethod(type, name, parameters, generics)
            ?? (type != null && parameters != null && generics is null ? FindWithExtraOptional(type.GetMethods(AllDeclared).Where(p => p.Name == name), Names(parameters)) as MethodInfo : null);
    }

    private static string[] Names(Type[] types) => types.Select(RewriteHelper.GetFullCecilName).ToArray();
}

/// <summary>Stands in for <see cref="Harmony.Patch"/>, which would stop a whole mod when a desktop method doesn't exist on Android.</summary>
[PcMembersOf(typeof(Harmony))]
public static class HarmonyPc
{
    /// <summary>Patch a method, or skip this one patch if the method doesn't exist here. Harmony would throw, which stops the rest of the mod's setup.</summary>
    public static MethodInfo? Patch(Harmony self, MethodBase? original, HarmonyMethod? prefix, HarmonyMethod? postfix, HarmonyMethod? transpiler, HarmonyMethod? finalizer)
    {
        if (original is null)
        {
            HarmonyMethod? patch = prefix ?? postfix ?? transpiler ?? finalizer;
            SCore.Instance?.SMAPIMonitor?.Log($"Skipped a Harmony patch from {self.Id} because its target doesn't exist in the Android game{(patch?.method != null ? $" (patch method: {patch.method.DeclaringType?.Name}.{patch.method.Name})" : "")}.", LogLevel.Trace);
            return null;
        }

        return self.Patch(original, prefix, postfix, transpiler, finalizer);
    }

    internal static void Log(string message)
    {
        SCore.Instance?.SMAPIMonitor?.Log(message, LogLevel.Trace);
    }
}

/// <summary>Fixes or removes <c>[HarmonyPatch]</c> annotations for a desktop method which doesn't exist on Android. Otherwise <c>PatchAll</c> throws on the first one, and the mod loses every patch and event registered after that.</summary>
internal sealed class HarmonyPatchRewriter : BaseInstructionHandler
{
    private const BindingFlags AllDeclared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
    private static readonly HashSet<string> TargetMethodNames = ["TargetMethod", "TargetMethods"];
    private static readonly HashSet<string> TargetMethodAttributes = ["HarmonyTargetMethod", "HarmonyTargetMethods"];
    private static readonly HashSet<string> PatchMethodNames = ["Prefix", "Postfix", "Transpiler", "Finalizer", "ReversePatch"];

    public HarmonyPatchRewriter()
        : base("Harmony patch for a desktop-only method") { }

    /// <inheritdoc />
    public override bool Handle(ModuleDefinition module)
    {
        if (module.AssemblyReferences.All(p => p.Name != "0Harmony"))
            return false;

        bool changed = false;
        foreach (TypeDefinition type in module.GetAllTypes())
        {
            List<CustomAttribute> onType = GetPatchAttributes(type);
            if (onType.Count == 0 || type.Methods.Any(p => TargetMethodNames.Contains(p.Name) || p.CustomAttributes.Any(a => TargetMethodAttributes.Contains(a.AttributeType.Name))))
                continue;

            // patches with their own target
            bool hasOwnTargets = false;
            foreach (MethodDefinition method in type.Methods)
            {
                List<CustomAttribute> onMethod = GetPatchAttributes(method);
                if (onMethod.Count == 0)
                    continue;

                hasOwnTargets = true;
                Result result = this.Check(module, [.. onType, .. onMethod], out string target);
                changed |= result != Result.Unchanged;
                if (result != Result.Unchanged)
                    this.Phrases.Add($"Harmony patch {type.Name} ({(result == Result.Fixed ? "adjusted for" : "skipped, no")} {target})");
                if (result != Result.Missing)
                    continue;

                RemoveHarmonyAttributes(method);
                if (PatchMethodNames.Contains(method.Name))
                    method.Name += "_NotOnAndroid"; // Harmony also recognizes patches by name
            }

            // patches which use the class target
            if (!hasOwnTargets)
            {
                Result result = this.Check(module, onType, out string target);
                changed |= result != Result.Unchanged;
                if (result != Result.Unchanged)
                    this.Phrases.Add($"Harmony patch {type.Name} ({(result == Result.Fixed ? "adjusted for" : "skipped, no")} {target})");
                if (result == Result.Missing)
                    RemoveHarmonyAttributes(type);
            }
        }

        return changed && this.MarkRewritten();
    }

    private enum Result { Unchanged, Fixed, Missing }

    /// <summary>Check whether the method targeted by a set of annotations exists, and add the parameter types which the desktop version doesn't have.</summary>
    private Result Check(ModuleDefinition module, List<CustomAttribute> attributes, out string target)
    {
        target = "";

        // merge the annotations like Harmony does
        TypeReference? declaringType = null;
        string? name = null;
        int methodType = 0; // normal
        CustomAttributeArgument[]? parameters = null;
        (CustomAttribute Attribute, int Index) parametersFrom = default;
        bool hasVariations = false;
        foreach (CustomAttribute attribute in attributes)
        {
            for (int i = 0; i < attribute.ConstructorArguments.Count; i++)
            {
                CustomAttributeArgument argument = attribute.ConstructorArguments[i];
                switch (argument.Type.FullName)
                {
                    case "System.Type":
                        declaringType = argument.Value as TypeReference;
                        break;

                    case "System.String":
                        if (argument.Value is not string text || attribute.ConstructorArguments.Count(p => p.Type.FullName == "System.String") > 1)
                            return Result.Unchanged; // target type given by name
                        name = text;
                        break;

                    case "HarmonyLib.MethodType":
                        methodType = Convert.ToInt32(argument.Value);
                        break;

                    case "System.Type[]":
                        parameters = argument.Value as CustomAttributeArgument[];
                        parametersFrom = (attribute, i);
                        break;

                    case "HarmonyLib.ArgumentType[]":
                        hasVariations = true;
                        break;
                }
            }
        }

        // only check game types
        if (declaringType is null || !IsGameType(declaringType))
            return Result.Unchanged;
        Type? type = typeof(Game1).Assembly.GetType(declaringType.FullName.Replace('/', '+'));
        target = $"{declaringType.FullName}.{name ?? $"(method type {methodType})"}{(parameters != null ? $"({string.Join(", ", parameters.Select(p => (p.Value as TypeReference)?.Name))})" : "")}";
        if (type is null)
            return Result.Missing;

        // get possible targets
        MethodBase[] candidates;
        switch (methodType)
        {
            case 0: // normal
                if (name is null)
                    return Result.Unchanged;
                candidates = type.GetMethods(AllDeclared).Where(p => p.Name == name).ToArray<MethodBase>();
                break;

            case 1: // getter
            case 2: // setter
                if (name is null)
                    return Result.Unchanged;
                return type.GetProperties(AllDeclared).Any(p => p.Name == name && (methodType == 1 ? p.GetMethod : p.SetMethod) != null)
                    ? Result.Unchanged
                    : Result.Missing;

            case 3: // constructor
                candidates = type.GetConstructors(AllDeclared).Where(p => !p.IsStatic).ToArray<MethodBase>();
                parameters ??= [];
                break;

            default:
                return Result.Unchanged;
        }

        if (candidates.Length == 0)
            return Result.Missing;
        if (parameters is null || hasVariations)
            return Result.Unchanged;

        // match parameters
        string?[] names = parameters.Select(p => (p.Value as TypeReference)?.FullName).ToArray();
        if (candidates.Any(p => p.GetParameters().Select(q => RewriteHelper.GetFullCecilName(q.ParameterType)).SequenceEqual(names)))
            return Result.Unchanged;
        if (parametersFrom.Attribute is null || AccessToolsPc.FindWithExtraOptional(candidates, names) is not { } longer)
            return names.Any(p => p is null || p.Contains('<') || p.Contains('!')) ? Result.Unchanged : Result.Missing; // generic names may be written differently

        CustomAttributeArgument from = parametersFrom.Attribute.ConstructorArguments[parametersFrom.Index];
        TypeReference typeType = ((ArrayType)from.Type).ElementType;
        parametersFrom.Attribute.ConstructorArguments[parametersFrom.Index] = new CustomAttributeArgument(
            from.Type,
            parameters.Concat(longer.GetParameters().Skip(names.Length).Select(p => new CustomAttributeArgument(typeType, module.ImportReference(p.ParameterType)))).ToArray()
        );
        return Result.Fixed;
    }

    private static bool IsGameType(TypeReference type)
    {
        return type is not (GenericInstanceType or ArrayType) && type.Scope?.Name is "Stardew Valley" or "StardewValley" or "Netcode" && !type.HasGenericParameters;
    }

    private static List<CustomAttribute> GetPatchAttributes(Mono.Cecil.ICustomAttributeProvider provider)
    {
        return provider.CustomAttributes.Where(p => p.AttributeType.FullName == "HarmonyLib.HarmonyPatch").ToList();
    }

    private static void RemoveHarmonyAttributes(Mono.Cecil.ICustomAttributeProvider provider)
    {
        foreach (CustomAttribute attribute in provider.CustomAttributes.Where(p => p.AttributeType.Namespace == "HarmonyLib").ToArray())
            provider.CustomAttributes.Remove(attribute);
    }
}
#endif

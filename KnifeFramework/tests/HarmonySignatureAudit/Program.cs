using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;

internal static class Program
{
    private sealed class Target { internal Target(string type, string method) { Type = type; Method = method; } internal string Type; internal string Method; }
    private static readonly Dictionary<string, Target> Expected = new Dictionary<string, Target>
    {
        { "ItemPurchasableInteractPatch", new Target("ItemPurchasable", "Interact") }, { "PlayerHandsPurchasePatch", new Target("PlayerHands", "PrepareForPurchasedItem") },
        { "ServerBuyItemPatch", new Target("Server", "RpcLogic___BuyItem___4197152275") }, { "PlayerBlockInputsPatch", new Target("Player", "get_BlockInputs") },
        { "PauseInputPatch", new Target("PauseManager", "PauseInput") }, { "PauseSelectorPatch", new Target("PauseManager", "OnPause") },
        { "ItemNamePatch", new Target("Item", "GetName") }, { "ItemStartClientPatch", new Target("Item", "OnStartClient") }, { "ItemSkinPatch", new Target("Item", "OnCurSkinChange") },
        { "ToolLoadPatch", new Target("Tool", "LoadFromSave") }, { "ToolPickupPatch", new Target("Tool", "OnPickUp") }, { "MeleeAttackPatch", new Target("Melee", "StartAttacking") }, { "ToolDropPatch", new Target("Tool", "OnDrop") },
        { "KnifeInventoryMeshPatch", new Target("Item", "get_Mesh") }, { "KnifeInventoryMeshScalePatch", new Target("Item", "get_InventoryMeshScale") },
        { "KnifeInventorySlotSkinPatch", new Target("InventorySlot", "ApplySkin") }, { "KnifeInventorySlotTrackingPatch", new Target("InventorySlot", "SetItem") }
    };

    private static int Main()
    {
        string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        string frameworkPath = Path.Combine(root, "bin", "Release", "netstandard2.1", "HowToFish.KnifeFramework.dll");
        string gamePath = @"C:\Program Files (x86)\Steam\steamapps\common\How to Fish\How to Fish\How to Fish_Data\Managed\Assembly-CSharp.dll";
        AssemblyDefinition framework = AssemblyDefinition.ReadAssembly(frameworkPath); AssemblyDefinition game = AssemblyDefinition.ReadAssembly(gamePath);
        List<string> failures = new List<string>();
        TypeDefinition[] patches = framework.MainModule.Types.Where(x => x.CustomAttributes.Any(a => a.AttributeType.Name == "HarmonyPatch")).ToArray();
        foreach (TypeDefinition patch in patches)
        {
            Target target; if (!Expected.TryGetValue(patch.Name, out target)) { failures.Add(patch.Name + " is an unexpected Harmony patch."); continue; }
            TypeDefinition targetType = game.MainModule.Types.FirstOrDefault(x => x.Name == target.Type); if (targetType == null) { failures.Add(patch.Name + " target type missing: " + target.Type); continue; }
            MethodDefinition targetMethod = targetType.Methods.SingleOrDefault(x => x.Name == target.Method);
            if (targetMethod == null) { failures.Add(patch.Name + " target method missing: " + target.Method); continue; }
            foreach (MethodDefinition method in patch.Methods.Where(x => x.Name == "Prefix" || x.Name == "Postfix" || x.Name == "Finalizer" || x.Name == "Transpiler")) ValidatePatchMethod(patch.Name, method, targetType, targetMethod, failures);
            string[] stateTypes = patch.Methods.Where(x => x.Name == "Prefix" || x.Name == "Postfix" || x.Name == "Finalizer" || x.Name == "Transpiler").SelectMany(x => x.Parameters).Where(x => x.Name == "__state").Select(x => ElementTypeName(x.ParameterType)).Distinct().ToArray();
            if (stateTypes.Length > 1) failures.Add(patch.Name + " uses mismatched __state types across patch methods.");
        }
        foreach (string expected in Expected.Keys) if (!patches.Any(x => x.Name == expected)) failures.Add("Expected patch missing: " + expected);
        ValidateServerPatch(framework.MainModule.Types.SingleOrDefault(x => x.Name == "ServerBuyItemPatch"), failures);
        if (failures.Count == 0) { Console.WriteLine("PASS: 17 Framework Harmony patch types and all special parameter contracts are valid."); return 0; }
        foreach (string failure in failures) Console.WriteLine("FAIL: " + failure); return 1;
    }

    private static void ValidatePatchMethod(string patchName, MethodDefinition patch, TypeDefinition targetType, MethodDefinition target, List<string> failures)
    {
        int states = 0;
        foreach (ParameterDefinition parameter in patch.Parameters)
        {
            string name = parameter.Name;
            if (!name.StartsWith("__", StringComparison.Ordinal))
            {
                ParameterDefinition original = target.Parameters.SingleOrDefault(x => x.Name == name);
                if (original == null) failures.Add(patchName + "." + patch.Name + " has non-special parameter not present on target: " + name);
                else if (!SameElementType(parameter.ParameterType, original.ParameterType)) failures.Add(patchName + "." + patch.Name + " parameter type mismatch: " + name);
                continue;
            }
            if (name == "__state") { states++; continue; }
            if (name == "__instance") { if (!SameElementType(parameter.ParameterType, targetType)) failures.Add(patchName + "." + patch.Name + " __instance type mismatch."); continue; }
            if (name == "__result") { if (!SameElementType(parameter.ParameterType, target.ReturnType)) failures.Add(patchName + "." + patch.Name + " __result type mismatch."); continue; }
            if (name == "__exception") { if (patch.Name != "Finalizer" || ElementTypeName(parameter.ParameterType) != "Exception") failures.Add(patchName + "." + patch.Name + " has invalid __exception injection."); continue; }
            if (name == "__originalMethod" || name == "__args") continue;
            if (name.Length > 2 && name.Skip(2).All(char.IsDigit))
            {
                int index = int.Parse(name.Substring(2));
                if (index >= target.Parameters.Count || !SameElementType(parameter.ParameterType, target.Parameters[index].ParameterType)) failures.Add(patchName + "." + patch.Name + " numeric argument injection mismatch: " + name);
                continue;
            }
            failures.Add(patchName + "." + patch.Name + " uses invalid Harmony injection name: " + name);
        }
        if (states > 1) failures.Add(patchName + "." + patch.Name + " declares more than one __state.");
    }
    private static void ValidateServerPatch(TypeDefinition patch, List<string> failures)
    {
        if (patch == null) { failures.Add("ServerBuyItemPatch missing."); return; }
        MethodDefinition prefix = patch.Methods.SingleOrDefault(x => x.Name == "Prefix"); MethodDefinition postfix = patch.Methods.SingleOrDefault(x => x.Name == "Postfix");
        if (prefix == null || postfix == null) { failures.Add("ServerBuyItemPatch requires Prefix and Postfix."); return; }
        ParameterDefinition state = prefix.Parameters.SingleOrDefault(x => x.Name == "__state");
        if (state == null || prefix.Parameters.Count(x => x.Name == "__state") != 1 || ElementTypeName(state.ParameterType) != "ServerBuyPatchState") failures.Add("ServerBuyItemPatch Prefix must use one ServerBuyPatchState __state.");
        ParameterDefinition first = prefix.Parameters.SingleOrDefault(x => x.Name == "__0"); ParameterDefinition second = prefix.Parameters.SingleOrDefault(x => x.Name == "__1");
        if (first == null || !(first.ParameterType is ByReferenceType) || ElementTypeName(first.ParameterType) != "Byte") failures.Add("ServerBuyItemPatch __0 must map by ref to byte item ID.");
        if (second == null || ElementTypeName(second.ParameterType) != "Player") failures.Add("ServerBuyItemPatch __1 must map to Player.");
        if (!(state.ParameterType is ByReferenceType)) failures.Add("ServerBuyItemPatch Prefix __state must be out/ref.");
        ParameterDefinition postState = postfix.Parameters.SingleOrDefault(x => x.Name == "__state");
        if (postState == null || postfix.Parameters.Count(x => x.Name == "__state") != 1 || ElementTypeName(postState.ParameterType) != "ServerBuyPatchState") failures.Add("ServerBuyItemPatch Postfix must consume ServerBuyPatchState __state.");
    }
    private static bool SameElementType(TypeReference a, TypeReference b) { return ElementTypeName(a) == ElementTypeName(b); }
    private static string ElementTypeName(TypeReference type) { ByReferenceType byRef = type as ByReferenceType; return (byRef == null ? type : byRef.ElementType).Name; }
}

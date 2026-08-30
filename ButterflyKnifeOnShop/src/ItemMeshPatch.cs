using HarmonyLib;
using UnityEngine;

namespace HowToFish.MoreKnives;

[HarmonyPatch(/*Could not decode attribute arguments.*/)]
internal static class ItemMeshPatch
{
	private static void Postfix(Item __instance, ref Mesh __result)
	{
		if (KnifeCatalog.TryGetByVariantCode(__instance.CurSkin, out var definition) && !definition.UsesVanillaModel)
		{
			__result = KnifeAssets.Get(definition).InventoryMesh;
		}
	}
}

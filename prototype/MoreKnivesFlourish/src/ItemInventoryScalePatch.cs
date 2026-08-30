using HarmonyLib;

namespace HowToFish.MoreKnives;

[HarmonyPatch(typeof(Item), "InventoryMeshScale", MethodType.Getter)]
internal static class ItemInventoryScalePatch
{
	private static void Postfix(Item __instance, ref float __result)
	{
		if (KnifeCatalog.TryGetByVariantCode(__instance.CurSkin, out var definition) && !definition.UsesVanillaModel)
		{
			__result = 0.58f;
		}
	}
}

using HarmonyLib;

namespace HowToFish.MoreKnives;

[HarmonyPatch(typeof(Item), "GetName")]
internal static class ItemNamePatch
{
	private static void Postfix(Item __instance, ref string __result)
	{
		if (KnifeCatalog.TryGet(__instance, out var definition))
		{
			__result = definition.DisplayName;
		}
	}
}

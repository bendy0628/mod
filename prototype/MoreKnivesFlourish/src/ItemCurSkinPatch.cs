using HarmonyLib;

namespace HowToFish.MoreKnives;

[HarmonyPatch(typeof(Item), "OnCurSkinChange")]
internal static class ItemCurSkinPatch
{
	private static void Postfix(Item __instance)
	{
		KnifeVisualController.ApplyOrClear(__instance);
	}
}

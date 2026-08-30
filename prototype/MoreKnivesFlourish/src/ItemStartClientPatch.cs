using HarmonyLib;

namespace HowToFish.MoreKnives;

[HarmonyPatch(typeof(Item), "OnStartClient")]
internal static class ItemStartClientPatch
{
	private static void Postfix(Item __instance)
	{
		KnifeVisualController.ApplyOrClear(__instance);
	}
}

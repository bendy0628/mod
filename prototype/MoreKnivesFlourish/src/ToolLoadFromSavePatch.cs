using HarmonyLib;

namespace HowToFish.MoreKnives;

[HarmonyPatch(typeof(Tool), "LoadFromSave")]
internal static class ToolLoadFromSavePatch
{
	private static void Postfix(Tool __instance)
	{
		KnifeVisualController.ApplyOrClear(__instance);
	}
}

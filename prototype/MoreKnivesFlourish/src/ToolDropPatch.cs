using HarmonyLib;

namespace HowToFish.MoreKnives;

[HarmonyPatch(typeof(Tool), "OnDrop")]
internal static class ToolDropPatch
{
	private static void Postfix(Tool __instance)
	{
		KnifeVisualController component = __instance.GetComponent<KnifeVisualController>();
		if ((bool)component)
		{
			component.CancelInspect();
		}
	}
}

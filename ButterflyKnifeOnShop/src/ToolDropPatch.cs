using HarmonyLib;
using UnityEngine;

namespace HowToFish.MoreKnives;

[HarmonyPatch(typeof(Tool), "OnDrop")]
internal static class ToolDropPatch
{
	private static void Postfix(Tool __instance)
	{
		KnifeVisualController component = ((Component)__instance).GetComponent<KnifeVisualController>();
		if (Object.op_Implicit((Object)(object)component))
		{
			component.CancelInspect();
		}
	}
}

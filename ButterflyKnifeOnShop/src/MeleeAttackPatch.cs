using HarmonyLib;
using UnityEngine;

namespace HowToFish.MoreKnives;

[HarmonyPatch(typeof(Melee), "StartAttacking")]
internal static class MeleeAttackPatch
{
	private static void Prefix(Melee __instance)
	{
		KnifeVisualController component = ((Component)__instance).GetComponent<KnifeVisualController>();
		if (Object.op_Implicit((Object)(object)component))
		{
			component.CancelInspect();
		}
	}
}

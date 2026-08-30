using HarmonyLib;

namespace HowToFish.MoreKnives;

[HarmonyPatch(typeof(Melee), "StartAttacking")]
internal static class MeleeAttackPatch
{
	private static void Prefix(Melee __instance)
	{
		KnifeVisualController component = __instance.GetComponent<KnifeVisualController>();
		if ((bool)component)
		{
			component.CancelInspect();
		}
	}
}

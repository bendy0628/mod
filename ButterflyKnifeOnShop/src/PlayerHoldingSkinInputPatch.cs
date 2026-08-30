using HarmonyLib;
using UnityEngine;

namespace HowToFish.MoreKnives;

[HarmonyPatch(typeof(PlayerHolding), "ChangeSkinInput")]
internal static class PlayerHoldingSkinInputPatch
{
	private static bool Prefix(PlayerHolding __instance)
	{
		Item val = ReflectionUtil.Get<Item>(__instance, "_heldItem");
		KnifeDefinition definition;
		if (Object.op_Implicit((Object)(object)val))
		{
			return !KnifeCatalog.TryGetByVariantCode(val.CurSkin, out definition);
		}
		return true;
	}
}

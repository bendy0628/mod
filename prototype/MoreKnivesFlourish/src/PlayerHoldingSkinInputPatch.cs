using HarmonyLib;

namespace HowToFish.MoreKnives;

[HarmonyPatch(typeof(PlayerHolding), "ChangeSkinInput")]
internal static class PlayerHoldingSkinInputPatch
{
	private static bool Prefix(PlayerHolding __instance)
	{
		Item item = ReflectionUtil.Get<Item>(__instance, "_heldItem");
		KnifeDefinition definition;
		if ((bool)item)
		{
			return !KnifeCatalog.TryGetByVariantCode(item.CurSkin, out definition);
		}
		return true;
	}
}

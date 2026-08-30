using System;
using HarmonyLib;

namespace HowToFish.MoreKnives;

[HarmonyPatch(typeof(ItemPurchasable), "Interact")]
internal static class ItemPurchasableInteractPatch
{
	private static bool Prefix(ItemPurchasable __instance, Player __0, out ShopSwapState __state)
	{
		__state = null;
		if (KnifeSelectionMenu.TryGetPurchase(__instance, __0, out var definition))
		{
			ShopSwap.Begin(__instance, definition, out __state);
			return true;
		}
		return !KnifeSelectionMenu.TryOpen(__instance, __0);
	}

	private static Exception Finalizer(Exception __exception, ShopSwapState __state)
	{
		ShopSwap.End(__state);
		return __exception;
	}
}

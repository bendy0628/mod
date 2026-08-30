using HarmonyLib;

namespace HowToFish.MoreKnives;

[HarmonyPatch(typeof(PlayerHands), "PrepareForPurchasedItem")]
internal static class PlayerHandsPurchasePatch
{
	private static void Prefix(ref byte itemID)
	{
		if (KnifeCatalog.TryGetByPurchaseId(itemID, out var _))
		{
			itemID = 63;
		}
	}
}

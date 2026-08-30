using HarmonyLib;
using UnityEngine;

namespace HowToFish.MoreKnives;

[HarmonyPatch(typeof(Server), "RpcLogic___BuyItem___4197152275")]
internal static class ServerBuyItemPatch
{
	private static void Prefix(ref byte __0, Player __1, out PurchaseState __state)
	{
		__state = null;
		if (KnifeCatalog.TryGetByPurchaseId(__0, out var definition) && !definition.UsesVanillaModel)
		{
			__state = new PurchaseState
			{
				Definition = definition,
				PreviousHeldItem = (Object.op_Implicit((Object)(object)__1) ? __1.Holding.HeldItem : null)
			};
			__0 = 63;
		}
	}

	private static void Postfix(Player __1, PurchaseState __state)
	{
		if (__state != null && Object.op_Implicit((Object)(object)__1))
		{
			Item heldItem = __1.Holding.HeldItem;
			if (Object.op_Implicit((Object)(object)heldItem) && !((Object)(object)heldItem == (Object)(object)__state.PreviousHeldItem) && heldItem.ID == 63)
			{
				heldItem._curSkin.Value = __state.Definition.VariantCode;
				KnifeVisualController.Ensure(heldItem, __state.Definition);
				MoreKnivesPlugin.Log.LogInfo((object)(((Object)__1).name + " bought " + __state.Definition.DisplayName + " for $" + __state.Definition.Price));
			}
		}
	}
}

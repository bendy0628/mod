using UnityEngine;

namespace HowToFish.MoreKnives;

internal static class ShopSwap
{
	public static void Begin(ItemPurchasable purchasable, KnifeDefinition definition, out ShopSwapState state)
	{
		state = null;
		if (Object.op_Implicit((Object)(object)purchasable) && definition != null)
		{
			Item val = ReflectionUtil.Get<Item>(purchasable, "_itemToPurchase");
			if (Object.op_Implicit((Object)(object)val))
			{
				state = new ShopSwapState
				{
					Item = val,
					OriginalId = val.ID,
					OriginalCost = val.Cost
				};
				ReflectionUtil.Set(val, "_id", definition.PurchaseId);
				ReflectionUtil.Set(val, "_cost", definition.Price);
			}
		}
	}

	public static void End(ShopSwapState state)
	{
		if (state != null && Object.op_Implicit((Object)(object)state.Item))
		{
			ReflectionUtil.Set(state.Item, "_id", state.OriginalId);
			ReflectionUtil.Set(state.Item, "_cost", state.OriginalCost);
		}
	}
}

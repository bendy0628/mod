namespace HowToFish.MoreKnives;

internal static class ShopSwap
{
	public static void Begin(ItemPurchasable purchasable, KnifeDefinition definition, out ShopSwapState state)
	{
		state = null;
		if ((bool)purchasable && definition != null)
		{
			Item item = ReflectionUtil.Get<Item>(purchasable, "_itemToPurchase");
			if ((bool)item)
			{
				state = new ShopSwapState
				{
					Item = item,
					OriginalId = item.ID,
					OriginalCost = item.Cost
				};
				ReflectionUtil.Set(item, "_id", definition.PurchaseId);
				ReflectionUtil.Set(item, "_cost", definition.Price);
			}
		}
	}

	public static void End(ShopSwapState state)
	{
		if (state != null && (bool)state.Item)
		{
			ReflectionUtil.Set(state.Item, "_id", state.OriginalId);
			ReflectionUtil.Set(state.Item, "_cost", state.OriginalCost);
		}
	}
}

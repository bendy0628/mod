using HarmonyLib;

namespace HowToFish.MoreKnives;

// Equipping runs through here for both paths - picking the knife up off the ground and
// selecting its inventory slot, since PlayerInventory routes slot changes through
// PlayerHolding.PickUpItem, which calls this. SetHeldItem(null) is the unequip, hence the
// null guard.
[HarmonyPatch(typeof(PlayerHolding), "SetHeldItem")]
internal static class PlayerHoldingSetHeldItemPatch
{
	private static void Postfix(Item __0)
	{
		if ((bool)__0 && KnifeCatalog.TryGetByVariantCode(__0.CurSkin, out var definition) && definition.Shape == KnifeShape.Butterfly)
		{
			KnifeVisualController.Ensure(__0, definition).PlayDeploy();
		}
	}
}

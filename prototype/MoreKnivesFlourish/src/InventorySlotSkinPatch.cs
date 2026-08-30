using HarmonyLib;
using UnityEngine;

namespace HowToFish.MoreKnives;

[HarmonyPatch(typeof(InventorySlot), "ApplySkin")]
internal static class InventorySlotSkinPatch
{
	private static bool Prefix(InventorySlot __instance, Item item)
	{
		if (!KnifeCatalog.TryGetByVariantCode((byte)(item ? item.CurSkin : 0), out var definition))
		{
			return true;
		}
		Renderer renderer = ReflectionUtil.Get<Renderer>(__instance, "_renderer");
		if ((bool)renderer)
		{
			renderer.sharedMaterial = KnifeAssets.Get(definition).BladeMaterial;
		}
		return false;
	}
}

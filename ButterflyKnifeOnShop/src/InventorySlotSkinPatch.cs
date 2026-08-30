using HarmonyLib;
using UnityEngine;

namespace HowToFish.MoreKnives;

[HarmonyPatch(typeof(InventorySlot), "ApplySkin")]
internal static class InventorySlotSkinPatch
{
	private static bool Prefix(InventorySlot __instance, Item item)
	{
		if (!KnifeCatalog.TryGetByVariantCode((byte)(Object.op_Implicit((Object)(object)item) ? item.CurSkin : 0), out var definition))
		{
			return true;
		}
		Renderer val = ReflectionUtil.Get<Renderer>(__instance, "_renderer");
		if (Object.op_Implicit((Object)(object)val))
		{
			val.sharedMaterial = KnifeAssets.Get(definition).BladeMaterial;
		}
		return false;
	}
}

using UnityEngine;

namespace HowToFish.KnifeFramework
{
    /// <summary>Pure registration lookup for the game's 3D inventory-preview path.</summary>
    internal static class KnifeInventoryPresentationResolver
    {
        internal static bool TryResolve(KnifeRegistry registry, Item item, out KnifeInventoryPresentation presentation)
        {
            presentation = null;
            if (registry == null || !item || item.ID != KnifeFrameworkApi.VanillaKnifeItemId) return false;
            KnifeRegistrationSnapshot registration;
            if (!registry.TryGetBySkinCode(item.CurSkin, out registration) || registration.InventoryPresentation == null || !registration.InventoryPresentation.IsUsable) return false;
            presentation = registration.InventoryPresentation;
            return true;
        }

        internal static bool HasRegisteredCustomSkin(KnifeRegistry registry, Item item)
        {
            KnifeRegistrationSnapshot ignored;
            return registry != null && item && item.ID == KnifeFrameworkApi.VanillaKnifeItemId && registry.TryGetBySkinCode(item.CurSkin, out ignored);
        }

        internal static bool IsKnownNativeKnifeSkin(Item item)
        {
            return item && item.SkinPreset != null && item.SkinPreset.Skins != null && item.CurSkin < item.SkinPreset.Skins.Count;
        }
    }
}

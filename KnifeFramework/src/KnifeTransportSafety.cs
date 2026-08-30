using System;
using System.Collections.Generic;
using UnityEngine;

namespace HowToFish.KnifeFramework
{
    /// <summary>Internal catalog audit. Custom proxy IDs must never alias loaded native items; native M9 skin indexes and 255 stay reserved.</summary>
    internal static class KnifeTransportSafety
    {
        internal static Func<IEnumerable<Item>> CatalogProbeForTests { get; set; }

        internal static bool Validate(byte proxyId, byte skinCode, out string error)
        {
            error = null;
            if (proxyId == 0 || proxyId == KnifeFrameworkApi.VanillaKnifeItemId) { error = "Purchase proxy ID is reserved."; return false; }
            if (skinCode == 0 || skinCode == byte.MaxValue) { error = "Skin transport code is reserved."; return false; }
            IEnumerable<Item> items = CatalogProbeForTests != null ? CatalogProbeForTests() : Resources.LoadAll<Item>("Items");
            if (items == null) { error = "Game item catalog is unavailable; custom transport safety cannot be verified."; return false; }
            Item nativeKnife = null;
            foreach (Item item in items)
            {
                if (!item) continue;
                if (item.ID == proxyId) { error = "Purchase proxy ID collides with a game item ID."; return false; }
                if (item.ID == KnifeFrameworkApi.VanillaKnifeItemId) nativeKnife = item;
            }
            if (!nativeKnife || nativeKnife.SkinPreset == null || nativeKnife.SkinPreset.Skins == null) { error = "Native knife skin catalog is unavailable; skin transport safety cannot be verified."; return false; }
            if (skinCode < nativeKnife.SkinPreset.Skins.Count) { error = "Skin transport code collides with a native knife skin index."; return false; }
            return true;
        }
    }
}

using HarmonyLib;
using UnityEngine;

namespace HowToFish.KnifeFramework
{
    /// <summary>Routes registered content's cached 3D preview mesh and material into the game's hotbar/inventory slots.</summary>
    internal static class KnifeInventoryPresentationRouter
    {
        internal static bool TryResolve(Item item, out KnifeInventoryPresentation presentation) { return KnifeInventoryPresentationResolver.TryResolve(KnifeRegistry.Shared, item, out presentation); }

        internal static void Refresh(InventorySlot slot, Item item)
        {
            if (!slot || !item) return;
            Mesh mesh = item.Mesh;
            if (!mesh) return;
            MeshFilter filter = ReflectionUtil.Get<MeshFilter>(slot, "_filter");
            if (filter)
            {
                filter.mesh = mesh;
                filter.transform.localPosition = item.InventoryMeshPos;
                filter.transform.localEulerAngles = item.InventoryMeshRot;
                filter.transform.localScale = Vector3.one * item.InventoryMeshScale;
            }
            slot.ApplySkin(item);
        }
    }

    [HarmonyPatch(typeof(Item), "Mesh", MethodType.Getter)]
    internal static class KnifeInventoryMeshPatch
    {
        private static void Postfix(Item __instance, ref Mesh __result)
        {
            KnifeInventoryPresentation presentation;
            if (KnifeInventoryPresentationRouter.TryResolve(__instance, out presentation)) __result = presentation.Mesh;
        }
    }

    [HarmonyPatch(typeof(Item), "InventoryMeshScale", MethodType.Getter)]
    internal static class KnifeInventoryMeshScalePatch
    {
        private static void Postfix(Item __instance, ref float __result)
        {
            KnifeInventoryPresentation presentation;
            if (KnifeInventoryPresentationRouter.TryResolve(__instance, out presentation)) __result = presentation.MeshScale;
        }
    }

    [HarmonyPatch(typeof(InventorySlot), "ApplySkin")]
    internal static class KnifeInventorySlotSkinPatch
    {
        private static bool Prefix(InventorySlot __instance, Item item)
        {
            if (!item || item.ID != KnifeFrameworkApi.VanillaKnifeItemId) return true;
            KnifeInventoryPresentation presentation;
            if (KnifeInventoryPresentationRouter.TryResolve(item, out presentation))
            {
                Renderer renderer = ReflectionUtil.Get<Renderer>(__instance, "_renderer");
                if (renderer) renderer.sharedMaterial = presentation.Material;
                return false;
            }
            if (KnifeInventoryPresentationResolver.HasRegisteredCustomSkin(KnifeRegistry.Shared, item) || !KnifeInventoryPresentationResolver.IsKnownNativeKnifeSkin(item))
            {
                Renderer renderer = ReflectionUtil.Get<Renderer>(__instance, "_renderer");
                if (renderer) ShaderManager.ResetItemSkin(renderer);
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(InventorySlot), "SetItem")]
    internal static class KnifeInventorySlotTrackingPatch
    {
        private static void Postfix(InventorySlot __instance, Item item)
        {
            if (!__instance) return;
            KnifeInventorySlotRefresher refresher = __instance.GetComponent<KnifeInventorySlotRefresher>();
            if (!refresher) refresher = __instance.gameObject.AddComponent<KnifeInventorySlotRefresher>();
            refresher.Observe(__instance, item);
        }
    }

    internal sealed class KnifeInventorySlotRefresher : MonoBehaviour
    {
        private InventorySlot _slot;
        private Item _item;
        private long _revision = -1;
        internal void Observe(InventorySlot slot, Item item) { _slot = slot; _item = item; _revision = KnifeRegistry.Shared.Revision; }
        private void Update()
        {
            if (!_slot) return;
            Item current = _slot.Item;
            long revision = KnifeRegistry.Shared.Revision;
            if (current == _item && revision == _revision) return;
            _item = current; _revision = revision;
            KnifeInventoryPresentationRouter.Refresh(_slot, current);
        }
    }
}

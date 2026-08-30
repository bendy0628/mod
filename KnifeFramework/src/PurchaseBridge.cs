using System;
using HarmonyLib;
using UnityEngine;

namespace HowToFish.KnifeFramework
{
    internal sealed class PendingKnifePurchase
    {
        public PendingKnifePurchase(ItemPurchasable source, Player player, KnifeRegistrationSnapshot registration)
        { Source = source; Player = player; Registration = registration; }
        public ItemPurchasable Source { get; private set; }
        public Player Player { get; private set; }
        public KnifeRegistrationSnapshot Registration { get; private set; }
    }
    internal sealed class ShopSwapState { public Item Item; public byte ItemId; public int Cost; }
    internal sealed class ServerBuyPatchState
    {
        internal Item PreviousHeldItem;
        internal KnifeRegistrationSnapshot Registration;
    }

    internal static class PurchaseBridge
    {
        private static PendingKnifePurchase _pending;
        internal static bool HasPending { get { return _pending != null; } }
        internal static bool Begin(ItemPurchasable source, Player player, KnifeRegistrationSnapshot registration)
        {
            if (!source || !player || registration == null) return false;
            _pending = new PendingKnifePurchase(source, player, registration);
            return true;
        }
        internal static void Clear() { _pending = null; }
        internal static bool TryEnter(ItemPurchasable source, Player player, out PendingKnifePurchase pending)
        {
            pending = _pending;
            if (pending == null || pending.Source != source || pending.Player != player) return false;
            _pending = null; // one exact native re-entry only; all later failure paths are clear by construction.
            return true;
        }
        internal static bool TryGetRegistration(byte proxyId, out KnifeRegistrationSnapshot registration) { return KnifeRegistry.Shared.TryGetByPurchaseProxyId(proxyId, out registration); }
        internal static ShopSwapState Swap(ItemPurchasable source, KnifeRegistrationSnapshot registration)
        {
            if (registration.IsOriginalM9) return null;
            Item offered = ReflectionUtil.Get<Item>(source, "_itemToPurchase");
            if (!offered) throw new InvalidOperationException("Vanilla shop offer is missing its item.");
            ShopSwapState state = new ShopSwapState { Item = offered, ItemId = offered.ID, Cost = offered.Cost };
            ReflectionUtil.SetPairTransactionally(offered, "_id", registration.PurchaseProxyId, "_cost", KnifeFrameworkApi.VanillaKnifePrice);
            return state;
        }
        internal static void Restore(ShopSwapState state)
        {
            if (state == null || !state.Item) return;
            ReflectionUtil.SetPairTransactionally(state.Item, "_id", state.ItemId, "_cost", state.Cost);
        }
    }

    [HarmonyPatch(typeof(ItemPurchasable), "Interact")]
    internal static class ItemPurchasableInteractPatch
    {
        [HarmonyPriority(Priority.First)]
        private static bool Prefix(ItemPurchasable __instance, Player player, out ShopSwapState __state)
        {
            __state = null;
            PendingKnifePurchase pending;
            if (PurchaseBridge.TryEnter(__instance, player, out pending))
            {
                try { __state = PurchaseBridge.Swap(__instance, pending.Registration); return true; }
                catch (Exception exception) { KnifeFrameworkPlugin.Log.LogError("Knife purchase setup failed: " + exception); PurchaseBridge.Clear(); return false; }
            }
            if (KnifeFrameworkPlugin.Selector != null && KnifeFrameworkPlugin.Selector.TryOpen(__instance, player)) return false;
            return true;
        }
        private static Exception Finalizer(Exception __exception, ShopSwapState __state)
        {
            try { PurchaseBridge.Restore(__state); }
            catch (Exception restoreException) { KnifeFrameworkPlugin.Log.LogError("Knife shop state restoration failed: " + restoreException); }
            if (__exception != null) PurchaseBridge.Clear();
            return __exception;
        }
    }

    [HarmonyPatch(typeof(PlayerHands), "PrepareForPurchasedItem")]
    internal static class PlayerHandsPurchasePatch
    {
        private static void Prefix(ref byte itemID)
        {
            KnifeRegistrationSnapshot registration;
            if (PurchaseBridge.TryGetRegistration(itemID, out registration)) itemID = KnifeFrameworkApi.VanillaKnifeItemId;
        }
    }

    [HarmonyPatch(typeof(Server), "RpcLogic___BuyItem___4197152275")]
    internal static class ServerBuyItemPatch
    {
        private static void Prefix(ref byte __0, Player __1, out ServerBuyPatchState __state)
        {
            __state = null;
            KnifeRegistrationSnapshot registration;
            if (!PurchaseBridge.TryGetRegistration(__0, out registration)) return;
            __state = new ServerBuyPatchState
            {
                PreviousHeldItem = __1 && __1.Holding != null ? __1.Holding.HeldItem : null,
                Registration = registration
            };
            __0 = KnifeFrameworkApi.VanillaKnifeItemId;
        }
        private static void Postfix(Player __1, ServerBuyPatchState __state)
        {
            if (!__1 || __state == null || __state.Registration == null) return;
            Item purchased = __1.Holding != null ? __1.Holding.HeldItem : null;
            if (!purchased || purchased == __state.PreviousHeldItem || purchased.ID != KnifeFrameworkApi.VanillaKnifeItemId) return;
            purchased._curSkin.Value = __state.Registration.SkinCode;
            KnifeVisualResolver.ApplyOrFallback(purchased);
        }
    }
}

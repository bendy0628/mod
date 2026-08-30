using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace HowToFish.KnifeFramework
{
    /// <summary>Framework-owned selector. It reads registry snapshots only and never invokes content code while rendering cards.</summary>
    internal sealed class KnifeSelector : MonoBehaviour
    {
        private ItemPurchasable _source;
        private Player _player;
        private IReadOnlyList<KnifeRegistrationSnapshot> _entries;
        private long _revision = -1;
        private KnifeContentId _preferred;
        private Vector2 _scroll;
        private bool _open;
        internal bool IsOpen { get { return _open; } }

        internal bool TryOpen(ItemPurchasable source, Player player)
        {
            Item offered = source ? ReflectionUtil.Get<Item>(source, "_itemToPurchase") : null;
            bool isLocal = player && player == Player.LocalPlayer;
            if (!SelectorPolicy.ShouldOpen(offered && offered.ID == KnifeFrameworkApi.VanillaKnifeItemId, isLocal, KnifeRegistry.Shared.HasCustomRegistrations, PauseManager.IsPaused)) return false;
            _source = source; _player = player; _open = true; _scroll = Vector2.zero; Refresh(); PlayerCamera.ToggleMouse(true); return true;
        }
        internal void Close()
        {
            bool wasOpen = _open;
            _open = false; _source = null; _player = null; _entries = null; _revision = -1; _scroll = Vector2.zero;
            PurchaseBridge.Clear(); if (wasOpen) PlayerCamera.ToggleMouse(false);
        }
        private void OnDisable() { Close(); }
        private void Update()
        {
            if (!_open) return;
            if (Input.GetKeyDown(KeyCode.Escape) || !_source || !_player || _player != Player.LocalPlayer || PauseManager.IsPaused) { Close(); return; }
            if (_revision != KnifeRegistry.Shared.Revision) Refresh();
        }
        private void Refresh() { _entries = KnifeRegistry.Shared.Snapshot; _revision = KnifeRegistry.Shared.Revision; if (!_preferred.IsValid || !Contains(_preferred)) _preferred = KnifeRegistry.Shared.OriginalM9.ContentId; }
        private bool Contains(KnifeContentId id) { if (_entries == null) return false; for (int i = 0; i < _entries.Count; i++) if (_entries[i].ContentId == id) return true; return false; }
        private void OnGUI()
        {
            if (!_open || _entries == null) return;
            float panelWidth = Mathf.Min(Mathf.Max(360f, Screen.width - 40f), 1180f);
            float panelHeight = Mathf.Min(Mathf.Max(260f, Screen.height - 40f), 760f);
            Rect panel = new Rect((Screen.width - panelWidth) * .5f, (Screen.height - panelHeight) * .5f, panelWidth, panelHeight);
            GUI.Box(panel, "Knife collection");
            if (GUI.Button(new Rect(panel.xMax - 90f, panel.y + 14f, 70f, 28f), "Close")) { Close(); return; }
            GUI.Label(new Rect(panel.x + 20f, panel.y + 48f, panel.width - 40f, 22f), "Select a knife. Prices are native and server-authoritative.");
            DrawGrid(new Rect(panel.x + 16f, panel.y + 78f, panel.width - 32f, panel.height - 128f));
            GUI.Label(new Rect(panel.x + 20f, panel.yMax - 38f, panel.width - 40f, 22f), "Escape closes this menu.");
        }
        private void DrawGrid(Rect viewport)
        {
            int columns = SelectorGridLayout.Columns(viewport.width); int rows = SelectorGridLayout.Rows(_entries.Count, columns);
            const float gap = 10f; float cardWidth = (viewport.width - gap * (columns + 1)) / columns; const float cardHeight = 158f;
            Rect content = new Rect(0f, 0f, viewport.width - 18f, gap + rows * (cardHeight + gap));
            _scroll = GUI.BeginScrollView(viewport, _scroll, content);
            for (int i = 0; i < _entries.Count; i++)
            {
                int column = i % columns; int row = i / columns;
                DrawCard(new Rect(gap + column * (cardWidth + gap), gap + row * (cardHeight + gap), cardWidth, cardHeight), _entries[i]);
            }
            GUI.EndScrollView();
        }
        private void DrawCard(Rect card, KnifeRegistrationSnapshot entry)
        {
            GUI.Box(card, GUIContent.none);
            Rect thumbnail = new Rect(card.x + 8f, card.y + 8f, card.width - 16f, 72f);
            if (entry.StaticThumbnail != null) GUI.DrawTexture(thumbnail, entry.StaticThumbnail, ScaleMode.ScaleToFit); else GUI.Box(thumbnail, "No preview");
            GUI.Label(new Rect(card.x + 8f, card.y + 86f, card.width - 16f, 36f), entry.DisplayName);
            GUI.Label(new Rect(card.x + 8f, card.y + 120f, card.width - 16f, 18f), "$" + entry.Price);
            if (GUI.Button(new Rect(card.x + 8f, card.yMax - 28f, card.width - 16f, 20f), entry.ContentId == _preferred ? "Buy selected" : "Select")) Choose(entry);
        }
        private void Choose(KnifeRegistrationSnapshot entry)
        {
            _preferred = entry.ContentId; ItemPurchasable source = _source; Player player = _player;
            Close(); if (!source || !player || !PurchaseBridge.Begin(source, player, entry)) return;
            try { source.Interact(player); } catch (Exception exception) { KnifeFrameworkPlugin.Log.LogError("Knife purchase re-entry failed: " + exception); PurchaseBridge.Clear(); }
        }
    }

    [HarmonyPatch(typeof(Player), "get_BlockInputs")]
    internal static class PlayerBlockInputsPatch { private static void Postfix(ref bool __result) { if (KnifeFrameworkPlugin.Selector != null && KnifeFrameworkPlugin.Selector.IsOpen) __result = true; } }
    [HarmonyPatch(typeof(PauseManager), "PauseInput")]
    internal static class PauseInputPatch { private static bool Prefix() { if (KnifeFrameworkPlugin.Selector == null || !KnifeFrameworkPlugin.Selector.IsOpen) return true; KnifeFrameworkPlugin.Selector.Close(); return false; } }
    [HarmonyPatch(typeof(PauseManager), "OnPause")]
    internal static class PauseSelectorPatch { private static void Prefix() { if (KnifeFrameworkPlugin.Selector != null) KnifeFrameworkPlugin.Selector.Close(); } }
}

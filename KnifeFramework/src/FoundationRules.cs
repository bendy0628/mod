using System;
using UnityEngine;

namespace HowToFish.KnifeFramework
{
    internal static class SelectorPolicy
    {
        internal static bool ShouldOpen(bool isVanillaKnifeOffer, bool isLocalPlayer, bool hasCustomRegistrations, bool isPaused)
        {
            return isVanillaKnifeOffer && isLocalPlayer && hasCustomRegistrations && !isPaused;
        }
    }

    internal static class SelectorGridLayout
    {
        internal static int Columns(float usableWidth) { if (usableWidth < 480f) return 2; if (usableWidth < 760f) return 3; if (usableWidth < 1040f) return 4; return 5; }
        internal static int Rows(int entryCount, int columns) { return Math.Max(1, (entryCount + columns - 1) / columns); }
    }

    /// <summary>Pure state holder used by the bridge so scope checks can be validated independently of Harmony and Unity.</summary>
    internal sealed class PendingPurchaseScope<TSource, TPlayer, TValue> where TSource : class where TPlayer : class where TValue : class
    {
        private TSource _source;
        private TPlayer _player;
        private TValue _value;
        internal bool Begin(TSource source, TPlayer player, TValue value)
        {
            if (source == null || player == null || value == null) return false;
            _source = source; _player = player; _value = value; return true;
        }
        internal bool TryConsume(TSource source, TPlayer player, out TValue value)
        {
            value = null;
            if (!ReferenceEquals(_source, source) || !ReferenceEquals(_player, player) || _value == null) return false;
            value = _value; Clear(); return true;
        }
        internal void Clear() { _source = null; _player = null; _value = null; }
        internal bool IsPending { get { return _value != null; } }
    }

    internal static class VisualRootContract
    {
        internal static GameObject ReadOnceAndValidate(IKnifeVisualInstance instance, Transform presentationRoot)
        {
            GameObject root = instance == null ? null : instance.Root;
            return IsValid(root, presentationRoot) ? root : null;
        }
        internal static bool IsValid(GameObject root, Transform presentationRoot)
        {
            return root && presentationRoot && root.transform.parent == presentationRoot;
        }
    }
}

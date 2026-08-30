using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using UnityEngine;

namespace HowToFish.KnifeFramework
{
    public sealed class KnifeRegistrationSnapshot : IEquatable<KnifeRegistrationSnapshot>
    {
        internal KnifeRegistrationSnapshot(KnifeContentId id, string displayName, string description, byte proxyId, byte skinCode, int price, int sortOrder, Texture2D thumbnail, KnifeInventoryPresentation inventoryPresentation, KnifeGripPose gripPose, IKnifeVisualProvider provider, bool original)
        { ContentId = id; DisplayName = displayName; Description = description; PurchaseProxyId = proxyId; SkinCode = skinCode; Price = price; SortOrder = sortOrder; StaticThumbnail = thumbnail; InventoryPresentation = inventoryPresentation; GripPose = gripPose; VisualProvider = provider; IsOriginalM9 = original; }
        public KnifeContentId ContentId { get; private set; }
        public string DisplayName { get; private set; }
        public string Description { get; private set; }
        public byte PurchaseProxyId { get; private set; }
        public byte SkinCode { get; private set; }
        public int Price { get; private set; }
        public int SortOrder { get; private set; }
        public Texture2D StaticThumbnail { get; private set; }
        public KnifeInventoryPresentation InventoryPresentation { get; private set; }
        public KnifeGripPose GripPose { get; private set; }
        public IKnifeVisualProvider VisualProvider { get; private set; }
        public bool IsOriginalM9 { get; private set; }
        public bool Equals(KnifeRegistrationSnapshot other)
        {
            return other != null && ContentId == other.ContentId && DisplayName == other.DisplayName && Description == other.Description && PurchaseProxyId == other.PurchaseProxyId && SkinCode == other.SkinCode && Price == other.Price && SortOrder == other.SortOrder && StaticThumbnail == other.StaticThumbnail && InventoryPresentationEquals(InventoryPresentation, other.InventoryPresentation) && GripPose.Equals(other.GripPose) && VisualProvider == other.VisualProvider && IsOriginalM9 == other.IsOriginalM9;
        }
        public override bool Equals(object obj) { return Equals(obj as KnifeRegistrationSnapshot); }
        public override int GetHashCode() { return ContentId.GetHashCode(); }
        private static bool InventoryPresentationEquals(KnifeInventoryPresentation left, KnifeInventoryPresentation right)
        {
            return left == null ? right == null : right != null && left.Mesh == right.Mesh && left.Material == right.Material && left.MeshScale == right.MeshScale;
        }
    }

    public sealed class KnifeRegistry
    {
        private static readonly KnifeContentId OriginalId = new KnifeContentId("local.howtofish.knifeframework", "original-m9");
        private static readonly KnifeRegistrationSnapshot Original = new KnifeRegistrationSnapshot(OriginalId, "Original M9", null, 0, 0, KnifeFrameworkApi.VanillaKnifePrice, int.MinValue, null, null, new KnifeGripPose(Vector3.zero, Quaternion.identity, 1f), null, true);
        private readonly object _gate = new object();
        private readonly Dictionary<KnifeContentId, KnifeRegistrationSnapshot> _byContent = new Dictionary<KnifeContentId, KnifeRegistrationSnapshot>();
        private readonly Dictionary<byte, KnifeRegistrationSnapshot> _byProxy = new Dictionary<byte, KnifeRegistrationSnapshot>();
        private readonly Dictionary<byte, KnifeRegistrationSnapshot> _bySkin = new Dictionary<byte, KnifeRegistrationSnapshot>();
        private IReadOnlyList<KnifeRegistrationSnapshot> _snapshot;
        private long _revision;

        public KnifeRegistry()
        {
            _snapshot = new ReadOnlyCollection<KnifeRegistrationSnapshot>(new[] { Original });
        }

        public static KnifeRegistry Shared { get; } = new KnifeRegistry();
        public KnifeRegistrationSnapshot OriginalM9 { get { return Original; } }
        public long Revision { get { lock (_gate) return _revision; } }
        public IReadOnlyList<KnifeRegistrationSnapshot> Snapshot { get { lock (_gate) return _snapshot; } }
        public int CustomRegistrationCount { get { lock (_gate) return _byContent.Count; } }
        public bool HasCustomRegistrations { get { lock (_gate) return _byContent.Count != 0; } }

        public KnifeRegistrationResult Register(KnifeRegistration registration)
        {
            KnifeRegistrationSnapshot candidate; string error;
            if (!TryCopy(registration, out candidate, out error)) return new KnifeRegistrationResult(KnifeRegistrationStatus.Invalid, error);
            lock (_gate)
            {
                KnifeRegistrationSnapshot existing;
                if (_byContent.TryGetValue(candidate.ContentId, out existing))
                    return existing.Equals(candidate) ? new KnifeRegistrationResult(KnifeRegistrationStatus.AlreadyRegistered, "Registration already exists.") : new KnifeRegistrationResult(KnifeRegistrationStatus.LogicalIdentityConflict, "Logical content identity is already registered with different immutable metadata.");
                if (_byProxy.ContainsKey(candidate.PurchaseProxyId)) return new KnifeRegistrationResult(KnifeRegistrationStatus.PurchaseProxyIdConflict, "Purchase proxy ID is already registered.");
                if (_bySkin.ContainsKey(candidate.SkinCode)) return new KnifeRegistrationResult(KnifeRegistrationStatus.SkinCodeConflict, "Skin transport code is already registered.");
                _byContent.Add(candidate.ContentId, candidate); _byProxy.Add(candidate.PurchaseProxyId, candidate); _bySkin.Add(candidate.SkinCode, candidate);
                PublishSnapshot();
                return new KnifeRegistrationResult(KnifeRegistrationStatus.Registered, "Registration accepted.");
            }
        }

        public KnifeRegistrationResult Unregister(KnifeContentId contentId)
        {
            if (!contentId.IsValid) return new KnifeRegistrationResult(KnifeRegistrationStatus.Invalid, "Content identity is invalid.");
            if (contentId == OriginalId) return new KnifeRegistrationResult(KnifeRegistrationStatus.OriginalM9IsPermanent, "Original M9 is a permanent built-in entry.");
            lock (_gate)
            {
                KnifeRegistrationSnapshot old;
                if (!_byContent.TryGetValue(contentId, out old)) return new KnifeRegistrationResult(KnifeRegistrationStatus.NotFound, "Registration was not found.");
                _byContent.Remove(contentId); _byProxy.Remove(old.PurchaseProxyId); _bySkin.Remove(old.SkinCode); PublishSnapshot();
                return new KnifeRegistrationResult(KnifeRegistrationStatus.Unregistered, "Registration removed.");
            }
        }

        public bool TryGet(KnifeContentId id, out KnifeRegistrationSnapshot registration) { lock (_gate) { if (id == OriginalId) { registration = Original; return true; } return _byContent.TryGetValue(id, out registration); } }
        public bool TryGetByPurchaseProxyId(byte proxyId, out KnifeRegistrationSnapshot registration) { lock (_gate) return _byProxy.TryGetValue(proxyId, out registration); }
        public bool TryGetBySkinCode(byte skinCode, out KnifeRegistrationSnapshot registration) { lock (_gate) return _bySkin.TryGetValue(skinCode, out registration); }

        private void PublishSnapshot()
        {
            List<KnifeRegistrationSnapshot> ordered = _byContent.Values.OrderBy(x => x.SortOrder).ThenBy(x => x.ContentId.CanonicalString, StringComparer.Ordinal).ToList();
            ordered.Insert(0, Original); _snapshot = new ReadOnlyCollection<KnifeRegistrationSnapshot>(ordered); _revision++;
        }
        private static bool TryCopy(KnifeRegistration source, out KnifeRegistrationSnapshot snapshot, out string error)
        {
            snapshot = null; error = null;
            if (source == null) { error = "Registration cannot be null."; return false; }
            if (!source.ContentId.IsValid) { error = "Content identity must be valid."; return false; }
            if (source.ContentId == OriginalId) { error = "Original M9 is framework-owned."; return false; }
            if (string.IsNullOrWhiteSpace(source.DisplayName)) { error = "Display name must be non-empty."; return false; }
            if (!KnifeTransportSafety.Validate(source.PurchaseProxyId, source.SkinCode, out error)) return false;
            if (source.Price != KnifeFrameworkApi.VanillaKnifePrice) { error = "KnifeFramework 0.1.0 supports only the native authoritative knife price of $45."; return false; }
            if (!source.GripPose.IsValid) { error = "Grip pose must use a positive finite uniform scale."; return false; }
            if (source.VisualProvider == null) { error = "A visual provider is required for custom content."; return false; }
            snapshot = new KnifeRegistrationSnapshot(source.ContentId, source.DisplayName.Trim(), string.IsNullOrWhiteSpace(source.Description) ? null : source.Description.Trim(), source.PurchaseProxyId, source.SkinCode, source.Price, source.SortOrder, source.StaticThumbnail, source.InventoryPresentation == null ? null : source.InventoryPresentation.Copy(), source.GripPose.Normalized(), source.VisualProvider, false);
            return true;
        }
    }
}

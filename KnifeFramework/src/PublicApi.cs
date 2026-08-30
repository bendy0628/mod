using System;
using UnityEngine;

namespace HowToFish.KnifeFramework
{
    /// <summary>Compatibility boundary for content packs. 0.x minor releases may document API breaks; patch releases do not intentionally break this API.</summary>
    public static class KnifeFrameworkApi
    {
        public const string Version = "0.1.0";
        public const byte VanillaKnifeItemId = 63;
        public const int VanillaKnifePrice = 45;
    }

    /// <summary>Canonical, package-independent logical knife identity.</summary>
    public struct KnifeContentId : IEquatable<KnifeContentId>, IComparable<KnifeContentId>
    {
        private readonly string _ownerGuid;
        private readonly string _contentKey;

        public KnifeContentId(string ownerGuid, string contentKey)
        {
            _ownerGuid = Normalize(ownerGuid, "ownerGuid");
            _contentKey = Normalize(contentKey, "contentKey");
        }

        public string OwnerGuid { get { return _ownerGuid; } }
        public string ContentKey { get { return _contentKey; } }
        public bool IsValid { get { return !string.IsNullOrEmpty(_ownerGuid) && !string.IsNullOrEmpty(_contentKey); } }
        public string CanonicalString { get { return IsValid ? _ownerGuid + "/" + _contentKey : string.Empty; } }

        public static bool TryCreate(string ownerGuid, string contentKey, out KnifeContentId value)
        {
            try { value = new KnifeContentId(ownerGuid, contentKey); return true; }
            catch (ArgumentException) { value = default(KnifeContentId); return false; }
        }

        public bool Equals(KnifeContentId other) { return string.Equals(_ownerGuid, other._ownerGuid, StringComparison.Ordinal) && string.Equals(_contentKey, other._contentKey, StringComparison.Ordinal); }
        public override bool Equals(object obj) { return obj is KnifeContentId && Equals((KnifeContentId)obj); }
        public override int GetHashCode() { unchecked { return ((_ownerGuid == null ? 0 : StringComparer.Ordinal.GetHashCode(_ownerGuid)) * 397) ^ (_contentKey == null ? 0 : StringComparer.Ordinal.GetHashCode(_contentKey)); } }
        public int CompareTo(KnifeContentId other) { return string.Compare(CanonicalString, other.CanonicalString, StringComparison.Ordinal); }
        public override string ToString() { return CanonicalString; }
        public static bool operator ==(KnifeContentId left, KnifeContentId right) { return left.Equals(right); }
        public static bool operator !=(KnifeContentId left, KnifeContentId right) { return !left.Equals(right); }

        private static string Normalize(string value, string parameter)
        {
            if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Knife content " + parameter + " must be non-empty.", parameter);
            string normalized = value.Trim().ToLowerInvariant();
            if (normalized.IndexOf('/') >= 0 || normalized.IndexOf('\\') >= 0) throw new ArgumentException("Knife content " + parameter + " cannot contain a path separator.", parameter);
            return normalized;
        }
    }

    public struct KnifeGripPose : IEquatable<KnifeGripPose>
    {
        public KnifeGripPose(Vector3 localPosition, Quaternion localRotation, float uniformScale)
        {
            LocalPosition = localPosition;
            LocalRotation = localRotation;
            UniformScale = uniformScale;
        }
        public Vector3 LocalPosition { get; private set; }
        public Quaternion LocalRotation { get; private set; }
        public float UniformScale { get; private set; }
        public bool IsValid
        {
            get
            {
                return IsFinite(LocalPosition.x) && IsFinite(LocalPosition.y) && IsFinite(LocalPosition.z) &&
                       IsFinite(LocalRotation.x) && IsFinite(LocalRotation.y) && IsFinite(LocalRotation.z) && IsFinite(LocalRotation.w) &&
                       IsFinite(UniformScale) && UniformScale > 0f && QuaternionMagnitudeSquared() > 0.000001f;
            }
        }
        public bool Equals(KnifeGripPose other) { return LocalPosition == other.LocalPosition && LocalRotation == other.LocalRotation && UniformScale.Equals(other.UniformScale); }
        public override bool Equals(object obj) { return obj is KnifeGripPose && Equals((KnifeGripPose)obj); }
        public override int GetHashCode() { unchecked { return ((LocalPosition.GetHashCode() * 397) ^ LocalRotation.GetHashCode()) * 397 ^ UniformScale.GetHashCode(); } }
        internal KnifeGripPose Normalized()
        {
            float magnitude = (float)Math.Sqrt(QuaternionMagnitudeSquared());
            return new KnifeGripPose(LocalPosition, new Quaternion(LocalRotation.x / magnitude, LocalRotation.y / magnitude, LocalRotation.z / magnitude, LocalRotation.w / magnitude), UniformScale);
        }
        private float QuaternionMagnitudeSquared() { return LocalRotation.x * LocalRotation.x + LocalRotation.y * LocalRotation.y + LocalRotation.z * LocalRotation.z + LocalRotation.w * LocalRotation.w; }
        private static bool IsFinite(float value) { return !float.IsNaN(value) && !float.IsInfinity(value); }
    }

    /// <summary>Mutable input only. The registry copies it into an immutable snapshot before publishing it.</summary>
    public sealed class KnifeRegistration
    {
        public KnifeContentId ContentId { get; set; }
        public string DisplayName { get; set; }
        public string Description { get; set; }
        public byte PurchaseProxyId { get; set; }
        public byte SkinCode { get; set; }
        public int Price { get; set; }
        public int SortOrder { get; set; }
        public Texture2D StaticThumbnail { get; set; }
        /// <summary>Optional cached 3D preview data for the game's inventory and hotbar mesh renderer.</summary>
        public KnifeInventoryPresentation InventoryPresentation { get; set; }
        public KnifeGripPose GripPose { get; set; }
        public IKnifeVisualProvider VisualProvider { get; set; }
    }

    /// <summary>Content-owned, prebuilt inventory preview assets. Framework only routes these assets; it never loads or destroys them.</summary>
    public sealed class KnifeInventoryPresentation
    {
        public Mesh Mesh { get; set; }
        public Material Material { get; set; }
        public float MeshScale { get; set; } = 1f;
        internal bool IsUsable { get { return Mesh != null && Material != null && MeshScale > 0f && !float.IsNaN(MeshScale) && !float.IsInfinity(MeshScale); } }
        internal KnifeInventoryPresentation Copy() { return new KnifeInventoryPresentation { Mesh = Mesh, Material = Material, MeshScale = MeshScale }; }
    }

    public enum KnifeRegistrationStatus { Registered, AlreadyRegistered, Unregistered, NotFound, Invalid, LogicalIdentityConflict, PurchaseProxyIdConflict, SkinCodeConflict, OriginalM9IsPermanent }

    public struct KnifeRegistrationResult
    {
        public KnifeRegistrationResult(KnifeRegistrationStatus status, string message) { Status = status; Message = message; }
        public KnifeRegistrationStatus Status { get; private set; }
        public string Message { get; private set; }
        public bool Succeeded { get { return Status == KnifeRegistrationStatus.Registered || Status == KnifeRegistrationStatus.AlreadyRegistered || Status == KnifeRegistrationStatus.Unregistered; } }
        public override string ToString() { return Status + ": " + Message; }
    }

    public enum KnifeLifecycleEvent { Equipped, PickedUp, Dropped, AttackStarted, IdentityChanged, Disabled }

    /// <summary>Presentation target requested by the framework. Version 0.1.0 implements FirstPersonHeld only; other kinds keep native visuals.</summary>
    public enum KnifePresentationKind { FirstPersonHeld, WorldDropped, RemoteHeld, Inventory }

    public interface IKnifeVisualProvider { IKnifeVisualInstance Create(KnifeVisualContext context); }
    public interface IKnifeVisualInstance : IDisposable
    {
        GameObject Root { get; }
        void OnLifecycleEvent(KnifeLifecycleEvent lifecycleEvent);
    }

    /// <summary>Framework-owned context. Providers must create their one stable Root beneath PresentationRoot with local-space transforms.</summary>
    public sealed class KnifeVisualContext
    {
        internal KnifeVisualContext(Item item, KnifePresentationKind presentationKind, Transform presentationRoot, KnifeContentId contentId, string displayName, KnifeGripPose gripPose)
        {
            Item = item; PresentationKind = presentationKind; PresentationRoot = presentationRoot; ContentId = contentId; DisplayName = displayName; GripPose = gripPose;
        }
        public Item Item { get; private set; }
        public KnifePresentationKind PresentationKind { get; private set; }
        public Transform PresentationRoot { get; private set; }
        public KnifeContentId ContentId { get; private set; }
        public string DisplayName { get; private set; }
        public KnifeGripPose GripPose { get; private set; }
    }
}

using UnityEngine;

namespace HowToFish.Karambit
{
    internal static class KarambitContent
    {
        internal const string OwnerGuid = "local.howtofish.karambit";
        internal const string ContentKey = "karambit";
        internal const byte SkinItemId = 63;
        internal const byte PurchaseProxyId = 247;
        internal const byte SkinCode = 194;
        internal const int Price = 45;
        internal const int SortOrder = 20;
        internal const string DisplayName = "Karambit";

        // Canonical model transform is independent from the approved Framework GripPose.
        internal static readonly Vector3 GripSocket = new Vector3(0f, 3.15f, -3.25f);
        internal static readonly Vector3 CanonicalBasisEuler = Vector3.zero;
        internal const float CanonicalScale = 0.48f;
        // User-approved live Idle baseline. Inspect animation is relative to this pose;
        // it is never replaced by offline-exported coordinates.
        internal static readonly Vector3 GripPosition = new Vector3(0.4500001f, -1.70841372f, 2.50262976f);
        internal static readonly Quaternion GripRotation = new Quaternion(0.020556379f, 0.539887548f, -0.835549559f, 0.099778776f);
        internal const float GripScale = 1f;

        internal const float InventoryMeshScale = 0.058f;
    }
}

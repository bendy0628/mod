using UnityEngine;

namespace HowToFish.MoreKnives
{
    /// <summary>Private content metadata only; KnifeFramework is the sole selector/purchase registry.</summary>
    internal static class ButterflyContent
    {
        internal const byte PurchaseProxyId = 206;
        internal const byte SkinCode = 134;
        internal const int Price = 45;
        internal static readonly Vector3 AcceptedGripPosition = new Vector3(0f, 1.991585f, 0.502631f);
        internal static readonly Vector3 CanonicalBasisEuler = new Vector3(0f, 90f, 0f);
        internal const float IntendedModelScale = 9.43f;
        internal static readonly Vector3 GripSocketPosition = new Vector3(0.053301252f, -0.39147246f, 0f);

        internal static readonly KnifeRigDefinition Rig = new KnifeRigDefinition(
            new KnifeModelRigDefinition(GripSocketPosition, Vector3.zero, CanonicalBasisEuler, IntendedModelScale,
                new ButterflyPivotDefinition(Vector3.zero, Vector3.zero, new Vector3(0.09700826f, -0.025804361f, 0f))),
            new GripPoseDefinition(AcceptedGripPosition, Vector3.zero, 1f),
            new GripPoseDefinition(new Vector3(0f, 3.691585f, 0.502631f), Vector3.zero, 1f), null, null);

        internal static readonly KnifeDefinition Definition = new KnifeDefinition(
            PurchaseProxyId, SkinCode, "Butterfly Knife", Price, KnifeShape.Butterfly, InspectStyle.ButterflyFlourish,
            new Color(0.30f, 0.33f, 0.82f), new Color(0.48f, 0.19f, 0.78f), new Color(0.34f, 0.80f, 0.96f), 0.135f, 0.92f,
            dual: false, usesVanillaModel: false, rig: Rig);
    }
}

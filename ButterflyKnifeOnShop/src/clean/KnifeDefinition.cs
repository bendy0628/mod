using UnityEngine;

namespace HowToFish.MoreKnives
{
    internal enum KnifeShape
    {
        Bayonet,
        M9Bayonet,
        Flip,
        Gut,
        Karambit,
        Huntsman,
        Butterfly,
        Falchion,
        DualDaggers,
        Bowie,
        Navaja,
        Stiletto,
        Ursus,
        Talon,
        Classic,
        Paracord,
        Survival,
        Nomad,
        Skeleton
    }

    internal enum InspectStyle
    {
        BayonetPresentation,
        M9BayonetSpin,
        FlipKnifeSnap,
        GutKnifeRoll,
        KarambitTwirl,
        HuntsmanEdgeCheck,
        ButterflyFlourish,
        FalchionBalance,
        ShadowDaggersFlourish,
        BowiePresentation,
        NavajaFingerFlip,
        StilettoSnap,
        UrsusTurnover,
        TalonRingRoll,
        ClassicInspection,
        ParacordRoll,
        SurvivalReverseGrip,
        NomadThumbRoll,
        SkeletonRingRoll
    }

    internal enum PartMaterial
    {
        Blade,
        Edge,
        Grip,
        Accent,
        Dark
    }

    internal sealed class KnifeDefinition
    {
        public KnifeDefinition(
            byte purchaseId,
            byte variantCode,
            string displayName,
            int price,
            KnifeShape shape,
            InspectStyle inspectStyle,
            Color bladeColor,
            Color gripColor,
            Color accentColor,
            float bladeWidth,
            float lengthScale,
            bool dual = false,
            bool usesVanillaModel = false,
            KnifeRigDefinition rig = null)
        {
            PurchaseId = purchaseId;
            VariantCode = variantCode;
            DisplayName = displayName;
            Price = price;
            Shape = shape;
            InspectStyle = inspectStyle;
            BladeColor = bladeColor;
            GripColor = gripColor;
            AccentColor = accentColor;
            BladeWidth = bladeWidth;
            LengthScale = lengthScale;
            Dual = dual;
            UsesVanillaModel = usesVanillaModel;
            Rig = rig;
        }

        public byte PurchaseId { get; private set; }

        public byte VariantCode { get; private set; }

        public string DisplayName { get; private set; }

        public int Price { get; private set; }

        public KnifeShape Shape { get; private set; }

        public InspectStyle InspectStyle { get; private set; }

        public Color BladeColor { get; private set; }

        public Color GripColor { get; private set; }

        public Color AccentColor { get; private set; }

        public float BladeWidth { get; private set; }

        public float LengthScale { get; private set; }

        public bool Dual { get; private set; }

        // The base game already supplies the detailed M9 Bayonet. Keep that asset
        // instead of replacing it with a procedural duplicate.
        public bool UsesVanillaModel { get; private set; }

        public KnifeRigDefinition Rig { get; private set; }
    }
}

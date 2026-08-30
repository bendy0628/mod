using UnityEngine;

namespace HowToFish.MoreKnives;

internal sealed class KnifeDefinition
{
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

	public bool UsesVanillaModel { get; private set; }

	public KnifeRigDefinition Rig { get; private set; }

	public KnifeDefinition(byte purchaseId, byte variantCode, string displayName, int price, KnifeShape shape, InspectStyle inspectStyle, Color bladeColor, Color gripColor, Color accentColor, float bladeWidth, float lengthScale, bool dual = false, bool usesVanillaModel = false, KnifeRigDefinition rig = null)
	{
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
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
}

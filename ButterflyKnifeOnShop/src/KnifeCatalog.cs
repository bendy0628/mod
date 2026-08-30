using System.Collections.Generic;
using UnityEngine;

namespace HowToFish.MoreKnives;

internal static class KnifeCatalog
{
	public const byte VanillaKnifeId = 63;

	public const int VanillaKnifeCost = 45;

	public const byte FirstPurchaseId = 200;

	public const byte FirstVariantCode = 128;

	private static readonly Color Steel = new Color(0.62f, 0.68f, 0.72f);

	private static readonly Color DarkSteel = new Color(0.27f, 0.31f, 0.34f);

	private static readonly Color Black = new Color(0.055f, 0.065f, 0.075f);

	private static readonly Color Tan = new Color(0.34f, 0.25f, 0.16f);

	private static readonly Color Green = new Color(0.16f, 0.25f, 0.16f);

	private static readonly Color Blue = new Color(0.1f, 0.19f, 0.28f);

	private static readonly Color Red = new Color(0.38f, 0.08f, 0.07f);

	private static readonly Color ButterflyBlade = new Color(0.3f, 0.33f, 0.82f);

	private static readonly Color ButterflyTitanium = new Color(0.48f, 0.19f, 0.78f);

	private static readonly Color ButterflyCyan = new Color(0.34f, 0.8f, 0.96f);

	private static readonly KnifeRigDefinition ButterflyRig = new KnifeRigDefinition(new KnifeModelRigDefinition(new Vector3(0.053301252f, -0.39147246f, 0f), Vector3.zero, new Vector3(0f, 90f, 0f), 9.43f, new ButterflyPivotDefinition(Vector3.zero, Vector3.zero, new Vector3(0.09700826f, -0.025804361f, 0f))), new GripPoseDefinition(new Vector3(0f, 1.991585f, 0.502631f), Vector3.zero, 1f), new GripPoseDefinition(new Vector3(0f, 3.691585f, 0.502631f), Vector3.zero, 1f), null, null);

	private static readonly List<KnifeDefinition> DefinitionsInternal = new List<KnifeDefinition>
	{
		new KnifeDefinition(63, byte.MaxValue, "M9 Bayonet (Original)", 45, KnifeShape.M9Bayonet, InspectStyle.M9BayonetSpin, DarkSteel, Black, Steel, 0.175f, 1.05f, dual: false, usesVanillaModel: true),
		new KnifeDefinition(206, 134, "Butterfly Knife", 45, KnifeShape.Butterfly, InspectStyle.ButterflyFlourish, ButterflyBlade, ButterflyTitanium, ButterflyCyan, 0.135f, 0.92f, dual: false, usesVanillaModel: false, ButterflyRig)
	};

	private static readonly Dictionary<byte, KnifeDefinition> ByPurchaseId = BuildPurchaseLookup();

	private static readonly Dictionary<byte, KnifeDefinition> ByVariantCode = BuildVariantLookup();

	public static IList<KnifeDefinition> Definitions => DefinitionsInternal;

	public static bool TryGetByPurchaseId(byte id, out KnifeDefinition definition)
	{
		return ByPurchaseId.TryGetValue(id, out definition);
	}

	public static bool TryGetByVariantCode(byte code, out KnifeDefinition definition)
	{
		return ByVariantCode.TryGetValue(code, out definition);
	}

	public static bool TryGet(Item item, out KnifeDefinition definition)
	{
		definition = null;
		if (!Object.op_Implicit((Object)(object)item))
		{
			return false;
		}
		if (!TryGetByVariantCode(item.CurSkin, out definition))
		{
			return TryGetByPurchaseId(item.ID, out definition);
		}
		return true;
	}

	private static KnifeDefinition New(int index, string name, int price, KnifeShape shape, InspectStyle inspect, Color blade, Color grip, Color accent, float width, float length, bool dual = false)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		return new KnifeDefinition((byte)(200 + index), (byte)(128 + index), name, price, shape, inspect, blade, grip, accent, width, length, dual);
	}

	private static Dictionary<byte, KnifeDefinition> BuildPurchaseLookup()
	{
		Dictionary<byte, KnifeDefinition> dictionary = new Dictionary<byte, KnifeDefinition>();
		foreach (KnifeDefinition item in DefinitionsInternal)
		{
			dictionary.Add(item.PurchaseId, item);
		}
		return dictionary;
	}

	private static Dictionary<byte, KnifeDefinition> BuildVariantLookup()
	{
		Dictionary<byte, KnifeDefinition> dictionary = new Dictionary<byte, KnifeDefinition>();
		foreach (KnifeDefinition item in DefinitionsInternal)
		{
			dictionary.Add(item.VariantCode, item);
		}
		return dictionary;
	}
}

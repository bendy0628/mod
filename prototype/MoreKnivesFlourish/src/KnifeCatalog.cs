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

	private static readonly Color KarambitSteel = new Color(0.72f, 0.76f, 0.8f);

	private static readonly Color KarambitBlack = new Color(0.085f, 0.09f, 0.1f);

	private static readonly Color KarambitCopper = new Color(0.76f, 0.52f, 0.24f);

	// Where the closed knife sits inside the fist, in Knife-bone units.
	// Solved against the rig rather than eyeballed: the hand's grip tunnel was measured by
	// running forward kinematics on the r_IK finger chain (rest pose from MoreKnives.RigDump.txt)
	// and expressing every joint in Knife-bone space. That puts the palm's inner surface near
	// X=+1.0 and the proximal phalanges crossing at Z=+1.8, while the handle slab is only 0.66
	// thick. At the old (0, 1.99, 0.50) the slab floated ~1.0 in front of the palm and the
	// middle/ring fingertips ran 0.20-0.26 deep THROUGH it. Shifting +0.60 on X seats the slab
	// against the palm so the fingers close in front of it instead of inside it, and +0.55 on Z
	// lifts it until its top edge stops just short of the proximal phalanges. Scale matches the
	// value the in-game calibration panel was tuned to; the panel only loads its file under
	// -moreknives-gripcalibration, so leaving 1.0 here made normal play differ from what was
	// being tuned.
	private static readonly GripPoseDefinition ButterflyRuntimeGrip = new GripPoseDefinition(new Vector3(0.6f, 1.991585f, 1.052631f), Vector3.zero, 1.2f);

	// Reverse grip, tuned in the in-game calibration panel (F6 under
	// -moreknives-gripcalibration) and baked from MoreKnives.KarambitGripPose.txt.
	// The euler reads oddly: (0, 180, 180) in Unity's YXZ order composes to exactly a 180
	// about X, which is the flip that turns the claw down while mirroring the curve - the
	// silhouette that shows the crescent hollow to the camera. Left as tuned rather than
	// rewritten to (180, 0, 0) so it matches the file it came from.
	// For reference, not as a correction: this seats at 0.56 total mesh interpenetration,
	// worst 0.28, three joints, with 75 percent of the fist's length on handle. A purely
	// geometric solve lands tighter (0.15 / 0.15 / 1) but puts the blade where the hand
	// hides it - the fit metric cannot see the screen, and this pose was chosen on it.
	// The knife's own IntendedScale stays 6.6; the 1.3 here is the grip scale on top.
	private static readonly KnifeRigDefinition KarambitRig = new KnifeRigDefinition(new KnifeModelRigDefinition(Vector3.zero, Vector3.zero, new Vector3(0f, 90f, 0f), 6.6f, new ButterflyPivotDefinition(Vector3.zero, Vector3.zero, Vector3.zero)), new GripPoseDefinition(new Vector3(0.4f, -1.1f, 1.1f), new Vector3(0f, 180f, 180f), 1.3f), new GripPoseDefinition(Vector3.zero, Vector3.zero, 1f), null, null);

	private static readonly KnifeRigDefinition ButterflyRig = new KnifeRigDefinition(new KnifeModelRigDefinition(new Vector3(0.053301252f, -0.39147246f, 0f), Vector3.zero, new Vector3(0f, 90f, 0f), 9.43f, new ButterflyPivotDefinition(Vector3.zero, Vector3.zero, new Vector3(0.09700826f, -0.025804361f, 0f))), ButterflyRuntimeGrip, new GripPoseDefinition(new Vector3(0f, 3.691585f, 0.502631f), Vector3.zero, 1f), null, null);

	private static readonly List<KnifeDefinition> DefinitionsInternal = new List<KnifeDefinition>
	{
		new KnifeDefinition(63, byte.MaxValue, "M9 Bayonet (Original)", 45, KnifeShape.M9Bayonet, InspectStyle.M9BayonetSpin, DarkSteel, Black, Steel, 0.175f, 1.05f, dual: false, usesVanillaModel: true),
		new KnifeDefinition(206, 134, "Butterfly Knife", 45, KnifeShape.Butterfly, InspectStyle.ButterflyFlourish, ButterflyBlade, ButterflyTitanium, ButterflyCyan, 0.135f, 0.92f, dual: false, usesVanillaModel: false, ButterflyRig),
		new KnifeDefinition(207, 135, "Karambit", 45, KnifeShape.Karambit, InspectStyle.KarambitTwirl, KarambitSteel, KarambitBlack, KarambitCopper, 0.16f, 0.95f, dual: false, usesVanillaModel: false, KarambitRig)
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
		if (!item)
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

using UnityEngine;

namespace HowToFish.MoreKnives;

internal sealed class KnifeModelRigDefinition
{
	public Vector3 GripSocketPosition { get; private set; }

	public Vector3 GripSocketEuler { get; private set; }

	public Vector3 CanonicalBasisEuler { get; private set; }

	public float IntendedScale { get; private set; }

	public ButterflyPivotDefinition MechanicalPivots { get; private set; }

	public KnifeModelRigDefinition(Vector3 gripSocketPosition, Vector3 gripSocketEuler, Vector3 canonicalBasisEuler, float intendedScale, ButterflyPivotDefinition pivots)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		GripSocketPosition = gripSocketPosition;
		GripSocketEuler = gripSocketEuler;
		CanonicalBasisEuler = canonicalBasisEuler;
		IntendedScale = intendedScale;
		MechanicalPivots = pivots;
	}
}

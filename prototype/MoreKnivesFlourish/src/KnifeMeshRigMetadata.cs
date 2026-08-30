using UnityEngine;

namespace HowToFish.MoreKnives;

internal sealed class KnifeMeshRigMetadata
{
	public int FormatVersion;

	public Vector3 GripSocketPosition;

	public Vector3 GripSocketEuler;

	public Vector3 CanonicalBasisEuler;

	public float IntendedScale;

	public ButterflyPivotDefinition MechanicalPivots;
}

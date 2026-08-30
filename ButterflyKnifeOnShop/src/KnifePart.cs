using UnityEngine;

namespace HowToFish.MoreKnives;

internal sealed class KnifePart
{
	public string Name;

	public Mesh Mesh;

	public Vector3 Position = Vector3.zero;

	public Quaternion Rotation = Quaternion.identity;

	public Vector3 Scale = Vector3.one;

	public PartMaterial Material;

	public string AnimationGroup;

	public Vector3 GroupPivot;
}

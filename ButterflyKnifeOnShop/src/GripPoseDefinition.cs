using UnityEngine;

namespace HowToFish.MoreKnives;

internal sealed class GripPoseDefinition
{
	public Vector3 Position { get; private set; }

	public Vector3 Euler { get; private set; }

	public float Scale { get; private set; }

	public GripPoseDefinition(Vector3 position, Vector3 euler, float scale)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		Position = position;
		Euler = euler;
		Scale = scale;
	}
}

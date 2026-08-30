using UnityEngine;

namespace HowToFish.MoreKnives;

internal sealed class GripPoseDefinition
{
	public Vector3 Position { get; private set; }

	public Vector3 Euler { get; private set; }

	public float Scale { get; private set; }

	public GripPoseDefinition(Vector3 position, Vector3 euler, float scale)
	{
		Position = position;
		Euler = euler;
		Scale = scale;
	}
}

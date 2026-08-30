using UnityEngine;

namespace HowToFish.MoreKnives;

internal sealed class ButterflyPivotDefinition
{
	public Vector3 Bite { get; private set; }

	public Vector3 Blade { get; private set; }

	public Vector3 Safe { get; private set; }

	public ButterflyPivotDefinition(Vector3 bite, Vector3 blade, Vector3 safe)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		Bite = bite;
		Blade = blade;
		Safe = safe;
	}
}

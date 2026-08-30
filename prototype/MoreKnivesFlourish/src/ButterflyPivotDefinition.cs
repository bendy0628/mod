using UnityEngine;

namespace HowToFish.MoreKnives;

internal sealed class ButterflyPivotDefinition
{
	public Vector3 Bite { get; private set; }

	public Vector3 Blade { get; private set; }

	public Vector3 Safe { get; private set; }

	public ButterflyPivotDefinition(Vector3 bite, Vector3 blade, Vector3 safe)
	{
		Bite = bite;
		Blade = blade;
		Safe = safe;
	}
}

using System.Collections.Generic;
using UnityEngine;

namespace HowToFish.MoreKnives;

internal sealed class KnifeAssetSet
{
	public readonly List<KnifePart> Parts = new List<KnifePart>();

	public Mesh InventoryMesh;

	public Material BladeMaterial;

	public Material EdgeMaterial;

	public Material GripMaterial;

	public Material AccentMaterial;

	public Material DarkMaterial;
}

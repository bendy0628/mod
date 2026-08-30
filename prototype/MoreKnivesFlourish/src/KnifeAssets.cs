using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HowToFish.MoreKnives;

internal static class KnifeAssets
{
	private static readonly Dictionary<byte, KnifeAssetSet> Cache = new Dictionary<byte, KnifeAssetSet>();

	public static void WarmUp()
	{
		foreach (KnifeDefinition definition in KnifeCatalog.Definitions)
		{
			if (!definition.UsesVanillaModel)
			{
				Get(definition);
			}
		}
	}

	public static KnifeAssetSet Get(KnifeDefinition definition)
	{
		if (Cache.TryGetValue(definition.VariantCode, out var value))
		{
			return value;
		}
		value = Build(definition);
		Cache.Add(definition.VariantCode, value);
		return value;
	}

	public static GameObject CreateWorldModel(KnifeDefinition definition, Transform parent, string suffix)
	{
		KnifeAssetSet knifeAssetSet = Get(definition);
		GameObject gameObject = new GameObject("MoreKnivesModel_" + definition.VariantCode + suffix);
		gameObject.hideFlags = HideFlags.DontSave;
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		Dictionary<string, Transform> dictionary = CreateAnimationGroups(definition, knifeAssetSet.Parts, gameObject.transform, suffix);
		foreach (KnifePart part in knifeAssetSet.Parts)
		{
			Transform parent2 = gameObject.transform;
			Vector3 position = part.Position;
			if (!string.IsNullOrEmpty(part.AnimationGroup))
			{
				if (!dictionary.TryGetValue(part.AnimationGroup, out var value))
				{
					GameObject gameObject2 = new GameObject(part.AnimationGroup + suffix);
					gameObject2.hideFlags = HideFlags.DontSave;
					gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
					gameObject2.transform.localPosition = part.GroupPivot;
					value = gameObject2.transform;
					dictionary.Add(part.AnimationGroup, value);
				}
				parent2 = value;
				position -= part.GroupPivot;
			}
			GameObject gameObject3 = new GameObject(part.Name + suffix);
			gameObject3.hideFlags = HideFlags.DontSave;
			gameObject3.transform.SetParent(parent2, worldPositionStays: false);
			gameObject3.transform.localPosition = position;
			gameObject3.transform.localRotation = part.Rotation;
			gameObject3.transform.localScale = part.Scale;
			gameObject3.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
			gameObject3.AddComponent<MeshRenderer>().sharedMaterial = GetMaterial(knifeAssetSet, part.Material);
		}
		SetLayerRecursively(gameObject, parent.gameObject.layer);
		if (definition.Rig != null)
		{
			gameObject.transform.localPosition = -definition.Rig.Model.GripSocketPosition;
		}
		return gameObject;
	}

	public static KnifeWorldRig CreateAttachmentRig(KnifeDefinition definition, Transform knifeBone, string suffix)
	{
		if (definition == null || definition.Rig == null || !knifeBone)
		{
			return null;
		}
		GameObject gameObject = new GameObject("MoreKnivesAttachmentRoot");
		gameObject.hideFlags = HideFlags.DontSave;
		gameObject.transform.SetParent(knifeBone, worldPositionStays: false);
		gameObject.transform.localPosition = Vector3.zero;
		gameObject.transform.localRotation = Quaternion.identity;
		gameObject.transform.localScale = Vector3.one;
		GameObject gameObject2 = new GameObject("GripPose_" + definition.Shape);
		gameObject2.hideFlags = HideFlags.DontSave;
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		ApplyGripPose(gameObject2.transform, definition.Rig.RuntimeGripPose);
		GameObject gameObject3 = new GameObject("InspectRoot");
		gameObject3.hideFlags = HideFlags.DontSave;
		gameObject3.transform.SetParent(gameObject2.transform, worldPositionStays: false);
		gameObject3.transform.localPosition = Vector3.zero;
		gameObject3.transform.localRotation = Quaternion.identity;
		gameObject3.transform.localScale = Vector3.one;
		GameObject gameObject4 = CreateWorldModel(definition, gameObject3.transform, suffix);
		gameObject4.name = ((definition.Shape == KnifeShape.Butterfly) ? "ButterflyRoot" : gameObject4.name);
		gameObject4.transform.localPosition = Vector3.zero;
		gameObject4.transform.localRotation = Quaternion.Euler(definition.Rig.Model.CanonicalBasisEuler);
		gameObject4.transform.localScale = Vector3.one * definition.Rig.Model.IntendedScale;
		return new KnifeWorldRig
		{
			AttachmentRoot = gameObject.transform,
			GripPose = gameObject2.transform,
			InspectRoot = gameObject3.transform,
			ModelRoot = gameObject4
		};
	}

	public static void ApplyGripPose(Transform target, GripPoseDefinition pose)
	{
		if ((bool)target && pose != null)
		{
			target.localPosition = pose.Position;
			target.localRotation = Quaternion.Euler(pose.Euler);
			target.localScale = Vector3.one * pose.Scale;
		}
	}

	public static bool ValidateCompatibilityMatrix(KnifeDefinition definition, out float maximumError)
	{
		maximumError = float.PositiveInfinity;
		if (definition == null || definition.Rig == null || definition.Rig.CompatibilityGripPose == null)
		{
			return false;
		}
		KnifeModelRigDefinition model = definition.Rig.Model;
		GripPoseDefinition compatibilityGripPose = definition.Rig.CompatibilityGripPose;
		Matrix4x4 matrix4x = Matrix4x4.TRS(compatibilityGripPose.Position, Quaternion.Euler(compatibilityGripPose.Euler), Vector3.one * compatibilityGripPose.Scale) * Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(model.CanonicalBasisEuler), Vector3.one * model.IntendedScale);
		Matrix4x4 matrix4x2 = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(model.CanonicalBasisEuler), Vector3.one * model.IntendedScale) * Matrix4x4.Translate(-model.GripSocketPosition);
		maximumError = 0f;
		for (int i = 0; i < 4; i++)
		{
			for (int j = 0; j < 4; j++)
			{
				maximumError = Mathf.Max(maximumError, Mathf.Abs(matrix4x[i, j] - matrix4x2[i, j]));
			}
		}
		return maximumError < 1E-05f;
	}

	private static Dictionary<string, Transform> CreateAnimationGroups(KnifeDefinition definition, List<KnifePart> parts, Transform root, string suffix)
	{
		Dictionary<string, Transform> dictionary = new Dictionary<string, Transform>();
		if (definition.Shape != KnifeShape.Butterfly)
		{
			return dictionary;
		}
		if (!TryFindGroupPivot(parts, "ButterflyBlade", out var pivot) || !TryFindGroupPivot(parts, "ButterflyHandleSafe", out var pivot2) || !TryFindGroupPivot(parts, "ButterflyHandleBite", out var pivot3))
		{
			return dictionary;
		}
		Transform value = CreateGroup(root, "BiteHandlePivot", pivot3);
		Transform transform = CreateGroup(root, "BladePivot", pivot);
		Transform value2 = CreateGroup(transform, "SafeHandlePivot", pivot2 - pivot);
		dictionary.Add("ButterflyHandleBite", value);
		dictionary.Add("ButterflyBlade", transform);
		dictionary.Add("ButterflyHandleSafe", value2);
		return dictionary;
	}

	private static Transform CreateGroup(Transform parent, string name, Vector3 localPosition)
	{
		GameObject gameObject = new GameObject(name);
		gameObject.hideFlags = HideFlags.DontSave;
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = localPosition;
		return gameObject.transform;
	}

	private static bool TryFindGroupPivot(List<KnifePart> parts, string group, out Vector3 pivot)
	{
		foreach (KnifePart part in parts)
		{
			if (part.AnimationGroup == group)
			{
				pivot = part.GroupPivot;
				return true;
			}
		}
		pivot = Vector3.zero;
		return false;
	}

	public static Material GetBladeMaterial(KnifeDefinition definition)
	{
		return Get(definition).BladeMaterial;
	}

	private static KnifeAssetSet Build(KnifeDefinition definition)
	{
		KnifeAssetSet knifeAssetSet = new KnifeAssetSet();
		bool flag = definition.Shape == KnifeShape.Butterfly;
		knifeAssetSet.BladeMaterial = CreateMaterial(definition.DisplayName + " Blade", definition.BladeColor, flag ? 0.94f : 0.88f, flag ? 0.86f : 0.76f, !flag);
		knifeAssetSet.EdgeMaterial = CreateMaterial(definition.DisplayName + " Edge", Color.Lerp(definition.BladeColor, Color.white, 0.46f), 0.98f, 0.94f, !flag);
		knifeAssetSet.GripMaterial = CreateMaterial(definition.DisplayName + " Grip", definition.GripColor, flag ? 0.9f : 0.08f, flag ? 0.78f : 0.28f, !flag);
		knifeAssetSet.AccentMaterial = CreateMaterial(definition.DisplayName + " Accent", definition.AccentColor, flag ? 0.76f : 0.68f, flag ? 0.82f : 0.58f, !flag);
		knifeAssetSet.DarkMaterial = CreateMaterial(definition.DisplayName + " Dark Detail", Color.Lerp(definition.GripColor, Color.black, 0.82f), 0.72f, 0.38f, !flag);
		BuildParts(definition, knifeAssetSet.Parts);
		knifeAssetSet.InventoryMesh = CombineForInventory(definition, knifeAssetSet.Parts);
		return knifeAssetSet;
	}

	private static void BuildParts(KnifeDefinition definition, List<KnifePart> parts)
	{
		if (definition.Shape == KnifeShape.Karambit || definition.Shape == KnifeShape.Talon)
		{
			BuildCurvedKnife(definition, parts);
			return;
		}
		if (definition.Shape == KnifeShape.DualDaggers)
		{
			BuildPushDagger(definition, parts);
			return;
		}
		if (definition.Shape == KnifeShape.Butterfly)
		{
			BuildButterfly(definition, parts);
			return;
		}
		if (definition.Shape == KnifeShape.Skeleton)
		{
			BuildSkeleton(definition, parts);
			return;
		}
		float bladeWidth = definition.BladeWidth;
		float lengthScale = definition.LengthScale;
		Vector2[] input = BladePolygon(definition.Shape, bladeWidth, lengthScale);
		Add(parts, "Blade", MeshBuilder.ExtrudePolygon(input, 0.035f, definition.DisplayName + " Blade"), PartMaterial.Blade);
		float num = Mathf.Clamp(bladeWidth * 0.78f, 0.105f, 0.17f);
		if (definition.Shape == KnifeShape.Paracord)
		{
			Add(parts, "ParacordCore", MeshBuilder.Box2D((0f - num) * 0.34f, 0f, num * 0.34f, 0.32f, 0.065f, "Paracord Core"), PartMaterial.Grip);
			for (int i = 0; i < 5; i++)
			{
				float num2 = 0.025f + (float)i * 0.058f;
				Add(parts, "ParacordWrap" + i, MeshBuilder.Box2D((0f - num) * 0.55f, num2, num * 0.55f, num2 + 0.035f, 0.082f, "Paracord Wrap"), PartMaterial.Accent);
			}
		}
		else
		{
			Vector2[] input2 = new Vector2[6]
			{
				new Vector2((0f - num) * 0.48f, 0f),
				new Vector2(num * 0.48f, 0f),
				new Vector2(num * 0.56f, 0.06f),
				new Vector2(num * 0.48f, 0.31f),
				new Vector2((0f - num) * 0.48f, 0.31f),
				new Vector2((0f - num) * 0.56f, 0.06f)
			};
			Add(parts, "Grip", MeshBuilder.ExtrudePolygon(input2, 0.075f, definition.DisplayName + " Grip"), PartMaterial.Grip);
		}
		AddHandleHardware(definition, parts, num);
		Add(parts, "Guard", MeshBuilder.Box2D((0f - bladeWidth) * 0.66f, 0.285f, bladeWidth * 0.66f, 0.335f, 0.075f, "Guard"), PartMaterial.Accent);
		Add(parts, "Pommel", MeshBuilder.Box2D((0f - num) * 0.58f, -0.018f, num * 0.58f, 0.035f, 0.08f, "Pommel"), PartMaterial.Accent);
		if (definition.Shape == KnifeShape.Bayonet || definition.Shape == KnifeShape.M9Bayonet)
		{
			Add(parts, "GuardRing", MeshBuilder.Torus(0.085f, 0.014f, 22, 7, "Guard Ring"), PartMaterial.Edge, new Vector3(bladeWidth * 0.78f, 0.31f, 0.025f));
		}
		if (definition.Shape == KnifeShape.Gut)
		{
			Vector2[] input3 = new Vector2[3]
			{
				new Vector2(-0.02f, 0.61f),
				new Vector2(bladeWidth * 0.73f, 0.69f),
				new Vector2(bladeWidth * 0.54f, 0.79f)
			};
			Add(parts, "GutHook", MeshBuilder.ExtrudePolygon(input3, 0.04f, "Gut Hook"), PartMaterial.Accent);
		}
		else if (definition.Shape == KnifeShape.M9Bayonet || definition.Shape == KnifeShape.Survival)
		{
			for (int j = 0; j < 5; j++)
			{
				float num3 = 0.47f + (float)j * 0.07f;
				Vector2[] input4 = new Vector2[3]
				{
					new Vector2((0f - bladeWidth) * 0.5f, num3),
					new Vector2((0f - bladeWidth) * 0.76f, num3 + 0.035f),
					new Vector2((0f - bladeWidth) * 0.48f, num3 + 0.065f)
				};
				Add(parts, "Serration" + j, MeshBuilder.ExtrudePolygon(input4, 0.04f, "Serration"), PartMaterial.Accent);
			}
		}
		else if (definition.Shape == KnifeShape.Stiletto)
		{
			Add(parts, "CenterRidge", MeshBuilder.Box2D(-0.012f, 0.31f, 0.012f, lengthScale * 0.92f, 0.052f, "Stiletto Ridge"), PartMaterial.Accent);
		}
		else if (definition.Shape == KnifeShape.Nomad || definition.Shape == KnifeShape.Huntsman)
		{
			Add(parts, "Fuller", MeshBuilder.Box2D((0f - bladeWidth) * 0.18f, 0.42f, bladeWidth * 0.18f, lengthScale * 0.82f, 0.043f, "Blade Fuller"), PartMaterial.Accent);
		}
		if (definition.Shape != KnifeShape.Stiletto)
		{
			AddBladeFaceDetail(definition, parts, bladeWidth, lengthScale);
		}
	}

	private static void AddHandleHardware(KnifeDefinition definition, List<KnifePart> parts, float gripWidth)
	{
		float num = Mathf.Max(0.022f, gripWidth * 0.3f);
		Add(parts, "HandlePanel", MeshBuilder.Box2D((0f - gripWidth) * 0.34f, 0.055f, gripWidth * 0.34f, 0.265f, 0.082f, "Handle Panel"), PartMaterial.Accent, new Vector3(0f, 0f, 0.04f));
		Add(parts, "HandlePinTop", MeshBuilder.Torus(0.014f, 0.005f, 14, 6, "Handle Pin"), PartMaterial.Edge, new Vector3(num, 0.245f, 0.048f));
		Add(parts, "HandlePinBottom", MeshBuilder.Torus(0.014f, 0.005f, 14, 6, "Handle Pin"), PartMaterial.Edge, new Vector3(0f - num, 0.065f, 0.048f));
		for (int i = 0; i < 6; i++)
		{
			float num2 = 0.065f + (float)i * 0.036f;
			Add(parts, "GripRidge" + i, MeshBuilder.Box2D((0f - gripWidth) * 0.47f, num2, gripWidth * 0.47f, num2 + 0.013f, 0.088f, "Grip Ridge"), PartMaterial.Accent, new Vector3(0f, 0f, 0.043f));
		}
		if (definition.Shape == KnifeShape.Bowie || definition.Shape == KnifeShape.Huntsman || definition.Shape == KnifeShape.Classic)
		{
			Add(parts, "HandleGroove", MeshBuilder.Box2D((0f - gripWidth) * 0.38f, 0.11f, gripWidth * 0.38f, 0.132f, 0.086f, "Handle Groove"), PartMaterial.Grip, new Vector3(0f, 0f, 0.044f));
		}
	}

	private static void AddBladeFaceDetail(KnifeDefinition definition, List<KnifePart> parts, float width, float tip)
	{
		Vector2[] input = new Vector2[5]
		{
			new Vector2((0f - width) * 0.1f, 0.39f),
			new Vector2(width * 0.1f, 0.39f),
			new Vector2(width * 0.065f, tip * 0.79f),
			new Vector2(0f, tip * 0.91f),
			new Vector2((0f - width) * 0.065f, tip * 0.79f)
		};
		Add(parts, "BladeFaceGroove", MeshBuilder.ExtrudePolygon(input, 0.01f, "Blade Face Groove"), PartMaterial.Accent, new Vector3(0f, 0f, 0.021f));
		if (definition.Shape == KnifeShape.Bayonet || definition.Shape == KnifeShape.M9Bayonet)
		{
			Add(parts, "BladeLanyardHole", MeshBuilder.Torus(0.026f, 0.008f, 20, 7, "Blade Lanyard Hole"), PartMaterial.Edge, new Vector3(0f, tip * 0.64f, 0.026f));
		}
	}

	private static void BuildCurvedKnife(KnifeDefinition definition, List<KnifePart> parts)
	{
		if (definition.Shape == KnifeShape.Karambit)
		{
			// Modelled in Blender and baked to MKBF v2 - see blender/karambit.py, which
			// authors straight in this model space so the export is a pass-through.
			// BuildKarambit stays as the fallback for a bad or missing payload.
			if (EmbeddedKnifeMesh.TryLoadRigid(EmbeddedKnifeMesh.KarambitResourceName, parts, out var _, out var karambitError))
			{
				return;
			}
			MoreKnivesPlugin.Log.LogError("Embedded karambit mesh could not be loaded; using the procedural fallback. " + karambitError);
			BuildKarambit(parts);
			return;
		}
		Vector2[] centerLine = new Vector2[6]
		{
			new Vector2(0f, 0.29f),
			new Vector2(0.15f, 0.45f),
			new Vector2(0.23f, 0.64f),
			new Vector2(0.19f, 0.83f),
			new Vector2(0.05f, 1f),
			new Vector2(-0.1f, 1.06f)
		};
		Add(parts, "CurvedBlade", MeshBuilder.Ribbon(centerLine, definition.BladeWidth * 0.42f, 0.035f, definition.DisplayName + " Blade"), PartMaterial.Blade);
		Add(parts, "Grip", MeshBuilder.Box2D(-0.075f, 0.03f, 0.075f, 0.32f, 0.075f, "Curved Grip"), PartMaterial.Grip);
		Add(parts, "FingerRing", MeshBuilder.Torus(0.085f, 0.022f, 20, 7, "Finger Ring"), PartMaterial.Accent, new Vector3(0f, 0.02f, 0f));
		Add(parts, "Guard", MeshBuilder.Box2D(-0.105f, 0.285f, 0.105f, 0.335f, 0.075f, "Curved Guard"), PartMaterial.Accent);
	}

	private static void BuildKarambit(List<KnifePart> parts)
	{
		Vector2[] centerLine = new Vector2[10]
		{
			new Vector2(0f, 0.3f),
			new Vector2(-0.055f, 0.4f),
			new Vector2(-0.135f, 0.52f),
			new Vector2(-0.245f, 0.64f),
			new Vector2(-0.385f, 0.73f),
			new Vector2(-0.535f, 0.77f),
			new Vector2(-0.675f, 0.74f),
			new Vector2(-0.785f, 0.67f),
			new Vector2(-0.865f, 0.56f),
			new Vector2(-0.915f, 0.44f)
		};
		Add(parts, "KarambitBlade", MeshBuilder.Ribbon(centerLine, 0.118f, 0.052f, "Karambit Blade"), PartMaterial.Blade);
		Vector2[] centerLine2 = new Vector2[6]
		{
			new Vector2(-0.02f, 0.34f),
			new Vector2(-0.13f, 0.53f),
			new Vector2(-0.29f, 0.67f),
			new Vector2(-0.47f, 0.74f),
			new Vector2(-0.66f, 0.72f),
			new Vector2(-0.81f, 0.63f)
		};
		Add(parts, "KarambitSpineHighlight", MeshBuilder.Ribbon(centerLine2, 0.014f, 0.01f, "Karambit Spine Highlight"), PartMaterial.Edge, new Vector3(0f, 0f, 0.033f));
		Vector2[] centerLine3 = new Vector2[7]
		{
			new Vector2(-0.025f, 0.38f),
			new Vector2(-0.12f, 0.51f),
			new Vector2(-0.25f, 0.62f),
			new Vector2(-0.4f, 0.69f),
			new Vector2(-0.56f, 0.71f),
			new Vector2(-0.7f, 0.67f),
			new Vector2(-0.8f, 0.59f)
		};
		Add(parts, "KarambitFuller", MeshBuilder.Ribbon(centerLine3, 0.022f, 0.014f, "Karambit Fuller"), PartMaterial.Accent, new Vector3(0f, 0f, 0.034f));
		Vector2[] centerLine4 = new Vector2[8]
		{
			new Vector2(-0.025f, 0.31f),
			new Vector2(-0.11f, 0.43f),
			new Vector2(-0.22f, 0.56f),
			new Vector2(-0.36f, 0.66f),
			new Vector2(-0.52f, 0.71f),
			new Vector2(-0.68f, 0.69f),
			new Vector2(-0.81f, 0.61f),
			new Vector2(-0.89f, 0.5f)
		};
		Add(parts, "KarambitCuttingEdge", MeshBuilder.Ribbon(centerLine4, 0.014f, 0.012f, "Karambit Cutting Edge"), PartMaterial.Edge, new Vector3(0f, 0f, 0.036f));
		Vector2[] input = new Vector2[15]
		{
			new Vector2(-0.105f, 0.295f),
			new Vector2(0.105f, 0.295f),
			new Vector2(0.125f, 0.255f),
			new Vector2(0.104f, 0.205f),
			new Vector2(0.126f, 0.155f),
			new Vector2(0.106f, 0.105f),
			new Vector2(0.127f, 0.055f),
			new Vector2(0.105f, -0.005f),
			new Vector2(0.067f, -0.06f),
			new Vector2(-0.064f, -0.06f),
			new Vector2(-0.108f, -0.005f),
			new Vector2(-0.092f, 0.055f),
			new Vector2(-0.112f, 0.105f),
			new Vector2(-0.094f, 0.16f),
			new Vector2(-0.114f, 0.215f)
		};
		Add(parts, "KarambitGrip", MeshBuilder.ExtrudePolygon(input, 0.086f, "Karambit Grip"), PartMaterial.Grip);
		Vector2[] input2 = new Vector2[13]
		{
			new Vector2(-0.084f, 0.265f),
			new Vector2(0.084f, 0.265f),
			new Vector2(0.099f, 0.215f),
			new Vector2(0.081f, 0.165f),
			new Vector2(0.1f, 0.11f),
			new Vector2(0.08f, 0.055f),
			new Vector2(0.094f, 0.015f),
			new Vector2(0.046f, -0.027f),
			new Vector2(-0.046f, -0.027f),
			new Vector2(-0.082f, 0.02f),
			new Vector2(-0.075f, 0.075f),
			new Vector2(-0.086f, 0.13f),
			new Vector2(-0.073f, 0.2f)
		};
		Add(parts, "KarambitScale", MeshBuilder.ExtrudePolygon(input2, 0.014f, "Karambit Scale"), PartMaterial.Accent, new Vector3(0f, 0f, 0.049f));
		for (int i = 0; i < 4; i++)
		{
			float num = 0.045f + (float)i * 0.053f;
			Add(parts, "KarambitScaleChannel" + i, MeshBuilder.Box2D(-0.066f, num, 0.066f, num + 0.013f, 0.01f, "Karambit Scale Channel"), PartMaterial.Grip, new Vector3(0f, 0f, 0.059f));
		}
		Add(parts, "KarambitGuard", MeshBuilder.ExtrudePolygon(new Vector2[4]
		{
			new Vector2(-0.125f, 0.275f),
			new Vector2(0.125f, 0.275f),
			new Vector2(0.112f, 0.326f),
			new Vector2(-0.112f, 0.326f)
		}, 0.09f, "Karambit Guard"), PartMaterial.Accent);
		Add(parts, "KarambitRingBridge", MeshBuilder.ExtrudePolygon(new Vector2[4]
		{
			new Vector2(-0.07f, -0.08f),
			new Vector2(0.07f, -0.08f),
			new Vector2(0.062f, 0.03f),
			new Vector2(-0.062f, 0.03f)
		}, 0.092f, "Karambit Ring Bridge"), PartMaterial.Grip);
		Add(parts, "FingerRingOuter", MeshBuilder.Torus(0.104f, 0.02f, 32, 10, "Karambit Finger Ring Outer"), PartMaterial.Edge, new Vector3(0f, -0.112f, 0.02f));
		Add(parts, "FingerRingInset", MeshBuilder.Torus(0.082f, 0.009f, 28, 8, "Karambit Finger Ring Inset"), PartMaterial.Accent, new Vector3(0f, -0.112f, 0.042f));
		AddFastener(parts, "KarambitPivot", new Vector3(0.055f, 0.257f, 0.061f), 0.018f, 0.008f);
		AddFastener(parts, "KarambitScalePinA", new Vector3(-0.055f, 0.205f, 0.061f), 0.012f, 0.006f);
		AddFastener(parts, "KarambitScalePinB", new Vector3(0.055f, 0.07f, 0.061f), 0.012f, 0.006f);
		AddFastener(parts, "KarambitRingPin", new Vector3(0.046f, -0.055f, 0.061f), 0.01f, 0.005f);
		for (int j = 0; j < 6; j++)
		{
			float num2 = -0.07f + (float)j * 0.028f;
			Add(parts, "KarambitJimp" + j, MeshBuilder.Box2D(num2, 0.314f, num2 + 0.014f, 0.347f, 0.018f, "Karambit Jimping"), PartMaterial.Accent, new Vector3(0f, 0f, 0.038f));
		}
	}

	private static void AddFastener(List<KnifePart> parts, string name, Vector3 position, float radius, float tube)
	{
		Add(parts, name + "Head", MeshBuilder.Cylinder(radius, tube * 2.2f, 20, name + " Head"), PartMaterial.Edge, position);
		Add(parts, name + "Ring", MeshBuilder.Torus(radius, tube, 20, 7, name + " Ring"), PartMaterial.Accent, position + new Vector3(0f, 0f, tube * 1.5f));
	}

	private static void BuildPushDagger(KnifeDefinition definition, List<KnifePart> parts)
	{
		Vector2[] input = new Vector2[5]
		{
			new Vector2(-0.105f, 0.24f),
			new Vector2(0.105f, 0.24f),
			new Vector2(0.075f, 0.57f),
			new Vector2(0f, 0.72f),
			new Vector2(-0.075f, 0.57f)
		};
		Add(parts, "DaggerBlade", MeshBuilder.ExtrudePolygon(input, 0.045f, "Dagger Blade"), PartMaterial.Blade);
		Add(parts, "DaggerGrip", MeshBuilder.Box2D(-0.22f, 0.12f, 0.22f, 0.23f, 0.09f, "Dagger Grip"), PartMaterial.Grip);
		Add(parts, "DaggerGuard", MeshBuilder.Box2D(-0.135f, 0.225f, 0.135f, 0.275f, 0.085f, "Dagger Guard"), PartMaterial.Accent);
	}

	private static void BuildButterfly(KnifeDefinition definition, List<KnifePart> parts)
	{
		if (EmbeddedKnifeMesh.TryLoadButterfly(parts, out var metadata, out var error))
		{
			ValidateRigMetadata(definition, metadata);
			return;
		}
		MoreKnivesPlugin.Log.LogError("The professional Blender Butterfly V4 could not be loaded; using the emergency fallback. " + error);
		Vector2[] input = new Vector2[13]
		{
			new Vector2(-0.064f, 0.292f),
			new Vector2(0.064f, 0.292f),
			new Vector2(0.078f, 0.405f),
			new Vector2(0.076f, 0.61f),
			new Vector2(0.064f, 0.79f),
			new Vector2(0.042f, 0.95f),
			new Vector2(0.018f, 1.075f),
			new Vector2(-0.006f, 1.115f),
			new Vector2(-0.03f, 1.08f),
			new Vector2(-0.052f, 0.96f),
			new Vector2(-0.072f, 0.78f),
			new Vector2(-0.084f, 0.58f),
			new Vector2(-0.081f, 0.405f)
		};
		Vector2[] input2 = new Vector2[7]
		{
			new Vector2(-0.02f, 0.375f),
			new Vector2(0.026f, 0.385f),
			new Vector2(0.024f, 0.63f),
			new Vector2(0.012f, 0.82f),
			new Vector2(-0.002f, 0.96f),
			new Vector2(-0.016f, 0.82f),
			new Vector2(-0.026f, 0.62f)
		};
		Vector2[] centerLine = new Vector2[5]
		{
			new Vector2(-0.058f, 0.325f),
			new Vector2(-0.067f, 0.47f),
			new Vector2(-0.057f, 0.68f),
			new Vector2(-0.039f, 0.86f),
			new Vector2(-0.02f, 1.015f)
		};
		Vector2[] input3 = new Vector2[8]
		{
			new Vector2(-0.145f, -0.075f),
			new Vector2(-0.024f, -0.075f),
			new Vector2(-0.017f, 0.16f),
			new Vector2(-0.022f, 0.255f),
			new Vector2(-0.037f, 0.305f),
			new Vector2(-0.127f, 0.305f),
			new Vector2(-0.143f, 0.255f),
			new Vector2(-0.151f, 0.14f)
		};
		Vector2[] input4 = new Vector2[8]
		{
			new Vector2(0.024f, -0.075f),
			new Vector2(0.145f, -0.075f),
			new Vector2(0.151f, 0.14f),
			new Vector2(0.143f, 0.255f),
			new Vector2(0.127f, 0.305f),
			new Vector2(0.037f, 0.305f),
			new Vector2(0.022f, 0.255f),
			new Vector2(0.017f, 0.16f)
		};
		Vector2[] input5 = new Vector2[6]
		{
			new Vector2(-0.126f, -0.035f),
			new Vector2(-0.043f, -0.035f),
			new Vector2(-0.037f, 0.18f),
			new Vector2(-0.047f, 0.267f),
			new Vector2(-0.117f, 0.267f),
			new Vector2(-0.131f, 0.18f)
		};
		Vector2[] input6 = new Vector2[6]
		{
			new Vector2(0.043f, -0.035f),
			new Vector2(0.126f, -0.035f),
			new Vector2(0.131f, 0.18f),
			new Vector2(0.117f, 0.267f),
			new Vector2(0.047f, 0.267f),
			new Vector2(0.037f, 0.18f)
		};
		Vector3 vector = new Vector3(0f, 0.3f, 0f);
		AddGrouped(parts, "ButterflyBlade", MeshBuilder.ExtrudePolygon(input, 0.05f, "Butterfly Blade"), PartMaterial.Blade, Vector3.zero, "ButterflyBlade", vector);
		AddGrouped(parts, "ButterflyBladeFuller", MeshBuilder.ExtrudePolygon(input2, 0.058f, "Butterfly Fuller"), PartMaterial.Accent, new Vector3(0f, 0f, 0.032f), "ButterflyBlade", vector);
		AddGrouped(parts, "ButterflyBladeEdge", MeshBuilder.Ribbon(centerLine, 0.012f, 0.012f, "Butterfly Cutting Edge"), PartMaterial.Edge, new Vector3(0f, 0f, 0.037f), "ButterflyBlade", vector);
		AddGrouped(parts, "ButterflyTang", MeshBuilder.ExtrudePolygon(new Vector2[4]
		{
			new Vector2(-0.088f, 0.275f),
			new Vector2(0.088f, 0.275f),
			new Vector2(0.075f, 0.342f),
			new Vector2(-0.075f, 0.342f)
		}, 0.068f, "Butterfly Tang"), PartMaterial.Accent, Vector3.zero, "ButterflyBlade", vector);
		AddGrouped(parts, "ButterflyHinge", MeshBuilder.Torus(0.072f, 0.016f, 28, 9, "Butterfly Hinge"), PartMaterial.Accent, vector + new Vector3(0f, 0f, 0.038f), "ButterflyBlade", vector);
		AddGrouped(parts, "ButterflyHingeBolt", MeshBuilder.Cylinder(0.028f, 0.018f, 22, "Butterfly Hinge Bolt"), PartMaterial.Edge, vector + new Vector3(0f, 0f, 0.058f), "ButterflyBlade", vector);
		AddGrouped(parts, "ButterflyHandleLeftBody", MeshBuilder.ExtrudePolygon(input3, 0.078f, "Butterfly Left Handle"), PartMaterial.Grip, Vector3.zero, "ButterflyHandleLeft", vector);
		AddGrouped(parts, "ButterflyHandleLeftLiner", MeshBuilder.ExtrudePolygon(new Vector2[6]
		{
			new Vector2(-0.137f, -0.05f),
			new Vector2(-0.033f, -0.05f),
			new Vector2(-0.028f, 0.17f),
			new Vector2(-0.04f, 0.283f),
			new Vector2(-0.121f, 0.283f),
			new Vector2(-0.137f, 0.18f)
		}, 0.01f, "Butterfly Left Liner"), PartMaterial.Accent, new Vector3(0f, 0f, 0.045f), "ButterflyHandleLeft", vector);
		AddGrouped(parts, "ButterflyHandleLeftScale", MeshBuilder.ExtrudePolygon(input5, 0.016f, "Butterfly Left Scale"), PartMaterial.Grip, new Vector3(0f, 0f, 0.055f), "ButterflyHandleLeft", vector);
		AddGrouped(parts, "ButterflyHandleLeftInset", MeshBuilder.Box2D(-0.116f, 0.025f, -0.052f, 0.225f, 0.012f, "Butterfly Left Channel"), PartMaterial.Accent, new Vector3(0f, 0f, 0.067f), "ButterflyHandleLeft", vector);
		AddGrouped(parts, "ButterflyHandleRightBody", MeshBuilder.ExtrudePolygon(input4, 0.078f, "Butterfly Right Handle"), PartMaterial.Grip, Vector3.zero, "ButterflyHandleRight", vector);
		AddGrouped(parts, "ButterflyHandleRightLiner", MeshBuilder.ExtrudePolygon(new Vector2[6]
		{
			new Vector2(0.033f, -0.05f),
			new Vector2(0.137f, -0.05f),
			new Vector2(0.137f, 0.18f),
			new Vector2(0.121f, 0.283f),
			new Vector2(0.04f, 0.283f),
			new Vector2(0.028f, 0.17f)
		}, 0.01f, "Butterfly Right Liner"), PartMaterial.Accent, new Vector3(0f, 0f, 0.045f), "ButterflyHandleRight", vector);
		AddGrouped(parts, "ButterflyHandleRightScale", MeshBuilder.ExtrudePolygon(input6, 0.016f, "Butterfly Right Scale"), PartMaterial.Grip, new Vector3(0f, 0f, 0.055f), "ButterflyHandleRight", vector);
		AddGrouped(parts, "ButterflyHandleRightInset", MeshBuilder.Box2D(0.052f, 0.025f, 0.116f, 0.225f, 0.012f, "Butterfly Right Channel"), PartMaterial.Accent, new Vector3(0f, 0f, 0.067f), "ButterflyHandleRight", vector);
		AddButterflyFasteners(parts, "ButterflyHandleLeft", -1f, vector);
		AddButterflyFasteners(parts, "ButterflyHandleRight", 1f, vector);
		AddGrouped(parts, "ButterflyLatch", MeshBuilder.ExtrudePolygon(new Vector2[4]
		{
			new Vector2(0.045f, -0.08f),
			new Vector2(0.112f, -0.08f),
			new Vector2(0.108f, -0.02f),
			new Vector2(0.05f, -0.02f)
		}, 0.066f, "Butterfly Latch"), PartMaterial.Accent, Vector3.zero, "ButterflyHandleRight", vector);
		AddGrouped(parts, "ButterflyLatchPin", MeshBuilder.Cylinder(0.011f, 0.014f, 16, "Butterfly Latch Pin"), PartMaterial.Edge, new Vector3(0.08f, -0.05f, 0.052f), "ButterflyHandleRight", vector);
	}

	private static void AddButterflyFasteners(List<KnifePart> parts, string group, float side, Vector3 pivot)
	{
		AddGrouped(parts, group + "PivotBolt", MeshBuilder.Cylinder(0.024f, 0.018f, 20, group + " Pivot Bolt"), PartMaterial.Edge, new Vector3(side * 0.07f, 0.27f, 0.06f), group, pivot);
		AddGrouped(parts, group + "PivotRing", MeshBuilder.Torus(0.025f, 0.006f, 20, 7, group + " Pivot Ring"), PartMaterial.Accent, new Vector3(side * 0.07f, 0.27f, 0.073f), group, pivot);
		AddGrouped(parts, group + "StopPin", MeshBuilder.Cylinder(0.012f, 0.014f, 16, group + " Stop Pin"), PartMaterial.Edge, new Vector3(side * 0.08f, 0.01f, 0.061f), group, pivot);
		AddGrouped(parts, group + "LatchPin", MeshBuilder.Cylinder(0.01f, 0.012f, 16, group + " Latch Pin"), PartMaterial.Edge, new Vector3(side * 0.078f, -0.05f, 0.06f), group, pivot);
		for (int i = 0; i < 7; i++)
		{
			float num = 0.025f + (float)i * 0.034f;
			AddGrouped(parts, group + "Jimp" + i, MeshBuilder.Box2D((side < 0f) ? (-0.134f) : 0.062f, num, (side < 0f) ? (-0.112f) : 0.134f, num + 0.012f, 0.014f, group + " Jimping"), PartMaterial.Accent, new Vector3(0f, 0f, 0.07f), group, pivot);
		}
	}

	private static void BuildSkeleton(KnifeDefinition definition, List<KnifePart> parts)
	{
		Vector2[] input = BladePolygon(KnifeShape.Skeleton, definition.BladeWidth, definition.LengthScale);
		Add(parts, "SkeletonBlade", MeshBuilder.ExtrudePolygon(input, 0.035f, "Skeleton Blade"), PartMaterial.Blade);
		Add(parts, "SkeletonRailLeft", MeshBuilder.Box2D(-0.075f, 0.02f, -0.045f, 0.31f, 0.06f, "Skeleton Rail"), PartMaterial.Grip);
		Add(parts, "SkeletonRailRight", MeshBuilder.Box2D(0.045f, 0.02f, 0.075f, 0.31f, 0.06f, "Skeleton Rail"), PartMaterial.Grip);
		for (int i = 0; i < 3; i++)
		{
			float num = 0.08f + (float)i * 0.085f;
			Add(parts, "SkeletonRung" + i, MeshBuilder.Box2D(-0.065f, num, 0.065f, num + 0.022f, 0.058f, "Skeleton Rung"), PartMaterial.Accent);
		}
		Add(parts, "SkeletonRing", MeshBuilder.Torus(0.075f, 0.018f, 18, 6, "Skeleton Ring"), PartMaterial.Accent, new Vector3(0f, 0.025f, 0f));
		Add(parts, "SkeletonGuard", MeshBuilder.Box2D(-0.115f, 0.285f, 0.115f, 0.335f, 0.07f, "Skeleton Guard"), PartMaterial.Accent);
	}

	private static Vector2[] BladePolygon(KnifeShape shape, float width, float tip)
	{
		switch (shape)
		{
		case KnifeShape.M9Bayonet:
			return new Vector2[6]
			{
				new Vector2((0f - width) * 0.48f, 0.31f),
				new Vector2(width * 0.48f, 0.31f),
				new Vector2(width * 0.43f, tip * 0.72f),
				new Vector2(width * 0.18f, tip * 0.91f),
				new Vector2((0f - width) * 0.08f, tip),
				new Vector2((0f - width) * 0.4f, tip * 0.84f)
			};
		case KnifeShape.Flip:
		case KnifeShape.Navaja:
			return new Vector2[5]
			{
				new Vector2((0f - width) * 0.45f, 0.3f),
				new Vector2(width * 0.45f, 0.3f),
				new Vector2(width * 0.4f, tip * 0.72f),
				new Vector2(0f, tip),
				new Vector2((0f - width) * 0.3f, tip * 0.82f)
			};
		case KnifeShape.Gut:
		case KnifeShape.Falchion:
			return new Vector2[6]
			{
				new Vector2((0f - width) * 0.5f, 0.3f),
				new Vector2(width * 0.5f, 0.3f),
				new Vector2(width * 0.52f, tip * 0.62f),
				new Vector2(width * 0.3f, tip * 0.88f),
				new Vector2((0f - width) * 0.08f, tip),
				new Vector2((0f - width) * 0.46f, tip * 0.76f)
			};
		case KnifeShape.Huntsman:
		case KnifeShape.Bowie:
			return new Vector2[6]
			{
				new Vector2((0f - width) * 0.52f, 0.3f),
				new Vector2(width * 0.52f, 0.3f),
				new Vector2(width * 0.48f, tip * 0.7f),
				new Vector2(width * 0.14f, tip * 0.88f),
				new Vector2((0f - width) * 0.16f, tip),
				new Vector2((0f - width) * 0.5f, tip * 0.82f)
			};
		case KnifeShape.Stiletto:
			return new Vector2[4]
			{
				new Vector2((0f - width) * 0.48f, 0.3f),
				new Vector2(0f, tip),
				new Vector2(width * 0.48f, 0.3f),
				new Vector2(0f, 0.36f)
			};
		case KnifeShape.Ursus:
		case KnifeShape.Survival:
		case KnifeShape.Nomad:
			return new Vector2[5]
			{
				new Vector2((0f - width) * 0.5f, 0.3f),
				new Vector2(width * 0.5f, 0.3f),
				new Vector2(width * 0.38f, tip * 0.78f),
				new Vector2(0f, tip),
				new Vector2((0f - width) * 0.42f, tip * 0.88f)
			};
		default:
			return new Vector2[5]
			{
				new Vector2((0f - width) * 0.46f, 0.3f),
				new Vector2(width * 0.46f, 0.3f),
				new Vector2(width * 0.37f, tip * 0.79f),
				new Vector2(0f, tip),
				new Vector2((0f - width) * 0.34f, tip * 0.86f)
			};
		}
	}

	private static void Add(List<KnifePart> parts, string name, Mesh mesh, PartMaterial material)
	{
		Add(parts, name, mesh, material, Vector3.zero);
	}

	private static void Add(List<KnifePart> parts, string name, Mesh mesh, PartMaterial material, Vector3 position)
	{
		parts.Add(new KnifePart
		{
			Name = name,
			Mesh = mesh,
			Material = material,
			Position = position
		});
	}

	private static void AddGrouped(List<KnifePart> parts, string name, Mesh mesh, PartMaterial material, Vector3 position, string group, Vector3 pivot)
	{
		parts.Add(new KnifePart
		{
			Name = name,
			Mesh = mesh,
			Material = material,
			Position = position,
			AnimationGroup = group,
			GroupPivot = pivot
		});
	}

	private static Mesh CombineForInventory(KnifeDefinition definition, List<KnifePart> parts)
	{
		CombineInstance[] array = new CombineInstance[parts.Count];
		Matrix4x4 matrix4x = Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f));
		Vector3 vector = ((definition.Rig == null) ? Vector3.zero : (-definition.Rig.Model.GripSocketPosition));
		for (int i = 0; i < parts.Count; i++)
		{
			KnifePart knifePart = parts[i];
			array[i] = new CombineInstance
			{
				mesh = knifePart.Mesh,
				transform = matrix4x * Matrix4x4.TRS(knifePart.Position + vector, knifePart.Rotation, knifePart.Scale)
			};
		}
		Mesh mesh = new Mesh();
		mesh.name = "MoreKnives_" + definition.DisplayName.Replace(" ", string.Empty);
		mesh.hideFlags = HideFlags.DontSave;
		mesh.indexFormat = IndexFormat.UInt32;
		mesh.CombineMeshes(array, mergeSubMeshes: true, useMatrices: true, hasLightmapData: false);
		mesh.RecalculateBounds();
		return mesh;
	}

	private static void ValidateRigMetadata(KnifeDefinition definition, KnifeMeshRigMetadata metadata)
	{
		if (definition != null && definition.Rig != null && metadata != null)
		{
			float num = Vector3.Distance(definition.Rig.Model.GripSocketPosition, metadata.GripSocketPosition);
			float num2 = Mathf.Abs(definition.Rig.Model.IntendedScale - metadata.IntendedScale);
			float num3 = ((metadata.MechanicalPivots == null) ? float.PositiveInfinity : Mathf.Max(Vector3.Distance(definition.Rig.Model.MechanicalPivots.Bite, metadata.MechanicalPivots.Bite), Mathf.Max(Vector3.Distance(definition.Rig.Model.MechanicalPivots.Blade, metadata.MechanicalPivots.Blade), Vector3.Distance(definition.Rig.Model.MechanicalPivots.Safe, metadata.MechanicalPivots.Safe))));
			if (num > 0.0001f || num2 > 0.0001f || num3 > 0.0001f)
			{
				MoreKnivesPlugin.Log.LogWarning("Butterfly MKBF rig metadata differs from the definition: socket=" + num.ToString("F6") + " scale=" + num2.ToString("F6") + " pivots=" + num3.ToString("F6"));
			}
		}
	}

	private static Material GetMaterial(KnifeAssetSet assets, PartMaterial partMaterial)
	{
		return partMaterial switch
		{
			PartMaterial.Grip => assets.GripMaterial, 
			PartMaterial.Edge => assets.EdgeMaterial, 
			PartMaterial.Accent => assets.AccentMaterial, 
			PartMaterial.Dark => assets.DarkMaterial, 
			_ => assets.BladeMaterial, 
		};
	}

	private static Material CreateMaterial(string name, Color color, float metallic, float smoothness, bool createNormalMap = true)
	{
		Shader shader = Shader.Find("Universal Render Pipeline/Lit");
		if (!shader)
		{
			shader = Shader.Find("Standard");
		}
		Material material = new Material(shader);
		material.name = "MoreKnives " + name;
		material.hideFlags = HideFlags.DontSave;
		if (material.HasProperty("_BaseColor"))
		{
			material.SetColor("_BaseColor", color);
		}
		if (material.HasProperty("_Color"))
		{
			material.SetColor("_Color", color);
		}
		if (material.HasProperty("_Metallic"))
		{
			material.SetFloat("_Metallic", metallic);
		}
		if (material.HasProperty("_Smoothness"))
		{
			material.SetFloat("_Smoothness", smoothness);
		}
		if (material.HasProperty("_Glossiness"))
		{
			material.SetFloat("_Glossiness", smoothness);
		}
		if (material.HasProperty("_ClearCoatMask"))
		{
			material.SetFloat("_ClearCoatMask", (metallic > 0.7f) ? 0.72f : 0.18f);
			material.SetFloat("_ClearCoatSmoothness", Mathf.Clamp01(smoothness + 0.08f));
			material.EnableKeyword("_CLEARCOAT");
		}
		Texture2D value = CreateSurfaceTexture(name, metallic > 0.5f);
		if (material.HasProperty("_BaseMap"))
		{
			material.SetTexture("_BaseMap", value);
		}
		if (material.HasProperty("_MainTex"))
		{
			material.SetTexture("_MainTex", value);
		}
		if (createNormalMap && material.HasProperty("_BumpMap"))
		{
			material.SetTexture("_BumpMap", CreateNormalTexture(name, metallic > 0.5f));
			material.EnableKeyword("_NORMALMAP");
		}
		return material;
	}

	private static Texture2D CreateSurfaceTexture(string name, bool metal)
	{
		Texture2D texture2D = new Texture2D(128, 128, TextureFormat.RGBA32, mipChain: false);
		texture2D.name = "MoreKnives Surface " + name;
		texture2D.wrapMode = TextureWrapMode.Repeat;
		texture2D.filterMode = FilterMode.Bilinear;
		Color32[] array = new Color32[16384];
		int hashCode = name.GetHashCode();
		for (int i = 0; i < 128; i++)
		{
			for (int j = 0; j < 128; j++)
			{
				float num = Mathf.Sin((float)j * 0.73f + (float)i * 0.17f + (float)hashCode * 0.001f) * 0.035f;
				float num2 = Mathf.Sin((float)j * 4.7f + (float)i * 3.1f + (float)hashCode * 0.0003f) * (metal ? 0.018f : 0.045f);
				float num3 = Mathf.Clamp01(1f + num + num2);
				if (!metal)
				{
					num3 = Mathf.Lerp(num3, 0.86f, 0.22f);
				}
				array[i * 128 + j] = new Color(num3, num3, num3, 1f);
			}
		}
		texture2D.SetPixels32(array);
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		return texture2D;
	}

	private static Texture2D CreateNormalTexture(string name, bool metal)
	{
		Texture2D texture2D = new Texture2D(128, 128, TextureFormat.RGBA32, mipChain: false);
		texture2D.name = "MoreKnives Normal " + name;
		texture2D.wrapMode = TextureWrapMode.Repeat;
		texture2D.filterMode = FilterMode.Bilinear;
		Color32[] array = new Color32[16384];
		int hashCode = name.GetHashCode();
		for (int i = 0; i < 128; i++)
		{
			for (int j = 0; j < 128; j++)
			{
				float num = Mathf.Sin((float)j * 0.63f + (float)i * 0.29f + (float)hashCode * 0.0011f);
				float num2 = Mathf.Sin((float)j * 5.1f + (float)i * 3.7f + (float)hashCode * 0.00017f);
				float num3 = (metal ? 0.018f : 0.03f) * num + (metal ? 0.008f : 0.012f) * num2;
				array[i * 128 + j] = new Color(0.5f + num3, 0.5f - num3, 1f, 1f);
			}
		}
		texture2D.SetPixels32(array);
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		return texture2D;
	}

	private static void SetLayerRecursively(GameObject gameObject, int layer)
	{
		gameObject.layer = layer;
		foreach (Transform item in gameObject.transform)
		{
			SetLayerRecursively(item.gameObject, layer);
		}
	}
}

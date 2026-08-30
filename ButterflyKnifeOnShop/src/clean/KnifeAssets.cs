using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HowToFish.MoreKnives
{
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

    internal sealed class KnifeWorldRig
    {
        public Transform AttachmentRoot;
        public Transform GripPose;
        public Transform InspectRoot;
        public GameObject ModelRoot;
    }

    internal static class KnifeAssets
    {
        private static readonly Dictionary<byte, KnifeAssetSet> Cache = new Dictionary<byte, KnifeAssetSet>();

        public static void WarmUp(KnifeDefinition definition)
        {
            if (definition != null && !definition.UsesVanillaModel)
            {
                if (definition.Shape == KnifeShape.Butterfly)
                {
                    List<KnifePart> validatedParts = new List<KnifePart>();
                    KnifeMeshRigMetadata metadata;
                    string error;
                    if (!EmbeddedKnifeMesh.TryLoadButterfly(validatedParts, out metadata, out error))
                        throw new InvalidOperationException("Accepted Butterfly V4 payload failed validation; refusing procedural fallback: " + error);
                    ValidateRigMetadata(definition, metadata);
                    foreach (KnifePart part in validatedParts) if (part.Mesh) UnityEngine.Object.Destroy(part.Mesh);
                }
                Get(definition);
            }
        }

        public static KnifeAssetSet Get(KnifeDefinition definition)
        {
            KnifeAssetSet assets;
            if (Cache.TryGetValue(definition.VariantCode, out assets))
            {
                return assets;
            }

            assets = Build(definition);
            Cache.Add(definition.VariantCode, assets);
            return assets;
        }

        public static GameObject CreateWorldModel(KnifeDefinition definition, Transform parent, string suffix)
        {
            KnifeAssetSet assets = Get(definition);
            GameObject root = new GameObject("MoreKnivesModel_" + definition.VariantCode + suffix);
            root.hideFlags = HideFlags.DontSave;
            root.transform.SetParent(parent, false);

            Dictionary<string, Transform> animationGroups = CreateAnimationGroups(definition, assets.Parts, root.transform, suffix);

            foreach (KnifePart part in assets.Parts)
            {
                Transform partParent = root.transform;
                Vector3 partPosition = part.Position;
                if (!string.IsNullOrEmpty(part.AnimationGroup))
                {
                    Transform group;
                    if (!animationGroups.TryGetValue(part.AnimationGroup, out group))
                    {
                        GameObject groupObject = new GameObject(part.AnimationGroup + suffix);
                        groupObject.hideFlags = HideFlags.DontSave;
                        groupObject.transform.SetParent(root.transform, false);
                        groupObject.transform.localPosition = part.GroupPivot;
                        group = groupObject.transform;
                        animationGroups.Add(part.AnimationGroup, group);
                    }
                    partParent = group;
                    partPosition -= part.GroupPivot;
                }

                GameObject child = new GameObject(part.Name + suffix);
                child.hideFlags = HideFlags.DontSave;
                child.transform.SetParent(partParent, false);
                child.transform.localPosition = partPosition;
                child.transform.localRotation = part.Rotation;
                child.transform.localScale = part.Scale;

                MeshFilter filter = child.AddComponent<MeshFilter>();
                filter.sharedMesh = part.Mesh;
                MeshRenderer renderer = child.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = GetMaterial(assets, part.Material);
            }

            SetLayerRecursively(root, parent.gameObject.layer);
            if (definition.Rig != null)
            {
                // Standalone shop previews retain the old presentation origin.
                // Attached runtime models reset this immediately and use GripPose.
                root.transform.localPosition = -definition.Rig.Model.GripSocketPosition;
            }
            return root;
        }

        /// <summary>
        /// Constructs the one sanctioned bridge from a game-owned Knife bone to
        /// a custom mesh.  Only GripPose contains a hand-rig calibration; model
        /// basis/scale stay on ButterflyRoot and InspectRoot is native-idle.
        /// </summary>
        public static KnifeWorldRig CreateAttachmentRig(KnifeDefinition definition, Transform knifeBone, string suffix)
        {
            if (definition == null || definition.Rig == null || !knifeBone)
            {
                return null;
            }

            GameObject attachmentObject = new GameObject("MoreKnivesAttachmentRoot");
            attachmentObject.hideFlags = HideFlags.DontSave;
            attachmentObject.transform.SetParent(knifeBone, false);
            attachmentObject.transform.localPosition = Vector3.zero;
            attachmentObject.transform.localRotation = Quaternion.identity;
            attachmentObject.transform.localScale = Vector3.one;

            GameObject gripObject = new GameObject("GripPose_" + definition.Shape);
            gripObject.hideFlags = HideFlags.DontSave;
            gripObject.transform.SetParent(attachmentObject.transform, false);
            ApplyGripPose(gripObject.transform, definition.Rig.RuntimeGripPose);

            GameObject inspectObject = new GameObject("InspectRoot");
            inspectObject.hideFlags = HideFlags.DontSave;
            inspectObject.transform.SetParent(gripObject.transform, false);
            inspectObject.transform.localPosition = Vector3.zero;
            inspectObject.transform.localRotation = Quaternion.identity;
            inspectObject.transform.localScale = Vector3.one;

            GameObject model = CreateWorldModel(definition, inspectObject.transform, suffix);
            model.name = definition.Shape == KnifeShape.Butterfly ? "ButterflyRoot" : model.name;
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(definition.Rig.Model.CanonicalBasisEuler);
            model.transform.localScale = Vector3.one * definition.Rig.Model.IntendedScale;
            return new KnifeWorldRig
            {
                AttachmentRoot = attachmentObject.transform,
                GripPose = gripObject.transform,
                InspectRoot = inspectObject.transform,
                ModelRoot = model
            };
        }

        public static void ApplyGripPose(Transform target, GripPoseDefinition pose)
        {
            if (!target || pose == null)
            {
                return;
            }
            target.localPosition = pose.Position;
            target.localRotation = Quaternion.Euler(pose.Euler);
            target.localScale = Vector3.one * pose.Scale;
        }

        public static bool ValidateCompatibilityMatrix(KnifeDefinition definition, out float maximumError)
        {
            maximumError = float.PositiveInfinity;
            if (definition == null || definition.Rig == null || definition.Rig.CompatibilityGripPose == null)
            {
                return false;
            }

            KnifeModelRigDefinition model = definition.Rig.Model;
            GripPoseDefinition compatibility = definition.Rig.CompatibilityGripPose;
            Matrix4x4 refactored = Matrix4x4.TRS(compatibility.Position,
                Quaternion.Euler(compatibility.Euler), Vector3.one * compatibility.Scale) *
                Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(model.CanonicalBasisEuler),
                    Vector3.one * model.IntendedScale);
            Matrix4x4 legacy = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(model.CanonicalBasisEuler),
                Vector3.one * model.IntendedScale) * Matrix4x4.Translate(-model.GripSocketPosition);
            maximumError = 0f;
            for (int row = 0; row < 4; row++)
            {
                for (int column = 0; column < 4; column++)
                {
                    maximumError = Mathf.Max(maximumError, Mathf.Abs(refactored[row, column] - legacy[row, column]));
                }
            }
            return maximumError < 0.00001f;
        }

        private static Dictionary<string, Transform> CreateAnimationGroups(
            KnifeDefinition definition,
            List<KnifePart> parts,
            Transform root,
            string suffix)
        {
            Dictionary<string, Transform> groups = new Dictionary<string, Transform>();
            if (definition.Shape != KnifeShape.Butterfly)
            {
                return groups;
            }

            Vector3 bladePivot;
            Vector3 safePivot;
            Vector3 bitePivot;
            if (!TryFindGroupPivot(parts, "ButterflyBlade", out bladePivot) ||
                !TryFindGroupPivot(parts, "ButterflyHandleSafe", out safePivot) ||
                !TryFindGroupPivot(parts, "ButterflyHandleBite", out bitePivot))
            {
                return groups;
            }

            // A real balisong is a two-joint chain.  The bite handle is fixed in
            // the palm, the blade turns around that pin, and the safe handle
            // turns around its second pin while inheriting the blade motion.
            // The old sibling layout made the parts intersect each other and
            // the hand even when each individual angle looked plausible.
            Transform bite = CreateGroup(root, "BiteHandlePivot", bitePivot);
            Transform blade = CreateGroup(root, "BladePivot", bladePivot);
            Transform safe = CreateGroup(blade, "SafeHandlePivot", safePivot - bladePivot);
            groups.Add("ButterflyHandleBite", bite);
            groups.Add("ButterflyBlade", blade);
            groups.Add("ButterflyHandleSafe", safe);
            return groups;
        }

        private static Transform CreateGroup(Transform parent, string name, Vector3 localPosition)
        {
            GameObject groupObject = new GameObject(name);
            groupObject.hideFlags = HideFlags.DontSave;
            groupObject.transform.SetParent(parent, false);
            groupObject.transform.localPosition = localPosition;
            return groupObject.transform;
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
            KnifeAssetSet assets = new KnifeAssetSet();
            bool precisionButterfly = definition.Shape == KnifeShape.Butterfly;
            assets.BladeMaterial = CreateMaterial(definition.DisplayName + " Blade", definition.BladeColor,
                precisionButterfly ? 0.94f : 0.88f, precisionButterfly ? 0.86f : 0.76f, !precisionButterfly);
            assets.EdgeMaterial = CreateMaterial(definition.DisplayName + " Edge", Color.Lerp(definition.BladeColor, Color.white, 0.46f), 0.98f, 0.94f, !precisionButterfly);
            assets.GripMaterial = CreateMaterial(definition.DisplayName + " Grip", definition.GripColor,
                precisionButterfly ? 0.90f : 0.08f, precisionButterfly ? 0.78f : 0.28f, !precisionButterfly);
            assets.AccentMaterial = CreateMaterial(definition.DisplayName + " Accent", definition.AccentColor,
                precisionButterfly ? 0.76f : 0.68f, precisionButterfly ? 0.82f : 0.58f, !precisionButterfly);
            assets.DarkMaterial = CreateMaterial(definition.DisplayName + " Dark Detail",
                Color.Lerp(definition.GripColor, Color.black, 0.82f), 0.72f, 0.38f, !precisionButterfly);

            BuildParts(definition, assets.Parts);
            assets.InventoryMesh = CombineForInventory(definition, assets.Parts);
            return assets;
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

            float width = definition.BladeWidth;
            float tip = definition.LengthScale;
            Vector2[] blade = BladePolygon(definition.Shape, width, tip);
            Add(parts, "Blade", MeshBuilder.ExtrudePolygon(blade, 0.035f, definition.DisplayName + " Blade"), PartMaterial.Blade);

            float gripWidth = Mathf.Clamp(width * 0.78f, 0.105f, 0.17f);
            if (definition.Shape == KnifeShape.Paracord)
            {
                Add(parts, "ParacordCore", MeshBuilder.Box2D(-gripWidth * 0.34f, 0.0f, gripWidth * 0.34f, 0.32f, 0.065f, "Paracord Core"), PartMaterial.Grip);
                for (int index = 0; index < 5; index++)
                {
                    float y = 0.025f + index * 0.058f;
                    Add(parts, "ParacordWrap" + index, MeshBuilder.Box2D(-gripWidth * 0.55f, y, gripWidth * 0.55f, y + 0.035f, 0.082f, "Paracord Wrap"), PartMaterial.Accent);
                }
            }
            else
            {
                Vector2[] grip =
                {
                    new Vector2(-gripWidth * 0.48f, 0.0f),
                    new Vector2(gripWidth * 0.48f, 0.0f),
                    new Vector2(gripWidth * 0.56f, 0.06f),
                    new Vector2(gripWidth * 0.48f, 0.31f),
                    new Vector2(-gripWidth * 0.48f, 0.31f),
                    new Vector2(-gripWidth * 0.56f, 0.06f)
                };
                Add(parts, "Grip", MeshBuilder.ExtrudePolygon(grip, 0.075f, definition.DisplayName + " Grip"), PartMaterial.Grip);
            }

            AddHandleHardware(definition, parts, gripWidth);

            Add(parts, "Guard", MeshBuilder.Box2D(-width * 0.66f, 0.285f, width * 0.66f, 0.335f, 0.075f, "Guard"), PartMaterial.Accent);
            Add(parts, "Pommel", MeshBuilder.Box2D(-gripWidth * 0.58f, -0.018f, gripWidth * 0.58f, 0.035f, 0.08f, "Pommel"), PartMaterial.Accent);
            if (definition.Shape == KnifeShape.Bayonet || definition.Shape == KnifeShape.M9Bayonet)
            {
                Add(parts, "GuardRing", MeshBuilder.Torus(0.085f, 0.014f, 22, 7, "Guard Ring"), PartMaterial.Edge, new Vector3(width * 0.78f, 0.31f, 0.025f));
            }

            if (definition.Shape == KnifeShape.Gut)
            {
                Vector2[] hook =
                {
                    new Vector2(-0.02f, 0.61f),
                    new Vector2(width * 0.73f, 0.69f),
                    new Vector2(width * 0.54f, 0.79f)
                };
                Add(parts, "GutHook", MeshBuilder.ExtrudePolygon(hook, 0.04f, "Gut Hook"), PartMaterial.Accent);
            }
            else if (definition.Shape == KnifeShape.M9Bayonet || definition.Shape == KnifeShape.Survival)
            {
                for (int tooth = 0; tooth < 5; tooth++)
                {
                    float y = 0.47f + tooth * 0.07f;
                    Vector2[] serration =
                    {
                        new Vector2(-width * 0.50f, y),
                        new Vector2(-width * 0.76f, y + 0.035f),
                        new Vector2(-width * 0.48f, y + 0.065f)
                    };
                    Add(parts, "Serration" + tooth, MeshBuilder.ExtrudePolygon(serration, 0.04f, "Serration"), PartMaterial.Accent);
                }
            }
            else if (definition.Shape == KnifeShape.Stiletto)
            {
                Add(parts, "CenterRidge", MeshBuilder.Box2D(-0.012f, 0.31f, 0.012f, tip * 0.92f, 0.052f, "Stiletto Ridge"), PartMaterial.Accent);
            }
            else if (definition.Shape == KnifeShape.Nomad || definition.Shape == KnifeShape.Huntsman)
            {
                Add(parts, "Fuller", MeshBuilder.Box2D(-width * 0.18f, 0.42f, width * 0.18f, tip * 0.82f, 0.043f, "Blade Fuller"), PartMaterial.Accent);
            }

            if (definition.Shape != KnifeShape.Stiletto)
            {
                AddBladeFaceDetail(definition, parts, width, tip);
            }
        }

        private static void AddHandleHardware(KnifeDefinition definition, List<KnifePart> parts, float gripWidth)
        {
            float pinX = Mathf.Max(0.022f, gripWidth * 0.30f);
            Add(parts, "HandlePanel", MeshBuilder.Box2D(-gripWidth * 0.34f, 0.055f, gripWidth * 0.34f, 0.265f, 0.082f, "Handle Panel"), PartMaterial.Accent, new Vector3(0f, 0f, 0.040f));
            Add(parts, "HandlePinTop", MeshBuilder.Torus(0.014f, 0.005f, 14, 6, "Handle Pin"), PartMaterial.Edge, new Vector3(pinX, 0.245f, 0.048f));
            Add(parts, "HandlePinBottom", MeshBuilder.Torus(0.014f, 0.005f, 14, 6, "Handle Pin"), PartMaterial.Edge, new Vector3(-pinX, 0.065f, 0.048f));
            for (int ridge = 0; ridge < 6; ridge++)
            {
                float y = 0.065f + ridge * 0.036f;
                Add(parts, "GripRidge" + ridge, MeshBuilder.Box2D(-gripWidth * 0.47f, y, gripWidth * 0.47f, y + 0.013f, 0.088f, "Grip Ridge"), PartMaterial.Accent, new Vector3(0f, 0f, 0.043f));
            }
            if (definition.Shape == KnifeShape.Bowie || definition.Shape == KnifeShape.Huntsman || definition.Shape == KnifeShape.Classic)
            {
                Add(parts, "HandleGroove", MeshBuilder.Box2D(-gripWidth * 0.38f, 0.11f, gripWidth * 0.38f, 0.132f, 0.086f, "Handle Groove"), PartMaterial.Grip, new Vector3(0f, 0f, 0.044f));
            }
        }

        private static void AddBladeFaceDetail(KnifeDefinition definition, List<KnifePart> parts, float width, float tip)
        {
            Vector2[] fuller =
            {
                new Vector2(-width * 0.10f, 0.39f),
                new Vector2(width * 0.10f, 0.39f),
                new Vector2(width * 0.065f, tip * 0.79f),
                new Vector2(0f, tip * 0.91f),
                new Vector2(-width * 0.065f, tip * 0.79f)
            };
            Add(parts, "BladeFaceGroove", MeshBuilder.ExtrudePolygon(fuller, 0.010f, "Blade Face Groove"), PartMaterial.Accent, new Vector3(0f, 0f, 0.021f));
            if (definition.Shape == KnifeShape.Bayonet || definition.Shape == KnifeShape.M9Bayonet)
            {
                Add(parts, "BladeLanyardHole", MeshBuilder.Torus(0.026f, 0.008f, 20, 7, "Blade Lanyard Hole"), PartMaterial.Edge, new Vector3(0f, tip * 0.64f, 0.026f));
            }
        }

        private static void BuildCurvedKnife(KnifeDefinition definition, List<KnifePart> parts)
        {
            if (definition.Shape == KnifeShape.Karambit)
            {
                BuildKarambit(parts);
                return;
            }

            Vector2[] centerLine;
            centerLine = new[]
            {
                new Vector2(0.0f, 0.29f),
                new Vector2(0.15f, 0.45f),
                new Vector2(0.23f, 0.64f),
                new Vector2(0.19f, 0.83f),
                new Vector2(0.05f, 1.00f),
                new Vector2(-0.10f, 1.06f)
            };

            Add(parts, "CurvedBlade", MeshBuilder.Ribbon(centerLine, definition.BladeWidth * 0.42f, 0.035f, definition.DisplayName + " Blade"), PartMaterial.Blade);
            Add(parts, "Grip", MeshBuilder.Box2D(-0.075f, 0.03f, 0.075f, 0.32f, 0.075f, "Curved Grip"), PartMaterial.Grip);
            Add(parts, "FingerRing", MeshBuilder.Torus(0.085f, 0.022f, 20, 7, "Finger Ring"), PartMaterial.Accent, new Vector3(0f, 0.02f, 0f));
            Add(parts, "Guard", MeshBuilder.Box2D(-0.105f, 0.285f, 0.105f, 0.335f, 0.075f, "Curved Guard"), PartMaterial.Accent);
        }

        private static void BuildKarambit(List<KnifePart> parts)
        {
            // Original karambit profile: a deep claw curve, raised spine,
            // hollow-ground fuller, and a real layered handle/ring assembly.
            // Everything is authored here; no CS/Valve mesh is redistributed.
            Vector2[] bladeLine =
            {
                new Vector2(0.00f, 0.30f),
                new Vector2(-0.055f, 0.40f),
                new Vector2(-0.135f, 0.52f),
                new Vector2(-0.245f, 0.64f),
                new Vector2(-0.385f, 0.73f),
                new Vector2(-0.535f, 0.77f),
                new Vector2(-0.675f, 0.74f),
                new Vector2(-0.785f, 0.67f),
                new Vector2(-0.865f, 0.56f),
                new Vector2(-0.915f, 0.44f)
            };
            Add(parts, "KarambitBlade", MeshBuilder.Ribbon(bladeLine, 0.118f, 0.052f, "Karambit Blade"), PartMaterial.Blade);

            Vector2[] spineLine =
            {
                new Vector2(-0.02f, 0.34f), new Vector2(-0.13f, 0.53f),
                new Vector2(-0.29f, 0.67f), new Vector2(-0.47f, 0.74f),
                new Vector2(-0.66f, 0.72f), new Vector2(-0.81f, 0.63f)
            };
            Add(parts, "KarambitSpineHighlight", MeshBuilder.Ribbon(spineLine, 0.014f, 0.010f, "Karambit Spine Highlight"),
                PartMaterial.Edge, new Vector3(0f, 0f, 0.033f));

            Vector2[] fullerLine =
            {
                new Vector2(-0.025f, 0.38f), new Vector2(-0.12f, 0.51f),
                new Vector2(-0.25f, 0.62f), new Vector2(-0.40f, 0.69f),
                new Vector2(-0.56f, 0.71f), new Vector2(-0.70f, 0.67f),
                new Vector2(-0.80f, 0.59f)
            };
            Add(parts, "KarambitFuller", MeshBuilder.Ribbon(fullerLine, 0.022f, 0.014f, "Karambit Fuller"), PartMaterial.Accent,
                new Vector3(0f, 0f, 0.034f));

            Vector2[] edgeLine =
            {
                new Vector2(-0.025f, 0.31f), new Vector2(-0.11f, 0.43f),
                new Vector2(-0.22f, 0.56f), new Vector2(-0.36f, 0.66f),
                new Vector2(-0.52f, 0.71f), new Vector2(-0.68f, 0.69f),
                new Vector2(-0.81f, 0.61f), new Vector2(-0.89f, 0.50f)
            };
            Add(parts, "KarambitCuttingEdge", MeshBuilder.Ribbon(edgeLine, 0.014f, 0.012f, "Karambit Cutting Edge"), PartMaterial.Edge,
                new Vector3(0f, 0f, 0.036f));

            Vector2[] grip =
            {
                new Vector2(-0.105f, 0.295f), new Vector2(0.105f, 0.295f),
                new Vector2(0.125f, 0.255f), new Vector2(0.104f, 0.205f),
                new Vector2(0.126f, 0.155f), new Vector2(0.106f, 0.105f),
                new Vector2(0.127f, 0.055f), new Vector2(0.105f, -0.005f),
                new Vector2(0.067f, -0.060f), new Vector2(-0.064f, -0.060f),
                new Vector2(-0.108f, -0.005f), new Vector2(-0.092f, 0.055f),
                new Vector2(-0.112f, 0.105f), new Vector2(-0.094f, 0.16f),
                new Vector2(-0.114f, 0.215f)
            };
            Add(parts, "KarambitGrip", MeshBuilder.ExtrudePolygon(grip, 0.086f, "Karambit Grip"), PartMaterial.Grip);

            Vector2[] scale =
            {
                new Vector2(-0.084f, 0.265f), new Vector2(0.084f, 0.265f),
                new Vector2(0.099f, 0.215f), new Vector2(0.081f, 0.165f),
                new Vector2(0.100f, 0.110f), new Vector2(0.080f, 0.055f),
                new Vector2(0.094f, 0.015f), new Vector2(0.046f, -0.027f),
                new Vector2(-0.046f, -0.027f), new Vector2(-0.082f, 0.020f),
                new Vector2(-0.075f, 0.075f), new Vector2(-0.086f, 0.130f),
                new Vector2(-0.073f, 0.200f)
            };
            Add(parts, "KarambitScale", MeshBuilder.ExtrudePolygon(scale, 0.014f, "Karambit Scale"), PartMaterial.Accent,
                new Vector3(0f, 0f, 0.049f));

            // Recessed scale channels and hardware are separate pieces so
            // light catches the edges instead of producing one flat block.
            for (int groove = 0; groove < 4; groove++)
            {
                float y = 0.045f + groove * 0.053f;
                Add(parts, "KarambitScaleChannel" + groove,
                    MeshBuilder.Box2D(-0.066f, y, 0.066f, y + 0.013f, 0.010f, "Karambit Scale Channel"),
                    PartMaterial.Grip, new Vector3(0f, 0f, 0.059f));
            }
            Add(parts, "KarambitGuard", MeshBuilder.ExtrudePolygon(new[]
            {
                new Vector2(-0.125f, 0.275f), new Vector2(0.125f, 0.275f),
                new Vector2(0.112f, 0.326f), new Vector2(-0.112f, 0.326f)
            }, 0.090f, "Karambit Guard"), PartMaterial.Accent);
            Add(parts, "KarambitRingBridge", MeshBuilder.ExtrudePolygon(new[]
            {
                new Vector2(-0.070f, -0.080f), new Vector2(0.070f, -0.080f),
                new Vector2(0.062f, 0.030f), new Vector2(-0.062f, 0.030f)
            }, 0.092f, "Karambit Ring Bridge"), PartMaterial.Grip);
            Add(parts, "FingerRingOuter", MeshBuilder.Torus(0.104f, 0.020f, 32, 10, "Karambit Finger Ring Outer"), PartMaterial.Edge,
                new Vector3(0f, -0.112f, 0.020f));
            Add(parts, "FingerRingInset", MeshBuilder.Torus(0.082f, 0.009f, 28, 8, "Karambit Finger Ring Inset"), PartMaterial.Accent,
                new Vector3(0f, -0.112f, 0.042f));
            AddFastener(parts, "KarambitPivot", new Vector3(0.055f, 0.257f, 0.061f), 0.018f, 0.008f);
            AddFastener(parts, "KarambitScalePinA", new Vector3(-0.055f, 0.205f, 0.061f), 0.012f, 0.006f);
            AddFastener(parts, "KarambitScalePinB", new Vector3(0.055f, 0.070f, 0.061f), 0.012f, 0.006f);
            AddFastener(parts, "KarambitRingPin", new Vector3(0.046f, -0.055f, 0.061f), 0.010f, 0.005f);

            // Fine jimping on the spine near the guard.
            for (int tooth = 0; tooth < 6; tooth++)
            {
                float x = -0.070f + tooth * 0.028f;
                Add(parts, "KarambitJimp" + tooth,
                    MeshBuilder.Box2D(x, 0.314f, x + 0.014f, 0.347f, 0.018f, "Karambit Jimping"),
                    PartMaterial.Accent, new Vector3(0f, 0f, 0.038f));
            }
        }

        private static void AddFastener(List<KnifePart> parts, string name, Vector3 position, float radius, float tube)
        {
            Add(parts, name + "Head", MeshBuilder.Cylinder(radius, tube * 2.2f, 20, name + " Head"),
                PartMaterial.Edge, position);
            Add(parts, name + "Ring", MeshBuilder.Torus(radius, tube, 20, 7, name + " Ring"),
                PartMaterial.Accent, position + new Vector3(0f, 0f, tube * 1.5f));
        }

        private static void BuildPushDagger(KnifeDefinition definition, List<KnifePart> parts)
        {
            Vector2[] blade =
            {
                new Vector2(-0.105f, 0.24f),
                new Vector2(0.105f, 0.24f),
                new Vector2(0.075f, 0.57f),
                new Vector2(0.0f, 0.72f),
                new Vector2(-0.075f, 0.57f)
            };
            Add(parts, "DaggerBlade", MeshBuilder.ExtrudePolygon(blade, 0.045f, "Dagger Blade"), PartMaterial.Blade);
            Add(parts, "DaggerGrip", MeshBuilder.Box2D(-0.22f, 0.12f, 0.22f, 0.23f, 0.09f, "Dagger Grip"), PartMaterial.Grip);
            Add(parts, "DaggerGuard", MeshBuilder.Box2D(-0.135f, 0.225f, 0.135f, 0.275f, 0.085f, "Dagger Guard"), PartMaterial.Accent);
        }

        private static void BuildButterfly(KnifeDefinition definition, List<KnifePart> parts)
        {
            string loadError;
            KnifeMeshRigMetadata metadata;
            if (EmbeddedKnifeMesh.TryLoadButterfly(parts, out metadata, out loadError))
            {
                ValidateRigMetadata(definition, metadata);
                return;
            }
            MoreKnivesPlugin.Log.LogError(
                "The professional Blender Butterfly V4 could not be loaded; using the emergency fallback. " + loadError);

            // Original balisong design: a clipped spear blade, hollow fuller,
            // two channel handles, liners, spacers, pivots, latch, and grip
            // inserts. The handles are real animated groups around the pivot.
            Vector2[] blade =
            {
                new Vector2(-0.064f, 0.292f), new Vector2(0.064f, 0.292f),
                new Vector2(0.078f, 0.405f), new Vector2(0.076f, 0.61f),
                new Vector2(0.064f, 0.79f), new Vector2(0.042f, 0.95f),
                new Vector2(0.018f, 1.075f), new Vector2(-0.006f, 1.115f),
                new Vector2(-0.030f, 1.080f), new Vector2(-0.052f, 0.96f),
                new Vector2(-0.072f, 0.78f), new Vector2(-0.084f, 0.58f),
                new Vector2(-0.081f, 0.405f)
            };
            Vector2[] bladeFuller =
            {
                new Vector2(-0.020f, 0.375f), new Vector2(0.026f, 0.385f),
                new Vector2(0.024f, 0.63f), new Vector2(0.012f, 0.82f),
                new Vector2(-0.002f, 0.96f), new Vector2(-0.016f, 0.82f),
                new Vector2(-0.026f, 0.62f)
            };
            Vector2[] bladeEdge =
            {
                new Vector2(-0.058f, 0.325f), new Vector2(-0.067f, 0.47f),
                new Vector2(-0.057f, 0.68f), new Vector2(-0.039f, 0.86f),
                new Vector2(-0.020f, 1.015f)
            };
            Vector2[] leftHandle =
            {
                new Vector2(-0.145f, -0.075f), new Vector2(-0.024f, -0.075f),
                new Vector2(-0.017f, 0.16f), new Vector2(-0.022f, 0.255f),
                new Vector2(-0.037f, 0.305f), new Vector2(-0.127f, 0.305f),
                new Vector2(-0.143f, 0.255f), new Vector2(-0.151f, 0.14f)
            };
            Vector2[] rightHandle =
            {
                new Vector2(0.024f, -0.075f), new Vector2(0.145f, -0.075f),
                new Vector2(0.151f, 0.14f), new Vector2(0.143f, 0.255f),
                new Vector2(0.127f, 0.305f), new Vector2(0.037f, 0.305f),
                new Vector2(0.022f, 0.255f), new Vector2(0.017f, 0.16f)
            };
            Vector2[] leftScale =
            {
                new Vector2(-0.126f, -0.035f), new Vector2(-0.043f, -0.035f),
                new Vector2(-0.037f, 0.18f), new Vector2(-0.047f, 0.267f),
                new Vector2(-0.117f, 0.267f), new Vector2(-0.131f, 0.18f)
            };
            Vector2[] rightScale =
            {
                new Vector2(0.043f, -0.035f), new Vector2(0.126f, -0.035f),
                new Vector2(0.131f, 0.18f), new Vector2(0.117f, 0.267f),
                new Vector2(0.047f, 0.267f), new Vector2(0.037f, 0.18f)
            };

            Vector3 pivot = new Vector3(0f, 0.30f, 0f);
            AddGrouped(parts, "ButterflyBlade", MeshBuilder.ExtrudePolygon(blade, 0.050f, "Butterfly Blade"), PartMaterial.Blade, Vector3.zero, "ButterflyBlade", pivot);
            AddGrouped(parts, "ButterflyBladeFuller", MeshBuilder.ExtrudePolygon(bladeFuller, 0.058f, "Butterfly Fuller"), PartMaterial.Accent,
                new Vector3(0f, 0f, 0.032f), "ButterflyBlade", pivot);
            AddGrouped(parts, "ButterflyBladeEdge", MeshBuilder.Ribbon(bladeEdge, 0.012f, 0.012f, "Butterfly Cutting Edge"), PartMaterial.Edge,
                new Vector3(0f, 0f, 0.037f), "ButterflyBlade", pivot);
            AddGrouped(parts, "ButterflyTang", MeshBuilder.ExtrudePolygon(new[]
            {
                new Vector2(-0.088f, 0.275f), new Vector2(0.088f, 0.275f),
                new Vector2(0.075f, 0.342f), new Vector2(-0.075f, 0.342f)
            }, 0.068f, "Butterfly Tang"), PartMaterial.Accent, Vector3.zero, "ButterflyBlade", pivot);
            AddGrouped(parts, "ButterflyHinge", MeshBuilder.Torus(0.072f, 0.016f, 28, 9, "Butterfly Hinge"), PartMaterial.Accent,
                pivot + new Vector3(0f, 0f, 0.038f), "ButterflyBlade", pivot);
            AddGrouped(parts, "ButterflyHingeBolt", MeshBuilder.Cylinder(0.028f, 0.018f, 22, "Butterfly Hinge Bolt"), PartMaterial.Edge,
                pivot + new Vector3(0f, 0f, 0.058f), "ButterflyBlade", pivot);

            AddGrouped(parts, "ButterflyHandleLeftBody", MeshBuilder.ExtrudePolygon(leftHandle, 0.078f, "Butterfly Left Handle"), PartMaterial.Grip, Vector3.zero, "ButterflyHandleLeft", pivot);
            AddGrouped(parts, "ButterflyHandleLeftLiner", MeshBuilder.ExtrudePolygon(new[]
            {
                new Vector2(-0.137f, -0.050f), new Vector2(-0.033f, -0.050f),
                new Vector2(-0.028f, 0.17f), new Vector2(-0.040f, 0.283f),
                new Vector2(-0.121f, 0.283f), new Vector2(-0.137f, 0.18f)
            }, 0.010f, "Butterfly Left Liner"), PartMaterial.Accent, new Vector3(0f, 0f, 0.045f), "ButterflyHandleLeft", pivot);
            AddGrouped(parts, "ButterflyHandleLeftScale", MeshBuilder.ExtrudePolygon(leftScale, 0.016f, "Butterfly Left Scale"), PartMaterial.Grip,
                new Vector3(0f, 0f, 0.055f), "ButterflyHandleLeft", pivot);
            AddGrouped(parts, "ButterflyHandleLeftInset", MeshBuilder.Box2D(-0.116f, 0.025f, -0.052f, 0.225f, 0.012f, "Butterfly Left Channel"), PartMaterial.Accent,
                new Vector3(0f, 0f, 0.067f), "ButterflyHandleLeft", pivot);
            AddGrouped(parts, "ButterflyHandleRightBody", MeshBuilder.ExtrudePolygon(rightHandle, 0.078f, "Butterfly Right Handle"), PartMaterial.Grip, Vector3.zero, "ButterflyHandleRight", pivot);
            AddGrouped(parts, "ButterflyHandleRightLiner", MeshBuilder.ExtrudePolygon(new[]
            {
                new Vector2(0.033f, -0.050f), new Vector2(0.137f, -0.050f),
                new Vector2(0.137f, 0.18f), new Vector2(0.121f, 0.283f),
                new Vector2(0.040f, 0.283f), new Vector2(0.028f, 0.17f)
            }, 0.010f, "Butterfly Right Liner"), PartMaterial.Accent, new Vector3(0f, 0f, 0.045f), "ButterflyHandleRight", pivot);
            AddGrouped(parts, "ButterflyHandleRightScale", MeshBuilder.ExtrudePolygon(rightScale, 0.016f, "Butterfly Right Scale"), PartMaterial.Grip,
                new Vector3(0f, 0f, 0.055f), "ButterflyHandleRight", pivot);
            AddGrouped(parts, "ButterflyHandleRightInset", MeshBuilder.Box2D(0.052f, 0.025f, 0.116f, 0.225f, 0.012f, "Butterfly Right Channel"), PartMaterial.Accent,
                new Vector3(0f, 0f, 0.067f), "ButterflyHandleRight", pivot);

            AddButterflyFasteners(parts, "ButterflyHandleLeft", -1f, pivot);
            AddButterflyFasteners(parts, "ButterflyHandleRight", 1f, pivot);
            AddGrouped(parts, "ButterflyLatch", MeshBuilder.ExtrudePolygon(new[]
            {
                new Vector2(0.045f, -0.080f), new Vector2(0.112f, -0.080f),
                new Vector2(0.108f, -0.020f), new Vector2(0.050f, -0.020f)
            }, 0.066f, "Butterfly Latch"), PartMaterial.Accent, Vector3.zero, "ButterflyHandleRight", pivot);
            AddGrouped(parts, "ButterflyLatchPin", MeshBuilder.Cylinder(0.011f, 0.014f, 16, "Butterfly Latch Pin"), PartMaterial.Edge,
                new Vector3(0.080f, -0.050f, 0.052f), "ButterflyHandleRight", pivot);
        }

        private static void AddButterflyFasteners(List<KnifePart> parts, string group, float side, Vector3 pivot)
        {
            AddGrouped(parts, group + "PivotBolt", MeshBuilder.Cylinder(0.024f, 0.018f, 20, group + " Pivot Bolt"), PartMaterial.Edge,
                new Vector3(side * 0.070f, 0.270f, 0.060f), group, pivot);
            AddGrouped(parts, group + "PivotRing", MeshBuilder.Torus(0.025f, 0.006f, 20, 7, group + " Pivot Ring"), PartMaterial.Accent,
                new Vector3(side * 0.070f, 0.270f, 0.073f), group, pivot);
            AddGrouped(parts, group + "StopPin", MeshBuilder.Cylinder(0.012f, 0.014f, 16, group + " Stop Pin"), PartMaterial.Edge,
                new Vector3(side * 0.080f, 0.010f, 0.061f), group, pivot);
            AddGrouped(parts, group + "LatchPin", MeshBuilder.Cylinder(0.010f, 0.012f, 16, group + " Latch Pin"), PartMaterial.Edge,
                new Vector3(side * 0.078f, -0.050f, 0.060f), group, pivot);
            for (int ridge = 0; ridge < 7; ridge++)
            {
                float y = 0.025f + ridge * 0.034f;
                AddGrouped(parts, group + "Jimp" + ridge, MeshBuilder.Box2D(side < 0f ? -0.134f : 0.062f, y,
                    side < 0f ? -0.112f : 0.134f, y + 0.012f, 0.014f, group + " Jimping"), PartMaterial.Accent,
                    new Vector3(0f, 0f, 0.070f), group, pivot);
            }
        }

        private static void BuildSkeleton(KnifeDefinition definition, List<KnifePart> parts)
        {
            Vector2[] blade = BladePolygon(KnifeShape.Skeleton, definition.BladeWidth, definition.LengthScale);
            Add(parts, "SkeletonBlade", MeshBuilder.ExtrudePolygon(blade, 0.035f, "Skeleton Blade"), PartMaterial.Blade);
            Add(parts, "SkeletonRailLeft", MeshBuilder.Box2D(-0.075f, 0.02f, -0.045f, 0.31f, 0.06f, "Skeleton Rail"), PartMaterial.Grip);
            Add(parts, "SkeletonRailRight", MeshBuilder.Box2D(0.045f, 0.02f, 0.075f, 0.31f, 0.06f, "Skeleton Rail"), PartMaterial.Grip);
            for (int rung = 0; rung < 3; rung++)
            {
                float y = 0.08f + rung * 0.085f;
                Add(parts, "SkeletonRung" + rung, MeshBuilder.Box2D(-0.065f, y, 0.065f, y + 0.022f, 0.058f, "Skeleton Rung"), PartMaterial.Accent);
            }
            Add(parts, "SkeletonRing", MeshBuilder.Torus(0.075f, 0.018f, 18, 6, "Skeleton Ring"), PartMaterial.Accent, new Vector3(0f, 0.025f, 0f));
            Add(parts, "SkeletonGuard", MeshBuilder.Box2D(-0.115f, 0.285f, 0.115f, 0.335f, 0.07f, "Skeleton Guard"), PartMaterial.Accent);
        }

        private static Vector2[] BladePolygon(KnifeShape shape, float width, float tip)
        {
            switch (shape)
            {
                case KnifeShape.M9Bayonet:
                    return new[]
                    {
                        new Vector2(-width * 0.48f, 0.31f),
                        new Vector2(width * 0.48f, 0.31f),
                        new Vector2(width * 0.43f, tip * 0.72f),
                        new Vector2(width * 0.18f, tip * 0.91f),
                        new Vector2(-width * 0.08f, tip),
                        new Vector2(-width * 0.40f, tip * 0.84f)
                    };
                case KnifeShape.Flip:
                case KnifeShape.Navaja:
                    return new[]
                    {
                        new Vector2(-width * 0.45f, 0.30f),
                        new Vector2(width * 0.45f, 0.30f),
                        new Vector2(width * 0.40f, tip * 0.72f),
                        new Vector2(0.0f, tip),
                        new Vector2(-width * 0.30f, tip * 0.82f)
                    };
                case KnifeShape.Gut:
                case KnifeShape.Falchion:
                    return new[]
                    {
                        new Vector2(-width * 0.50f, 0.30f),
                        new Vector2(width * 0.50f, 0.30f),
                        new Vector2(width * 0.52f, tip * 0.62f),
                        new Vector2(width * 0.30f, tip * 0.88f),
                        new Vector2(-width * 0.08f, tip),
                        new Vector2(-width * 0.46f, tip * 0.76f)
                    };
                case KnifeShape.Huntsman:
                case KnifeShape.Bowie:
                    return new[]
                    {
                        new Vector2(-width * 0.52f, 0.30f),
                        new Vector2(width * 0.52f, 0.30f),
                        new Vector2(width * 0.48f, tip * 0.70f),
                        new Vector2(width * 0.14f, tip * 0.88f),
                        new Vector2(-width * 0.16f, tip),
                        new Vector2(-width * 0.50f, tip * 0.82f)
                    };
                case KnifeShape.Stiletto:
                    return new[]
                    {
                        new Vector2(-width * 0.48f, 0.30f),
                        new Vector2(0.0f, tip),
                        new Vector2(width * 0.48f, 0.30f),
                        new Vector2(0.0f, 0.36f)
                    };
                case KnifeShape.Ursus:
                case KnifeShape.Survival:
                case KnifeShape.Nomad:
                    return new[]
                    {
                        new Vector2(-width * 0.50f, 0.30f),
                        new Vector2(width * 0.50f, 0.30f),
                        new Vector2(width * 0.38f, tip * 0.78f),
                        new Vector2(0.0f, tip),
                        new Vector2(-width * 0.42f, tip * 0.88f)
                    };
                default:
                    return new[]
                    {
                        new Vector2(-width * 0.46f, 0.30f),
                        new Vector2(width * 0.46f, 0.30f),
                        new Vector2(width * 0.37f, tip * 0.79f),
                        new Vector2(0.0f, tip),
                        new Vector2(-width * 0.34f, tip * 0.86f)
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

        private static void AddGrouped(
            List<KnifePart> parts,
            string name,
            Mesh mesh,
            PartMaterial material,
            Vector3 position,
            string group,
            Vector3 pivot)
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
            CombineInstance[] combine = new CombineInstance[parts.Count];
            Matrix4x4 orientLikeVanillaKnife = Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f));
            Vector3 inventoryOrigin = definition.Rig == null ? Vector3.zero : -definition.Rig.Model.GripSocketPosition;
            for (int index = 0; index < parts.Count; index++)
            {
                KnifePart part = parts[index];
                combine[index] = new CombineInstance
                {
                    mesh = part.Mesh,
                    // Inventory uses the legacy display origin, while world
                    // attachment uses canonical data plus GripPose.  This avoids
                    // changing save/inventory presentation as part of Phase 1.
                    transform = orientLikeVanillaKnife * Matrix4x4.TRS(part.Position + inventoryOrigin, part.Rotation, part.Scale)
                };
            }

            Mesh mesh = new Mesh();
            mesh.name = "MoreKnives_" + definition.DisplayName.Replace(" ", string.Empty);
            mesh.hideFlags = HideFlags.DontSave;
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.CombineMeshes(combine, true, true, false);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void ValidateRigMetadata(KnifeDefinition definition, KnifeMeshRigMetadata metadata)
        {
            if (definition == null || definition.Rig == null || metadata == null)
            {
                return;
            }

            float socketError = Vector3.Distance(definition.Rig.Model.GripSocketPosition, metadata.GripSocketPosition);
            float scaleError = Mathf.Abs(definition.Rig.Model.IntendedScale - metadata.IntendedScale);
            float pivotError = metadata.MechanicalPivots == null ? float.PositiveInfinity : Mathf.Max(
                Vector3.Distance(definition.Rig.Model.MechanicalPivots.Bite, metadata.MechanicalPivots.Bite),
                Mathf.Max(Vector3.Distance(definition.Rig.Model.MechanicalPivots.Blade, metadata.MechanicalPivots.Blade),
                    Vector3.Distance(definition.Rig.Model.MechanicalPivots.Safe, metadata.MechanicalPivots.Safe)));
            if (socketError > 0.0001f || scaleError > 0.0001f || pivotError > 0.0001f)
            {
                MoreKnivesPlugin.Log.LogWarning("Butterfly MKBF rig metadata differs from the definition: socket=" +
                    socketError.ToString("F6") + " scale=" + scaleError.ToString("F6") +
                    " pivots=" + pivotError.ToString("F6"));
            }
        }

        private static Material GetMaterial(KnifeAssetSet assets, PartMaterial partMaterial)
        {
            switch (partMaterial)
            {
                case PartMaterial.Grip:
                    return assets.GripMaterial;
                case PartMaterial.Edge:
                    return assets.EdgeMaterial;
                case PartMaterial.Accent:
                    return assets.AccentMaterial;
                case PartMaterial.Dark:
                    return assets.DarkMaterial;
                default:
                    return assets.BladeMaterial;
            }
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
                material.SetFloat("_ClearCoatMask", metallic > 0.7f ? 0.72f : 0.18f);
                material.SetFloat("_ClearCoatSmoothness", Mathf.Clamp01(smoothness + 0.08f));
                material.EnableKeyword("_CLEARCOAT");
            }
            Texture2D surface = CreateSurfaceTexture(name, metallic > 0.5f);
            if (material.HasProperty("_BaseMap"))
            {
                material.SetTexture("_BaseMap", surface);
            }
            if (material.HasProperty("_MainTex"))
            {
                material.SetTexture("_MainTex", surface);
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
            const int size = 128;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "MoreKnives Surface " + name;
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Bilinear;
            Color32[] pixels = new Color32[size * size];
            int seed = name.GetHashCode();
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float grain = Mathf.Sin((x * 0.73f + y * 0.17f) + seed * 0.001f) * 0.035f;
                    float micro = Mathf.Sin((x * 4.7f + y * 3.1f) + seed * 0.0003f) * (metal ? 0.018f : 0.045f);
                    float value = Mathf.Clamp01(1f + grain + micro);
                    if (!metal)
                    {
                        value = Mathf.Lerp(value, 0.86f, 0.22f);
                    }
                    pixels[y * size + x] = new Color(value, value, value, 1f);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Texture2D CreateNormalTexture(string name, bool metal)
        {
            const int size = 128;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "MoreKnives Normal " + name;
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Bilinear;
            Color32[] pixels = new Color32[size * size];
            int seed = name.GetHashCode();
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float grain = Mathf.Sin((x * 0.63f + y * 0.29f) + seed * 0.0011f);
                    float micro = Mathf.Sin((x * 5.1f + y * 3.7f) + seed * 0.00017f);
                    float strength = (metal ? 0.018f : 0.030f) * grain + (metal ? 0.008f : 0.012f) * micro;
                    pixels[y * size + x] = new Color(0.5f + strength, 0.5f - strength, 1f, 1f);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static void SetLayerRecursively(GameObject gameObject, int layer)
        {
            gameObject.layer = layer;
            foreach (Transform child in gameObject.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }
    }

    internal static class MeshBuilder
    {
        public static Mesh Box2D(float xMin, float yMin, float xMax, float yMax, float thickness, string name)
        {
            return ExtrudePolygon(new[]
            {
                new Vector2(xMin, yMin),
                new Vector2(xMax, yMin),
                new Vector2(xMax, yMax),
                new Vector2(xMin, yMax)
            }, thickness, name);
        }

        public static Mesh Ribbon(Vector2[] centerLine, float halfWidth, float thickness, string name)
        {
            List<Vector2> outline = new List<Vector2>();
            Vector2[] left = new Vector2[centerLine.Length];
            Vector2[] right = new Vector2[centerLine.Length];
            for (int index = 0; index < centerLine.Length; index++)
            {
                Vector2 tangent;
                if (index == 0)
                {
                    tangent = centerLine[1] - centerLine[0];
                }
                else if (index == centerLine.Length - 1)
                {
                    tangent = centerLine[index] - centerLine[index - 1];
                }
                else
                {
                    tangent = centerLine[index + 1] - centerLine[index - 1];
                }
                tangent.Normalize();
                Vector2 normal = new Vector2(-tangent.y, tangent.x);
                float taper = Mathf.Lerp(1f, 0.12f, (float)index / (centerLine.Length - 1));
                left[index] = centerLine[index] + normal * halfWidth * taper;
                right[index] = centerLine[index] - normal * halfWidth * taper;
            }
            outline.AddRange(left);
            for (int index = right.Length - 1; index >= 0; index--)
            {
                outline.Add(right[index]);
            }
            return ExtrudePolygon(outline.ToArray(), thickness, name);
        }

        public static Mesh Torus(float radius, float tube, int segments, int sides, string name)
        {
            List<Vector3> vertices = new List<Vector3>();
            List<int> triangles = new List<int>();
            for (int segment = 0; segment < segments; segment++)
            {
                float major = (float)segment / segments * Mathf.PI * 2f;
                float cosMajor = Mathf.Cos(major);
                float sinMajor = Mathf.Sin(major);
                for (int side = 0; side < sides; side++)
                {
                    float minor = (float)side / sides * Mathf.PI * 2f;
                    float ring = radius + tube * Mathf.Cos(minor);
                    vertices.Add(new Vector3(cosMajor * ring, sinMajor * ring, tube * Mathf.Sin(minor)));
                }
            }

            for (int segment = 0; segment < segments; segment++)
            {
                int nextSegment = (segment + 1) % segments;
                for (int side = 0; side < sides; side++)
                {
                    int nextSide = (side + 1) % sides;
                    int a = segment * sides + side;
                    int b = nextSegment * sides + side;
                    int c = nextSegment * sides + nextSide;
                    int d = segment * sides + nextSide;
                    triangles.Add(a);
                    triangles.Add(b);
                    triangles.Add(c);
                    triangles.Add(a);
                    triangles.Add(c);
                    triangles.Add(d);
                }
            }

            return Finish(name, vertices, triangles);
        }

        public static Mesh Cylinder(float radius, float depth, int sides, string name)
        {
            sides = Mathf.Max(8, sides);
            List<Vector3> vertices = new List<Vector3>(sides * 2 + 2);
            List<int> triangles = new List<int>(sides * 12);
            float half = depth * 0.5f;
            vertices.Add(new Vector3(0f, 0f, -half));
            vertices.Add(new Vector3(0f, 0f, half));
            for (int side = 0; side < sides; side++)
            {
                float angle = (float)side / sides * Mathf.PI * 2f;
                float x = Mathf.Cos(angle) * radius;
                float y = Mathf.Sin(angle) * radius;
                vertices.Add(new Vector3(x, y, -half));
                vertices.Add(new Vector3(x, y, half));
            }

            for (int side = 0; side < sides; side++)
            {
                int next = (side + 1) % sides;
                int backA = 2 + side * 2;
                int backB = 2 + next * 2;
                int frontA = backA + 1;
                int frontB = backB + 1;
                triangles.Add(backA);
                triangles.Add(backB);
                triangles.Add(frontB);
                triangles.Add(backA);
                triangles.Add(frontB);
                triangles.Add(frontA);
                triangles.Add(0);
                triangles.Add(backB);
                triangles.Add(backA);
                triangles.Add(1);
                triangles.Add(frontA);
                triangles.Add(frontB);
            }

            return Finish(name, vertices, triangles);
        }

        public static Mesh ExtrudePolygon(Vector2[] input, float thickness, string name)
        {
            if (input == null || input.Length < 3)
            {
                throw new ArgumentException("A polygon needs at least three points.", "input");
            }

            List<Vector2> polygon = new List<Vector2>(input);
            if (SignedArea(polygon) < 0f)
            {
                polygon.Reverse();
            }

            List<int> faceTriangles = Triangulate(polygon);
            List<Vector3> vertices = new List<Vector3>();
            List<int> triangles = new List<int>();
            float half = thickness * 0.5f;
            float bevelDepth = Mathf.Clamp(thickness * 0.24f, 0.0025f, 0.018f);
            float bevelWidth = Mathf.Clamp(Mathf.Max(0.006f, thickness * 0.42f), 0.004f, 0.020f);
            Vector2 centroid = Vector2.zero;
            foreach (Vector2 point in polygon)
            {
                centroid += point;
            }
            centroid /= polygon.Count;

            int outerBack = AddRing(vertices, polygon, centroid, 1f, -half);
            int innerBack = AddRing(vertices, polygon, centroid, 1f - bevelWidth, -half + bevelDepth);
            int innerFront = AddRing(vertices, polygon, centroid, 1f - bevelWidth, half - bevelDepth);
            int outerFront = AddRing(vertices, polygon, centroid, 1f, half);

            for (int index = 0; index < faceTriangles.Count; index += 3)
            {
                int a = faceTriangles[index];
                int b = faceTriangles[index + 1];
                int c = faceTriangles[index + 2];
                triangles.Add(innerFront + a);
                triangles.Add(innerFront + c);
                triangles.Add(innerFront + b);
                triangles.Add(innerBack + a);
                triangles.Add(innerBack + b);
                triangles.Add(innerBack + c);
            }

            AddRingFaces(triangles, outerFront, innerFront, polygon.Count, true);
            AddRingFaces(triangles, innerBack, outerBack, polygon.Count, true);
            AddRingFaces(triangles, outerBack, outerFront, polygon.Count, false);

            return Finish(name, vertices, triangles);
        }

        private static int AddRing(List<Vector3> vertices, List<Vector2> polygon, Vector2 centroid, float scale, float z)
        {
            int start = vertices.Count;
            foreach (Vector2 point in polygon)
            {
                Vector2 scaled = centroid + (point - centroid) * scale;
                vertices.Add(new Vector3(scaled.x, scaled.y, z));
            }
            return start;
        }

        private static void AddRingFaces(List<int> triangles, int first, int second, int count, bool reverse)
        {
            for (int index = 0; index < count; index++)
            {
                int next = (index + 1) % count;
                int a = first + index;
                int b = first + next;
                int c = second + next;
                int d = second + index;
                if (reverse)
                {
                    triangles.Add(a);
                    triangles.Add(c);
                    triangles.Add(b);
                    triangles.Add(a);
                    triangles.Add(d);
                    triangles.Add(c);
                }
                else
                {
                    triangles.Add(a);
                    triangles.Add(b);
                    triangles.Add(c);
                    triangles.Add(a);
                    triangles.Add(c);
                    triangles.Add(d);
                }
            }
        }

        private static Mesh Finish(string name, List<Vector3> vertices, List<int> triangles)
        {
            Mesh mesh = new Mesh();
            mesh.name = "MoreKnives " + name;
            mesh.hideFlags = HideFlags.DontSave;
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            List<Vector2> uv = new List<Vector2>(vertices.Count);
            foreach (Vector3 vertex in vertices)
            {
                uv.Add(new Vector2(vertex.x * 8f, vertex.y * 8f));
            }
            mesh.SetUVs(0, uv);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static float SignedArea(List<Vector2> polygon)
        {
            float area = 0f;
            for (int index = 0; index < polygon.Count; index++)
            {
                Vector2 current = polygon[index];
                Vector2 next = polygon[(index + 1) % polygon.Count];
                area += current.x * next.y - next.x * current.y;
            }
            return area * 0.5f;
        }

        private static List<int> Triangulate(List<Vector2> polygon)
        {
            List<int> remaining = new List<int>();
            for (int index = 0; index < polygon.Count; index++)
            {
                remaining.Add(index);
            }

            List<int> triangles = new List<int>();
            int guard = polygon.Count * polygon.Count;
            while (remaining.Count > 3 && guard-- > 0)
            {
                bool clipped = false;
                for (int index = 0; index < remaining.Count; index++)
                {
                    int previous = remaining[(index + remaining.Count - 1) % remaining.Count];
                    int current = remaining[index];
                    int next = remaining[(index + 1) % remaining.Count];
                    if (!IsConvex(polygon[previous], polygon[current], polygon[next]))
                    {
                        continue;
                    }

                    bool containsPoint = false;
                    for (int testIndex = 0; testIndex < remaining.Count; testIndex++)
                    {
                        int point = remaining[testIndex];
                        if (point == previous || point == current || point == next)
                        {
                            continue;
                        }
                        if (PointInTriangle(polygon[point], polygon[previous], polygon[current], polygon[next]))
                        {
                            containsPoint = true;
                            break;
                        }
                    }
                    if (containsPoint)
                    {
                        continue;
                    }

                    triangles.Add(previous);
                    triangles.Add(current);
                    triangles.Add(next);
                    remaining.RemoveAt(index);
                    clipped = true;
                    break;
                }

                if (!clipped)
                {
                    break;
                }
            }

            if (remaining.Count == 3)
            {
                triangles.Add(remaining[0]);
                triangles.Add(remaining[1]);
                triangles.Add(remaining[2]);
            }
            else if (triangles.Count == 0)
            {
                for (int index = 1; index < polygon.Count - 1; index++)
                {
                    triangles.Add(0);
                    triangles.Add(index);
                    triangles.Add(index + 1);
                }
            }
            return triangles;
        }

        private static bool IsConvex(Vector2 a, Vector2 b, Vector2 c)
        {
            return Cross(b - a, c - b) > 0.000001f;
        }

        private static bool PointInTriangle(Vector2 point, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(b - a, point - a);
            float d2 = Cross(c - b, point - b);
            float d3 = Cross(a - c, point - c);
            bool hasNegative = d1 < 0f || d2 < 0f || d3 < 0f;
            bool hasPositive = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(hasNegative && hasPositive);
        }

        private static float Cross(Vector2 a, Vector2 b)
        {
            return a.x * b.y - a.y * b.x;
        }
    }
}

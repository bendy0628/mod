using UnityEngine;

namespace HowToFish.MoreKnives
{
    /// <summary>
    /// Authoring-space metadata.  It belongs to the model, not to a particular
    /// game hand rig.  The mesh payload carries the same values for verification.
    /// </summary>
    internal sealed class KnifeModelRigDefinition
    {
        public KnifeModelRigDefinition(Vector3 gripSocketPosition, Vector3 gripSocketEuler,
            Vector3 canonicalBasisEuler, float intendedScale, ButterflyPivotDefinition pivots)
        {
            GripSocketPosition = gripSocketPosition;
            GripSocketEuler = gripSocketEuler;
            CanonicalBasisEuler = canonicalBasisEuler;
            IntendedScale = intendedScale;
            MechanicalPivots = pivots;
        }

        public Vector3 GripSocketPosition { get; private set; }
        public Vector3 GripSocketEuler { get; private set; }
        public Vector3 CanonicalBasisEuler { get; private set; }
        public float IntendedScale { get; private set; }
        public ButterflyPivotDefinition MechanicalPivots { get; private set; }
    }

    /// <summary>
    /// The only game-rig-specific mapping.  Position, rotation, and scale are
    /// deliberately separate so they can be calibrated and persisted at runtime.
    /// </summary>
    internal sealed class GripPoseDefinition
    {
        public GripPoseDefinition(Vector3 position, Vector3 euler, float scale)
        {
            Position = position;
            Euler = euler;
            Scale = scale;
        }

        public Vector3 Position { get; private set; }
        public Vector3 Euler { get; private set; }
        public float Scale { get; private set; }
    }

    internal sealed class ButterflyPivotDefinition
    {
        public ButterflyPivotDefinition(Vector3 bite, Vector3 blade, Vector3 safe)
        {
            Bite = bite;
            Blade = blade;
            Safe = safe;
        }

        public Vector3 Bite { get; private set; }
        public Vector3 Blade { get; private set; }
        public Vector3 Safe { get; private set; }
    }

    /// <summary>
    /// A reusable per-knife attachment contract.  Future inspect and hand-pose
    /// systems can opt in through profile IDs without becoming active in Phase 1.
    /// </summary>
    internal sealed class KnifeRigDefinition
    {
        public KnifeRigDefinition(KnifeModelRigDefinition model, GripPoseDefinition runtimeGripPose,
            GripPoseDefinition compatibilityGripPose, string inspectProfileId, string handPoseProfileId)
        {
            Model = model;
            RuntimeGripPose = runtimeGripPose;
            CompatibilityGripPose = compatibilityGripPose;
            InspectProfileId = inspectProfileId;
            HandPoseProfileId = handPoseProfileId;
        }

        public KnifeModelRigDefinition Model { get; private set; }
        public GripPoseDefinition RuntimeGripPose { get; private set; }
        public GripPoseDefinition CompatibilityGripPose { get; private set; }
        public string InspectProfileId { get; private set; }
        public string HandPoseProfileId { get; private set; }
    }

    internal sealed class KnifeMeshRigMetadata
    {
        public int FormatVersion;
        public Vector3 GripSocketPosition;
        public Vector3 GripSocketEuler;
        public Vector3 CanonicalBasisEuler;
        public float IntendedScale;
        public ButterflyPivotDefinition MechanicalPivots;
    }
}

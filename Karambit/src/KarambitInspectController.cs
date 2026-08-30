using System;
using UnityEngine;

namespace HowToFish.Karambit
{
    /// <summary>
    /// Owns the local first-person Karambit hand pose while Inspect is active.
    /// The controller deliberately writes in Update so the external arm IK
    /// solver can consume r_IK in LateUpdate.  It never touches the viewmodel
    /// sway/bob transforms or the imported model hierarchy.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    internal sealed class KarambitInspectController : MonoBehaviour
    {
        internal const string KnifeAnimatedPath = "Knife/KnifeAnimated";
        internal const string HandsPath = KnifeAnimatedPath + "/Hands";
        internal const string RightIkPath = HandsPath + "/r_IK";
        internal const string KnifePath = RightIkPath + "/Knife";
        internal const string LeftIkPath = HandsPath + "/l_IK";

        // These are the authored runtime paths from the active Item.  They are
        // intentionally resolved relative to that Item, never with a global
        // scene lookup.
        internal static readonly string[] RequiredRightFingerPaths =
        {
            RightIkPath + "/r_thumb_low",
            RightIkPath + "/r_thumb_low/r_thumb_mid",
            RightIkPath + "/r_thumb_low/r_thumb_mid/r_thumb_tip",
            RightIkPath + "/r_index_low",
            RightIkPath + "/r_index_low/r_index_mid",
            RightIkPath + "/r_index_low/r_index_mid/r_index_tip",
            RightIkPath + "/r_middle_low",
            RightIkPath + "/r_middle_low/r_middle_mid",
            RightIkPath + "/r_middle_low/r_middle_mid/r_middle_tip",
            RightIkPath + "/r_ring_low",
            RightIkPath + "/r_ring_low/r_ring_mid",
            RightIkPath + "/r_ring_low/r_ring_mid/r_ring_tip",
            RightIkPath + "/r_pinky_low",
            RightIkPath + "/r_pinky_low/r_pinky_mid",
            RightIkPath + "/r_pinky_low/r_pinky_mid/r_pinky_tip"
        };

        private const float PresentStartEnd = 0.25f;
        private const float PresentBladeEnd = 0.70f;
        private const float HoldEnd = 1.05f;
        private const float InspectDuration = 1.45f;

        private enum InspectPhase
        {
            Idle,
            PresentStart,
            PresentBlade,
            Hold,
            Return
        }

        private sealed class TransformBaseline
        {
            internal readonly Transform Transform;
            internal readonly Vector3 LocalPosition;
            internal readonly Quaternion LocalRotation;
            internal readonly Vector3 LocalScale;

            internal TransformBaseline(Transform transform)
            {
                Transform = transform;
                LocalPosition = transform.localPosition;
                LocalRotation = transform.localRotation;
                LocalScale = transform.localScale;
            }
        }

        private Item _item;
        private Transform _rightIk;
        private Transform _knife;
        private readonly Transform[] _rightFingerBones = new Transform[15];
        private readonly Quaternion[] _blendedFingerOffsets = new Quaternion[15];
        private TransformBaseline _rightIkBaseline;
        private TransformBaseline _knifeBaseline;
        private readonly TransformBaseline[] _rightFingerBaselines = new TransformBaseline[15];
        private bool _initialized;
        private bool _inspecting;
        private bool _idleApplied;
        private bool _missingHierarchyReported;
        private float _elapsed;
        private InspectPhase _phase = InspectPhase.Idle;

        internal bool IsInitialized { get { return _initialized; } }
        internal bool IsInspecting { get { return _inspecting; } }
        internal string CurrentPhase { get { return _phase.ToString(); } }

        internal static bool IsLocalKarambit(Item item)
        {
            if (!item || item.ID != KarambitContent.SkinItemId || item.CurSkin != KarambitContent.SkinCode)
                return false;

            Player holder = item.Holder;
            if (!holder) return false;
            try
            {
                // Owner.IsLocalClient is the authoritative first-person check.
                // IsOwner is retained as a safe single-player fallback while
                // FishNet is still initializing the connection object.
                return (holder.Owner != null && holder.Owner.IsLocalClient) || holder.IsOwner;
            }
            catch
            {
                return false;
            }
        }

        internal void Initialize(Item item)
        {
            if (_initialized) return;
            _item = item;
            if (!TryResolveBones(item))
            {
                enabled = false;
                return;
            }

            _rightIkBaseline = new TransformBaseline(_rightIk);
            _knifeBaseline = new TransformBaseline(_knife);
            for (int i = 0; i < _rightFingerBones.Length; i++)
                _rightFingerBaselines[i] = new TransformBaseline(_rightFingerBones[i]);

            _initialized = true;
            enabled = true;

            // The provider can be created before pickup.  Only the local held
            // item is allowed to own the first-person idle pose.
            if (IsLocalKarambit(_item)) ApplyIdle();
        }

        internal void StartInspect()
        {
            if (!_initialized || !IsLocalKarambit(_item)) return;

            // A second Inspect always starts from a deterministic idle state;
            // it can never leave a half-completed presentation pose behind.
            if (_inspecting) CancelAndRestore("retriggered");
            ApplyIdleImmediate();
            _elapsed = 0f;
            _phase = InspectPhase.PresentStart;
            _inspecting = true;
            _idleApplied = false;
            Log("[KARAMBIT] Inspect started (custom local first-person timeline).");
        }

        internal void ApplyIdle()
        {
            if (!_initialized) return;
            bool shouldLog = !_idleApplied || _inspecting;
            _inspecting = false;
            _elapsed = 0f;
            _phase = InspectPhase.Idle;
            ApplyIdleImmediate();
            if (shouldLog) Log("[KARAMBIT] Idle pose applied.");
        }

        internal void CancelAndRestore(string reason)
        {
            if (!_initialized) return;
            bool wasInspecting = _inspecting;
            bool hadOwnedIdle = _idleApplied;
            _inspecting = false;
            _elapsed = 0f;
            _phase = InspectPhase.Idle;
            if (wasInspecting || hadOwnedIdle) ApplyIdleImmediate();
            if (wasInspecting)
                Log("[KARAMBIT] Inspect cancelled (" + (string.IsNullOrEmpty(reason) ? "interrupted" : reason) + ").");
        }

        internal void Shutdown()
        {
            if (!_initialized) return;
            CancelAndRestore("disposed");
            _initialized = false;
            enabled = false;
        }

        private void Update()
        {
            if (!_initialized || !_inspecting) return;

            if (!HasLiveBones())
            {
                // The Item can be destroyed before the Framework lifecycle
                // callback arrives. Do not dereference destroyed Unity objects
                // while trying to restore a pose that no longer exists.
                _inspecting = false;
                _initialized = false;
                enabled = false;
                return;
            }

            // A lifecycle callback normally catches these transitions.  This
            // guard covers an invalidated holder or skin between callbacks.
            if (!_item || !_item.gameObject.activeInHierarchy || !IsLocalKarambit(_item))
            {
                CancelAndRestore("state invalidated");
                return;
            }

            _elapsed += Mathf.Max(0f, Time.deltaTime);
            if (_elapsed >= InspectDuration)
            {
                _inspecting = false;
                _elapsed = 0f;
                _phase = InspectPhase.Idle;
                ApplyIdleImmediate();
                Log("[KARAMBIT] Inspect completed; idle endpoint restored.");
                return;
            }

            ApplyTimeline(_elapsed);
        }

        private bool TryResolveBones(Item item)
        {
            if (!item)
                return ReportMissing(KnifeAnimatedPath);

            Transform animated = item.transform.Find(KnifeAnimatedPath);
            Transform hands = animated ? animated.Find("Hands") : null;
            Transform rightIk = hands ? hands.Find("r_IK") : null;
            Transform knife = rightIk ? rightIk.Find("Knife") : null;
            if (!animated || !hands || !rightIk || !knife || rightIk.parent != hands || knife.parent != rightIk)
                return ReportMissing(RightIkPath + "/Knife");

            for (int i = 0; i < RequiredRightFingerPaths.Length; i++)
            {
                Transform bone = item.transform.Find(RequiredRightFingerPaths[i]);
                if (!bone)
                    return ReportMissing(RequiredRightFingerPaths[i]);
                _rightFingerBones[i] = bone;
            }

            // Verify the low/mid/tip chain, rather than accepting similarly
            // named transforms elsewhere in the Item hierarchy.
            for (int finger = 0; finger < 5; finger++)
            {
                int index = finger * 3;
                if (_rightFingerBones[index].parent != rightIk ||
                    _rightFingerBones[index + 1].parent != _rightFingerBones[index] ||
                    _rightFingerBones[index + 2].parent != _rightFingerBones[index + 1])
                    return ReportMissing(RequiredRightFingerPaths[index]);
            }

            _rightIk = rightIk;
            _knife = knife;
            return true;
        }

        private bool ReportMissing(string path)
        {
            if (!_missingHierarchyReported)
            {
                _missingHierarchyReported = true;
                Log("[KARAMBIT] Inspect controller disabled; missing runtime bone: " + path);
            }
            return false;
        }

        private void ApplyTimeline(float time)
        {
            if (time < PresentStartEnd)
            {
                _phase = InspectPhase.PresentStart;
                ApplyBlendedPose(KarambitPoseLibrary.Idle, KarambitPoseLibrary.PresentStart, time / PresentStartEnd);
            }
            else if (time < PresentBladeEnd)
            {
                _phase = InspectPhase.PresentBlade;
                ApplyBlendedPose(KarambitPoseLibrary.PresentStart, KarambitPoseLibrary.PresentBlade,
                    (time - PresentStartEnd) / (PresentBladeEnd - PresentStartEnd));
            }
            else if (time < HoldEnd)
            {
                _phase = InspectPhase.Hold;
                ApplyPose(KarambitPoseLibrary.PresentBlade);
            }
            else
            {
                _phase = InspectPhase.Return;
                ApplyBlendedPose(KarambitPoseLibrary.PresentBlade, KarambitPoseLibrary.Idle,
                    (time - HoldEnd) / (InspectDuration - HoldEnd));
            }
        }

        private void ApplyBlendedPose(KarambitPose from, KarambitPose to, float normalizedTime)
        {
            float t = SmoothStep(Mathf.Clamp01(normalizedTime));
            Vector3 wristPosition = Vector3.LerpUnclamped(from.WristLocalPositionOffset, to.WristLocalPositionOffset, t);
            Quaternion wristRotation = Quaternion.Slerp(from.WristLocalRotationOffset, to.WristLocalRotationOffset, t);
            Vector3 knifePosition = Vector3.LerpUnclamped(from.KnifeLocalPositionOffset, to.KnifeLocalPositionOffset, t);
            Quaternion knifeRotation = Quaternion.Slerp(from.KnifeLocalRotationOffset, to.KnifeLocalRotationOffset, t);
            for (int i = 0; i < _blendedFingerOffsets.Length; i++)
                _blendedFingerOffsets[i] = Quaternion.Slerp(from.FingerRotationOffsets[i], to.FingerRotationOffsets[i], t);
            ApplyPose(wristPosition, wristRotation, knifePosition, knifeRotation, _blendedFingerOffsets);
        }

        private void ApplyPose(KarambitPose pose)
        {
            ApplyPose(pose.WristLocalPositionOffset, pose.WristLocalRotationOffset,
                pose.KnifeLocalPositionOffset, pose.KnifeLocalRotationOffset, pose.FingerRotationOffsets);
        }

        private void ApplyPose(Vector3 wristPositionOffset, Quaternion wristRotationOffset,
            Vector3 knifePositionOffset, Quaternion knifeRotationOffset, Quaternion[] fingerRotationOffsets)
        {
            _rightIk.localPosition = _rightIkBaseline.LocalPosition + wristPositionOffset;
            _rightIk.localRotation = _rightIkBaseline.LocalRotation * wristRotationOffset;
            _rightIk.localScale = _rightIkBaseline.LocalScale;

            _knife.localPosition = _knifeBaseline.LocalPosition + knifePositionOffset;
            _knife.localRotation = _knifeBaseline.LocalRotation * knifeRotationOffset;
            _knife.localScale = _knifeBaseline.LocalScale;

            for (int i = 0; i < _rightFingerBones.Length; i++)
            {
                TransformBaseline baseline = _rightFingerBaselines[i];
                baseline.Transform.localPosition = baseline.LocalPosition;
                baseline.Transform.localRotation = baseline.LocalRotation * fingerRotationOffsets[i];
                baseline.Transform.localScale = baseline.LocalScale;
            }
        }

        private void ApplyIdleImmediate()
        {
            if (!_initialized || !HasLiveBones()) return;
            ApplyPose(KarambitPoseLibrary.Idle);
            _idleApplied = true;
        }

        private bool HasLiveBones()
        {
            if (_rightIkBaseline == null || _knifeBaseline == null || !_rightIkBaseline.Transform || !_knifeBaseline.Transform)
                return false;
            for (int i = 0; i < _rightFingerBaselines.Length; i++)
            {
                if (_rightFingerBaselines[i] == null || !_rightFingerBaselines[i].Transform)
                    return false;
            }
            return true;
        }

        internal static float SmoothStep(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private static void Log(string message)
        {
            if (KarambitPlugin.Log != null) KarambitPlugin.Log.LogInfo(message);
        }
    }

    /// <summary>One centralized, baseline-relative pose definition.</summary>
    internal sealed class KarambitPose
    {
        internal readonly Vector3 WristLocalPositionOffset;
        internal readonly Quaternion WristLocalRotationOffset;
        internal readonly Vector3 KnifeLocalPositionOffset;
        internal readonly Quaternion KnifeLocalRotationOffset;
        internal readonly Quaternion[] FingerRotationOffsets;

        internal KarambitPose(Vector3 wristPositionOffset, Vector3 wristEulerOffset,
            Vector3 knifePositionOffset, Vector3 knifeEulerOffset, Vector3[] fingerEulerOffsets)
        {
            WristLocalPositionOffset = wristPositionOffset;
            WristLocalRotationOffset = Quaternion.Euler(wristEulerOffset);
            KnifeLocalPositionOffset = knifePositionOffset;
            KnifeLocalRotationOffset = Quaternion.Euler(knifeEulerOffset);
            FingerRotationOffsets = new Quaternion[15];
            for (int i = 0; i < FingerRotationOffsets.Length; i++)
                FingerRotationOffsets[i] = Quaternion.Euler(fingerEulerOffsets[i]);
        }
    }

    /// <summary>
    /// Development-only tuning block for Phase 3B.  Every number is a small
    /// offset from the captured runtime M9 baseline; no native transform is
    /// hard-coded as restoration data.  Keep future calibration edits here.
    /// </summary>
    internal static class KarambitPoseLibrary
    {
        private static readonly Vector3[] IdleFingerEulerOffsets =
        {
            new Vector3(0f, -5f, 2f), new Vector3(0f, -7f, 2f), new Vector3(0f, -4f, 1f),
            new Vector3(-6f, 0f, 0f), new Vector3(-10f, 0f, 0f), new Vector3(-7f, 0f, 0f),
            new Vector3(-4f, 0f, 0f), new Vector3(-8f, 0f, 0f), new Vector3(-6f, 0f, 0f),
            new Vector3(-4f, 0f, 0f), new Vector3(-8f, 0f, 0f), new Vector3(-6f, 0f, 0f),
            new Vector3(-3f, 0f, 0f), new Vector3(-6f, 0f, 0f), new Vector3(-5f, 0f, 0f)
        };

        // Karambit reverse-grip idle: ring/index contact stays closed while
        // the blade is kept readable.  Values are intentionally conservative
        // until a live visual pass confirms the authored local axes.
        internal static readonly KarambitPose Idle = new KarambitPose(
            new Vector3(0f, 0.025f, 0f), new Vector3(-4f, 3f, 0f),
            Vector3.zero, new Vector3(0f, 6f, 0f), IdleFingerEulerOffsets);

        internal static readonly KarambitPose PresentStart = new KarambitPose(
            new Vector3(0f, 0.055f, 0.075f), new Vector3(-6f, 4f, 0f),
            Vector3.zero, new Vector3(0f, 7f, 0f), IdleFingerEulerOffsets);

        internal static readonly KarambitPose PresentBlade = new KarambitPose(
            new Vector3(0f, 0.10f, 0.13f), new Vector3(-12f, 9f, 3f),
            Vector3.zero, new Vector3(0f, 10f, 0f), IdleFingerEulerOffsets);
    }
}

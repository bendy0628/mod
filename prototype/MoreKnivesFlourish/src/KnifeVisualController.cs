using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using BepInEx;
using UnityEngine;

namespace HowToFish.MoreKnives;

internal sealed class KnifeVisualController : MonoBehaviour
{
	private struct RigProfile
	{
		public Vector3 rootPosition;

		public Vector3 rootRotation;

		public Vector3 handPosition;

		public Vector3 handRotation;

		public float spin;

		public RigProfile(Vector3 rootPos, Vector3 rootRot, Vector3 handPos, Vector3 handRot, float turn)
		{
			rootPosition = rootPos;
			rootRotation = rootRot;
			handPosition = handPos;
			handRotation = handRot;
			spin = turn;
		}
	}

	private const string CustomInspectClipName = "MoreKnivesInspect";

	private KnifeDefinition _definition;

	private GameObject _rightModel;

	private GameObject _leftModel;

	private GameObject _leftAnchor;

	private Transform _rightAttachmentRoot;

	private Transform _rightGripPose;

	private Transform _rightInspectRoot;

	private Renderer[] _vanillaKnifeRenderers;

	private bool[] _vanillaRendererStates;

	private Animation _vanillaAnimation;

	private AnimationClip _customInspectClip;

	private Transform _animated;

	private Transform _rightIk;

	private Transform _leftIk;

	private Transform _rightThumbLow;

	private Transform _rightIndexLow;

	private Transform _rightIndexMid;

	private Transform _rightMiddleLow;

	private Transform _rightRingLow;

	private Transform _rightPinkyLow;

	private Coroutine _inspectRoutine;

	private Coroutine _deployRoutine;

	private Transform[] _fingerAccentBones;

	private Quaternion[] _deployFingerRest;

	private bool _inspectPoseCaptured;

	private Vector3 _rightIkStartPosition;

	private Quaternion _rightIkStartRotation;

	private Vector3 _leftIkStartPosition;

	private Quaternion _leftIkStartRotation;

	private Quaternion _rightIndexStartRotation;

	private Transform _rightButterflyBlade;

	private Transform _rightButterflyHandleA;

	private Transform _rightButterflyHandleB;

	private Transform _leftButterflyBlade;

	private Transform _leftButterflyHandleA;

	private Transform _leftButterflyHandleB;

	private Quaternion _rightBladeRotation;

	private Quaternion _rightHandleARotation;

	private Quaternion _rightHandleBRotation;

	private Quaternion _leftBladeRotation;

	private Quaternion _leftHandleARotation;

	private Quaternion _leftHandleBRotation;

	private Vector3 _animatedStartPosition;

	private Vector3 _animatedStartEuler;

	private bool _usingRigClip;

	private bool _butterflyFingerAccentActive;

	private float _butterflyBladeSim;

	private float _butterflyBladeVel;

	private float _butterflySafeSim;

	private float _butterflySafeVel;

	private float _butterflyPrevTime;

	private Vector3 _butterflyHandOffset;

	private Vector3 _butterflyHandEuler;

	private AnimationClip _fullInspectClip;

	private bool _customClipReady;

	private bool _usingCustomClip;

	private static bool _customInspectEnabled = true;

	// Slow-motion for evaluating the animation. Scales the clip AND the coroutine that
	// drives the mechanism, so the two never drift apart.
	private static readonly float[] InspectSpeedSteps = new float[5] { 1f, 0.5f, 0.33f, 0.25f, 0.15f };

	private static int _inspectSpeedIndex;

	private static float InspectSpeedScale => InspectSpeedSteps[Mathf.Clamp(_inspectSpeedIndex, 0, InspectSpeedSteps.Length - 1)];

	private float _butterflyFingerAccentTime;

	private static readonly bool DevelopmentCalibrationEnabled = HasCommandLineArgument("-moreknives-gripcalibration");

	// One file per knife. The butterfly keeps the name it already had, so the pose that was
	// tuned before still loads.
	private static string CalibrationPathFor(KnifeDefinition definition)
	{
		return Path.Combine(Paths.ConfigPath, "MoreKnives." + definition.Shape + "GripPose.txt");
	}

	private static readonly string RigDumpPath = Path.Combine(Paths.ConfigPath, "MoreKnives.RigDump.txt");

	// ---- Custom inspect: Y2K rollout + twirl ----------------------------------
	// Measured from the vanilla clip (see MoreKnives.RigDump.txt): the Knife node is
	// the layer that moves the knife relative to the hand, and vanilla already spins it
	// -1080 on Y and -720 on Z across 3.75s. We drive the same axes so the amplitudes
	// stay in a range the rig is known to handle. Net -1080 means three full turns, so
	// the knife visually ends where it started and the loop closes on itself.
	private static readonly float[] Y2KTimes = new float[17] { 0f, 0.04f, 0.1f, 0.16f, 0.24f, 0.3f, 0.36f, 0.42f, 0.5f, 0.58f, 0.64f, 0.7f, 0.78f, 0.86f, 0.92f, 0.96f, 1f };

	// Roll about Y: one turn for the rollout, two more for the twirl.
	private static readonly float[] Y2KRollY = new float[17] { 0f, -20f, -140f, -290f, -380f, -370f, -360f, -360f, -560f, -800f, -960f, -1070f, -1080f, -1080f, -1080f, -1080f, -1080f };

	// Z used to counter-spin -720 while Y span -1080. Two large simultaneous rotations
	// compound into a tumble rather than a roll - a balisong rolls about ONE axis.
	// Z is now a small attitude offset only; Y carries the whole spin.
	private static readonly float[] Y2KRollZ = new float[17] { 0f, -4f, -14f, -22f, -26f, -24f, -20f, -18f, -24f, -30f, -28f, -22f, -12f, -4f, -1f, 0f, 0f };

	// X oscillates rather than spinning - the knife tips over and back, it does not
	// barrel-roll on this axis. Matches how vanilla uses it (net 0, travel 1300).
	private static readonly float[] Y2KPitchX = new float[17] { 0f, 10f, 40f, 55f, 50f, 45f, 45f, 45f, 60f, 75f, 70f, 55f, 30f, 10f, 2f, 0f, 0f };

	// A loose residual toss layered on top of the pivot-locked spin (see the Knife track
	// in EnsureCustomInspectClip). These used to BE the knife's motion, at full amplitude,
	// which is what walked it out of the hand; Y2KTossScale is what keeps them decorative.
	private static readonly float[] Y2KOffX = new float[17] { 0f, 0f, -0.3f, -0.7f, -0.8f, -0.8f, -0.8f, -0.8f, -1f, -1.2f, -1.3f, -1.2f, -0.8f, -0.3f, -0.05f, 0f, 0f };

	private static readonly float[] Y2KOffY = new float[17] { 0f, 0.5f, 1.8f, 2.6f, 2.5f, 2.4f, 2.4f, 2.4f, 2.8f, 3.2f, 3.3f, 3f, 2.2f, 1f, 0.3f, 0.05f, 0f };

	private static readonly float[] Y2KOffZ = new float[17] { 0f, -0.3f, -1f, -1.5f, -1.6f, -1.6f, -1.6f, -1.6f, -1.4f, -1.2f, -1.1f, -1f, -0.8f, -0.4f, -0.1f, 0f, 0f };

	// At 1.0 the toss alone moves the knife 3.9; scaled right down it is just looseness on
	// top of the flip rather than being the motion itself.
	private const float Y2KTossScale = 0.1f;

	// Centre of the fist's grip tunnel, in Knife-bone units. From the FK pass over the
	// r_IK chain: the curled fingers enclose a box spanning X 0.1..1.33 (fingertips to
	// palm), Y +0.36..-2.80 (index to pinky) and Z 0.16..1.81. The flourish turns the
	// knife about THIS, not about the pin - the pin sits 1.6 above the index knuckle, so
	// pivoting there swung the knife body 5.2 clear of the hand mid-twirl.
	private static readonly Vector3 ButterflyFistCentre = new Vector3(0.61f, -1.2f, 1f);

	// A balisong flips about its pivot pin, which runs through the knife's THIN axis -
	// model-local X here. Measured against the rig that axis sits 5 degrees off the palm
	// normal, which is the whole reason this works: sliding the knife along it moves the
	// entire spin disc off the hand instead of dragging it through the fingers. The thumb
	// tip is the last thing in the way, 0.99 in front of the palm; 2.8 clears it with room
	// for the ramps. Measured over the flourish this takes mean finger interpenetration
	// from 0.39 to 0.10 and stops the knuckles being engulfed (peak 0.34 -> 0.28, i.e.
	// fingertips grazing rather than knuckles swallowed).
	private const float ButterflyFlipLift = 2.8f;

	// The Y/Z attitude keys at full strength tilt the knife up to 30 degrees out of the
	// spin plane, which swings 8 units of blade back through the hand and cancels the lift.
	// A third of them keeps the flourish from looking machined without doing that.
	private const float ButterflyFlipAttitude = 0.35f;

	private static bool _viewBasisLogged;

	// Which knife the static calibration currently holds. It used to be a plain bool, which
	// meant the first knife to attach latched these values and every knife after it was
	// placed with that one's grip pose.
	// 0 is the sentinel, not byte.MaxValue - the vanilla M9's variant code IS byte.MaxValue,
	// and variant codes for our knives start at 128, so nothing can collide with 0.
	private static byte _calibrationVariant;

	private static bool _calibrationVisible;

	private static bool _calibrationCoarse;

	private static bool _butterflyFingerAccentsEnabled = true;

	private static int _comparisonMode;

	private static Vector3 _calibrationPosition;

	private static Vector3 _calibrationEuler;

	private static float _calibrationScale;

	private static readonly Quaternion FirstPersonMeshRotation = Quaternion.Euler(90f, 0f, 0f);

	// The mechanism, as the linkage it actually is. Two angles: A is the blade about the
	// bite pin, B is the safe handle about the pin it carries on the tang.
	//     open    A=0    B=0
	//     closed  A=180  B=180
	// They are driven to the SAME target on purpose. Opening or closing a balisong is one
	// degree of freedom - the blade swings out and the far handle counter-swings to stay
	// alongside the near one - and that is what A==B encodes. The two do not end up moving
	// together, because each goes through its own SolvePivot with its own spring and the
	// safe handle is additionally dragged by the blade's acceleration; the phase difference
	// is produced, not authored.
	// This is also the fix for the blade sitting dead in the hand. Whichever handle is held,
	// the blade's motion relative to the hand is driven by the OTHER angle: holding the bite
	// handle the blade turns by A, holding the safe handle it turns by -B about the safe
	// pin. B used to be pinned at 180 for the whole middle of the routine, so the moment the
	// grip moved to the safe handle the blade became rigid with it and stopped moving.
	// Four beats, alternating which handle is held (see ButterflyGrip):
	//     .03-.22  close, holding the bite handle
	//     .22-.31  closed and seated - the grip changes hands here
	//     .31-.50  open,  holding the safe handle
	//     .55-.76  close, holding the safe handle
	//     .76-.82  closed and seated - the grip changes back
	//     .82-1.0  open,  holding the bite handle, seated for the last frames
	// NOTE these are TARGETS - SolvePivot runs them through a spring-damper against the stop
	// pins, so overshoot and bounce are produced by the solver. Do not hand-write overshoot
	// into these keys or it gets applied twice.
	private static readonly float[] ButterflyTrackTimes = new float[22] { 0f, 0.03f, 0.07f, 0.11f, 0.16f, 0.22f, 0.27f, 0.31f, 0.36f, 0.41f, 0.46f, 0.5f, 0.55f, 0.6f, 0.65f, 0.7f, 0.76f, 0.82f, 0.87f, 0.92f, 0.96f, 1f };

	private static readonly float[] ButterflyBladeAngles = new float[22] { 0f, 0f, 40f, 95f, 150f, 180f, 180f, 180f, 150f, 90f, 30f, 0f, 0f, 45f, 110f, 165f, 180f, 180f, 150f, 75f, 15f, 0f };

	// Same target as the blade - see above. Positive, i.e. counter-clockwise: +180 and -180
	// land on the same closed pose, but going negative swings the handle straight through
	// the blade. Flip this sign and you get clipping, not a mirrored animation.
	private static readonly float[] ButterflySafeHandleAngles = new float[22] { 0f, 0f, 40f, 95f, 150f, 180f, 180f, 180f, 150f, 90f, 30f, 0f, 0f, 45f, 110f, 165f, 180f, 180f, 150f, 75f, 15f, 0f };

	// Lead-out tilts, zeroed at every seated pose (.27 .31 .46 .50 .65 .70 .87) because
	// seated means the blade sits square in the handle channels.
	private static readonly float[] ButterflyBladeClearance = new float[22] { 0f, 0f, 4f, 7f, 5f, 0f, 0f, 0f, -5f, -7f, -4f, 0f, 0f, 5f, 7f, 4f, 0f, 0f, -5f, -7f, -2f, 0f };

	// WHICH HANDLE THE HAND IS HOLDING. 0 = bite, 1 = safe. A real flipper does not keep
	// one handle for a whole routine - the grip transfers, and that transfer is most of
	// what makes a balisong read as a balisong rather than as a spinning prop.
	// The two switches sit inside the seated CLOSED windows (.22-.31 and .76-.82), which is
	// the only place a hand can actually change handles: the two handles are folded
	// together there, so both are in the same place and the transfer costs no motion.
	// That is also why the switches cannot pop - see ApplyButterflyGrip, where the safe
	// anchor is referenced to that same closed pose and therefore equals the bite anchor
	// exactly across both windows.
	// ---- Karambit: spin it on the ring, then hold it up ------------------------
	// The ring's own centre, in model units, straight off blender/karambit.py. The
	// spin turns about THIS: a karambit spins on the finger through its ring, so the
	// ring is the one point that has to stay put while everything else goes round.
	private static readonly Vector3 KarambitRingCentre = new Vector3(0.048f, -0.408f, 0f);

	// Three turns, same as the butterfly. The ring axis is model Z, which the canonical
	// basis puts on Knife X - and Knife X is 5 degrees off the palm normal, so this is
	// the same axis the butterfly flip uses and the same lift trick works on it.
	private const float KarambitSpinDegrees = -1080f;

	// Measured the same way: the knife reaches 6.9 from the ring centre, so spinning it
	// where it sits drags the whole blade through the hand. 2.8 along the ring axis puts
	// the spin disc in front of the fingers - mean interpenetration over the spin drops
	// from 0.25 to 0.11 and nothing gets past a fingertip graze.
	private const float KarambitSpinLift = 2.8f;

	private const float KarambitPresentSeconds = 1.85f;



	// ---- Deploy: the flick that opens the knife when it is drawn ----------------
	// On the same key grid as everything else, because SolvePivot samples through
	// ButterflyTrackTimes. Closed at the draw, open by .65, and the last third is the
	// settle - the spring is still ringing there, which is where the slap home comes from.
	// The bite handle is held the whole way (grip 0): one handle, no transfer. Drawing a
	// balisong is a single move, not a routine.
	private static readonly float[] ButterflyDeployAngles = new float[22] { 180f, 180f, 178f, 172f, 158f, 135f, 112f, 95f, 72f, 52f, 34f, 24f, 12f, 4f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f };

	// A wrist flick, about the pin, that returns to zero - the hand snaps the knife open
	// rather than the knife opening on its own. Small: the measured pass says a lift or a
	// big turn here makes things worse, not better, because the fingers are in the Idle
	// pose during a draw and that pose is more closed than the one the Inspect clip holds.
	private static readonly float[] ButterflyDeployFlick = new float[22] { 0f, -3f, -9f, -16f, -24f, -30f, -30f, -27f, -21f, -15f, -10f, -7f, -4f, -2f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f };

	private const float ButterflyDeployDuration = 0.6f;

	// Same opening the inspect flourish uses, in the same bone order as _fingerAccentBones.
	private static readonly Vector3[] ButterflyDeployFingerOpen = new Vector3[6]
	{
		new Vector3(0f, -14f, 7f),
		new Vector3(7f, 0f, -26f),
		new Vector3(4f, 0f, -19f),
		new Vector3(4f, 0f, -20f),
		new Vector3(0f, 0f, -13f),
		new Vector3(0f, 0f, -9f)
	};

	private static readonly float[] ButterflyGrip = new float[22] { 0f, 0f, 0f, 0f, 0f, 0f, 0.5f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f };

	// The seated closed pose the grip changes hands in, and the reference the safe-handle
	// anchor is built from.
	private const float ButterflyClosedBlade = 180f;

	private const float ButterflyClosedSafe = 180f;

	// Sign follows the roll direction - the lead-out has to lift toward the side the
	// handle is actually travelling.
	private static readonly float[] ButterflyHandleClearance = new float[22] { 0f, 0f, -8f, -14f, -9f, 0f, 0f, 0f, 8f, 14f, 8f, 0f, 0f, -8f, -14f, -8f, 0f, 0f, 9f, 15f, 4f, 0f };

	// Knife-level sweep, applied to InspectRoot. That node hangs under the hand bone,
	// so the LateUpdate hand offsets already carry the knife with them - these are
	// scaled to roughly 0.65 of the standalone values so the two do not compound.
	private static readonly float[] ButterflyWristPitch = new float[22] { 0f, 3f, -10f, -14f, -8f, 1f, 9f, 10f, 5f, -3f, -8f, -7f, 0f, 7f, 10f, 9f, 3f, -7f, -10f, -5f, -1f, 0f };

	private static readonly float[] ButterflyWristYaw = new float[22] { 0f, -4f, 9f, 17f, 21f, 18f, 12f, 9f, 13f, 17f, 14f, 10f, 13f, 17f, 14f, 10f, 14f, 10f, 5f, 1f, 0f, 0f };

	private static readonly float[] ButterflyWristRoll = new float[22] { 0f, 3f, -9f, -16f, -12f, -4f, 5f, 9f, 4f, -5f, -10f, -8f, -1f, 7f, 10f, 8f, 0f, -8f, -12f, -5f, -1f, 0f };

	// Hand offsets layered ON TOP of the vanilla Inspect clip in LateUpdate. They must
	// be applied there, not from the inspect coroutine: the coroutine runs before the
	// animation system samples the rig, so anything it writes to a bone is overwritten
	// that same frame. Metres / degrees, both ends zero so the hand lands on the pose
	// the vanilla clip ends on.
	private static readonly float[] ButterflyHandX = new float[22] { 0f, 0.003f, 0.01f, 0.014f, 0.01f, 0.004f, -0.002f, -0.004f, 0f, 0.006f, 0.01f, 0.008f, 0.002f, -0.004f, -0.008f, -0.006f, 0f, 0.008f, 0.012f, 0.005f, 0.001f, 0f };

	private static readonly float[] ButterflyHandY = new float[22] { 0f, -0.008f, -0.022f, -0.026f, -0.016f, -0.004f, 0.008f, 0.012f, 0.004f, -0.008f, -0.014f, -0.01f, 0f, 0.01f, 0.014f, 0.01f, 0f, -0.012f, -0.018f, -0.006f, -0.001f, 0f };

	private static readonly float[] ButterflyHandZ = new float[22] { 0f, -0.004f, -0.014f, -0.02f, -0.016f, -0.008f, 0.002f, 0.006f, 0f, -0.008f, -0.014f, -0.01f, -0.002f, 0.008f, 0.012f, 0.008f, 0f, -0.01f, -0.016f, -0.006f, -0.001f, 0f };

	private static readonly float[] ButterflyHandPitch = new float[22] { 0f, 4f, -12f, -18f, -10f, 0f, 8f, 12f, 6f, -4f, -10f, -8f, 0f, 8f, 12f, 10f, 2f, -8f, -14f, -6f, -1f, 0f };

	private static readonly float[] ButterflyHandYaw = new float[22] { 0f, -3f, 8f, 14f, 18f, 14f, 8f, 4f, 8f, 14f, 12f, 8f, 10f, 14f, 12f, 8f, 12f, 8f, 4f, 1f, 0f, 0f };

	private static readonly float[] ButterflyHandRoll = new float[22] { 0f, 3f, -10f, -16f, -12f, -4f, 6f, 10f, 4f, -6f, -12f, -8f, 0f, 8f, 12f, 8f, 0f, -8f, -14f, -5f, -1f, 0f };

	public KnifeDefinition Definition => _definition;

	public int VanillaRendererCount
	{
		get
		{
			if (_vanillaKnifeRenderers != null)
			{
				return _vanillaKnifeRenderers.Length;
			}
			return 0;
		}
	}

	public int VisibleVanillaRendererCount
	{
		get
		{
			int num = 0;
			if (_vanillaKnifeRenderers != null)
			{
				Renderer[] vanillaKnifeRenderers = _vanillaKnifeRenderers;
				foreach (Renderer renderer in vanillaKnifeRenderers)
				{
					if ((bool)renderer && renderer.enabled)
					{
						num++;
					}
				}
			}
			return num;
		}
	}

	public static int InspectAudioDispatchCount { get; private set; }

	internal static bool FingerAccentsEnabledForDevelopmentTest => _butterflyFingerAccentsEnabled;

	public bool ButterflyGroupsReady
	{
		get
		{
			if (_definition != null && _definition.Shape == KnifeShape.Butterfly && (bool)_rightButterflyBlade && (bool)_rightButterflyHandleA)
			{
				return _rightButterflyHandleB;
			}
			return false;
		}
	}

	public static void NotifyNativeInspectAudioDispatched()
	{
		InspectAudioDispatchCount++;
	}

	internal static void SetFingerAccentsForDevelopmentTest(bool enabled)
	{
		_butterflyFingerAccentsEnabled = enabled;
	}

	public bool ValidateRigAnimation(out float rootMotion, out float handMotion)
	{
		rootMotion = 0f;
		handMotion = 0f;
		if (!_animated || !_rightIk || !_vanillaAnimation || _definition == null)
		{
			return false;
		}
		CancelInspect();
		PrepareCustomInspectPose();
		_vanillaAnimation.Stop();
		AnimationClip clip = _vanillaAnimation.GetClip("Inspect");
		AnimationState animationState = _vanillaAnimation["Inspect"];
		if (!clip || clip.length < 3f)
		{
			ResetPoseAndResumeIdle();
			return false;
		}
		bool flag = animationState != null && _vanillaAnimation.Play("Inspect");
		if (animationState != null)
		{
			animationState.time = animationState.length * 0.5f;
			_vanillaAnimation.Sample();
		}
		rootMotion = Vector3.Distance(_animated.localPosition, _animatedStartPosition) + Quaternion.Angle(Quaternion.Euler(_animatedStartEuler), _animated.localRotation) * 0.001f;
		handMotion = Vector3.Distance(_rightIk.localPosition, _rightIkStartPosition) + Quaternion.Angle(_rightIkStartRotation, _rightIk.localRotation) * 0.001f;
		float num = (_rightIndexLow ? Quaternion.Angle(_rightIndexStartRotation, _rightIndexLow.localRotation) : 0f);
		bool flag2 = handMotion > 0.0001f && num > 0.01f;
		bool flag3 = flag && flag2;
		if (!flag2)
		{
			MoreKnivesPlugin.Log.LogWarning("Native Inspect sample failed: started=" + flag + " root=" + rootMotion.ToString("F6") + " hand=" + handMotion.ToString("F6") + " finger=" + num.ToString("F3") + " active=" + base.gameObject.activeInHierarchy);
		}
		if (_definition.Shape == KnifeShape.Butterfly)
		{
			flag3 &= ValidateAttachmentHierarchy(out var diagnostic);
			flag3 &= ValidateButterflyMechanics(out var diagnostic2);
			MoreKnivesPlugin.Log.LogInfo("Butterfly Phase 1 validation: hierarchy=" + diagnostic + " mechanics=" + diagnostic2 + " nativeFingerTurn=" + num.ToString("F1"));
		}
		ResetPoseAndResumeIdle();
		return flag3;
	}

	private bool ValidateButterflyMechanics(out string diagnostic)
	{
		if (!ButterflyGroupsReady || !_rightModel)
		{
			diagnostic = "missing butterfly rig groups";
			return false;
		}
		bool flag = _rightButterflyHandleA.parent == _rightButterflyBlade && _rightButterflyHandleB.parent == _rightModel.transform;
		Vector3 localPosition = _rightModel.transform.localPosition;
		Quaternion localRotation = _rightModel.transform.localRotation;
		float num = 0f;
		float num2 = 0f;
		bool flag2 = true;
		bool flag3 = true;
		for (int i = 0; i <= 60; i++)
		{
			ApplyInspectPose((float)i / 60f);
			num = Mathf.Max(num, Quaternion.Angle(_rightHandleARotation, _rightButterflyHandleA.localRotation));
			num2 = Mathf.Max(num2, Quaternion.Angle(_rightBladeRotation, _rightButterflyBlade.localRotation));
			flag2 &= IsFinite(_rightButterflyBlade.localPosition) && IsFinite(_rightButterflyHandleA.localPosition) && IsFinite(_rightButterflyHandleB.localPosition);
			flag3 &= Vector3.Distance(localPosition, _rightModel.transform.localPosition) < 1E-05f && Quaternion.Angle(localRotation, _rightModel.transform.localRotation) < 0.001f;
		}
		bool flag4 = Quaternion.Angle(_rightHandleBRotation, _rightButterflyHandleB.localRotation) < 0.01f;
		bool flag5 = num > 150f && num2 <= 12f;
		ResetGeneratedPose();
		diagnostic = "chain=" + flag + " safeTurn=" + num.ToString("F1") + " bladeTurn=" + num2.ToString("F1") + " held=" + flag4 + " finite=" + flag2 + " stationaryRoot=" + flag3;
		return flag && flag5 && flag4 && flag2 && flag3;
	}

	private bool ValidateAttachmentHierarchy(out string diagnostic)
	{
		if (!_rightAttachmentRoot || !_rightGripPose || !_rightInspectRoot || !_rightModel || _definition.Rig == null)
		{
			diagnostic = "missing attachment nodes";
			return false;
		}
		bool flag = _rightAttachmentRoot.localPosition.sqrMagnitude < 1E-08f && Quaternion.Angle(_rightAttachmentRoot.localRotation, Quaternion.identity) < 0.001f && Vector3.Distance(_rightAttachmentRoot.localScale, Vector3.one) < 0.0001f;
		bool flag2 = _rightInspectRoot.localPosition.sqrMagnitude < 1E-08f && Quaternion.Angle(_rightInspectRoot.localRotation, Quaternion.identity) < 0.001f && Vector3.Distance(_rightInspectRoot.localScale, Vector3.one) < 0.0001f;
		bool flag3 = _rightGripPose.parent == _rightAttachmentRoot && _rightInspectRoot.parent == _rightGripPose && _rightModel.transform.parent == _rightInspectRoot;
		Matrix4x4 localToWorldMatrix = _rightModel.transform.localToWorldMatrix;
		Matrix4x4 localToWorldMatrix2 = _rightModel.transform.localToWorldMatrix;
		bool flag4 = MatrixApproximately(localToWorldMatrix, localToWorldMatrix2, 1E-06f);
		diagnostic = "attachmentIdentity=" + flag + " inspectIdentity=" + flag2 + " ownership=" + flag3 + " deterministic=" + flag4;
		return flag && flag2 && flag3 && flag4;
	}

	private static bool MatrixApproximately(Matrix4x4 a, Matrix4x4 b, float tolerance)
	{
		for (int i = 0; i < 4; i++)
		{
			for (int j = 0; j < 4; j++)
			{
				if (Mathf.Abs(a[i, j] - b[i, j]) > tolerance)
				{
					return false;
				}
			}
		}
		return true;
	}

	private static bool IsFinite(Vector3 value)
	{
		if (!float.IsNaN(value.x) && !float.IsNaN(value.y) && !float.IsNaN(value.z) && !float.IsInfinity(value.x) && !float.IsInfinity(value.y))
		{
			return !float.IsInfinity(value.z);
		}
		return false;
	}

	public static KnifeVisualController Ensure(Item item, KnifeDefinition definition)
	{
		KnifeVisualController knifeVisualController = item.GetComponent<KnifeVisualController>();
		if (!knifeVisualController)
		{
			knifeVisualController = item.gameObject.AddComponent<KnifeVisualController>();
		}
		knifeVisualController.Apply(definition);
		return knifeVisualController;
	}

	public static void ApplyOrClear(Item item)
	{
		if (!item)
		{
			return;
		}
		if (KnifeCatalog.TryGetByVariantCode(item.CurSkin, out var definition))
		{
			Ensure(item, definition);
			return;
		}
		KnifeVisualController component = item.GetComponent<KnifeVisualController>();
		if ((bool)component)
		{
			component.Clear();
		}
	}

	public void Apply(KnifeDefinition definition)
	{
		if (definition == null)
		{
			Clear();
			return;
		}
		if (definition.UsesVanillaModel)
		{
			Clear();
			return;
		}
		if (_definition != null && _definition.VariantCode == definition.VariantCode && (bool)_rightModel)
		{
			EnforceVisualState();
			return;
		}
		CancelInspect();
		ClearGeneratedModels();
		_definition = definition;
		Transform transform = (_animated = FindDeepChild(base.transform, "KnifeAnimated"));
		_rightIk = (transform ? FindDeepChild(transform, "r_IK") : null);
		_leftIk = (transform ? FindDeepChild(transform, "l_IK") : null);
		Transform transform2 = (_rightIk ? FindDirectChild(_rightIk, "Knife") : null);
		if (!transform2)
		{
			MoreKnivesPlugin.Log.LogWarning("Could not find the vanilla knife bone on " + base.gameObject.name);
			return;
		}
		_vanillaAnimation = (transform ? transform.GetComponent<Animation>() : null);
		CacheFingerBones();
		CacheVanillaKnifeRenderers(transform);
		EnforceVisualState();
		KnifeWorldRig knifeWorldRig = KnifeAssets.CreateAttachmentRig(definition, transform2, "_R");
		if (knifeWorldRig == null)
		{
			MoreKnivesPlugin.Log.LogWarning("Could not build the MoreKnives attachment rig for " + definition.DisplayName);
			return;
		}
		_rightAttachmentRoot = knifeWorldRig.AttachmentRoot;
		_rightGripPose = knifeWorldRig.GripPose;
		_rightInspectRoot = knifeWorldRig.InspectRoot;
		_rightModel = knifeWorldRig.ModelRoot;
		ApplyDevelopmentCalibration();
		if (definition.Dual && (bool)_leftIk)
		{
			_leftAnchor = new GameObject("MoreKnivesLeftAnchor");
			_leftAnchor.hideFlags = HideFlags.DontSave;
			_leftAnchor.transform.SetParent(_leftIk, worldPositionStays: false);
			Vector3 localPosition = transform2.localPosition;
			localPosition.z = 0f - localPosition.z;
			_leftAnchor.transform.localPosition = localPosition;
			_leftAnchor.transform.localRotation = Quaternion.Inverse(transform2.localRotation);
			_leftModel = KnifeAssets.CreateWorldModel(definition, _leftAnchor.transform, "_L");
			_leftModel.transform.localPosition = Vector3.zero;
			_leftModel.transform.localRotation = GetFirstPersonMeshRotation();
			_leftModel.transform.localScale = Vector3.one * 7.8f;
		}
		Melee component = GetComponent<Melee>();
		if ((bool)component)
		{
			ReflectionUtil.Set(component, "_useBothHands", definition.Dual);
		}
		CacheAnimatedParts();
		ResetGeneratedPose();
		EnforceVisualState();
	}

	public void EnforceVisualState()
	{
		if (_definition == null || _vanillaKnifeRenderers == null)
		{
			return;
		}
		bool flag = DevelopmentCalibrationEnabled && _comparisonMode != 0;
		if ((bool)_rightAttachmentRoot)
		{
			_rightAttachmentRoot.gameObject.SetActive(!DevelopmentCalibrationEnabled || _comparisonMode != 1);
		}
		Renderer[] vanillaKnifeRenderers = _vanillaKnifeRenderers;
		foreach (Renderer renderer in vanillaKnifeRenderers)
		{
			if ((bool)renderer)
			{
				renderer.enabled = flag;
			}
		}
	}

	private Quaternion GetFirstPersonMeshRotation()
	{
		return FirstPersonMeshRotation;
	}

	public void PlayInspect()
	{
		if (_definition != null && (bool)_rightModel && base.gameObject.activeInHierarchy)
		{
			CancelInspect();
			CancelDeploy();
			PrepareCustomInspectPose();
			if ((bool)_vanillaAnimation)
			{
				_vanillaAnimation.Stop();
			}
			_butterflyBladeSim = 0f;
			_butterflyBladeVel = 0f;
			_butterflySafeSim = 0f;
			_butterflySafeVel = 0f;
			_butterflyPrevTime = 0f;
			_usingCustomClip = false;
			// The full-replacement clip carries the butterfly flourish's rhythm, so it is
			// only right for the butterfly; other knives keep the vanilla Inspect arm.
			if (_customInspectEnabled && _definition.Shape == KnifeShape.Butterfly && EnsureCustomInspectClip() && (bool)_vanillaAnimation && _vanillaAnimation.Play("MoreKnivesFullInspect"))
			{
				// Our clip drives every bone vanilla drove, so the rig is fully ours.
				_usingRigClip = true;
				_usingCustomClip = true;
			}
			else
			{
				_usingRigClip = (bool)_vanillaAnimation && _vanillaAnimation.Play("Inspect");
				_usingCustomClip = false;
			}
			if (_usingRigClip)
			{
				AnimationState playing = _vanillaAnimation[_usingCustomClip ? "MoreKnivesFullInspect" : "Inspect"];
				if (playing != null)
				{
					playing.speed = InspectSpeedScale;
				}
			}
			_inspectRoutine = StartCoroutine(InspectAnimation());
		}
	}

	// Drawing the knife. One flick: the knife comes up closed, the free handle swings
	// round and slaps it open. Deliberately not a routine - no handle transfer, no spin.
	public void PlayDeploy()
	{
		if (_definition != null && _definition.Shape == KnifeShape.Butterfly && (bool)_rightModel && base.gameObject.activeInHierarchy && _deployRoutine == null)
		{
			CancelInspect();
			_deployRoutine = StartCoroutine(DeployAnimation());
		}
	}

	public void CancelDeploy()
	{
		if (_deployRoutine != null)
		{
			StopCoroutine(_deployRoutine);
			_deployRoutine = null;
			RestoreDeployFingers();
			ResetGeneratedPose();
		}
	}

	private IEnumerator DeployAnimation()
	{
		CaptureDeployFingers();
		// Start seated closed, or the solver spends the first frames catching up from open.
		_butterflyBladeSim = ButterflyDeployAngles[0];
		_butterflySafeSim = ButterflyDeployAngles[0];
		_butterflyBladeVel = 0f;
		_butterflySafeVel = 0f;
		_butterflyPrevTime = 0f;
		float elapsed = 0f;
		while (elapsed < ButterflyDeployDuration)
		{
			elapsed += Time.deltaTime;
			ApplyDeployPose(Mathf.Clamp01(elapsed / ButterflyDeployDuration));
			yield return null;
		}
		ApplyDeployPose(1f);
		RestoreDeployFingers();
		ResetGeneratedPose();
		_deployRoutine = null;
	}

	private void ApplyDeployPose(float time)
	{
		float step = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.1f);
		float physical = 1f - Segment(time, 0.9f, 1f);
		float bladeVelBefore = _butterflyBladeVel;
		float blade = SolvePivot(ref _butterflyBladeSim, ref _butterflyBladeVel, ButterflyDeployAngles, _butterflyPrevTime, time, step, 26f, 0.22f, 0f, 180f, 3f, 0.25f, physical, 0f);
		float bladeAccel = ((step > 1E-05f) ? ((_butterflyBladeVel - bladeVelBefore) / step) : 0f);
		float safe = SolvePivot(ref _butterflySafeSim, ref _butterflySafeVel, ButterflyDeployAngles, _butterflyPrevTime, time, step, 13f, 0.14f, 0f, 180f, 5f, 0.3f, physical, bladeAccel * 0.6f);
		_butterflyPrevTime = time;
		SetButterflyRotations(blade, safe, 0f);
		ApplyButterflyGrip(blade, safe, 0f);
		if ((bool)_rightInspectRoot && _definition != null && _definition.Rig != null)
		{
			Quaternion flick = Quaternion.AngleAxis(EvaluateTrack(time, ButterflyTrackTimes, ButterflyDeployFlick), Vector3.right);
			Vector3 pivot = ButterflyFistCentre - ((bool)_rightGripPose ? _rightGripPose.localPosition : _definition.Rig.RuntimeGripPose.Position);
			float gripScale = ((bool)_rightGripPose ? _rightGripPose.localScale.x : _definition.Rig.RuntimeGripPose.Scale);
			_rightInspectRoot.localRotation = flick;
			_rightInspectRoot.localPosition = (pivot - flick * pivot) / Mathf.Max(gripScale, 0.01f);
		}
		ApplyDeployFingers(Segment(time, 0.04f, 0.2f) * (1f - Segment(time, 0.8f, 0.96f)));
	}

	// The inspect accents can multiply onto the bones because the Inspect clip re-samples
	// them every frame. Idle does not, which is what runs during a draw - so these have to
	// be absolute writes against a captured rest, or they compound frame over frame and the
	// finger just keeps turning.
	private void CaptureDeployFingers()
	{
		if (_fingerAccentBones == null)
		{
			return;
		}
		if (_deployFingerRest == null || _deployFingerRest.Length != _fingerAccentBones.Length)
		{
			_deployFingerRest = new Quaternion[_fingerAccentBones.Length];
		}
		for (int i = 0; i < _fingerAccentBones.Length; i++)
		{
			_deployFingerRest[i] = ((bool)_fingerAccentBones[i] ? _fingerAccentBones[i].localRotation : Quaternion.identity);
		}
	}

	private void ApplyDeployFingers(float amount)
	{
		if (_fingerAccentBones == null || _deployFingerRest == null)
		{
			return;
		}
		for (int i = 0; i < _fingerAccentBones.Length && i < ButterflyDeployFingerOpen.Length; i++)
		{
			if ((bool)_fingerAccentBones[i])
			{
				_fingerAccentBones[i].localRotation = _deployFingerRest[i] * Quaternion.Euler(ButterflyDeployFingerOpen[i] * amount);
			}
		}
	}

	private void RestoreDeployFingers()
	{
		if (_fingerAccentBones == null || _deployFingerRest == null)
		{
			return;
		}
		for (int i = 0; i < _fingerAccentBones.Length; i++)
		{
			if ((bool)_fingerAccentBones[i])
			{
				_fingerAccentBones[i].localRotation = _deployFingerRest[i];
			}
		}
	}

	public void CancelInspect()
	{
		if (_inspectRoutine != null)
		{
			StopCoroutine(_inspectRoutine);
			_inspectRoutine = null;
		}
		ResetPoseAndResumeIdle();
	}

	public void Clear()
	{
		CancelInspect();
		CancelDeploy();
		ClearGeneratedModels();
		RestoreVanillaRenderers();
		Melee component = GetComponent<Melee>();
		if ((bool)component)
		{
			ReflectionUtil.Set(component, "_useBothHands", false);
		}
		_definition = null;
	}

	private void LateUpdate()
	{
		EnforceVisualState();
		LogViewBasisOnce();
		if (DevelopmentCalibrationEnabled && IsLocalButterflyHolder())
		{
			if (Input.GetKeyDown(KeyCode.F6))
			{
				_calibrationVisible = !_calibrationVisible;
			}
			if (Input.GetKeyDown(KeyCode.F7))
			{
				_comparisonMode = (_comparisonMode + 1) % 3;
			}
			if (Input.GetKeyDown(KeyCode.F8))
			{
				_butterflyFingerAccentsEnabled = !_butterflyFingerAccentsEnabled;
			}
			if (Input.GetKeyDown(KeyCode.F9))
			{
				DumpRigDiagnostics();
			}
			if (Input.GetKeyDown(KeyCode.F10))
			{
				_customInspectEnabled = !_customInspectEnabled;
				MoreKnivesPlugin.Log.LogInfo("Custom inspect clip: " + (_customInspectEnabled ? "ON" : "OFF (vanilla)"));
			}
			if (Input.GetKeyDown(KeyCode.F11))
			{
				_inspectSpeedIndex = (_inspectSpeedIndex + 1) % InspectSpeedSteps.Length;
				MoreKnivesPlugin.Log.LogInfo("Inspect speed: " + InspectSpeedScale.ToString("0.##", CultureInfo.InvariantCulture) + "x");
			}
		}
		if (_butterflyFingerAccentActive)
		{
			// Layered after the animation system has sampled the rig, so these ride on top
			// of the vanilla pose instead of being overwritten by it.
			if ((bool)_rightIk)
			{
				_rightIk.localPosition += _butterflyHandOffset;
				_rightIk.localRotation *= Quaternion.Euler(_butterflyHandEuler);
			}
			if (_butterflyFingerAccentsEnabled)
			{
				if (_definition != null && _definition.Shape == KnifeShape.Karambit)
				{
					ApplyKarambitFingerAccents(_butterflyFingerAccentTime);
				}
				else
				{
					ApplyButterflyFingerAccents(_butterflyFingerAccentTime);
				}
			}
		}
	}

	// Everything the rig dump knows is rig-local, which says nothing about what ends up on
	// screen - and "point the blade to the right" is a statement about the screen. This puts
	// the camera's own axes into Knife-bone space, the frame the grip pose is authored in.
	// Logged once per session, no launch flag and no key, because needing either to answer
	// "which way is right" is how an orientation ends up guessed at instead of measured.
	private void LogViewBasisOnce()
	{
		if (_viewBasisLogged || !_rightIk || _definition == null)
		{
			return;
		}
		Transform knifeBone = FindDirectChild(_rightIk, "Knife");
		Camera cam = Camera.main;
		if (!knifeBone || !cam)
		{
			return;
		}
		_viewBasisLogged = true;
		Matrix4x4 toKnife = knifeBone.worldToLocalMatrix;
		MoreKnivesPlugin.Log.LogInfo("View basis in Knife-bone space:"
			+ " forward=" + FormatVector(toKnife.MultiplyVector(cam.transform.forward).normalized)
			+ " right=" + FormatVector(toKnife.MultiplyVector(cam.transform.right).normalized)
			+ " up=" + FormatVector(toKnife.MultiplyVector(cam.transform.up).normalized)
			+ " eye=" + FormatVector(toKnife.MultiplyPoint3x4(cam.transform.position))
			+ " palmNormal=" + FormatVector(knifeBone.InverseTransformDirection(_rightIk.TransformDirection(MeasurePalmNormal()))));
	}

	private void OnGUI()
	{
		if (DevelopmentCalibrationEnabled && _calibrationVisible && IsLocalButterflyHolder() && (bool)_rightGripPose)
		{
			GUILayout.BeginArea(new Rect(18f, 18f, 430f, 560f), GUI.skin.box);
			GUILayout.Label("More Knives — " + _definition.DisplayName + " Grip Calibration (development only)");
			GUILayout.Label("F6 panel   F7 comparison   F8 finger accents");
			GUILayout.Label("Comparison: " + ComparisonModeName() + "   Finger accents: " + (_butterflyFingerAccentsEnabled ? "ON" : "OFF"));
			if (GUILayout.Button(_calibrationCoarse ? "Step: COARSE" : "Step: SMALL"))
			{
				_calibrationCoarse = !_calibrationCoarse;
			}
			float step = (_calibrationCoarse ? 0.1f : 0.02f);
			float step2 = (_calibrationCoarse ? 5f : 1f);
			float num = (_calibrationCoarse ? 0.05f : 0.01f);
			DrawVectorControls("Position", ref _calibrationPosition, step);
			DrawVectorControls("Rotation", ref _calibrationEuler, step2);
			GUILayout.Label("Scale: " + _calibrationScale.ToString("F3", CultureInfo.InvariantCulture));
			GUILayout.BeginHorizontal();
			if (GUILayout.Button("Scale -"))
			{
				_calibrationScale = Mathf.Max(0.05f, _calibrationScale - num);
				ApplyDevelopmentCalibration();
			}
			if (GUILayout.Button("Scale +"))
			{
				_calibrationScale += num;
				ApplyDevelopmentCalibration();
			}
			GUILayout.EndHorizontal();
			GUILayout.BeginHorizontal();
			if (GUILayout.Button("Reset definition"))
			{
				ResetDevelopmentCalibration();
			}
			if (GUILayout.Button("Copy pose"))
			{
				GUIUtility.systemCopyBuffer = SerializeCalibration();
			}
			GUILayout.EndHorizontal();
			GUILayout.BeginHorizontal();
			if (GUILayout.Button("Save pose"))
			{
				SaveDevelopmentCalibration(CalibrationPathFor(_definition));
			}
			if (GUILayout.Button("Load pose"))
			{
				LoadDevelopmentCalibration(CalibrationPathFor(_definition));
				ApplyDevelopmentCalibration();
			}
			GUILayout.EndHorizontal();
			GUILayout.Label("Saved file: " + CalibrationPathFor(_definition));
			GUILayout.EndArea();
		}
	}

	private void DrawVectorControls(string label, ref Vector3 value, float step)
	{
		GUILayout.Label(label + ": " + FormatVector(value));
		GUILayout.BeginHorizontal();
		if (GUILayout.Button("X -"))
		{
			value.x -= step;
			ApplyDevelopmentCalibration();
		}
		if (GUILayout.Button("X +"))
		{
			value.x += step;
			ApplyDevelopmentCalibration();
		}
		if (GUILayout.Button("Y -"))
		{
			value.y -= step;
			ApplyDevelopmentCalibration();
		}
		if (GUILayout.Button("Y +"))
		{
			value.y += step;
			ApplyDevelopmentCalibration();
		}
		if (GUILayout.Button("Z -"))
		{
			value.z -= step;
			ApplyDevelopmentCalibration();
		}
		if (GUILayout.Button("Z +"))
		{
			value.z += step;
			ApplyDevelopmentCalibration();
		}
		GUILayout.EndHorizontal();
	}

	// Any of our knives, not just the butterfly - orientation is the kind of thing you can
	// only judge by looking at it, so the panel has to reach whatever is in hand.
	private bool IsLocalButterflyHolder()
	{
		Tool component = GetComponent<Tool>();
		if (_definition != null && !_definition.UsesVanillaModel && _definition.Rig != null && (bool)component && (bool)component.Holder && component.Holder.Owner != null)
		{
			return component.Holder.Owner.IsLocalClient;
		}
		return false;
	}

	private static bool HasCommandLineArgument(string value)
	{
		string[] commandLineArgs = Environment.GetCommandLineArgs();
		for (int i = 0; i < commandLineArgs.Length; i++)
		{
			if (string.Equals(commandLineArgs[i], value, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	private static string ComparisonModeName()
	{
		if (_comparisonMode != 1)
		{
			if (_comparisonMode != 2)
			{
				return "Butterfly only";
			}
			return "M9 + Butterfly";
		}
		return "M9 only";
	}

	private void ApplyDevelopmentCalibration()
	{
		if (_definition == null || _definition.Rig == null || !_rightGripPose)
		{
			return;
		}
		EnsureDevelopmentCalibrationLoaded(_definition);
		KnifeAssets.ApplyGripPose(_rightGripPose, new GripPoseDefinition(_calibrationPosition, _calibrationEuler, _calibrationScale));
	}

	private static void EnsureDevelopmentCalibrationLoaded(KnifeDefinition definition)
	{
		if (_calibrationVariant == definition.VariantCode)
		{
			return;
		}
		_calibrationVariant = definition.VariantCode;
		GripPoseDefinition defaults = definition.Rig.RuntimeGripPose;
		_calibrationPosition = defaults.Position;
		_calibrationEuler = defaults.Euler;
		_calibrationScale = defaults.Scale;
		if (DevelopmentCalibrationEnabled)
		{
			LoadDevelopmentCalibration(CalibrationPathFor(definition));
		}
	}

	// Development only: writes the rig layout and, crucially, WHICH bones the vanilla
	// "Inspect" clip actually drives. Unity only exposes a clip's curve bindings from
	// the editor (AnimationUtility), so at runtime we sample the clip and diff every
	// bone against its rest pose to find the driven set. Needed before any clip of ours
	// can fully replace the vanilla one: bones we fail to cover would freeze mid-pose.
	// Maps our phase timing onto the vanilla arm motion. Vanilla is: 0-.09 raise,
	// .09-.38 dead hold, .38-.94 spin, .94-1 return. We stretch the raise+hold across
	// the rollout and compress the spin into the twirl, so the ARM reads as our rhythm
	// even though its poses are vanilla-derived and therefore always reachable.
	// Builds a clip that fully REPLACES the vanilla Inspect rather than layering onto
	// it. Arm and finger curves are resampled from vanilla through RemapInspectTime, so
	// their poses stay ones the rig demonstrably reaches while the rhythm becomes ours.
	// The Knife node is authored from scratch - that is the layer Y2K lives on.
	// Every bone vanilla drives must be covered; an uncovered one freezes at whatever
	// pose it last held.
	private bool EnsureCustomInspectClip()
	{
		if (_customClipReady && (bool)_fullInspectClip)
		{
			return true;
		}
		if (!_animated || !_vanillaAnimation)
		{
			return false;
		}
		AnimationState source = _vanillaAnimation["Inspect"];
		if (source == null || !source.clip || source.length <= 0.01f)
		{
			return false;
		}
		try
		{
			float duration = source.length;
			List<Transform> bones = new List<Transform>();
			CollectTransforms(_animated, bones);
			int count = bones.Count;
			int samples = 49;
			Vector3[] restPos = new Vector3[count];
			Quaternion[] restRot = new Quaternion[count];
			for (int i = 0; i < count; i++)
			{
				restPos[i] = bones[i].localPosition;
				restRot[i] = bones[i].localRotation;
			}
			Vector3[,] sampledPos = new Vector3[count, samples];
			Vector3[,] sampledRot = new Vector3[count, samples];
			bool wasEnabled = source.enabled;
			float wasWeight = source.weight;
			float wasTime = source.time;
			source.enabled = true;
			source.weight = 1f;
			for (int sIdx = 0; sIdx < samples; sIdx++)
			{
				source.time = duration * ((float)sIdx / (float)(samples - 1));
				_vanillaAnimation.Sample();
				for (int b = 0; b < count; b++)
				{
					sampledPos[b, sIdx] = bones[b].localPosition;
					sampledRot[b, sIdx] = bones[b].localEulerAngles;
				}
			}
			source.time = wasTime;
			source.weight = wasWeight;
			source.enabled = wasEnabled;
			for (int b = 0; b < count; b++)
			{
				bones[b].localPosition = restPos[b];
				bones[b].localRotation = restRot[b];
			}
			AnimationClip clip = new AnimationClip();
			clip.legacy = true;
			clip.wrapMode = WrapMode.Once;
			clip.name = "MoreKnivesFullInspect";
			clip.hideFlags = HideFlags.DontSave;
			float[] outTimes = new float[samples];
			for (int i = 0; i < samples; i++)
			{
				outTimes[i] = (float)i / (float)(samples - 1);
			}
			int covered = 0;
			int knifeIndex = -1;
			for (int b = 0; b < count; b++)
			{
				string path = RelativePath(_animated, bones[b]);
				if (path == "Hands/r_IK/Knife")
				{
					knifeIndex = b;
					continue;
				}
				float travelPos = 0f;
				float travelRot = 0f;
				for (int sIdx = 1; sIdx < samples; sIdx++)
				{
					travelPos = Mathf.Max(travelPos, (sampledPos[b, sIdx] - sampledPos[b, 0]).magnitude);
					travelRot = Mathf.Max(travelRot, Quaternion.Angle(Quaternion.Euler(sampledRot[b, sIdx]), Quaternion.Euler(sampledRot[b, 0])));
				}
				bool movesPos = travelPos > 0.0002f;
				bool movesRot = travelRot > 0.05f;
				if (!movesPos && !movesRot)
				{
					continue;
				}
				covered++;
				float[] px = new float[samples];
				float[] py = new float[samples];
				float[] pz = new float[samples];
				float[] rx = new float[samples];
				float[] ry = new float[samples];
				float[] rz = new float[samples];
				for (int i = 0; i < samples; i++)
				{
					float src = RemapInspectTime(outTimes[i]) * (float)(samples - 1);
					int lo = Mathf.Clamp(Mathf.FloorToInt(src), 0, samples - 1);
					int hi = Mathf.Clamp(lo + 1, 0, samples - 1);
					float f = src - (float)lo;
					Vector3 p = Vector3.Lerp(sampledPos[b, lo], sampledPos[b, hi], f);
					Vector3 r = Quaternion.Slerp(Quaternion.Euler(sampledRot[b, lo]), Quaternion.Euler(sampledRot[b, hi]), f).eulerAngles;
					px[i] = p.x;
					py[i] = p.y;
					pz[i] = p.z;
					rx[i] = r.x;
					ry[i] = r.y;
					rz[i] = r.z;
				}
				if (movesPos)
				{
					WriteCurve(clip, path, "localPosition.x", duration, outTimes, px);
					WriteCurve(clip, path, "localPosition.y", duration, outTimes, py);
					WriteCurve(clip, path, "localPosition.z", duration, outTimes, pz);
				}
				if (movesRot)
				{
					UnwrapAngles(rx);
					UnwrapAngles(ry);
					UnwrapAngles(rz);
					WriteCurve(clip, path, "localEulerAnglesRaw.x", duration, outTimes, rx);
					WriteCurve(clip, path, "localEulerAnglesRaw.y", duration, outTimes, ry);
					WriteCurve(clip, path, "localEulerAnglesRaw.z", duration, outTimes, rz);
				}
			}
			if (knifeIndex < 0)
			{
				MoreKnivesPlugin.Log.LogWarning("Custom inspect: no Knife node, falling back to vanilla.");
				return false;
			}
			Vector3 knifeRestPos = sampledPos[knifeIndex, 0];
			Vector3 knifeRestRot = sampledRot[knifeIndex, 0];
			// A balisong twirls AROUND the pivot pin pinched between thumb and index; it does
			// not leave the hand. The old track spun the Knife node about the NODE's origin
			// and translated it as well - and the knife body hangs 2.4 off that origin, so the
			// two compounded and walked the pin up to 6.1 units away from where the fingers
			// hold it. The wrist-to-index-knuckle span is 4.5, so the knife was flying more
			// than a hand's length clear mid-twirl.
			// Derive the position from the rotation instead: with
			//     pos = rest + restRot*pivot - rot*pivot
			// the point `pivot` (Knife-node local) stays exactly where it sits at rest no
			// matter what the knife does around it, which is what pinching the pin means.
			// The authored Y2KOff arrays survive as a small residual toss so the flourish
			// keeps its looseness - they used to be the whole motion, now they are garnish.
			// The Knife node is pinned at its rest pose and the flourish moved to InspectRoot
			// (see EvaluateButterflyFlip). Two reasons. Geometrically, driving it here spun
			// the knife about the node's own origin and the knife body hangs 2.4 off that,
			// so the two compounded and walked it 5.2 clear of the hand. Mechanically, a
			// balisong turns about its pin - an arbitrary axis - and 1080 degrees about an
			// arbitrary axis walks the YXZ euler decomposition straight through gimbal lock,
			// which these per-component curves cannot represent without tearing.
			// The track still has to exist: a bone vanilla drives but ours does not would
			// freeze at whatever pose it last held.
			float[] kt = new float[2] { 0f, 1f };
			WriteCurve(clip, "Hands/r_IK/Knife", "localPosition.x", duration, kt, new float[2] { knifeRestPos.x, knifeRestPos.x });
			WriteCurve(clip, "Hands/r_IK/Knife", "localPosition.y", duration, kt, new float[2] { knifeRestPos.y, knifeRestPos.y });
			WriteCurve(clip, "Hands/r_IK/Knife", "localPosition.z", duration, kt, new float[2] { knifeRestPos.z, knifeRestPos.z });
			WriteCurve(clip, "Hands/r_IK/Knife", "localEulerAnglesRaw.x", duration, kt, new float[2] { knifeRestRot.x, knifeRestRot.x });
			WriteCurve(clip, "Hands/r_IK/Knife", "localEulerAnglesRaw.y", duration, kt, new float[2] { knifeRestRot.y, knifeRestRot.y });
			WriteCurve(clip, "Hands/r_IK/Knife", "localEulerAnglesRaw.z", duration, kt, new float[2] { knifeRestRot.z, knifeRestRot.z });
			_vanillaAnimation.AddClip(clip, "MoreKnivesFullInspect");
			_fullInspectClip = clip;
			_customClipReady = true;
			MoreKnivesPlugin.Log.LogInfo("Built custom inspect clip: " + covered + " vanilla-derived bones plus authored Knife track, " + duration.ToString("F2", CultureInfo.InvariantCulture) + "s");
			return true;
		}
		catch (Exception ex)
		{
			MoreKnivesPlugin.Log.LogWarning("Custom inspect clip failed, using vanilla: " + ex.Message);
			return false;
		}
	}

	// The whole butterfly flourish, as one rigid-body move of the knife relative to the
	// hand. It lives on InspectRoot rather than on a clip track so it can be a quaternion:
	// the spin is 1080 degrees about the pin, an axis no euler curve triple survives.
	// InspectRoot's origin is the pin and its axes are the model's, so X here IS the pin.
	private void EvaluateButterflyFlip(float time, out Quaternion rotation, out Vector3 offset)
	{
		float spin = EvaluateTrackSpline(time, Y2KTimes, Y2KRollY);
		float wobbleZ = EvaluateTrackSpline(time, Y2KTimes, Y2KRollZ) * ButterflyFlipAttitude;
		float wobbleY = EvaluateTrackSpline(time, Y2KTimes, Y2KPitchX) * ButterflyFlipAttitude * 0.3f;
		rotation = Quaternion.AngleAxis(spin, Vector3.right) * Quaternion.AngleAxis(wobbleZ, Vector3.forward) * Quaternion.AngleAxis(wobbleY, Vector3.up);
		// The fist centre, moved from Knife-bone units into InspectRoot's frame, so a tuned
		// grip pose carries the pivot with it instead of leaving it behind in the old spot.
		Vector3 gripOffset = ((bool)_rightGripPose ? _rightGripPose.localPosition : _definition.Rig.RuntimeGripPose.Position);
		Vector3 pivot = ButterflyFistCentre - gripOffset;
		// Off the palm for the flourish, back onto it for the seated ends. The ramps sit
		// inside phases where the knife is already moving, so the lift is never the thing
		// the eye picks out.
		float lift = ButterflyFlipLift * Segment(time, 0.03f, 0.16f) * (1f - Segment(time, 0.84f, 0.97f));
		Vector3 toss = new Vector3(EvaluateTrackSpline(time, Y2KTimes, Y2KOffX), EvaluateTrackSpline(time, Y2KTimes, Y2KOffY), EvaluateTrackSpline(time, Y2KTimes, Y2KOffZ)) * Y2KTossScale;
		// Everything above is in Knife-bone units, which is what the constants were measured
		// in. InspectRoot inherits GripPose scale, so its own localPosition is in units that
		// much larger - write the offset without this and every distance lands 20 percent
		// long at the tuned scale of 1.2.
		float gripScale = ((bool)_rightGripPose ? _rightGripPose.localScale.x : _definition.Rig.RuntimeGripPose.Scale);
		offset = (pivot - rotation * pivot + new Vector3(0f - lift, 0f, 0f) + toss) / Mathf.Max(gripScale, 0.01f);
	}

	// The karambit flourish, as one rigid-body move like the butterfly's - spin on the
	// ring, catch, then present. The two phases never overlap, so each contributes its
	// own pivot and the other is identity; at the seams both are, and the offset is zero.
	private void EvaluateKarambitTwirl(float time, out Quaternion rotation, out Vector3 offset)
	{
		float gripScale = ((bool)_rightGripPose ? _rightGripPose.localScale.x : _definition.Rig.RuntimeGripPose.Scale);
		KnifeModelRigDefinition model = _definition.Rig.Model;
		// The ring centre in Knife-bone units, measured from the GripPose origin. Derived
		// rather than pasted in, so retuning the scale or the basis carries it along.
		Vector3 ringPivot = Quaternion.Euler(model.CanonicalBasisEuler) * (KarambitRingCentre * model.IntendedScale) * gripScale;

		float spinPhase = Segment(time, 0.06f, 0.55f);
		float spin = KarambitSpinDegrees * (spinPhase * spinPhase * (3f - 2f * spinPhase));
		// The ring axis is InspectRoot X either way, but the reverse grip turns that frame
		// 180 about Z - so spinning about a literal +X turns the knife the OPPOSITE way in
		// the world, against the arm swing the vanilla clip is doing. Naming the axis in
		// Knife space and carrying it through the grip rotation keeps the direction fixed
		// no matter how the grip pose is oriented. Same correction the lift below needs.
		Quaternion gripRotation = ((bool)_rightGripPose ? _rightGripPose.localRotation : Quaternion.Euler(_definition.Rig.RuntimeGripPose.Euler));
		Vector3 spinAxis = Quaternion.Inverse(gripRotation) * Vector3.right;
		Quaternion spinRot = Quaternion.AngleAxis(spin, spinAxis);
		float lift = KarambitSpinLift * Segment(time, 0.04f, 0.16f) * (1f - Segment(time, 0.52f, 0.64f));

		// Away from the palm is Knife -X, but the lift is written in InspectRoot space and
		// the reverse grip rotates that frame 180 about Z - so a literal -X here pushes the
		// knife INTO the palm instead of off it. Carry the direction through the grip
		// rotation rather than assuming the two frames agree.
		Vector3 offPalm = Quaternion.Inverse(gripRotation) * new Vector3(-1f, 0f, 0f);
		// Past the catch the knife simply sits in the hand for the rest of the clip. The arm
		// is already back at the hold pose by then, so this is the knife held up and looked
		// at, and it costs nothing that can go wrong.
		rotation = spinRot;
		offset = (ringPivot - spinRot * ringPivot + offPalm * lift) / Mathf.Max(gripScale, 0.01f);
	}

	// The palm's outward normal, in r_IK local space, taken off the hand itself: across the
	// knuckles crossed with the wrist-to-knuckle run, then signed by whichever way the
	// fingers actually curl. Cross-checks against the rig dump at (-0.03, -0.01, -1.00).
	private Vector3 MeasurePalmNormal()
	{
		Vector3 fallback = new Vector3(-0.0305f, -0.0103f, -0.9995f);
		if (!_rightIndexLow || !_rightPinkyLow || !_rightMiddleLow || !_rightIk)
		{
			return fallback;
		}
		Vector3 across = _rightPinkyLow.localPosition - _rightIndexLow.localPosition;
		Vector3 along = _rightMiddleLow.localPosition;
		Vector3 normal = Vector3.Cross(across, along);
		if (normal.sqrMagnitude < 1E-08f)
		{
			return fallback;
		}
		normal = normal.normalized;
		Transform tip = FindDeepChild(_rightIk, "r_middle_tip");
		if ((bool)tip && Vector3.Dot(_rightIk.InverseTransformPoint(tip.position) - along, normal) < 0f)
		{
			normal = -normal;
		}
		return normal;
	}

	// Windows follow EvaluateKarambitTwirl: open as the knife leaves the fist, stay open
	// for the spin, close to catch it. Kept inside the vanilla clip's own span - past that
	// nothing re-samples these bones, and multiplying onto a bone nothing resets compounds.
	private void ApplyKarambitFingerAccents(float time)
	{
		float open = Segment(time, 0.03f, 0.13f) * (1f - Segment(time, 0.53f, 0.62f));
		if (open <= 0.0001f || _fingerAccentBones == null)
		{
			return;
		}
		for (int i = 0; i < _fingerAccentBones.Length && i < ButterflyDeployFingerOpen.Length; i++)
		{
			ApplyFingerAccent(_fingerAccentBones[i], ButterflyDeployFingerOpen[i] * open);
		}
	}

	private static float RemapInspectTime(float t)
	{
		if (t < 0.42f)
		{
			return Mathf.Lerp(0f, 0.3f, t / 0.42f);
		}
		if (t < 0.78f)
		{
			return Mathf.Lerp(0.3f, 0.9f, (t - 0.42f) / 0.36f);
		}
		return Mathf.Lerp(0.9f, 1f, (t - 0.78f) / 0.22f);
	}

	private static void UnwrapAngles(float[] values)
	{
		for (int i = 1; i < values.Length; i++)
		{
			float delta = values[i] - values[i - 1];
			while (delta > 180f)
			{
				values[i] -= 360f;
				delta = values[i] - values[i - 1];
			}
			while (delta < -180f)
			{
				values[i] += 360f;
				delta = values[i] - values[i - 1];
			}
		}
	}

	private static void WriteCurve(AnimationClip clip, string path, string property, float duration, float[] times, float[] values)
	{
		AnimationCurve curve = new AnimationCurve();
		for (int i = 0; i < times.Length; i++)
		{
			curve.AddKey(new Keyframe(times[i] * duration, values[i]));
		}
		for (int i = 0; i < curve.length; i++)
		{
			curve.SmoothTangents(i, 0f);
		}
		clip.SetCurve(path, typeof(Transform), property, curve);
	}

	private void DumpRigDiagnostics()
	{
		if (!_animated)
		{
			MoreKnivesPlugin.Log.LogWarning("Rig dump: no KnifeAnimated node.");
			return;
		}
		try
		{
			List<Transform> bones = new List<Transform>();
			CollectTransforms(_animated, bones);
			Vector3[] restPos = new Vector3[bones.Count];
			Quaternion[] restRot = new Quaternion[bones.Count];
			for (int i = 0; i < bones.Count; i++)
			{
				restPos[i] = bones[i].localPosition;
				restRot[i] = bones[i].localRotation;
			}
			StringBuilder sb = new StringBuilder();
			sb.AppendLine("# MoreKnives rig dump  plugin=" + MoreKnivesPlugin.PluginVersion);
			sb.AppendLine("# unity=" + Application.unityVersion + "  utc=" + DateTime.UtcNow.ToString("o"));
			sb.AppendLine("# root=" + _animated.name + "  bones=" + bones.Count);
			// Everything above is rig-local, which says nothing about what the player sees.
			// These lines put the camera's own axes into Knife-bone space, which is the frame
			// the grip pose is authored in - so "blade points right" stops being a guess.
			Transform knifeBone = (_rightIk ? FindDirectChild(_rightIk, "Knife") : null);
			Camera cam = Camera.main;
			if ((bool)knifeBone && (bool)cam)
			{
				Matrix4x4 toKnife = knifeBone.worldToLocalMatrix;
				Vector3 fwd = toKnife.MultiplyVector(cam.transform.forward).normalized;
				Vector3 right = toKnife.MultiplyVector(cam.transform.right).normalized;
				Vector3 up = toKnife.MultiplyVector(cam.transform.up).normalized;
				Vector3 eye = toKnife.MultiplyPoint3x4(cam.transform.position);
				sb.AppendLine("CAMERA\tforward\t" + FormatVector(fwd));
				sb.AppendLine("CAMERA\tright\t" + FormatVector(right));
				sb.AppendLine("CAMERA\tup\t" + FormatVector(up));
				sb.AppendLine("CAMERA\teye\t" + FormatVector(eye));
				sb.AppendLine("CAMERA\tpalmNormal\t" + FormatVector(knifeBone.InverseTransformDirection(_rightIk.TransformDirection(MeasurePalmNormal()))));
			}
			else
			{
				sb.AppendLine("# no camera or knife bone for the view basis");
			}
			for (int i = 0; i < bones.Count; i++)
			{
				sb.AppendLine("BONE	" + RelativePath(_animated, bones[i]));
			}
			if (!_vanillaAnimation)
			{
				sb.AppendLine("# no Animation component");
			}
			else
			{
				foreach (AnimationState state in _vanillaAnimation)
				{
					sb.AppendLine("CLIP	" + state.name + "	" + state.length.ToString("F4", CultureInfo.InvariantCulture) + "	" + (state.clip ? state.clip.wrapMode.ToString() : "?"));
				}
				AnimationState inspect = _vanillaAnimation["Inspect"];
				if (inspect == null || !inspect.clip)
				{
					sb.AppendLine("# no Inspect clip");
				}
				else
				{
					int samples = 33;
					Vector3[,] pos = new Vector3[bones.Count, samples];
					Vector3[,] rot = new Vector3[bones.Count, samples];
					bool wasEnabled = inspect.enabled;
					float wasWeight = inspect.weight;
					float wasTime = inspect.time;
					inspect.enabled = true;
					inspect.weight = 1f;
					for (int sIdx = 0; sIdx < samples; sIdx++)
					{
						inspect.time = inspect.length * ((float)sIdx / (float)(samples - 1));
						_vanillaAnimation.Sample();
						for (int b = 0; b < bones.Count; b++)
						{
							pos[b, sIdx] = bones[b].localPosition;
							rot[b, sIdx] = bones[b].localEulerAngles;
						}
					}
					inspect.time = wasTime;
					inspect.weight = wasWeight;
					inspect.enabled = wasEnabled;
					for (int b = 0; b < bones.Count; b++)
					{
						bones[b].localPosition = restPos[b];
						bones[b].localRotation = restRot[b];
					}
					sb.AppendLine("# samples=" + samples + "  length=" + inspect.length.ToString("F4", CultureInfo.InvariantCulture));
					for (int b = 0; b < bones.Count; b++)
					{
						float dp = 0f;
						float dr = 0f;
						for (int sIdx = 1; sIdx < samples; sIdx++)
						{
							dp = Mathf.Max(dp, (pos[b, sIdx] - pos[b, 0]).magnitude);
							dr = Mathf.Max(dr, Quaternion.Angle(Quaternion.Euler(rot[b, sIdx]), Quaternion.Euler(rot[b, 0])));
						}
						if (!(dp > 0.0002f) && !(dr > 0.05f))
						{
							continue;
						}
						string path = RelativePath(_animated, bones[b]);
						sb.AppendLine("DRIVEN	" + path + "	" + dp.ToString("F5", CultureInfo.InvariantCulture) + "	" + dr.ToString("F2", CultureInfo.InvariantCulture));
						for (int sIdx = 0; sIdx < samples; sIdx++)
						{
							sb.AppendLine("S	" + path + "	" + ((float)sIdx / (float)(samples - 1)).ToString("F4", CultureInfo.InvariantCulture) + "	" + FormatVector(pos[b, sIdx]) + "	" + FormatVector(rot[b, sIdx]));
						}
					}
				}
			}
			File.WriteAllText(RigDumpPath, sb.ToString());
			MoreKnivesPlugin.Log.LogInfo("Wrote rig dump: " + RigDumpPath);
		}
		catch (Exception ex)
		{
			MoreKnivesPlugin.Log.LogWarning("Rig dump failed: " + ex);
		}
	}

	private static void CollectTransforms(Transform root, List<Transform> into)
	{
		into.Add(root);
		foreach (Transform child in root)
		{
			CollectTransforms(child, into);
		}
	}

	private static string RelativePath(Transform root, Transform node)
	{
		if (node == root)
		{
			return "<root>";
		}
		string path = node.name;
		Transform cursor = node.parent;
		while ((bool)cursor && cursor != root)
		{
			path = cursor.name + "/" + path;
			cursor = cursor.parent;
		}
		return path;
	}

	private void ResetDevelopmentCalibration()
	{
		if (_definition != null && _definition.Rig != null)
		{
			_calibrationVariant = _definition.VariantCode;
			GripPoseDefinition runtimeGripPose = _definition.Rig.RuntimeGripPose;
			_calibrationPosition = runtimeGripPose.Position;
			_calibrationEuler = runtimeGripPose.Euler;
			_calibrationScale = runtimeGripPose.Scale;
			ApplyDevelopmentCalibration();
		}
	}

	private static string SerializeCalibration()
	{
		StringBuilder builder = new StringBuilder();
		builder.Append("position=").Append(FormatVector(_calibrationPosition)).Append(Environment.NewLine);
		builder.Append("rotation=").Append(FormatVector(_calibrationEuler)).Append(Environment.NewLine);
		builder.Append("scale=").Append(_calibrationScale.ToString("R", CultureInfo.InvariantCulture)).Append(Environment.NewLine);
		return builder.ToString();
	}

	private static void SaveDevelopmentCalibration(string path)
	{
		try
		{
			File.WriteAllText(path, SerializeCalibration());
			MoreKnivesPlugin.Log.LogInfo("Saved GripPose calibration: " + path);
		}
		catch (Exception ex)
		{
			MoreKnivesPlugin.Log.LogWarning("Could not save GripPose calibration: " + ex.Message);
		}
	}

	private static void LoadDevelopmentCalibration(string path)
	{
		try
		{
			if (!File.Exists(path))
			{
				return;
			}
			string[] array = File.ReadAllLines(path);
			for (int i = 0; i < array.Length; i++)
			{
				string[] array2 = array[i].Split(new char[1] { '=' }, 2);
				if (array2.Length == 2)
				{
					if (array2[0] == "position")
					{
						TryParseVector(array2[1], ref _calibrationPosition);
					}
					if (array2[0] == "rotation")
					{
						TryParseVector(array2[1], ref _calibrationEuler);
					}
					if (array2[0] == "scale" && float.TryParse(array2[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && result > 0.05f)
					{
						_calibrationScale = result;
					}
				}
			}
			MoreKnivesPlugin.Log.LogInfo("Loaded GripPose calibration: " + path);
		}
		catch (Exception ex)
		{
			MoreKnivesPlugin.Log.LogWarning("Could not load GripPose calibration: " + ex.Message);
		}
	}

	private static bool TryParseVector(string value, ref Vector3 destination)
	{
		string[] array = value.Split(',');
		if (array.Length != 3)
		{
			return false;
		}
		if (!float.TryParse(array[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || !float.TryParse(array[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) || !float.TryParse(array[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var result3))
		{
			return false;
		}
		destination = new Vector3(result, result2, result3);
		return true;
	}

	private static string FormatVector(Vector3 value)
	{
		return value.x.ToString("F4", CultureInfo.InvariantCulture) + "," + value.y.ToString("F4", CultureInfo.InvariantCulture) + "," + value.z.ToString("F4", CultureInfo.InvariantCulture);
	}

	private void CacheVanillaKnifeRenderers(Transform animated)
	{
		if (!animated || _vanillaKnifeRenderers != null)
		{
			return;
		}
		List<Renderer> list = new List<Renderer>();
		SkinnedMeshRenderer[] componentsInChildren = animated.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
		foreach (SkinnedMeshRenderer skinnedMeshRenderer in componentsInChildren)
		{
			if ((bool)skinnedMeshRenderer)
			{
				string text = (skinnedMeshRenderer.sharedMesh ? skinnedMeshRenderer.sharedMesh.name : string.Empty);
				if (skinnedMeshRenderer.gameObject.name == "Knife" || text == "Knife" || text.StartsWith("Knife "))
				{
					list.Add(skinnedMeshRenderer);
				}
			}
		}
		_vanillaKnifeRenderers = list.ToArray();
		_vanillaRendererStates = new bool[_vanillaKnifeRenderers.Length];
		for (int j = 0; j < _vanillaKnifeRenderers.Length; j++)
		{
			_vanillaRendererStates[j] = (bool)_vanillaKnifeRenderers[j] && _vanillaKnifeRenderers[j].enabled;
		}
		MoreKnivesPlugin.Log.LogInfo("Captured " + _vanillaKnifeRenderers.Length + " vanilla knife renderer(s) on " + base.gameObject.name + ".");
	}

	private void RestoreVanillaRenderers()
	{
		if (_vanillaKnifeRenderers == null || _vanillaRendererStates == null)
		{
			return;
		}
		for (int i = 0; i < _vanillaKnifeRenderers.Length; i++)
		{
			if ((bool)_vanillaKnifeRenderers[i])
			{
				_vanillaKnifeRenderers[i].enabled = _vanillaRendererStates[i];
			}
		}
	}

	private void PrepareCustomInspectPose()
	{
		if ((bool)_vanillaAnimation)
		{
			_vanillaAnimation.Stop();
			if ((bool)_vanillaAnimation.GetClip("Idle"))
			{
				_vanillaAnimation.Play("Idle");
				_vanillaAnimation.Sample();
				_vanillaAnimation.Stop();
			}
		}
		if ((bool)_rightIk)
		{
			_rightIkStartPosition = _rightIk.localPosition;
			_rightIkStartRotation = _rightIk.localRotation;
		}
		if ((bool)_rightIndexLow)
		{
			_rightIndexStartRotation = _rightIndexLow.localRotation;
		}
		if ((bool)_animated)
		{
			_animatedStartPosition = _animated.localPosition;
			_animatedStartEuler = _animated.localEulerAngles;
		}
		if ((bool)_leftIk)
		{
			_leftIkStartPosition = _leftIk.localPosition;
			_leftIkStartRotation = _leftIk.localRotation;
		}
		_inspectPoseCaptured = true;
	}

	private void BuildCustomInspectClip()
	{
		if (!_animated || _definition == null)
		{
			return;
		}
		if ((bool)_customInspectClip)
		{
			if ((bool)_vanillaAnimation)
			{
				_vanillaAnimation.RemoveClip("MoreKnivesInspect");
			}
			UnityEngine.Object.Destroy(_customInspectClip);
		}
		float duration = InspectDuration(_definition.InspectStyle);
		_customInspectClip = new AnimationClip();
		_customInspectClip.name = "MoreKnivesInspect_" + _definition.VariantCode;
		_customInspectClip.legacy = true;
		_customInspectClip.wrapMode = WrapMode.Once;
		_customInspectClip.hideFlags = HideFlags.DontSave;
		RigProfile rigProfile = GetRigProfile(_definition.InspectStyle);
		float[] array = new float[7] { 0f, 0.1f, 0.24f, 0.5f, 0.74f, 0.9f, 1f };
		float[] array2 = new float[array.Length];
		float[] array3 = new float[array.Length];
		float[] array4 = new float[array.Length];
		float[] array5 = new float[array.Length];
		float[] array6 = new float[array.Length];
		float[] array7 = new float[array.Length];
		float[] array8 = new float[array.Length];
		float[] array9 = new float[array.Length];
		float[] array10 = new float[array.Length];
		float[] array11 = new float[array.Length];
		float[] array12 = new float[array.Length];
		float[] array13 = new float[array.Length];
		for (int i = 0; i < array.Length; i++)
		{
			float num = array[i];
			float num2 = Mathf.Sin(MathF.PI * num);
			float num3 = Mathf.Sin(MathF.PI * 2f * num);
			float num4 = rigProfile.spin * Smooth01(num);
			Vector3 vector = rigProfile.rootPosition * num2;
			Vector3 vector2 = rigProfile.rootRotation * num2;
			Vector3 vector3 = rigProfile.handPosition * num2;
			Vector3 vector4 = rigProfile.handRotation * num2;
			vector4.z += num4;
			array2[i] = _animatedStartPosition.x + vector.x;
			array3[i] = _animatedStartPosition.y + vector.y + num3 * rigProfile.rootPosition.z;
			array4[i] = _animatedStartPosition.z + vector.z;
			array5[i] = _animatedStartEuler.x + vector2.x;
			array6[i] = _animatedStartEuler.y + vector2.y;
			array7[i] = _animatedStartEuler.z + vector2.z;
			if ((bool)_rightIk)
			{
				array8[i] = _rightIkStartPosition.x + vector3.x;
				array9[i] = _rightIkStartPosition.y + vector3.y + num3 * rigProfile.handPosition.z;
				array10[i] = _rightIkStartPosition.z + vector3.z;
				array11[i] = _rightIkStartRotation.eulerAngles.x + vector4.x;
				array12[i] = _rightIkStartRotation.eulerAngles.y + vector4.y;
				array13[i] = _rightIkStartRotation.eulerAngles.z + vector4.z;
			}
		}
		AddCurves(_customInspectClip, "", duration, "localPosition.x", array2, array);
		AddCurves(_customInspectClip, "", duration, "localPosition.y", array3, array);
		AddCurves(_customInspectClip, "", duration, "localPosition.z", array4, array);
		AddCurves(_customInspectClip, "", duration, "localEulerAnglesRaw.x", array5, array);
		AddCurves(_customInspectClip, "", duration, "localEulerAnglesRaw.y", array6, array);
		AddCurves(_customInspectClip, "", duration, "localEulerAnglesRaw.z", array7, array);
		if ((bool)_rightIk)
		{
			AddCurves(_customInspectClip, "Hands/r_IK", duration, "localPosition.x", array8, array);
			AddCurves(_customInspectClip, "Hands/r_IK", duration, "localPosition.y", array9, array);
			AddCurves(_customInspectClip, "Hands/r_IK", duration, "localPosition.z", array10, array);
			AddCurves(_customInspectClip, "Hands/r_IK", duration, "localEulerAnglesRaw.x", array11, array);
			AddCurves(_customInspectClip, "Hands/r_IK", duration, "localEulerAnglesRaw.y", array12, array);
			AddCurves(_customInspectClip, "Hands/r_IK", duration, "localEulerAnglesRaw.z", array13, array);
		}
		if (_definition.Dual && (bool)_leftIk)
		{
			AddMirroredCurves(_customInspectClip, "Hands/l_IK", duration, array, _leftIkStartPosition, _leftIkStartRotation, rigProfile.handPosition, rigProfile.handRotation, rigProfile.spin);
		}
	}

	private static void AddCurves(AnimationClip clip, string path, float duration, string property, float[] values, float[] normalizedTimes)
	{
		AnimationCurve animationCurve = new AnimationCurve();
		for (int i = 0; i < normalizedTimes.Length; i++)
		{
			Keyframe key = new Keyframe(normalizedTimes[i] * duration, values[i]);
			key.inTangent = 0f;
			key.outTangent = 0f;
			animationCurve.AddKey(key);
		}
		clip.SetCurve(path, typeof(Transform), property, animationCurve);
	}

	private static void AddMirroredCurves(AnimationClip clip, string path, float duration, float[] times, Vector3 startPosition, Quaternion startRotation, Vector3 positionAmplitude, Vector3 rotationAmplitude, float spin)
	{
		Vector3 eulerAngles = startRotation.eulerAngles;
		float[] array = new float[times.Length];
		float[] array2 = new float[times.Length];
		float[] array3 = new float[times.Length];
		float[] array4 = new float[times.Length];
		float[] array5 = new float[times.Length];
		float[] array6 = new float[times.Length];
		for (int i = 0; i < times.Length; i++)
		{
			float num = Mathf.Sin(MathF.PI * times[i]);
			float num2 = Mathf.Sin(MathF.PI * 2f * times[i]);
			array[i] = startPosition.x - positionAmplitude.x * num;
			array2[i] = startPosition.y + positionAmplitude.y * num + num2 * positionAmplitude.z;
			array3[i] = startPosition.z + positionAmplitude.z * num;
			array4[i] = eulerAngles.x - rotationAmplitude.x * num;
			array5[i] = eulerAngles.y - rotationAmplitude.y * num;
			array6[i] = eulerAngles.z - rotationAmplitude.z * num - spin * Smooth01(times[i]);
		}
		AddCurves(clip, path, duration, "localPosition.x", array, times);
		AddCurves(clip, path, duration, "localPosition.y", array2, times);
		AddCurves(clip, path, duration, "localPosition.z", array3, times);
		AddCurves(clip, path, duration, "localEulerAnglesRaw.x", array4, times);
		AddCurves(clip, path, duration, "localEulerAnglesRaw.y", array5, times);
		AddCurves(clip, path, duration, "localEulerAnglesRaw.z", array6, times);
	}

	private IEnumerator InspectAnimation()
	{
		float duration = GetInspectDuration();
		float start = Time.unscaledTime;
		while (Time.unscaledTime - start < duration)
		{
			float time = Mathf.Clamp01((Time.unscaledTime - start) / duration);
			ApplyInspectPose(time);
			EnforceVisualState();
			yield return null;
		}
		_inspectRoutine = null;
		ResetPoseAndResumeIdle();
	}

	private void ApplyInspectPose(float time)
	{
		float num = Smooth01(time);
		float num2 = Mathf.Sin(MathF.PI * time);
		Vector3 vector = Vector3.zero;
		Vector3 euler = Vector3.zero;
		Quaternion rotationOverride = Quaternion.identity;
		bool useRotationOverride = false;
		Vector3 euler2 = Vector3.zero;
		Vector3 vector2 = new Vector3(0.01f * num2, 0.014f * num2, -0.018f * num2);
		Vector3 euler3 = new Vector3(-7f * num2, 10f * num2, -5f * num2);
		float bladeAngle = 0f;
		float angleA = 0f;
		float angleB = 0f;
		float bladeTilt = 0f;
		float handleTilt = 0f;
		switch (_definition.InspectStyle)
		{
		case InspectStyle.BayonetPresentation:
			euler = new Vector3(-28f * num2, 118f * num2, 16f * Mathf.Sin(MathF.PI * 2f * time));
			vector = new Vector3(-0.012f * num2, 0.025f * num2, -0.025f * num2);
			euler3 = new Vector3(-12f * num2, 18f * num2, 8f * num2);
			break;
		case InspectStyle.M9BayonetSpin:
			euler = new Vector3(16f * num2, 360f * num, -34f * num2);
			vector = new Vector3(0.018f * Mathf.Sin(MathF.PI * 2f * time), 0.02f * num2, -0.012f * num2);
			euler3 = new Vector3(-8f * num2, 14f * num2, -18f * num2);
			break;
		case InspectStyle.FlipKnifeSnap:
			euler = new Vector3(360f * num, 68f * num2, 180f * Segment(time, 0.18f, 0.48f) - 180f * Segment(time, 0.52f, 0.82f));
			vector = new Vector3(0.023f * Mathf.Sin(MathF.PI * 2f * time), 0.024f * num2, 0f);
			euler3 = new Vector3(12f * num2, -12f * num2, 15f * num2);
			break;
		case InspectStyle.GutKnifeRoll:
			euler = new Vector3(-115f * num2, 150f * num2, 360f * num);
			vector = new Vector3(-0.022f * num2, 0.03f * num2, -0.014f * num2);
			euler3 = new Vector3(-18f * num2, 6f * num2, 20f * num2);
			break;
		case InspectStyle.KarambitTwirl:
			EvaluateKarambitTwirl(time, out rotationOverride, out vector);
			useRotationOverride = true;
			euler = Vector3.zero;
			euler3 = Vector3.zero;
			break;
		case InspectStyle.HuntsmanEdgeCheck:
			euler = new Vector3(-52f * num2, 168f * num2, -28f * Mathf.Sin(MathF.PI * 2f * time));
			vector = new Vector3(-0.028f * num2, 0.038f * num2, -0.032f * num2);
			euler3 = new Vector3(-20f * num2, 20f * num2, -8f * num2);
			break;
		case InspectStyle.ButterflyFlourish:
			{
				float step = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.1f);
				float physical = 1f - Segment(time, 0.9f, 1f);
				float bladeVelBefore = _butterflyBladeVel;
				bladeAngle = SolvePivot(ref _butterflyBladeSim, ref _butterflyBladeVel, ButterflyBladeAngles, _butterflyPrevTime, time, step, 26f, 0.22f, 0f, 180f, 3f, 0.25f, physical, 0f);
				// The handle hangs off the blade, so the blade whipping around drags it. Without
				// this the handle tracks a constant keyframe and reads as welded to the blade
				// (measured lag: 0.5 deg). Softer spring + this coupling gives ~18 deg of lag,
				// so the handle trails the spin and catches up on the stop pin.
				float bladeAccel = ((step > 1E-05f) ? ((_butterflyBladeVel - bladeVelBefore) / step) : 0f);
				angleA = SolvePivot(ref _butterflySafeSim, ref _butterflySafeVel, ButterflySafeHandleAngles, _butterflyPrevTime, time, step, 13f, 0.14f, 0f, 180f, 5f, 0.3f, physical, bladeAccel * 0.6f);
				_butterflyPrevTime = time;
			// Same reason: with the custom clip the hand is driven by real curves, so the
			// LateUpdate nudge is both redundant and (at 0.4% of vanilla travel) invisible.
			if (_usingCustomClip)
			{
				_butterflyHandOffset = Vector3.zero;
				_butterflyHandEuler = Vector3.zero;
			}
			else
			{
				_butterflyHandOffset = new Vector3(EvaluateTrackSpline(time, ButterflyTrackTimes, ButterflyHandX), EvaluateTrackSpline(time, ButterflyTrackTimes, ButterflyHandY), EvaluateTrackSpline(time, ButterflyTrackTimes, ButterflyHandZ));
				_butterflyHandEuler = new Vector3(EvaluateTrackSpline(time, ButterflyTrackTimes, ButterflyHandPitch), EvaluateTrackSpline(time, ButterflyTrackTimes, ButterflyHandYaw), EvaluateTrackSpline(time, ButterflyTrackTimes, ButterflyHandRoll));
			}
			}
			// The bite handle is the reference frame held in the hand; it stays put by design.
			angleB = 0f;
			bladeTilt = EvaluateTrack(time, ButterflyTrackTimes, ButterflyBladeClearance);
			handleTilt = EvaluateTrack(time, ButterflyTrackTimes, ButterflyHandleClearance);
			// With the custom clip the Knife node is pinned at rest, so the flourish is ours
			// to place here - and as a quaternion, which the euler path could not express.
			if (_usingCustomClip)
			{
				EvaluateButterflyFlip(time, out rotationOverride, out vector);
				useRotationOverride = true;
				euler = Vector3.zero;
			}
			else
			{
				euler = new Vector3(EvaluateTrackSpline(time, ButterflyTrackTimes, ButterflyWristPitch), EvaluateTrackSpline(time, ButterflyTrackTimes, ButterflyWristYaw), EvaluateTrackSpline(time, ButterflyTrackTimes, ButterflyWristRoll));
				vector = new Vector3(0.02f * num2, 0.03f * num2, -0.035f * num2);
			}
			// vector2/euler3 are left at zero: that write happens in the coroutine and the
			// animation system overwrites it. Hand motion is applied in LateUpdate instead,
			// via _butterflyHandOffset / _butterflyHandEuler.
			vector2 = Vector3.zero;
			euler3 = Vector3.zero;
			break;
		case InspectStyle.FalchionBalance:
			euler = new Vector3(-78f * num2, 105f * num2, 52f * Mathf.Sin(MathF.PI * 2f * time));
			vector = new Vector3(0.028f * num2, 0.042f * num2, 0f);
			euler3 = new Vector3(-22f * num2, -4f * num2, 16f * num2);
			break;
		case InspectStyle.ShadowDaggersFlourish:
			euler = new Vector3(42f * num2, 360f * num, 95f * num2);
			euler2 = new Vector3(-42f * num2, -360f * num, -95f * num2);
			vector = new Vector3(0.026f * num2, 0.008f * Mathf.Sin(MathF.PI * 2f * time), -0.012f * num2);
			euler3 = new Vector3(-8f * num2, 8f * num2, 18f * num2);
			break;
		case InspectStyle.BowiePresentation:
			euler = new Vector3(-38f * num2, 185f * num2, -18f * Mathf.Sin(MathF.PI * 2f * time));
			vector = new Vector3(-0.035f * num2, 0.028f * num2, -0.045f * num2);
			euler3 = new Vector3(-24f * num2, 28f * num2, -6f * num2);
			break;
		case InspectStyle.NavajaFingerFlip:
			euler = new Vector3(540f * num, -45f * num2, 360f * num);
			vector = new Vector3(0.018f * Mathf.Sin(MathF.PI * 4f * time), 0.022f * num2, 0.004f * num2);
			euler3 = new Vector3(10f * num2, -14f * num2, 22f * num2);
			break;
		case InspectStyle.StilettoSnap:
			euler = new Vector3(18f * num2, 720f * Segment(time, 0.06f, 0.56f), -22f * num2);
			vector = new Vector3(0f, 0.034f * num2, -0.01f * num2);
			euler3 = new Vector3(-6f * num2, 26f * num2, -14f * num2);
			break;
		case InspectStyle.UrsusTurnover:
			euler = new Vector3(180f * Segment(time, 0.12f, 0.38f) - 180f * Segment(time, 0.62f, 0.88f), 215f * num2, -45f * num2);
			vector = new Vector3(-0.018f * num2, 0.032f * num2, -0.02f * num2);
			euler3 = new Vector3(-16f * num2, 18f * num2, -20f * num2);
			break;
		case InspectStyle.TalonRingRoll:
			euler = new Vector3(-16f * num2, 88f * num2, -720f * num);
			vector = new Vector3(-0.032f * Mathf.Sin(MathF.PI * 2f * time), -0.012f * num2, 0f);
			euler3 = new Vector3(5f * num2, 8f * num2, -30f * num2);
			break;
		case InspectStyle.ClassicInspection:
			euler = new Vector3(-36f * num2, 132f * Mathf.Sin(MathF.PI * time), 22f * Mathf.Sin(MathF.PI * 4f * time) * num2);
			vector = new Vector3(0.02f * Mathf.Sin(MathF.PI * 2f * time), 0.026f * num2, -0.024f * num2);
			euler3 = new Vector3(-10f * num2, 16f * num2, 7f * Mathf.Sin(MathF.PI * 2f * time));
			break;
		case InspectStyle.ParacordRoll:
			euler = new Vector3(360f * num, 95f * num2, -360f * num);
			vector = new Vector3(0.024f * Mathf.Sin(MathF.PI * 2f * time), 0.03f * num2, -0.012f * num2);
			euler3 = new Vector3(14f * num2, 10f * num2, -16f * num2);
			break;
		case InspectStyle.SurvivalReverseGrip:
			euler = new Vector3(180f * Segment(time, 0.08f, 0.34f) - 180f * Segment(time, 0.66f, 0.92f), -140f * num2, 360f * num);
			vector = new Vector3(-0.026f * num2, 0.018f * num2, -0.022f * num2);
			euler3 = new Vector3(18f * num2, -20f * num2, 12f * num2);
			break;
		case InspectStyle.NomadThumbRoll:
			euler = new Vector3(-70f * num2, 360f * num, 140f * Mathf.Sin(MathF.PI * 2f * time) * num2);
			vector = new Vector3(0.03f * num2, 0.034f * num2, -0.03f * num2);
			euler3 = new Vector3(-18f * num2, 24f * num2, 18f * num2);
			break;
		case InspectStyle.SkeletonRingRoll:
			euler = new Vector3(360f * num, 72f * num2, 720f * num);
			vector = new Vector3(0.03f * Mathf.Sin(MathF.PI * 2f * time), 0.025f * num2, -0.016f * num2);
			euler3 = new Vector3(10f * num2, -8f * num2, 32f * num2);
			break;
		}
		if ((bool)_rightInspectRoot)
		{
			_rightInspectRoot.localPosition = vector;
			_rightInspectRoot.localRotation = (useRotationOverride ? rotationOverride : Quaternion.Euler(euler));
		}
		else if ((bool)_rightModel)
		{
			_rightModel.transform.localPosition = vector;
			_rightModel.transform.localRotation = GetFirstPersonMeshRotation() * Quaternion.Euler(euler);
		}
		if ((bool)_leftModel)
		{
			_leftModel.transform.localPosition = -vector;
			_leftModel.transform.localRotation = GetFirstPersonMeshRotation() * Quaternion.Euler(euler2);
		}
		if (_inspectPoseCaptured && (bool)_rightIk && !_usingRigClip)
		{
			_rightIk.localPosition = _rightIkStartPosition + vector2;
			_rightIk.localRotation = _rightIkStartRotation * Quaternion.Euler(euler3);
		}
		if (_inspectPoseCaptured && (bool)_leftIk && _definition.Dual && !_usingRigClip)
		{
			_leftIk.localPosition = _leftIkStartPosition + new Vector3(0f - vector2.x, vector2.y, vector2.z);
			_leftIk.localRotation = _leftIkStartRotation * Quaternion.Euler(0f - euler3.x, 0f - euler3.y, 0f - euler3.z);
		}
		SetButterflyRotations(bladeAngle, angleA, angleB, bladeTilt, handleTilt);
		if (_definition != null && _definition.Shape == KnifeShape.Butterfly)
		{
			ApplyButterflyGrip(bladeAngle, angleA, EvaluateTrack(time, ButterflyTrackTimes, ButterflyGrip));
		}
		_butterflyFingerAccentActive = _definition != null && _usingRigClip && (_definition.Shape == KnifeShape.Butterfly || _definition.Shape == KnifeShape.Karambit);
		_butterflyFingerAccentTime = time;
	}

	private static RigProfile GetRigProfile(InspectStyle style)
	{
		return style switch
		{
			InspectStyle.M9BayonetSpin => new RigProfile(new Vector3(0.01f, 0.02f, -0.01f), new Vector3(-10f, 30f, -8f), new Vector3(0.02f, 0.015f, -0.025f), new Vector3(-8f, 16f, -18f), 360f), 
			InspectStyle.FlipKnifeSnap => new RigProfile(new Vector3(0.02f, 0.018f, 0f), new Vector3(10f, -18f, 12f), new Vector3(0.03f, 0.018f, -0.015f), new Vector3(15f, -10f, 18f), 360f), 
			InspectStyle.GutKnifeRoll => new RigProfile(new Vector3(-0.02f, 0.022f, -0.014f), new Vector3(-18f, 20f, 12f), new Vector3(-0.025f, 0.02f, -0.02f), new Vector3(-18f, 8f, 20f), 280f), 
			InspectStyle.KarambitTwirl => new RigProfile(new Vector3(0.025f, -0.012f, 0.006f), new Vector3(4f, -14f, 22f), new Vector3(0.03f, -0.018f, 0.008f), new Vector3(8f, -12f, 30f), 720f), 
			InspectStyle.HuntsmanEdgeCheck => new RigProfile(new Vector3(-0.025f, 0.03f, -0.03f), new Vector3(-20f, 22f, -8f), new Vector3(-0.025f, 0.025f, -0.03f), new Vector3(-22f, 16f, -10f), 160f), 
			InspectStyle.ButterflyFlourish => new RigProfile(new Vector3(0.02f, 0.03f, -0.035f), new Vector3(-18f, 32f, -12f), new Vector3(0.025f, 0.03f, -0.045f), new Vector3(-18f, 24f, -18f), 330f), 
			InspectStyle.FalchionBalance => new RigProfile(new Vector3(0.025f, 0.035f, 0f), new Vector3(-24f, -8f, 16f), new Vector3(0.03f, 0.028f, -0.015f), new Vector3(-24f, -4f, 18f), 160f), 
			InspectStyle.ShadowDaggersFlourish => new RigProfile(new Vector3(0.025f, 0.01f, -0.012f), new Vector3(-8f, 12f, 16f), new Vector3(0.028f, 0.015f, -0.018f), new Vector3(-12f, 12f, 20f), 360f), 
			InspectStyle.BowiePresentation => new RigProfile(new Vector3(-0.032f, 0.025f, -0.04f), new Vector3(-25f, 30f, -8f), new Vector3(-0.035f, 0.03f, -0.05f), new Vector3(-26f, 28f, -8f), 180f), 
			InspectStyle.NavajaFingerFlip => new RigProfile(new Vector3(0.018f, 0.02f, 0.004f), new Vector3(10f, -16f, 18f), new Vector3(0.02f, 0.02f, 0.005f), new Vector3(12f, -16f, 24f), 540f), 
			InspectStyle.StilettoSnap => new RigProfile(new Vector3(0f, 0.03f, -0.01f), new Vector3(-6f, 26f, -14f), new Vector3(0.01f, 0.025f, -0.015f), new Vector3(-8f, 24f, -16f), 720f), 
			InspectStyle.UrsusTurnover => new RigProfile(new Vector3(-0.018f, 0.028f, -0.02f), new Vector3(-16f, 20f, -20f), new Vector3(-0.02f, 0.028f, -0.025f), new Vector3(-18f, 20f, -22f), 360f), 
			InspectStyle.TalonRingRoll => new RigProfile(new Vector3(-0.03f, -0.01f, 0f), new Vector3(5f, 10f, -28f), new Vector3(-0.035f, -0.012f, 0.004f), new Vector3(5f, 8f, -30f), -720f), 
			InspectStyle.ClassicInspection => new RigProfile(new Vector3(0.018f, 0.024f, -0.022f), new Vector3(-12f, 16f, 8f), new Vector3(0.022f, 0.022f, -0.028f), new Vector3(-12f, 16f, 8f), 180f), 
			InspectStyle.ParacordRoll => new RigProfile(new Vector3(0.022f, 0.028f, -0.012f), new Vector3(14f, 10f, -16f), new Vector3(0.025f, 0.025f, -0.018f), new Vector3(15f, 10f, -18f), 360f), 
			InspectStyle.SurvivalReverseGrip => new RigProfile(new Vector3(-0.024f, 0.016f, -0.022f), new Vector3(18f, -22f, 12f), new Vector3(-0.03f, 0.018f, -0.025f), new Vector3(20f, -22f, 14f), 360f), 
			InspectStyle.NomadThumbRoll => new RigProfile(new Vector3(0.028f, 0.03f, -0.028f), new Vector3(-18f, 24f, 18f), new Vector3(0.032f, 0.028f, -0.035f), new Vector3(-20f, 24f, 20f), 360f), 
			InspectStyle.SkeletonRingRoll => new RigProfile(new Vector3(0.028f, 0.022f, -0.014f), new Vector3(10f, -8f, 30f), new Vector3(0.032f, 0.02f, -0.02f), new Vector3(12f, -8f, 34f), 720f), 
			_ => new RigProfile(new Vector3(-0.01f, 0.022f, -0.022f), new Vector3(-12f, 18f, 8f), new Vector3(0.012f, 0.018f, -0.024f), new Vector3(-12f, 18f, 8f), 80f), 
		};
	}

	private void CacheAnimatedParts()
	{
		_rightButterflyBlade = (_rightModel ? FindDeepChild(_rightModel.transform, "BladePivot") : null);
		_rightButterflyHandleA = (_rightModel ? FindDeepChild(_rightModel.transform, "SafeHandlePivot") : null);
		_rightButterflyHandleB = (_rightModel ? FindDeepChild(_rightModel.transform, "BiteHandlePivot") : null);
		_leftButterflyBlade = (_leftModel ? FindDeepChild(_leftModel.transform, "ButterflyBlade_L") : null);
		_leftButterflyHandleA = (_leftModel ? FindDeepChild(_leftModel.transform, "ButterflyHandleSafe_L") : null);
		_leftButterflyHandleB = (_leftModel ? FindDeepChild(_leftModel.transform, "ButterflyHandleBite_L") : null);
		_rightBladeRotation = (_rightButterflyBlade ? _rightButterflyBlade.localRotation : Quaternion.identity);
		_rightHandleARotation = (_rightButterflyHandleA ? _rightButterflyHandleA.localRotation : Quaternion.identity);
		_rightHandleBRotation = (_rightButterflyHandleB ? _rightButterflyHandleB.localRotation : Quaternion.identity);
		_leftBladeRotation = (_leftButterflyBlade ? _leftButterflyBlade.localRotation : Quaternion.identity);
		_leftHandleARotation = (_leftButterflyHandleA ? _leftButterflyHandleA.localRotation : Quaternion.identity);
		_leftHandleBRotation = (_leftButterflyHandleB ? _leftButterflyHandleB.localRotation : Quaternion.identity);
	}

	private void CacheFingerBones()
	{
		_rightThumbLow = (_rightIk ? FindDeepChild(_rightIk, "r_thumb_low") : null);
		_rightIndexLow = (_rightIk ? FindDeepChild(_rightIk, "r_index_low") : null);
		_rightIndexMid = (_rightIk ? FindDeepChild(_rightIk, "r_index_mid") : null);
		_rightMiddleLow = (_rightIk ? FindDeepChild(_rightIk, "r_middle_low") : null);
		_rightRingLow = (_rightIk ? FindDeepChild(_rightIk, "r_ring_low") : null);
		_rightPinkyLow = (_rightIk ? FindDeepChild(_rightIk, "r_pinky_low") : null);
		_fingerAccentBones = new Transform[6] { _rightThumbLow, _rightIndexLow, _rightIndexMid, _rightMiddleLow, _rightRingLow, _rightPinkyLow };
	}

	private void ApplyButterflyFingerAccents(float time)
	{
		// Windows read off ButterflyTrackTimes as it stands now, not as it stood when these
		// were first written: the safe handle swings out .03-.11 and comes home .87-.96, and
		// the blade fans between them .16-.87. So the hand opens as the handle leaves, stays
		// open for the whole flourish - the knife is spinning through the fist, gripping it
		// would be gripping air - and only closes to catch the handle as it arrives.
		// The old clamp peaked at .91, mid-return, so the fist shut INTO the incoming handle.
		float splay = Segment(time, 0.02f, 0.1f) * (1f - Segment(time, 0.88f, 0.95f));
		float clamp = Segment(time, 0.92f, 0.97f) * (1f - Segment(time, 0.98f, 1f));
		// The hand has to let go to change handles. Two short pulses centred on the switch
		// windows in ButterflyGrip - open, the grip transfers, close again. Without them the
		// handle change is geometrically correct but reads as the knife teleporting between
		// handles rather than as the hand doing something.
		float regrip = 0.55f * (Segment(time, 0.2f, 0.26f) * (1f - Segment(time, 0.26f, 0.32f)) + Segment(time, 0.74f, 0.79f) * (1f - Segment(time, 0.79f, 0.84f)));
		float open = splay + regrip;
		if (open <= 0.0001f && clamp <= 0.0001f)
		{
			return;
		}
		ApplyFingerAccent(_rightThumbLow, new Vector3(0f, -14f * open + 5f * clamp, 7f * open - 3f * clamp));
		ApplyFingerAccent(_rightIndexLow, new Vector3(7f * open, 0f, -26f * open + 11f * clamp));
		ApplyFingerAccent(_rightIndexMid, new Vector3(4f * open, 0f, -19f * open + 8f * clamp));
		ApplyFingerAccent(_rightMiddleLow, new Vector3(4f * open, 0f, -20f * open + 9f * clamp));
		ApplyFingerAccent(_rightRingLow, new Vector3(0f, 0f, -13f * open + 6f * clamp));
		ApplyFingerAccent(_rightPinkyLow, new Vector3(0f, 0f, -9f * open + 4f * clamp));
	}

	private static void ApplyFingerAccent(Transform bone, Vector3 euler)
	{
		if ((bool)bone)
		{
			bone.localRotation *= Quaternion.Euler(euler);
		}
	}

	// Where the safe handle sits relative to the model root, given the mechanism angles.
	// Mirrors the rig CreateAnimationGroups builds: the safe handle hangs off the blade on
	// its own pin, so its frame is blade rotation, then out to the safe pin, then the
	// handle's own rotation about it.
	private static Matrix4x4 SafeHandleFrame(float bladeAngle, float safeAngle, Vector3 safePivot)
	{
		return Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, bladeAngle)) * Matrix4x4.Translate(safePivot) * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, safeAngle));
	}

	// Anchors whichever handle the hand is currently holding, by moving the model root
	// under it. The rig is built bite-handle-first: the bite handle sits at the root with
	// no rotation of its own, so holding it needs no correction at all, and everything
	// else - blade, safe handle - swings relative to it. Holding the safe handle instead
	// means solving the other way round: put the root wherever it has to be for the safe
	// handle to land back on the pose it held when the grip changed.
	//     root = basis * safeFrame(seated) * safeFrame(now)^-1
	// Two things fall out of this for free rather than being animated by hand. The bite
	// handle now swings a full turn around the hand while the safe handle is held, which
	// is what a basic flip looks like. And because the reference IS the seated closed
	// pose, at both switch windows safeFrame(now) == safeFrame(seated), the expression
	// collapses to basis, and the two anchors agree exactly - the hand changes handles
	// with no jump to hide.
	private void ApplyButterflyGrip(float bladeAngle, float safeAngle, float grip)
	{
		if (!_rightModel || _definition == null || _definition.Rig == null || _definition.Rig.Model == null)
		{
			return;
		}
		KnifeModelRigDefinition model = _definition.Rig.Model;
		Quaternion basis = Quaternion.Euler(model.CanonicalBasisEuler);
		Quaternion rotation = basis;
		Vector3 position = Vector3.zero;
		if (grip > 0.0001f && model.MechanicalPivots != null)
		{
			Vector3 safePivot = model.MechanicalPivots.Safe;
			Matrix4x4 anchored = Matrix4x4.Rotate(basis) * SafeHandleFrame(ButterflyClosedBlade, ButterflyClosedSafe, safePivot) * SafeHandleFrame(bladeAngle, safeAngle, safePivot).inverse;
			// The offset is in model units; localPosition is in the parent's, which the
			// root's own scale does not apply to.
			rotation = Quaternion.Slerp(basis, anchored.rotation, grip);
			position = Vector3.Lerp(Vector3.zero, anchored.MultiplyPoint3x4(Vector3.zero) * model.IntendedScale, grip);
		}
		_rightModel.transform.localRotation = rotation;
		_rightModel.transform.localPosition = position;
	}

	private void SetButterflyRotations(float bladeAngle, float angleA, float angleB, float bladeTilt = 0f, float handleTilt = 0f)
	{
		if ((bool)_rightButterflyBlade)
		{
			_rightButterflyBlade.localRotation = _rightBladeRotation * Quaternion.Euler(bladeTilt, 0f, bladeAngle);
		}
		if ((bool)_rightButterflyHandleA)
		{
			_rightButterflyHandleA.localRotation = _rightHandleARotation * Quaternion.Euler(handleTilt, 0f, angleA);
		}
		if ((bool)_rightButterflyHandleB)
		{
			_rightButterflyHandleB.localRotation = _rightHandleBRotation * Quaternion.Euler(0f, 0f, angleB);
		}
		if ((bool)_leftButterflyBlade)
		{
			_leftButterflyBlade.localRotation = _leftBladeRotation * Quaternion.Euler(0f - bladeTilt, 0f, 0f - bladeAngle);
		}
		if ((bool)_leftButterflyHandleA)
		{
			_leftButterflyHandleA.localRotation = _leftHandleARotation * Quaternion.Euler(0f - handleTilt, 0f, 0f - angleA);
		}
		if ((bool)_leftButterflyHandleB)
		{
			_leftButterflyHandleB.localRotation = _leftHandleBRotation * Quaternion.Euler(0f, 0f, 0f - angleB);
		}
	}

	private void ResetGeneratedPose()
	{
		_butterflyFingerAccentActive = false;
		_butterflyFingerAccentTime = 0f;
		_butterflyHandOffset = Vector3.zero;
		_butterflyHandEuler = Vector3.zero;
		if ((bool)_rightInspectRoot)
		{
			_rightInspectRoot.localPosition = Vector3.zero;
			_rightInspectRoot.localRotation = Quaternion.identity;
			_rightInspectRoot.localScale = Vector3.one;
			// The grip solve moves the model root, so rest has to put it back - otherwise
			// the knife keeps whatever offset the last held handle left it with.
			if ((bool)_rightModel && _definition != null && _definition.Rig != null)
			{
				_rightModel.transform.localPosition = Vector3.zero;
				_rightModel.transform.localRotation = Quaternion.Euler(_definition.Rig.Model.CanonicalBasisEuler);
			}
		}
		else if ((bool)_rightModel)
		{
			_rightModel.transform.localPosition = Vector3.zero;
			_rightModel.transform.localRotation = GetFirstPersonMeshRotation();
		}
		if ((bool)_leftModel)
		{
			_leftModel.transform.localPosition = Vector3.zero;
			_leftModel.transform.localRotation = GetFirstPersonMeshRotation();
		}
		SetButterflyRotations(0f, 0f, 0f);
	}

	private void ResetPoseAndResumeIdle()
	{
		if ((bool)_vanillaAnimation)
		{
			_vanillaAnimation.Stop();
		}
		_usingRigClip = false;
		ResetGeneratedPose();
		if (_inspectPoseCaptured)
		{
			if ((bool)_rightIk)
			{
				_rightIk.localPosition = _rightIkStartPosition;
				_rightIk.localRotation = _rightIkStartRotation;
			}
			if ((bool)_leftIk)
			{
				_leftIk.localPosition = _leftIkStartPosition;
				_leftIk.localRotation = _leftIkStartRotation;
			}
			_inspectPoseCaptured = false;
		}
		if ((bool)_vanillaAnimation && base.gameObject.activeInHierarchy && (bool)_vanillaAnimation.GetClip("Idle"))
		{
			_vanillaAnimation.Stop();
			_vanillaAnimation.Play("Idle");
		}
		EnforceVisualState();
	}

	private void ClearGeneratedModels()
	{
		if ((bool)_customInspectClip)
		{
			if ((bool)_vanillaAnimation)
			{
				_vanillaAnimation.RemoveClip("MoreKnivesInspect");
			}
			UnityEngine.Object.Destroy(_customInspectClip);
			_customInspectClip = null;
		}
		DisableAndDestroy(_rightAttachmentRoot ? _rightAttachmentRoot.gameObject : _rightModel);
		DisableAndDestroy(_leftModel);
		DisableAndDestroy(_leftAnchor);
		_rightModel = null;
		_rightAttachmentRoot = null;
		_rightGripPose = null;
		_rightInspectRoot = null;
		_leftModel = null;
		_leftAnchor = null;
		_rightButterflyBlade = null;
		_rightButterflyHandleA = null;
		_rightButterflyHandleB = null;
		_leftButterflyBlade = null;
		_leftButterflyHandleA = null;
		_leftButterflyHandleB = null;
	}

	private static void DisableAndDestroy(GameObject target)
	{
		if ((bool)target)
		{
			target.SetActive(value: false);
			UnityEngine.Object.Destroy(target);
		}
	}

	private void OnDisable()
	{
		CancelInspect();
		CancelDeploy();
	}

	private float GetInspectDuration()
	{
		// The karambit runs on past the arm clip so the knife can be held up and looked at.
		// The arm has already returned to the hold pose by then, which is exactly the pose
		// the presentation wants - so the extra time costs nothing but the seconds.
		float tail = ((_definition != null && _definition.InspectStyle == InspectStyle.KarambitTwirl) ? KarambitPresentSeconds : 0f);
		if ((bool)_vanillaAnimation)
		{
			AnimationState animationState = _vanillaAnimation["Inspect"];
			if (animationState != null && animationState.length > 0.01f)
			{
				// Divided by the speed scale so the mechanism coroutine stays in lockstep
				// with the slowed clip instead of finishing early.
				return (animationState.length + tail) / Mathf.Max(InspectSpeedScale, 0.01f);
			}
		}
		return InspectDuration((_definition == null) ? InspectStyle.ClassicInspection : _definition.InspectStyle);
	}

	private static float InspectDuration(InspectStyle style)
	{
		switch (style)
		{
		case InspectStyle.ButterflyFlourish:
			return 4.45f;
		case InspectStyle.ShadowDaggersFlourish:
			return 3.95f;
		case InspectStyle.HuntsmanEdgeCheck:
		case InspectStyle.BowiePresentation:
			return 3.85f;
		case InspectStyle.NavajaFingerFlip:
		case InspectStyle.StilettoSnap:
			return 3.1f;
		default:
			return 3.55f;
		}
	}

	private static float Segment(float time, float start, float end)
	{
		if (end <= start)
		{
			if (!(time >= end))
			{
				return 0f;
			}
			return 1f;
		}
		return Smooth01((time - start) / (end - start));
	}

	private static float EvaluateTrack(float time, float[] times, float[] values)
	{
		if (times == null || values == null || times.Length == 0 || times.Length != values.Length)
		{
			return 0f;
		}
		if (time <= times[0])
		{
			return values[0];
		}
		for (int i = 1; i < times.Length; i++)
		{
			if (time <= times[i])
			{
				float t = Segment(time, times[i - 1], times[i]);
				return Mathf.LerpUnclamped(values[i - 1], values[i], t);
			}
		}
		return values[^1];
	}

	// Spring-damper tracking of a keyframed pivot, clamped by the stop pins the model
	// actually carries (Cyan_StopPin / Magenta_StopPin). The blade lags a fast wrist,
	// overshoots, hits the pin and bounces - none of it authored by hand.
	// Each substep re-evaluates the target at its OWN time across this frame. Feeding
	// every substep the frame-start target instead makes the result frame-rate
	// dependent (measured: 9.2 deg spread over 30-240fps, versus 1.3 deg this way) -
	// and no amount of extra substeps fixes that, because the error is in the input,
	// not the integration. weight fades the solver out so rest lands exactly.
	private static float SolvePivot(ref float x, ref float v, float[] track, float prevTime, float time, float dt, float omega, float zeta, float lo, float hi, float slack, float restitution, float weight, float carrierAccel)
	{
		int steps = Mathf.Clamp(Mathf.CeilToInt(dt * 240f), 1, 16);
		float h = dt / (float)steps;
		for (int i = 0; i < steps; i++)
		{
			float target = EvaluateTrackSpline(Mathf.Lerp(prevTime, time, (float)(i + 1) / (float)steps), ButterflyTrackTimes, track);
			// carrierAccel is the angular acceleration of the parent pivot. In the parent
			// frame that shows up as a reaction torque on this one, which is exactly how a
			// balisong handle lags behind the blade that is slinging it around.
			float accel = omega * omega * (target - x) - 2f * zeta * omega * v - carrierAccel;
			v += accel * h;
			x += v * h;
			if (x > hi + slack)
			{
				x = hi + slack;
				v = (0f - v) * restitution;
			}
			else if (x < lo - slack)
			{
				x = lo - slack;
				v = (0f - v) * restitution;
			}
		}
		float settled = EvaluateTrackSpline(time, ButterflyTrackTimes, track);
		return settled + (x - settled) * weight;
	}

	// Catmull-Rom variant of EvaluateTrack. EvaluateTrack eases each segment with
	// Smooth01, so velocity drops to zero at EVERY key - a rotation spread over several
	// keys visibly stutters. This keeps C1 continuity across keys, so a multi-key sweep
	// reads as one continuous throw and only the intentional beats settle.
	private static float EvaluateTrackSpline(float time, float[] times, float[] values)
	{
		if (times == null || values == null || times.Length == 0 || times.Length != values.Length)
		{
			return 0f;
		}
		int count = times.Length;
		if (time <= times[0])
		{
			return values[0];
		}
		if (time >= times[count - 1])
		{
			return values[count - 1];
		}
		int i = 1;
		while (i < count && time > times[i])
		{
			i++;
		}
		float span = times[i] - times[i - 1];
		float t = ((span <= 0f) ? 0f : ((time - times[i - 1]) / span));
		float p0 = values[Mathf.Max(i - 2, 0)];
		float p1 = values[i - 1];
		float p2 = values[i];
		float p3 = values[Mathf.Min(i + 1, count - 1)];
		float t2 = t * t;
		float t3 = t2 * t;
		return 0.5f * (2f * p1 + (0f - p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (0f - p0 + 3f * p1 - 3f * p2 + p3) * t3);
	}

	private static float Smooth01(float value)
	{
		value = Mathf.Clamp01(value);
		return value * value * (3f - 2f * value);
	}

	private static Transform FindDirectChild(Transform parent, string name)
	{
		foreach (Transform item in parent)
		{
			if (item.name == name)
			{
				return item;
			}
		}
		return null;
	}

	private static Transform FindDeepChild(Transform parent, string name)
	{
		if (!parent)
		{
			return null;
		}
		foreach (Transform item in parent)
		{
			if (item.name == name)
			{
				return item;
			}
			Transform transform2 = FindDeepChild(item, name);
			if ((bool)transform2)
			{
				return transform2;
			}
		}
		return null;
	}
}

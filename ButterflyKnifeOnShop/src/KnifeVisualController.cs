using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using BepInEx;
using FishNet.Connection;
using FishNet.Object;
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
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			//IL_0008: Unknown result type (might be due to invalid IL or missing references)
			//IL_0009: Unknown result type (might be due to invalid IL or missing references)
			//IL_000f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0010: Unknown result type (might be due to invalid IL or missing references)
			//IL_0016: Unknown result type (might be due to invalid IL or missing references)
			//IL_0018: Unknown result type (might be due to invalid IL or missing references)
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

	private float _butterflyFingerAccentTime;

	private static readonly bool DevelopmentCalibrationEnabled = HasCommandLineArgument("-moreknives-gripcalibration");

	private static readonly string CalibrationPath = Path.Combine(Paths.ConfigPath, "MoreKnives.ButterflyGripPose.txt");

	private static bool _calibrationLoaded;

	private static bool _calibrationVisible;

	private static bool _calibrationCoarse;

	private static bool _butterflyFingerAccentsEnabled = true;

	private static int _comparisonMode;

	private static Vector3 _calibrationPosition;

	private static Vector3 _calibrationEuler;

	private static float _calibrationScale;

	private static readonly Quaternion FirstPersonMeshRotation = Quaternion.Euler(90f, 0f, 0f);

	private static readonly float[] ButterflyTrackTimes = new float[10] { 0f, 0.06f, 0.16f, 0.3f, 0.44f, 0.52f, 0.66f, 0.8f, 0.9f, 1f };

	private static readonly float[] ButterflyBladeAngles = new float[10] { 0f, 0f, 4f, -6f, 0f, 0f, 8f, -5f, 0f, 0f };

	private static readonly float[] ButterflySafeHandleAngles = new float[10] { 0f, 0f, 90f, 245f, 360f, 360f, 205f, -25f, 0f, 0f };

	private static readonly float[] ButterflyBladeClearance = new float[10] { 0f, 0f, 3f, 6f, 2f, 0f, -4f, -2f, 0f, 0f };

	private static readonly float[] ButterflyHandleClearance = new float[10] { 0f, 0f, 10f, 20f, 8f, 0f, -16f, -8f, 0f, 0f };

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
				foreach (Renderer val in vanillaKnifeRenderers)
				{
					if (Object.op_Implicit((Object)(object)val) && val.enabled)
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
			if (_definition != null && _definition.Shape == KnifeShape.Butterfly && Object.op_Implicit((Object)(object)_rightButterflyBlade) && Object.op_Implicit((Object)(object)_rightButterflyHandleA))
			{
				return Object.op_Implicit((Object)(object)_rightButterflyHandleB);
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
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0100: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Unknown result type (might be due to invalid IL or missing references)
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		rootMotion = 0f;
		handMotion = 0f;
		if (!Object.op_Implicit((Object)(object)_animated) || !Object.op_Implicit((Object)(object)_rightIk) || !Object.op_Implicit((Object)(object)_vanillaAnimation) || _definition == null)
		{
			return false;
		}
		CancelInspect();
		PrepareCustomInspectPose();
		_vanillaAnimation.Stop();
		AnimationClip clip = _vanillaAnimation.GetClip("Inspect");
		AnimationState val = _vanillaAnimation["Inspect"];
		if (!Object.op_Implicit((Object)(object)clip) || clip.length < 3f)
		{
			ResetPoseAndResumeIdle();
			return false;
		}
		bool flag = (TrackedReference)(object)val != (TrackedReference)null && _vanillaAnimation.Play("Inspect");
		if ((TrackedReference)(object)val != (TrackedReference)null)
		{
			val.time = val.length * 0.5f;
			_vanillaAnimation.Sample();
		}
		rootMotion = Vector3.Distance(_animated.localPosition, _animatedStartPosition) + Quaternion.Angle(Quaternion.Euler(_animatedStartEuler), _animated.localRotation) * 0.001f;
		handMotion = Vector3.Distance(_rightIk.localPosition, _rightIkStartPosition) + Quaternion.Angle(_rightIkStartRotation, _rightIk.localRotation) * 0.001f;
		float num = (Object.op_Implicit((Object)(object)_rightIndexLow) ? Quaternion.Angle(_rightIndexStartRotation, _rightIndexLow.localRotation) : 0f);
		bool flag2 = handMotion > 0.0001f && num > 0.01f;
		bool flag3 = flag && flag2;
		if (!flag2)
		{
			MoreKnivesPlugin.Log.LogWarning((object)("Native Inspect sample failed: started=" + flag + " root=" + rootMotion.ToString("F6") + " hand=" + handMotion.ToString("F6") + " finger=" + num.ToString("F3") + " active=" + ((Component)this).gameObject.activeInHierarchy));
		}
		if (_definition.Shape == KnifeShape.Butterfly)
		{
			flag3 &= ValidateAttachmentHierarchy(out var diagnostic);
			flag3 &= ValidateButterflyMechanics(out var diagnostic2);
			MoreKnivesPlugin.Log.LogInfo((object)("Butterfly Phase 1 validation: hierarchy=" + diagnostic + " mechanics=" + diagnostic2 + " nativeFingerTurn=" + num.ToString("F1")));
		}
		ResetPoseAndResumeIdle();
		return flag3;
	}

	private bool ValidateButterflyMechanics(out string diagnostic)
	{
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_0144: Unknown result type (might be due to invalid IL or missing references)
		if (!ButterflyGroupsReady || !Object.op_Implicit((Object)(object)_rightModel))
		{
			diagnostic = "missing butterfly rig groups";
			return false;
		}
		bool flag = (Object)(object)_rightButterflyHandleA.parent == (Object)(object)_rightButterflyBlade && (Object)(object)_rightButterflyHandleB.parent == (Object)(object)_rightModel.transform;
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
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0152: Unknown result type (might be due to invalid IL or missing references)
		//IL_0162: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		//IL_0168: Unknown result type (might be due to invalid IL or missing references)
		if (!Object.op_Implicit((Object)(object)_rightAttachmentRoot) || !Object.op_Implicit((Object)(object)_rightGripPose) || !Object.op_Implicit((Object)(object)_rightInspectRoot) || !Object.op_Implicit((Object)(object)_rightModel) || _definition.Rig == null)
		{
			diagnostic = "missing attachment nodes";
			return false;
		}
		Vector3 localPosition = _rightAttachmentRoot.localPosition;
		bool flag = ((Vector3)(ref localPosition)).sqrMagnitude < 1E-08f && Quaternion.Angle(_rightAttachmentRoot.localRotation, Quaternion.identity) < 0.001f && Vector3.Distance(_rightAttachmentRoot.localScale, Vector3.one) < 0.0001f;
		localPosition = _rightInspectRoot.localPosition;
		bool flag2 = ((Vector3)(ref localPosition)).sqrMagnitude < 1E-08f && Quaternion.Angle(_rightInspectRoot.localRotation, Quaternion.identity) < 0.001f && Vector3.Distance(_rightInspectRoot.localScale, Vector3.one) < 0.0001f;
		bool flag3 = (Object)(object)_rightGripPose.parent == (Object)(object)_rightAttachmentRoot && (Object)(object)_rightInspectRoot.parent == (Object)(object)_rightGripPose && (Object)(object)_rightModel.transform.parent == (Object)(object)_rightInspectRoot;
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
				if (Mathf.Abs(((Matrix4x4)(ref a))[i, j] - ((Matrix4x4)(ref b))[i, j]) > tolerance)
				{
					return false;
				}
			}
		}
		return true;
	}

	private static bool IsFinite(Vector3 value)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		if (!float.IsNaN(value.x) && !float.IsNaN(value.y) && !float.IsNaN(value.z) && !float.IsInfinity(value.x) && !float.IsInfinity(value.y))
		{
			return !float.IsInfinity(value.z);
		}
		return false;
	}

	public static KnifeVisualController Ensure(Item item, KnifeDefinition definition)
	{
		KnifeVisualController knifeVisualController = ((Component)item).GetComponent<KnifeVisualController>();
		if (!Object.op_Implicit((Object)(object)knifeVisualController))
		{
			knifeVisualController = ((Component)item).gameObject.AddComponent<KnifeVisualController>();
		}
		knifeVisualController.Apply(definition);
		return knifeVisualController;
	}

	public static void ApplyOrClear(Item item)
	{
		if (!Object.op_Implicit((Object)(object)item))
		{
			return;
		}
		if (KnifeCatalog.TryGetByVariantCode(item.CurSkin, out var definition))
		{
			Ensure(item, definition);
			return;
		}
		KnifeVisualController component = ((Component)item).GetComponent<KnifeVisualController>();
		if (Object.op_Implicit((Object)(object)component))
		{
			component.Clear();
		}
	}

	public void Apply(KnifeDefinition definition)
	{
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01aa: Expected O, but got Unknown
		//IL_01cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0203: Unknown result type (might be due to invalid IL or missing references)
		//IL_0208: Unknown result type (might be due to invalid IL or missing references)
		//IL_0239: Unknown result type (might be due to invalid IL or missing references)
		//IL_024f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0264: Unknown result type (might be due to invalid IL or missing references)
		//IL_026e: Unknown result type (might be due to invalid IL or missing references)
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
		if (_definition != null && _definition.VariantCode == definition.VariantCode && Object.op_Implicit((Object)(object)_rightModel))
		{
			EnforceVisualState();
			return;
		}
		CancelInspect();
		ClearGeneratedModels();
		_definition = definition;
		Transform val = (_animated = FindDeepChild(((Component)this).transform, "KnifeAnimated"));
		_rightIk = (Object.op_Implicit((Object)(object)val) ? FindDeepChild(val, "r_IK") : null);
		_leftIk = (Object.op_Implicit((Object)(object)val) ? FindDeepChild(val, "l_IK") : null);
		Transform val2 = (Object.op_Implicit((Object)(object)_rightIk) ? FindDirectChild(_rightIk, "Knife") : null);
		if (!Object.op_Implicit((Object)(object)val2))
		{
			MoreKnivesPlugin.Log.LogWarning((object)("Could not find the vanilla knife bone on " + ((Object)((Component)this).gameObject).name));
			return;
		}
		_vanillaAnimation = (Object.op_Implicit((Object)(object)val) ? ((Component)val).GetComponent<Animation>() : null);
		CacheFingerBones();
		CacheVanillaKnifeRenderers(val);
		EnforceVisualState();
		KnifeWorldRig knifeWorldRig = KnifeAssets.CreateAttachmentRig(definition, val2, "_R");
		if (knifeWorldRig == null)
		{
			MoreKnivesPlugin.Log.LogWarning((object)("Could not build the MoreKnives attachment rig for " + definition.DisplayName));
			return;
		}
		_rightAttachmentRoot = knifeWorldRig.AttachmentRoot;
		_rightGripPose = knifeWorldRig.GripPose;
		_rightInspectRoot = knifeWorldRig.InspectRoot;
		_rightModel = knifeWorldRig.ModelRoot;
		ApplyDevelopmentCalibration();
		if (definition.Dual && Object.op_Implicit((Object)(object)_leftIk))
		{
			_leftAnchor = new GameObject("MoreKnivesLeftAnchor");
			((Object)_leftAnchor).hideFlags = (HideFlags)52;
			_leftAnchor.transform.SetParent(_leftIk, false);
			Vector3 localPosition = val2.localPosition;
			localPosition.z = 0f - localPosition.z;
			_leftAnchor.transform.localPosition = localPosition;
			_leftAnchor.transform.localRotation = Quaternion.Inverse(val2.localRotation);
			_leftModel = KnifeAssets.CreateWorldModel(definition, _leftAnchor.transform, "_L");
			_leftModel.transform.localPosition = Vector3.zero;
			_leftModel.transform.localRotation = GetFirstPersonMeshRotation();
			_leftModel.transform.localScale = Vector3.one * 7.8f;
		}
		Melee component = ((Component)this).GetComponent<Melee>();
		if (Object.op_Implicit((Object)(object)component))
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
		if (Object.op_Implicit((Object)(object)_rightAttachmentRoot))
		{
			((Component)_rightAttachmentRoot).gameObject.SetActive(!DevelopmentCalibrationEnabled || _comparisonMode != 1);
		}
		Renderer[] vanillaKnifeRenderers = _vanillaKnifeRenderers;
		foreach (Renderer val in vanillaKnifeRenderers)
		{
			if (Object.op_Implicit((Object)(object)val))
			{
				val.enabled = flag;
			}
		}
	}

	private Quaternion GetFirstPersonMeshRotation()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		return FirstPersonMeshRotation;
	}

	public void PlayInspect()
	{
		if (_definition != null && Object.op_Implicit((Object)(object)_rightModel) && ((Component)this).gameObject.activeInHierarchy)
		{
			CancelInspect();
			PrepareCustomInspectPose();
			if (Object.op_Implicit((Object)(object)_vanillaAnimation))
			{
				_vanillaAnimation.Stop();
			}
			_usingRigClip = Object.op_Implicit((Object)(object)_vanillaAnimation) && _vanillaAnimation.Play("Inspect");
			_inspectRoutine = ((MonoBehaviour)this).StartCoroutine(InspectAnimation());
		}
	}

	public void CancelInspect()
	{
		if (_inspectRoutine != null)
		{
			((MonoBehaviour)this).StopCoroutine(_inspectRoutine);
			_inspectRoutine = null;
		}
		ResetPoseAndResumeIdle();
	}

	public void Clear()
	{
		CancelInspect();
		ClearGeneratedModels();
		RestoreVanillaRenderers();
		Melee component = ((Component)this).GetComponent<Melee>();
		if (Object.op_Implicit((Object)(object)component))
		{
			ReflectionUtil.Set(component, "_useBothHands", false);
		}
		_definition = null;
	}

	private void LateUpdate()
	{
		EnforceVisualState();
		if (DevelopmentCalibrationEnabled && IsLocalButterflyHolder())
		{
			if (Input.GetKeyDown((KeyCode)287))
			{
				_calibrationVisible = !_calibrationVisible;
			}
			if (Input.GetKeyDown((KeyCode)288))
			{
				_comparisonMode = (_comparisonMode + 1) % 3;
			}
			if (Input.GetKeyDown((KeyCode)289))
			{
				_butterflyFingerAccentsEnabled = !_butterflyFingerAccentsEnabled;
			}
		}
		if (_butterflyFingerAccentActive && _butterflyFingerAccentsEnabled)
		{
			ApplyButterflyFingerAccents(_butterflyFingerAccentTime);
		}
	}

	private void OnGUI()
	{
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		if (DevelopmentCalibrationEnabled && _calibrationVisible && IsLocalButterflyHolder() && Object.op_Implicit((Object)(object)_rightGripPose))
		{
			GUILayout.BeginArea(new Rect(18f, 18f, 430f, 560f), GUI.skin.box);
			GUILayout.Label("More Knives — Butterfly Grip Calibration (development only)", Array.Empty<GUILayoutOption>());
			GUILayout.Label("F6 panel   F7 comparison   F8 finger accents", Array.Empty<GUILayoutOption>());
			GUILayout.Label("Comparison: " + ComparisonModeName() + "   Finger accents: " + (_butterflyFingerAccentsEnabled ? "ON" : "OFF"), Array.Empty<GUILayoutOption>());
			if (GUILayout.Button(_calibrationCoarse ? "Step: COARSE" : "Step: SMALL", Array.Empty<GUILayoutOption>()))
			{
				_calibrationCoarse = !_calibrationCoarse;
			}
			float step = (_calibrationCoarse ? 0.1f : 0.02f);
			float step2 = (_calibrationCoarse ? 5f : 1f);
			float num = (_calibrationCoarse ? 0.05f : 0.01f);
			DrawVectorControls("Position", ref _calibrationPosition, step);
			DrawVectorControls("Rotation", ref _calibrationEuler, step2);
			GUILayout.Label("Scale: " + _calibrationScale.ToString("F3", CultureInfo.InvariantCulture), Array.Empty<GUILayoutOption>());
			GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
			if (GUILayout.Button("Scale -", Array.Empty<GUILayoutOption>()))
			{
				_calibrationScale = Mathf.Max(0.05f, _calibrationScale - num);
				ApplyDevelopmentCalibration();
			}
			if (GUILayout.Button("Scale +", Array.Empty<GUILayoutOption>()))
			{
				_calibrationScale += num;
				ApplyDevelopmentCalibration();
			}
			GUILayout.EndHorizontal();
			GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
			if (GUILayout.Button("Reset definition", Array.Empty<GUILayoutOption>()))
			{
				ResetDevelopmentCalibration();
			}
			if (GUILayout.Button("Copy pose", Array.Empty<GUILayoutOption>()))
			{
				GUIUtility.systemCopyBuffer = SerializeCalibration();
			}
			GUILayout.EndHorizontal();
			GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
			if (GUILayout.Button("Save pose", Array.Empty<GUILayoutOption>()))
			{
				SaveDevelopmentCalibration();
			}
			if (GUILayout.Button("Load pose", Array.Empty<GUILayoutOption>()))
			{
				LoadDevelopmentCalibration();
				ApplyDevelopmentCalibration();
			}
			GUILayout.EndHorizontal();
			GUILayout.Label("Saved file: " + CalibrationPath, Array.Empty<GUILayoutOption>());
			GUILayout.EndArea();
		}
	}

	private void DrawVectorControls(string label, ref Vector3 value, float step)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		GUILayout.Label(label + ": " + FormatVector(value), Array.Empty<GUILayoutOption>());
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		if (GUILayout.Button("X -", Array.Empty<GUILayoutOption>()))
		{
			value.x -= step;
			ApplyDevelopmentCalibration();
		}
		if (GUILayout.Button("X +", Array.Empty<GUILayoutOption>()))
		{
			value.x += step;
			ApplyDevelopmentCalibration();
		}
		if (GUILayout.Button("Y -", Array.Empty<GUILayoutOption>()))
		{
			value.y -= step;
			ApplyDevelopmentCalibration();
		}
		if (GUILayout.Button("Y +", Array.Empty<GUILayoutOption>()))
		{
			value.y += step;
			ApplyDevelopmentCalibration();
		}
		if (GUILayout.Button("Z -", Array.Empty<GUILayoutOption>()))
		{
			value.z -= step;
			ApplyDevelopmentCalibration();
		}
		if (GUILayout.Button("Z +", Array.Empty<GUILayoutOption>()))
		{
			value.z += step;
			ApplyDevelopmentCalibration();
		}
		GUILayout.EndHorizontal();
	}

	private bool IsLocalButterflyHolder()
	{
		Tool component = ((Component)this).GetComponent<Tool>();
		if (_definition != null && _definition.Shape == KnifeShape.Butterfly && Object.op_Implicit((Object)(object)component) && Object.op_Implicit((Object)(object)((Item)component).Holder) && ((NetworkBehaviour)((Item)component).Holder).Owner != (NetworkConnection)null)
		{
			return ((NetworkBehaviour)((Item)component).Holder).Owner.IsLocalClient;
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
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		if (_definition != null && _definition.Rig != null && Object.op_Implicit((Object)(object)_rightGripPose))
		{
			EnsureDevelopmentCalibrationLoaded(_definition.Rig.RuntimeGripPose);
			KnifeAssets.ApplyGripPose(_rightGripPose, new GripPoseDefinition(_calibrationPosition, _calibrationEuler, _calibrationScale));
		}
	}

	private static void EnsureDevelopmentCalibrationLoaded(GripPoseDefinition defaults)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		if (!_calibrationLoaded)
		{
			_calibrationPosition = defaults.Position;
			_calibrationEuler = defaults.Euler;
			_calibrationScale = defaults.Scale;
			_calibrationLoaded = true;
			if (DevelopmentCalibrationEnabled)
			{
				LoadDevelopmentCalibration();
			}
		}
	}

	private void ResetDevelopmentCalibration()
	{
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		if (_definition != null && _definition.Rig != null)
		{
			GripPoseDefinition runtimeGripPose = _definition.Rig.RuntimeGripPose;
			_calibrationPosition = runtimeGripPose.Position;
			_calibrationEuler = runtimeGripPose.Euler;
			_calibrationScale = runtimeGripPose.Scale;
			ApplyDevelopmentCalibration();
		}
	}

	private static string SerializeCalibration()
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		return "position=" + FormatVector(_calibrationPosition) + Environment.NewLine + "rotation=" + FormatVector(_calibrationEuler) + Environment.NewLine + "scale=" + _calibrationScale.ToString("R", CultureInfo.InvariantCulture) + Environment.NewLine;
	}

	private static void SaveDevelopmentCalibration()
	{
		try
		{
			File.WriteAllText(CalibrationPath, SerializeCalibration());
			MoreKnivesPlugin.Log.LogInfo((object)("Saved Butterfly GripPose calibration: " + CalibrationPath));
		}
		catch (Exception ex)
		{
			MoreKnivesPlugin.Log.LogWarning((object)("Could not save Butterfly GripPose calibration: " + ex.Message));
		}
	}

	private static void LoadDevelopmentCalibration()
	{
		try
		{
			if (!File.Exists(CalibrationPath))
			{
				return;
			}
			string[] array = File.ReadAllLines(CalibrationPath);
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
			MoreKnivesPlugin.Log.LogInfo((object)("Loaded Butterfly GripPose calibration: " + CalibrationPath));
		}
		catch (Exception ex)
		{
			MoreKnivesPlugin.Log.LogWarning((object)("Could not load Butterfly GripPose calibration: " + ex.Message));
		}
	}

	private static bool TryParseVector(string value, ref Vector3 destination)
	{
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		string[] array = value.Split(',', StringSplitOptions.None);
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
		if (!Object.op_Implicit((Object)(object)animated) || _vanillaKnifeRenderers != null)
		{
			return;
		}
		List<Renderer> list = new List<Renderer>();
		SkinnedMeshRenderer[] componentsInChildren = ((Component)animated).GetComponentsInChildren<SkinnedMeshRenderer>(true);
		foreach (SkinnedMeshRenderer val in componentsInChildren)
		{
			if (Object.op_Implicit((Object)(object)val))
			{
				string text = (Object.op_Implicit((Object)(object)val.sharedMesh) ? ((Object)val.sharedMesh).name : string.Empty);
				if (((Object)((Component)val).gameObject).name == "Knife" || text == "Knife" || text.StartsWith("Knife "))
				{
					list.Add((Renderer)(object)val);
				}
			}
		}
		_vanillaKnifeRenderers = list.ToArray();
		_vanillaRendererStates = new bool[_vanillaKnifeRenderers.Length];
		for (int j = 0; j < _vanillaKnifeRenderers.Length; j++)
		{
			_vanillaRendererStates[j] = Object.op_Implicit((Object)(object)_vanillaKnifeRenderers[j]) && _vanillaKnifeRenderers[j].enabled;
		}
		MoreKnivesPlugin.Log.LogInfo((object)("Captured " + _vanillaKnifeRenderers.Length + " vanilla knife renderer(s) on " + ((Object)((Component)this).gameObject).name + "."));
	}

	private void RestoreVanillaRenderers()
	{
		if (_vanillaKnifeRenderers == null || _vanillaRendererStates == null)
		{
			return;
		}
		for (int i = 0; i < _vanillaKnifeRenderers.Length; i++)
		{
			if (Object.op_Implicit((Object)(object)_vanillaKnifeRenderers[i]))
			{
				_vanillaKnifeRenderers[i].enabled = _vanillaRendererStates[i];
			}
		}
	}

	private void PrepareCustomInspectPose()
	{
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		if (Object.op_Implicit((Object)(object)_vanillaAnimation))
		{
			_vanillaAnimation.Stop();
			if (Object.op_Implicit((Object)(object)_vanillaAnimation.GetClip("Idle")))
			{
				_vanillaAnimation.Play("Idle");
				_vanillaAnimation.Sample();
				_vanillaAnimation.Stop();
			}
		}
		if (Object.op_Implicit((Object)(object)_rightIk))
		{
			_rightIkStartPosition = _rightIk.localPosition;
			_rightIkStartRotation = _rightIk.localRotation;
		}
		if (Object.op_Implicit((Object)(object)_rightIndexLow))
		{
			_rightIndexStartRotation = _rightIndexLow.localRotation;
		}
		if (Object.op_Implicit((Object)(object)_animated))
		{
			_animatedStartPosition = _animated.localPosition;
			_animatedStartEuler = _animated.localEulerAngles;
		}
		if (Object.op_Implicit((Object)(object)_leftIk))
		{
			_leftIkStartPosition = _leftIk.localPosition;
			_leftIkStartRotation = _leftIk.localRotation;
		}
		_inspectPoseCaptured = true;
	}

	private void BuildCustomInspectClip()
	{
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Expected O, but got Unknown
		//IL_018c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0193: Unknown result type (might be due to invalid IL or missing references)
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		//IL_019b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0205: Unknown result type (might be due to invalid IL or missing references)
		//IL_0221: Unknown result type (might be due to invalid IL or missing references)
		//IL_0239: Unknown result type (might be due to invalid IL or missing references)
		//IL_0251: Unknown result type (might be due to invalid IL or missing references)
		//IL_0269: Unknown result type (might be due to invalid IL or missing references)
		//IL_0291: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_0300: Unknown result type (might be due to invalid IL or missing references)
		//IL_030a: Unknown result type (might be due to invalid IL or missing references)
		//IL_031d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0327: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_04af: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b5: Unknown result type (might be due to invalid IL or missing references)
		if (!Object.op_Implicit((Object)(object)_animated) || _definition == null)
		{
			return;
		}
		if (Object.op_Implicit((Object)(object)_customInspectClip))
		{
			if (Object.op_Implicit((Object)(object)_vanillaAnimation))
			{
				_vanillaAnimation.RemoveClip("MoreKnivesInspect");
			}
			Object.Destroy((Object)(object)_customInspectClip);
		}
		float duration = InspectDuration(_definition.InspectStyle);
		_customInspectClip = new AnimationClip();
		((Object)_customInspectClip).name = "MoreKnivesInspect_" + _definition.VariantCode;
		_customInspectClip.legacy = true;
		_customInspectClip.wrapMode = (WrapMode)1;
		((Object)_customInspectClip).hideFlags = (HideFlags)52;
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
			float num2 = Mathf.Sin((float)Math.PI * num);
			float num3 = Mathf.Sin((float)Math.PI * 2f * num);
			float num4 = rigProfile.spin * Smooth01(num);
			Vector3 val = rigProfile.rootPosition * num2;
			Vector3 val2 = rigProfile.rootRotation * num2;
			Vector3 val3 = rigProfile.handPosition * num2;
			Vector3 val4 = rigProfile.handRotation * num2;
			val4.z += num4;
			array2[i] = _animatedStartPosition.x + val.x;
			array3[i] = _animatedStartPosition.y + val.y + num3 * rigProfile.rootPosition.z;
			array4[i] = _animatedStartPosition.z + val.z;
			array5[i] = _animatedStartEuler.x + val2.x;
			array6[i] = _animatedStartEuler.y + val2.y;
			array7[i] = _animatedStartEuler.z + val2.z;
			if (Object.op_Implicit((Object)(object)_rightIk))
			{
				array8[i] = _rightIkStartPosition.x + val3.x;
				array9[i] = _rightIkStartPosition.y + val3.y + num3 * rigProfile.handPosition.z;
				array10[i] = _rightIkStartPosition.z + val3.z;
				array11[i] = ((Quaternion)(ref _rightIkStartRotation)).eulerAngles.x + val4.x;
				array12[i] = ((Quaternion)(ref _rightIkStartRotation)).eulerAngles.y + val4.y;
				array13[i] = ((Quaternion)(ref _rightIkStartRotation)).eulerAngles.z + val4.z;
			}
		}
		AddCurves(_customInspectClip, "", duration, "localPosition.x", array2, array);
		AddCurves(_customInspectClip, "", duration, "localPosition.y", array3, array);
		AddCurves(_customInspectClip, "", duration, "localPosition.z", array4, array);
		AddCurves(_customInspectClip, "", duration, "localEulerAnglesRaw.x", array5, array);
		AddCurves(_customInspectClip, "", duration, "localEulerAnglesRaw.y", array6, array);
		AddCurves(_customInspectClip, "", duration, "localEulerAnglesRaw.z", array7, array);
		if (Object.op_Implicit((Object)(object)_rightIk))
		{
			AddCurves(_customInspectClip, "Hands/r_IK", duration, "localPosition.x", array8, array);
			AddCurves(_customInspectClip, "Hands/r_IK", duration, "localPosition.y", array9, array);
			AddCurves(_customInspectClip, "Hands/r_IK", duration, "localPosition.z", array10, array);
			AddCurves(_customInspectClip, "Hands/r_IK", duration, "localEulerAnglesRaw.x", array11, array);
			AddCurves(_customInspectClip, "Hands/r_IK", duration, "localEulerAnglesRaw.y", array12, array);
			AddCurves(_customInspectClip, "Hands/r_IK", duration, "localEulerAnglesRaw.z", array13, array);
		}
		if (_definition.Dual && Object.op_Implicit((Object)(object)_leftIk))
		{
			AddMirroredCurves(_customInspectClip, "Hands/l_IK", duration, array, _leftIkStartPosition, _leftIkStartRotation, rigProfile.handPosition, rigProfile.handRotation, rigProfile.spin);
		}
	}

	private static void AddCurves(AnimationClip clip, string path, float duration, string property, float[] values, float[] normalizedTimes)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Expected O, but got Unknown
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		AnimationCurve val = new AnimationCurve();
		Keyframe val2 = default(Keyframe);
		for (int i = 0; i < normalizedTimes.Length; i++)
		{
			((Keyframe)(ref val2))._002Ector(normalizedTimes[i] * duration, values[i]);
			((Keyframe)(ref val2)).inTangent = 0f;
			((Keyframe)(ref val2)).outTangent = 0f;
			val.AddKey(val2);
		}
		clip.SetCurve(path, typeof(Transform), property, val);
	}

	private static void AddMirroredCurves(AnimationClip clip, string path, float duration, float[] times, Vector3 startPosition, Quaternion startRotation, Vector3 positionAmplitude, Vector3 rotationAmplitude, float spin)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		Vector3 eulerAngles = ((Quaternion)(ref startRotation)).eulerAngles;
		float[] array = new float[times.Length];
		float[] array2 = new float[times.Length];
		float[] array3 = new float[times.Length];
		float[] array4 = new float[times.Length];
		float[] array5 = new float[times.Length];
		float[] array6 = new float[times.Length];
		for (int i = 0; i < times.Length; i++)
		{
			float num = Mathf.Sin((float)Math.PI * times[i]);
			float num2 = Mathf.Sin((float)Math.PI * 2f * times[i]);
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
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_02de: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_039d: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_08ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_08f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_08f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_091d: Unknown result type (might be due to invalid IL or missing references)
		//IL_092f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0934: Unknown result type (might be due to invalid IL or missing references)
		//IL_0935: Unknown result type (might be due to invalid IL or missing references)
		//IL_093a: Unknown result type (might be due to invalid IL or missing references)
		//IL_095c: Unknown result type (might be due to invalid IL or missing references)
		//IL_095d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0973: Unknown result type (might be due to invalid IL or missing references)
		//IL_0978: Unknown result type (might be due to invalid IL or missing references)
		//IL_097a: Unknown result type (might be due to invalid IL or missing references)
		//IL_097f: Unknown result type (might be due to invalid IL or missing references)
		//IL_09ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_09b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_09b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_09c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_09ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_09cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_09d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a0f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a14: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a1c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a23: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a2a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a2f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a40: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a45: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a4d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a55: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a5d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a62: Unknown result type (might be due to invalid IL or missing references)
		float num = Smooth01(time);
		float num2 = Mathf.Sin((float)Math.PI * time);
		Vector3 zero = Vector3.zero;
		Vector3 zero2 = Vector3.zero;
		Vector3 zero3 = Vector3.zero;
		Vector3 zero4 = default(Vector3);
		((Vector3)(ref zero4))._002Ector(0.01f * num2, 0.014f * num2, -0.018f * num2);
		Vector3 zero5 = default(Vector3);
		((Vector3)(ref zero5))._002Ector(-7f * num2, 10f * num2, -5f * num2);
		float bladeAngle = 0f;
		float angleA = 0f;
		float angleB = 0f;
		float bladeTilt = 0f;
		float handleTilt = 0f;
		switch (_definition.InspectStyle)
		{
		case InspectStyle.BayonetPresentation:
			((Vector3)(ref zero2))._002Ector(-28f * num2, 118f * num2, 16f * Mathf.Sin((float)Math.PI * 2f * time));
			((Vector3)(ref zero))._002Ector(-0.012f * num2, 0.025f * num2, -0.025f * num2);
			((Vector3)(ref zero5))._002Ector(-12f * num2, 18f * num2, 8f * num2);
			break;
		case InspectStyle.M9BayonetSpin:
			((Vector3)(ref zero2))._002Ector(16f * num2, 360f * num, -34f * num2);
			((Vector3)(ref zero))._002Ector(0.018f * Mathf.Sin((float)Math.PI * 2f * time), 0.02f * num2, -0.012f * num2);
			((Vector3)(ref zero5))._002Ector(-8f * num2, 14f * num2, -18f * num2);
			break;
		case InspectStyle.FlipKnifeSnap:
			((Vector3)(ref zero2))._002Ector(360f * num, 68f * num2, 180f * Segment(time, 0.18f, 0.48f) - 180f * Segment(time, 0.52f, 0.82f));
			((Vector3)(ref zero))._002Ector(0.023f * Mathf.Sin((float)Math.PI * 2f * time), 0.024f * num2, 0f);
			((Vector3)(ref zero5))._002Ector(12f * num2, -12f * num2, 15f * num2);
			break;
		case InspectStyle.GutKnifeRoll:
			((Vector3)(ref zero2))._002Ector(-115f * num2, 150f * num2, 360f * num);
			((Vector3)(ref zero))._002Ector(-0.022f * num2, 0.03f * num2, -0.014f * num2);
			((Vector3)(ref zero5))._002Ector(-18f * num2, 6f * num2, 20f * num2);
			break;
		case InspectStyle.KarambitTwirl:
			((Vector3)(ref zero2))._002Ector(4f * num2, 7f * num2, 12f * Mathf.Sin((float)Math.PI * 2f * time));
			((Vector3)(ref zero))._002Ector(0.004f * Mathf.Sin((float)Math.PI * 2f * time), -0.002f * num2, 0.001f * num2);
			zero5 = Vector3.zero;
			break;
		case InspectStyle.HuntsmanEdgeCheck:
			((Vector3)(ref zero2))._002Ector(-52f * num2, 168f * num2, -28f * Mathf.Sin((float)Math.PI * 2f * time));
			((Vector3)(ref zero))._002Ector(-0.028f * num2, 0.038f * num2, -0.032f * num2);
			((Vector3)(ref zero5))._002Ector(-20f * num2, 20f * num2, -8f * num2);
			break;
		case InspectStyle.ButterflyFlourish:
			bladeAngle = EvaluateTrack(time, ButterflyTrackTimes, ButterflyBladeAngles);
			angleA = EvaluateTrack(time, ButterflyTrackTimes, ButterflySafeHandleAngles);
			angleB = 0f;
			bladeTilt = EvaluateTrack(time, ButterflyTrackTimes, ButterflyBladeClearance);
			handleTilt = EvaluateTrack(time, ButterflyTrackTimes, ButterflyHandleClearance);
			zero2 = Vector3.zero;
			zero = Vector3.zero;
			zero4 = Vector3.zero;
			zero5 = Vector3.zero;
			break;
		case InspectStyle.FalchionBalance:
			((Vector3)(ref zero2))._002Ector(-78f * num2, 105f * num2, 52f * Mathf.Sin((float)Math.PI * 2f * time));
			((Vector3)(ref zero))._002Ector(0.028f * num2, 0.042f * num2, 0f);
			((Vector3)(ref zero5))._002Ector(-22f * num2, -4f * num2, 16f * num2);
			break;
		case InspectStyle.ShadowDaggersFlourish:
			((Vector3)(ref zero2))._002Ector(42f * num2, 360f * num, 95f * num2);
			((Vector3)(ref zero3))._002Ector(-42f * num2, -360f * num, -95f * num2);
			((Vector3)(ref zero))._002Ector(0.026f * num2, 0.008f * Mathf.Sin((float)Math.PI * 2f * time), -0.012f * num2);
			((Vector3)(ref zero5))._002Ector(-8f * num2, 8f * num2, 18f * num2);
			break;
		case InspectStyle.BowiePresentation:
			((Vector3)(ref zero2))._002Ector(-38f * num2, 185f * num2, -18f * Mathf.Sin((float)Math.PI * 2f * time));
			((Vector3)(ref zero))._002Ector(-0.035f * num2, 0.028f * num2, -0.045f * num2);
			((Vector3)(ref zero5))._002Ector(-24f * num2, 28f * num2, -6f * num2);
			break;
		case InspectStyle.NavajaFingerFlip:
			((Vector3)(ref zero2))._002Ector(540f * num, -45f * num2, 360f * num);
			((Vector3)(ref zero))._002Ector(0.018f * Mathf.Sin((float)Math.PI * 4f * time), 0.022f * num2, 0.004f * num2);
			((Vector3)(ref zero5))._002Ector(10f * num2, -14f * num2, 22f * num2);
			break;
		case InspectStyle.StilettoSnap:
			((Vector3)(ref zero2))._002Ector(18f * num2, 720f * Segment(time, 0.06f, 0.56f), -22f * num2);
			((Vector3)(ref zero))._002Ector(0f, 0.034f * num2, -0.01f * num2);
			((Vector3)(ref zero5))._002Ector(-6f * num2, 26f * num2, -14f * num2);
			break;
		case InspectStyle.UrsusTurnover:
			((Vector3)(ref zero2))._002Ector(180f * Segment(time, 0.12f, 0.38f) - 180f * Segment(time, 0.62f, 0.88f), 215f * num2, -45f * num2);
			((Vector3)(ref zero))._002Ector(-0.018f * num2, 0.032f * num2, -0.02f * num2);
			((Vector3)(ref zero5))._002Ector(-16f * num2, 18f * num2, -20f * num2);
			break;
		case InspectStyle.TalonRingRoll:
			((Vector3)(ref zero2))._002Ector(-16f * num2, 88f * num2, -720f * num);
			((Vector3)(ref zero))._002Ector(-0.032f * Mathf.Sin((float)Math.PI * 2f * time), -0.012f * num2, 0f);
			((Vector3)(ref zero5))._002Ector(5f * num2, 8f * num2, -30f * num2);
			break;
		case InspectStyle.ClassicInspection:
			((Vector3)(ref zero2))._002Ector(-36f * num2, 132f * Mathf.Sin((float)Math.PI * time), 22f * Mathf.Sin((float)Math.PI * 4f * time) * num2);
			((Vector3)(ref zero))._002Ector(0.02f * Mathf.Sin((float)Math.PI * 2f * time), 0.026f * num2, -0.024f * num2);
			((Vector3)(ref zero5))._002Ector(-10f * num2, 16f * num2, 7f * Mathf.Sin((float)Math.PI * 2f * time));
			break;
		case InspectStyle.ParacordRoll:
			((Vector3)(ref zero2))._002Ector(360f * num, 95f * num2, -360f * num);
			((Vector3)(ref zero))._002Ector(0.024f * Mathf.Sin((float)Math.PI * 2f * time), 0.03f * num2, -0.012f * num2);
			((Vector3)(ref zero5))._002Ector(14f * num2, 10f * num2, -16f * num2);
			break;
		case InspectStyle.SurvivalReverseGrip:
			((Vector3)(ref zero2))._002Ector(180f * Segment(time, 0.08f, 0.34f) - 180f * Segment(time, 0.66f, 0.92f), -140f * num2, 360f * num);
			((Vector3)(ref zero))._002Ector(-0.026f * num2, 0.018f * num2, -0.022f * num2);
			((Vector3)(ref zero5))._002Ector(18f * num2, -20f * num2, 12f * num2);
			break;
		case InspectStyle.NomadThumbRoll:
			((Vector3)(ref zero2))._002Ector(-70f * num2, 360f * num, 140f * Mathf.Sin((float)Math.PI * 2f * time) * num2);
			((Vector3)(ref zero))._002Ector(0.03f * num2, 0.034f * num2, -0.03f * num2);
			((Vector3)(ref zero5))._002Ector(-18f * num2, 24f * num2, 18f * num2);
			break;
		case InspectStyle.SkeletonRingRoll:
			((Vector3)(ref zero2))._002Ector(360f * num, 72f * num2, 720f * num);
			((Vector3)(ref zero))._002Ector(0.03f * Mathf.Sin((float)Math.PI * 2f * time), 0.025f * num2, -0.016f * num2);
			((Vector3)(ref zero5))._002Ector(10f * num2, -8f * num2, 32f * num2);
			break;
		}
		if (Object.op_Implicit((Object)(object)_rightInspectRoot))
		{
			_rightInspectRoot.localPosition = zero;
			_rightInspectRoot.localRotation = Quaternion.Euler(zero2);
		}
		else if (Object.op_Implicit((Object)(object)_rightModel))
		{
			_rightModel.transform.localPosition = zero;
			_rightModel.transform.localRotation = GetFirstPersonMeshRotation() * Quaternion.Euler(zero2);
		}
		if (Object.op_Implicit((Object)(object)_leftModel))
		{
			_leftModel.transform.localPosition = -zero;
			_leftModel.transform.localRotation = GetFirstPersonMeshRotation() * Quaternion.Euler(zero3);
		}
		if (_inspectPoseCaptured && Object.op_Implicit((Object)(object)_rightIk) && !_usingRigClip)
		{
			_rightIk.localPosition = _rightIkStartPosition + zero4;
			_rightIk.localRotation = _rightIkStartRotation * Quaternion.Euler(zero5);
		}
		if (_inspectPoseCaptured && Object.op_Implicit((Object)(object)_leftIk) && _definition.Dual && !_usingRigClip)
		{
			_leftIk.localPosition = _leftIkStartPosition + new Vector3(0f - zero4.x, zero4.y, zero4.z);
			_leftIk.localRotation = _leftIkStartRotation * Quaternion.Euler(0f - zero5.x, 0f - zero5.y, 0f - zero5.z);
		}
		SetButterflyRotations(bladeAngle, angleA, angleB, bladeTilt, handleTilt);
		_butterflyFingerAccentActive = _definition != null && _definition.Shape == KnifeShape.Butterfly && _usingRigClip;
		_butterflyFingerAccentTime = time;
	}

	private static RigProfile GetRigProfile(InspectStyle style)
	{
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_0189: Unknown result type (might be due to invalid IL or missing references)
		//IL_019d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_020c: Unknown result type (might be due to invalid IL or missing references)
		//IL_022b: Unknown result type (might be due to invalid IL or missing references)
		//IL_023f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0253: Unknown result type (might be due to invalid IL or missing references)
		//IL_0267: Unknown result type (might be due to invalid IL or missing references)
		//IL_0286: Unknown result type (might be due to invalid IL or missing references)
		//IL_029a: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0309: Unknown result type (might be due to invalid IL or missing references)
		//IL_031d: Unknown result type (might be due to invalid IL or missing references)
		//IL_033c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0350: Unknown result type (might be due to invalid IL or missing references)
		//IL_0364: Unknown result type (might be due to invalid IL or missing references)
		//IL_0378: Unknown result type (might be due to invalid IL or missing references)
		//IL_0397: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_03bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0406: Unknown result type (might be due to invalid IL or missing references)
		//IL_041a: Unknown result type (might be due to invalid IL or missing references)
		//IL_042e: Unknown result type (might be due to invalid IL or missing references)
		//IL_044d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0461: Unknown result type (might be due to invalid IL or missing references)
		//IL_0475: Unknown result type (might be due to invalid IL or missing references)
		//IL_0489: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_04bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0503: Unknown result type (might be due to invalid IL or missing references)
		//IL_0517: Unknown result type (might be due to invalid IL or missing references)
		//IL_052b: Unknown result type (might be due to invalid IL or missing references)
		//IL_053f: Unknown result type (might be due to invalid IL or missing references)
		//IL_055e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0572: Unknown result type (might be due to invalid IL or missing references)
		//IL_0586: Unknown result type (might be due to invalid IL or missing references)
		//IL_059a: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_05cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_05e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_05f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0614: Unknown result type (might be due to invalid IL or missing references)
		//IL_0628: Unknown result type (might be due to invalid IL or missing references)
		//IL_063c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0650: Unknown result type (might be due to invalid IL or missing references)
		//IL_066f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0683: Unknown result type (might be due to invalid IL or missing references)
		//IL_0697: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_06de: Unknown result type (might be due to invalid IL or missing references)
		//IL_06f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0706: Unknown result type (might be due to invalid IL or missing references)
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
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_018c: Unknown result type (might be due to invalid IL or missing references)
		//IL_017f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0191: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01db: Unknown result type (might be due to invalid IL or missing references)
		_rightButterflyBlade = (Object.op_Implicit((Object)(object)_rightModel) ? FindDeepChild(_rightModel.transform, "BladePivot") : null);
		_rightButterflyHandleA = (Object.op_Implicit((Object)(object)_rightModel) ? FindDeepChild(_rightModel.transform, "SafeHandlePivot") : null);
		_rightButterflyHandleB = (Object.op_Implicit((Object)(object)_rightModel) ? FindDeepChild(_rightModel.transform, "BiteHandlePivot") : null);
		_leftButterflyBlade = (Object.op_Implicit((Object)(object)_leftModel) ? FindDeepChild(_leftModel.transform, "ButterflyBlade_L") : null);
		_leftButterflyHandleA = (Object.op_Implicit((Object)(object)_leftModel) ? FindDeepChild(_leftModel.transform, "ButterflyHandleSafe_L") : null);
		_leftButterflyHandleB = (Object.op_Implicit((Object)(object)_leftModel) ? FindDeepChild(_leftModel.transform, "ButterflyHandleBite_L") : null);
		_rightBladeRotation = (Object.op_Implicit((Object)(object)_rightButterflyBlade) ? _rightButterflyBlade.localRotation : Quaternion.identity);
		_rightHandleARotation = (Object.op_Implicit((Object)(object)_rightButterflyHandleA) ? _rightButterflyHandleA.localRotation : Quaternion.identity);
		_rightHandleBRotation = (Object.op_Implicit((Object)(object)_rightButterflyHandleB) ? _rightButterflyHandleB.localRotation : Quaternion.identity);
		_leftBladeRotation = (Object.op_Implicit((Object)(object)_leftButterflyBlade) ? _leftButterflyBlade.localRotation : Quaternion.identity);
		_leftHandleARotation = (Object.op_Implicit((Object)(object)_leftButterflyHandleA) ? _leftButterflyHandleA.localRotation : Quaternion.identity);
		_leftHandleBRotation = (Object.op_Implicit((Object)(object)_leftButterflyHandleB) ? _leftButterflyHandleB.localRotation : Quaternion.identity);
	}

	private void CacheFingerBones()
	{
		_rightThumbLow = (Object.op_Implicit((Object)(object)_rightIk) ? FindDeepChild(_rightIk, "r_thumb_low") : null);
		_rightIndexLow = (Object.op_Implicit((Object)(object)_rightIk) ? FindDeepChild(_rightIk, "r_index_low") : null);
		_rightIndexMid = (Object.op_Implicit((Object)(object)_rightIk) ? FindDeepChild(_rightIk, "r_index_mid") : null);
		_rightMiddleLow = (Object.op_Implicit((Object)(object)_rightIk) ? FindDeepChild(_rightIk, "r_middle_low") : null);
		_rightRingLow = (Object.op_Implicit((Object)(object)_rightIk) ? FindDeepChild(_rightIk, "r_ring_low") : null);
		_rightPinkyLow = (Object.op_Implicit((Object)(object)_rightIk) ? FindDeepChild(_rightIk, "r_pinky_low") : null);
	}

	private void ApplyButterflyFingerAccents(float time)
	{
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		float num = Segment(time, 0.12f, 0.22f) * (1f - Segment(time, 0.36f, 0.48f));
		float num2 = Segment(time, 0.64f, 0.73f) * (1f - Segment(time, 0.82f, 0.92f));
		float num3 = Mathf.Max(num, num2 * 0.76f);
		if (!(num3 <= 0.0001f))
		{
			ApplyFingerAccent(_rightThumbLow, new Vector3(0f, -8f * num3, 4f * num3));
			ApplyFingerAccent(_rightIndexLow, new Vector3(4f * num3, 0f, -10f * num3));
			ApplyFingerAccent(_rightIndexMid, new Vector3(2f * num3, 0f, -7f * num3));
			ApplyFingerAccent(_rightMiddleLow, new Vector3(2f * num3, 0f, -4f * num3));
			ApplyFingerAccent(_rightRingLow, new Vector3(0f, 0f, -1.5f * num3));
			ApplyFingerAccent(_rightPinkyLow, new Vector3(0f, 0f, -1f * num3));
		}
	}

	private static void ApplyFingerAccent(Transform bone, Vector3 euler)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		if (Object.op_Implicit((Object)(object)bone))
		{
			bone.localRotation *= Quaternion.Euler(euler);
		}
	}

	private void SetButterflyRotations(float bladeAngle, float angleA, float angleB, float bladeTilt = 0f, float handleTilt = 0f)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		if (Object.op_Implicit((Object)(object)_rightButterflyBlade))
		{
			_rightButterflyBlade.localRotation = _rightBladeRotation * Quaternion.Euler(bladeTilt, 0f, bladeAngle);
		}
		if (Object.op_Implicit((Object)(object)_rightButterflyHandleA))
		{
			_rightButterflyHandleA.localRotation = _rightHandleARotation * Quaternion.Euler(handleTilt, 0f, angleA);
		}
		if (Object.op_Implicit((Object)(object)_rightButterflyHandleB))
		{
			_rightButterflyHandleB.localRotation = _rightHandleBRotation * Quaternion.Euler(0f, 0f, angleB);
		}
		if (Object.op_Implicit((Object)(object)_leftButterflyBlade))
		{
			_leftButterflyBlade.localRotation = _leftBladeRotation * Quaternion.Euler(0f - bladeTilt, 0f, 0f - bladeAngle);
		}
		if (Object.op_Implicit((Object)(object)_leftButterflyHandleA))
		{
			_leftButterflyHandleA.localRotation = _leftHandleARotation * Quaternion.Euler(0f - handleTilt, 0f, 0f - angleA);
		}
		if (Object.op_Implicit((Object)(object)_leftButterflyHandleB))
		{
			_leftButterflyHandleB.localRotation = _leftHandleBRotation * Quaternion.Euler(0f, 0f, 0f - angleB);
		}
	}

	private void ResetGeneratedPose()
	{
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		_butterflyFingerAccentActive = false;
		_butterflyFingerAccentTime = 0f;
		if (Object.op_Implicit((Object)(object)_rightInspectRoot))
		{
			_rightInspectRoot.localPosition = Vector3.zero;
			_rightInspectRoot.localRotation = Quaternion.identity;
			_rightInspectRoot.localScale = Vector3.one;
		}
		else if (Object.op_Implicit((Object)(object)_rightModel))
		{
			_rightModel.transform.localPosition = Vector3.zero;
			_rightModel.transform.localRotation = GetFirstPersonMeshRotation();
		}
		if (Object.op_Implicit((Object)(object)_leftModel))
		{
			_leftModel.transform.localPosition = Vector3.zero;
			_leftModel.transform.localRotation = GetFirstPersonMeshRotation();
		}
		SetButterflyRotations(0f, 0f, 0f);
	}

	private void ResetPoseAndResumeIdle()
	{
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		if (Object.op_Implicit((Object)(object)_vanillaAnimation))
		{
			_vanillaAnimation.Stop();
		}
		_usingRigClip = false;
		ResetGeneratedPose();
		if (_inspectPoseCaptured)
		{
			if (Object.op_Implicit((Object)(object)_rightIk))
			{
				_rightIk.localPosition = _rightIkStartPosition;
				_rightIk.localRotation = _rightIkStartRotation;
			}
			if (Object.op_Implicit((Object)(object)_leftIk))
			{
				_leftIk.localPosition = _leftIkStartPosition;
				_leftIk.localRotation = _leftIkStartRotation;
			}
			_inspectPoseCaptured = false;
		}
		if (Object.op_Implicit((Object)(object)_vanillaAnimation) && ((Component)this).gameObject.activeInHierarchy && Object.op_Implicit((Object)(object)_vanillaAnimation.GetClip("Idle")))
		{
			_vanillaAnimation.Stop();
			_vanillaAnimation.Play("Idle");
		}
		EnforceVisualState();
	}

	private void ClearGeneratedModels()
	{
		if (Object.op_Implicit((Object)(object)_customInspectClip))
		{
			if (Object.op_Implicit((Object)(object)_vanillaAnimation))
			{
				_vanillaAnimation.RemoveClip("MoreKnivesInspect");
			}
			Object.Destroy((Object)(object)_customInspectClip);
			_customInspectClip = null;
		}
		DisableAndDestroy(Object.op_Implicit((Object)(object)_rightAttachmentRoot) ? ((Component)_rightAttachmentRoot).gameObject : _rightModel);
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
		if (Object.op_Implicit((Object)(object)target))
		{
			target.SetActive(false);
			Object.Destroy((Object)(object)target);
		}
	}

	private void OnDisable()
	{
		CancelInspect();
	}

	private float GetInspectDuration()
	{
		if (Object.op_Implicit((Object)(object)_vanillaAnimation))
		{
			AnimationState val = _vanillaAnimation["Inspect"];
			if ((TrackedReference)(object)val != (TrackedReference)null && val.length > 0.01f)
			{
				return val.length;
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
				float num = Segment(time, times[i - 1], times[i]);
				return Mathf.LerpUnclamped(values[i - 1], values[i], num);
			}
		}
		return values[values.Length - 1];
	}

	private static float Smooth01(float value)
	{
		value = Mathf.Clamp01(value);
		return value * value * (3f - 2f * value);
	}

	private static Transform FindDirectChild(Transform parent, string name)
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Expected O, but got Unknown
		foreach (Transform item in parent)
		{
			Transform val = item;
			if (((Object)val).name == name)
			{
				return val;
			}
		}
		return null;
	}

	private static Transform FindDeepChild(Transform parent, string name)
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Expected O, but got Unknown
		if (!Object.op_Implicit((Object)(object)parent))
		{
			return null;
		}
		foreach (Transform item in parent)
		{
			Transform val = item;
			if (((Object)val).name == name)
			{
				return val;
			}
			Transform val2 = FindDeepChild(val, name);
			if (Object.op_Implicit((Object)(object)val2))
			{
				return val2;
			}
		}
		return null;
	}
}

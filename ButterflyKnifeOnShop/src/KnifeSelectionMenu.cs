using System;
using UnityEngine;

namespace HowToFish.MoreKnives;

internal sealed class KnifeSelectionMenu : MonoBehaviour
{
	private const float Margin = 20f;

	private const float Gap = 10f;

	private const int PreviewLayer = 30;

	private static KnifeSelectionMenu _instance;

	private static ItemPurchasable _purchaseSource;

	private static Player _purchasePlayer;

	private static KnifeDefinition _purchaseDefinition;

	private ItemPurchasable _source;

	private Player _player;

	private bool _previewOnly;

	private KnifeDefinition _selected;

	private Vector2 _scroll;

	private Texture2D[] _icons;

	private GameObject _previewRig;

	private Transform _previewStage;

	private GameObject _previewModel;

	private Camera _previewCamera;

	private Light _previewKeyLight;

	private Light _previewFillLight;

	private RenderTexture _selectedPreview;

	private float _nextPreviewRender;

	private GUIStyle _panelStyle;

	private GUIStyle _titleStyle;

	private GUIStyle _subtitleStyle;

	private GUIStyle _sectionStyle;

	private GUIStyle _cardStyle;

	private GUIStyle _cardHoverStyle;

	private GUIStyle _cardSelectedStyle;

	private GUIStyle _cardNameStyle;

	private GUIStyle _cardPriceStyle;

	private GUIStyle _previewNameStyle;

	private GUIStyle _previewPriceStyle;

	private GUIStyle _bodyStyle;

	private GUIStyle _buyStyle;

	private GUIStyle _closeStyle;

	private GUIStyle _footerStyle;

	private Texture2D _accentTexture;

	private Texture2D _dividerTexture;

	public static bool IsOpen
	{
		get
		{
			if (Object.op_Implicit((Object)(object)_instance))
			{
				return Object.op_Implicit((Object)(object)_instance._source);
			}
			return false;
		}
	}

	private bool IsVisible
	{
		get
		{
			if (!Object.op_Implicit((Object)(object)_source))
			{
				return _previewOnly;
			}
			return true;
		}
	}

	public static int EntryCount => KnifeCatalog.Definitions.Count;

	public static void Create()
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Expected O, but got Unknown
		if (!Object.op_Implicit((Object)(object)_instance))
		{
			GameObject val = new GameObject("More Knives - Selection Menu");
			Object.DontDestroyOnLoad((Object)val);
			_instance = val.AddComponent<KnifeSelectionMenu>();
		}
	}

	public static bool TryOpen(ItemPurchasable source, Player player)
	{
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		if (!IsVanillaKnifeShop(source) || !Object.op_Implicit((Object)(object)player) || (Object)(object)player != (Object)(object)Player.LocalPlayer)
		{
			return false;
		}
		Create();
		if (PauseManager.IsPaused || PlayerThinking.IsThinking)
		{
			return true;
		}
		_instance._source = source;
		_instance._player = player;
		_instance._scroll = Vector2.zero;
		if (_instance._selected == null && KnifeCatalog.Definitions.Count > 0)
		{
			_instance._selected = KnifeCatalog.Definitions[0];
		}
		_instance.EnsurePreviewResources();
		_instance.SetPreviewKnife(_instance._selected);
		PlayerCamera.ToggleMouse(true);
		MoreKnivesPlugin.Log.LogInfo((object)"Opened the redesigned knife selection menu.");
		return true;
	}

	public static bool TryGetPurchase(ItemPurchasable source, Player player, out KnifeDefinition definition)
	{
		definition = null;
		if (!Object.op_Implicit((Object)(object)_purchaseSource) || (Object)(object)_purchaseSource != (Object)(object)source || !Object.op_Implicit((Object)(object)_purchasePlayer) || (Object)(object)_purchasePlayer != (Object)(object)player || _purchaseDefinition == null)
		{
			return false;
		}
		definition = _purchaseDefinition;
		return true;
	}

	public static void Close()
	{
		if (Object.op_Implicit((Object)(object)_instance))
		{
			_instance.CloseInternal(restoreMouse: true);
		}
	}

	public static void OpenPreviewForTest()
	{
		Create();
		_instance._previewOnly = true;
		if (_instance._selected == null && KnifeCatalog.Definitions.Count > 0)
		{
			_instance._selected = KnifeCatalog.Definitions[0];
		}
		_instance.EnsurePreviewResources();
		_instance.SetPreviewKnife(_instance._selected);
	}

	private static bool IsVanillaKnifeShop(ItemPurchasable source)
	{
		if (!Object.op_Implicit((Object)(object)source))
		{
			return false;
		}
		Item val = ReflectionUtil.Get<Item>(source, "_itemToPurchase");
		if (Object.op_Implicit((Object)(object)val))
		{
			return val.ID == 63;
		}
		return false;
	}

	private void Update()
	{
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		if (!IsVisible)
		{
			return;
		}
		if (_previewOnly)
		{
			UpdatePreviewModel();
			return;
		}
		if (!Object.op_Implicit((Object)(object)_player) || !Object.op_Implicit((Object)(object)Server.Instance) || PauseManager.IsPaused || PlayerThinking.IsThinking)
		{
			CloseInternal(!PauseManager.IsPaused);
			return;
		}
		if ((int)Cursor.lockState != 0 || !Cursor.visible)
		{
			PlayerCamera.ToggleMouse(true);
		}
		UpdatePreviewModel();
	}

	private void OnGUI()
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_0168: Unknown result type (might be due to invalid IL or missing references)
		//IL_0192: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_027c: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_030b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0316: Unknown result type (might be due to invalid IL or missing references)
		//IL_0332: Unknown result type (might be due to invalid IL or missing references)
		//IL_0354: Unknown result type (might be due to invalid IL or missing references)
		//IL_035a: Invalid comparison between Unknown and I4
		//IL_035e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0365: Invalid comparison between Unknown and I4
		if (!IsVisible)
		{
			return;
		}
		EnsureStyles();
		GUI.depth = -10000;
		Color color = GUI.color;
		GUI.color = new Color(0.008f, 0.01f, 0.016f, 0.94f);
		GUI.DrawTexture(new Rect(0f, 0f, (float)Screen.width, (float)Screen.height), (Texture)(object)Texture2D.whiteTexture);
		GUI.color = color;
		float num = Mathf.Min(1360f, (float)Screen.width - 40f);
		float num2 = Mathf.Min(820f, (float)Screen.height - 40f);
		Rect val = default(Rect);
		((Rect)(ref val))._002Ector(((float)Screen.width - num) * 0.5f, ((float)Screen.height - num2) * 0.5f, num, num2);
		GUI.Box(val, GUIContent.none, _panelStyle);
		GUI.DrawTexture(new Rect(((Rect)(ref val)).x, ((Rect)(ref val)).y, ((Rect)(ref val)).width, 4f), (Texture)(object)_accentTexture);
		GUI.DrawTexture(new Rect(((Rect)(ref val)).x + 28f, ((Rect)(ref val)).y + 88f, ((Rect)(ref val)).width - 56f, 1f), (Texture)(object)_dividerTexture);
		float num3 = ((Rect)(ref val)).x + 28f;
		float num4 = ((Rect)(ref val)).width - 56f;
		GUI.Label(new Rect(num3, ((Rect)(ref val)).y + 18f, num4 - 70f, 42f), "KNIFE COLLECTION", _titleStyle);
		GUI.Label(new Rect(num3, ((Rect)(ref val)).y + 57f, num4, 28f), "Choose a knife, check its model preview, then confirm the purchase", _subtitleStyle);
		if (GUI.Button(new Rect(((Rect)(ref val)).xMax - 70f, ((Rect)(ref val)).y + 20f, 40f, 38f), "X", _closeStyle))
		{
			CloseInternal(restoreMouse: true);
			return;
		}
		float num5 = ((((Rect)(ref val)).width >= 1000f) ? 430f : 340f);
		float num6 = 24f;
		float num7 = num4 - num5 - num6;
		Rect val2 = default(Rect);
		((Rect)(ref val2))._002Ector(num3, ((Rect)(ref val)).y + 100f, num7, ((Rect)(ref val)).height - 160f);
		Rect panel = default(Rect);
		((Rect)(ref panel))._002Ector(((Rect)(ref val2)).xMax + num6, ((Rect)(ref val2)).y, num5, ((Rect)(ref val2)).height);
		GUI.Label(new Rect(((Rect)(ref val2)).x, ((Rect)(ref val2)).y, ((Rect)(ref val2)).width - 150f, 28f), KnifeCatalog.Definitions.Count + " AVAILABLE KNIVES", _sectionStyle);
		GUI.Label(new Rect(((Rect)(ref val2)).xMax - 150f, ((Rect)(ref val2)).y + 2f, 150f, 24f), "ALL MODELS  /  $45", _footerStyle);
		DrawKnifeGrid(new Rect(((Rect)(ref val2)).x, ((Rect)(ref val2)).y + 36f, ((Rect)(ref val2)).width, ((Rect)(ref val2)).height - 36f));
		DrawSelectedPreview(panel);
		GUI.Label(new Rect(num3, ((Rect)(ref val)).yMax - 43f, num4, 24f), "Click a card to preview  |  Buy only after confirming  |  Esc closes the menu", _footerStyle);
		Event current = Event.current;
		if (current != null && (int)current.type == 4 && (int)current.keyCode == 27)
		{
			current.Use();
			CloseInternal(restoreMouse: true);
		}
	}

	private void DrawKnifeGrid(Rect area)
	{
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_0211: Unknown result type (might be due to invalid IL or missing references)
		//IL_023b: Unknown result type (might be due to invalid IL or missing references)
		//IL_018d: Unknown result type (might be due to invalid IL or missing references)
		int num = ((((Rect)(ref area)).width >= 700f) ? 4 : ((((Rect)(ref area)).width >= 480f) ? 3 : 2));
		float num2 = ((Rect)(ref area)).width - 18f;
		float num3 = (num2 - 10f * (float)(num - 1)) / (float)num;
		int num4 = Mathf.CeilToInt((float)KnifeCatalog.Definitions.Count / (float)num);
		float num5 = Mathf.Max(((Rect)(ref area)).height - 2f, (float)num4 * 148f + (float)(num4 - 1) * 10f);
		Rect val = default(Rect);
		((Rect)(ref val))._002Ector(0f, 0f, num2, num5);
		_scroll = GUI.BeginScrollView(area, _scroll, val, false, num5 > ((Rect)(ref area)).height);
		Rect val2 = default(Rect);
		for (int i = 0; i < KnifeCatalog.Definitions.Count; i++)
		{
			KnifeDefinition knifeDefinition = KnifeCatalog.Definitions[i];
			int num6 = i % num;
			int num7 = i / num;
			((Rect)(ref val2))._002Ector((float)num6 * (num3 + 10f), (float)num7 * 158f, num3, 148f);
			bool flag = _selected == knifeDefinition;
			bool flag2 = ((Rect)(ref val2)).Contains(Event.current.mousePosition);
			GUI.Box(val2, GUIContent.none, flag ? _cardSelectedStyle : (flag2 ? _cardHoverStyle : _cardStyle));
			if (_icons != null && i < _icons.Length && Object.op_Implicit((Object)(object)_icons[i]))
			{
				GUI.DrawTexture(new Rect(((Rect)(ref val2)).x + 7f, ((Rect)(ref val2)).y + 6f, ((Rect)(ref val2)).width - 14f, 88f), (Texture)(object)_icons[i], (ScaleMode)2, true);
			}
			GUI.Label(new Rect(((Rect)(ref val2)).x + 7f, ((Rect)(ref val2)).y + 96f, ((Rect)(ref val2)).width - 14f, 25f), knifeDefinition.DisplayName, _cardNameStyle);
			GUI.Label(new Rect(((Rect)(ref val2)).x + 7f, ((Rect)(ref val2)).y + 121f, ((Rect)(ref val2)).width - 14f, 22f), "$" + knifeDefinition.Price, _cardPriceStyle);
			if (GUI.Button(val2, GUIContent.none, GUIStyle.none))
			{
				_selected = knifeDefinition;
				SetPreviewKnife(knifeDefinition);
			}
		}
		GUI.EndScrollView();
	}

	private void DrawSelectedPreview(Rect panel)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_0163: Unknown result type (might be due to invalid IL or missing references)
		//IL_0251: Unknown result type (might be due to invalid IL or missing references)
		//IL_020e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c0: Unknown result type (might be due to invalid IL or missing references)
		GUI.Box(panel, GUIContent.none, _cardStyle);
		if (_selected != null)
		{
			GUI.Label(new Rect(((Rect)(ref panel)).x + 22f, ((Rect)(ref panel)).y + 18f, ((Rect)(ref panel)).width - 44f, 38f), _selected.DisplayName, _previewNameStyle);
			GUI.Label(new Rect(((Rect)(ref panel)).x + 22f, ((Rect)(ref panel)).y + 56f, ((Rect)(ref panel)).width - 44f, 30f), "$" + _selected.Price, _previewPriceStyle);
			GUI.Label(new Rect(((Rect)(ref panel)).x + 22f, ((Rect)(ref panel)).y + 83f, ((Rect)(ref panel)).width - 44f, 18f), "INSPECT PREVIEW", _footerStyle);
			Rect val = default(Rect);
			((Rect)(ref val))._002Ector(((Rect)(ref panel)).x + 18f, ((Rect)(ref panel)).y + 106f, ((Rect)(ref panel)).width - 36f, Mathf.Min(292f, ((Rect)(ref panel)).height * 0.44f));
			Color color = GUI.color;
			GUI.color = new Color(0.025f, 0.03f, 0.042f, 1f);
			GUI.DrawTexture(val, (Texture)(object)Texture2D.whiteTexture);
			GUI.color = color;
			if (Object.op_Implicit((Object)(object)_selectedPreview) && Object.op_Implicit((Object)(object)_previewModel))
			{
				GUI.DrawTexture(new Rect(((Rect)(ref val)).x + 14f, ((Rect)(ref val)).y + 18f, ((Rect)(ref val)).width - 28f, ((Rect)(ref val)).height - 36f), (Texture)(object)_selectedPreview, (ScaleMode)2, true);
			}
			else if (_selected.UsesVanillaModel)
			{
				GUI.Label(new Rect(((Rect)(ref val)).x + 28f, ((Rect)(ref val)).y + 90f, ((Rect)(ref val)).width - 56f, 90f), "ORIGINAL GAME MODEL\n\nUses the detailed M9 Bayonet already built into How to Fish.", _bodyStyle);
			}
			float num = ((Rect)(ref val)).yMax + 17f;
			GUI.Label(new Rect(((Rect)(ref panel)).x + 24f, num, ((Rect)(ref panel)).width - 48f, 65f), "Unique inspect: " + InspectLabel(_selected.InspectStyle) + (_selected.UsesVanillaModel ? "\nNative mesh  •  Native hands and inspect" : "\nOriginal authored mesh  •  Native hands + safe pivot motion"), _bodyStyle);
			if (GUI.Button(new Rect(((Rect)(ref panel)).x + 24f, ((Rect)(ref panel)).yMax - 92f, ((Rect)(ref panel)).width - 48f, 60f), "BUY FOR $" + _selected.Price, _buyStyle))
			{
				Buy(_selected);
			}
		}
	}

	private void Buy(KnifeDefinition definition)
	{
		ItemPurchasable source = _source;
		Player player = _player;
		if (!Object.op_Implicit((Object)(object)source) || !Object.op_Implicit((Object)(object)player) || definition == null)
		{
			CloseInternal(restoreMouse: true);
			return;
		}
		_purchaseSource = source;
		_purchasePlayer = player;
		_purchaseDefinition = definition;
		CloseInternal(restoreMouse: false);
		try
		{
			((Interactable)source).Interact(player);
		}
		finally
		{
			_purchaseSource = null;
			_purchasePlayer = null;
			_purchaseDefinition = null;
			PlayerCamera.ToggleMouse(false);
		}
	}

	private void CloseInternal(bool restoreMouse)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		bool num = Object.op_Implicit((Object)(object)_source);
		_source = null;
		_player = null;
		_previewOnly = false;
		_scroll = Vector2.zero;
		if (Object.op_Implicit((Object)(object)_previewRig))
		{
			_previewRig.SetActive(false);
		}
		if (Object.op_Implicit((Object)(object)_previewCamera))
		{
			((Behaviour)_previewCamera).enabled = false;
		}
		if (num && restoreMouse)
		{
			PlayerCamera.ToggleMouse(false);
		}
	}

	private void UpdatePreviewModel()
	{
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		if (Object.op_Implicit((Object)(object)_previewModel))
		{
			float num = Mathf.Sin(Time.unscaledTime * 0.72f) * 18f;
			_previewModel.transform.localRotation = Quaternion.Euler(10f, num, -68f);
			if (Time.unscaledTime >= _nextPreviewRender)
			{
				RenderSelectedPreview();
				_nextPreviewRender = Time.unscaledTime + 1f / 30f;
			}
		}
	}

	private void EnsurePreviewResources()
	{
		try
		{
			if (_icons == null || _icons.Length != KnifeCatalog.Definitions.Count)
			{
				BuildKnifeIcons();
			}
		}
		catch (Exception ex)
		{
			MoreKnivesPlugin.Log.LogWarning((object)("Could not build knife UI previews: " + ex));
		}
	}

	private void EnsurePreviewRig()
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Expected O, but got Unknown
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Expected O, but got Unknown
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Expected O, but got Unknown
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0162: Expected O, but got Unknown
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0202: Expected O, but got Unknown
		//IL_022e: Unknown result type (might be due to invalid IL or missing references)
		//IL_027d: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02af: Expected O, but got Unknown
		if (!Object.op_Implicit((Object)(object)_previewRig))
		{
			_previewRig = new GameObject("More Knives - UI Preview Rig");
			((Object)_previewRig).hideFlags = (HideFlags)52;
			_previewRig.transform.SetParent(((Component)this).transform, false);
			_previewRig.transform.position = new Vector3(0f, -10000f, 0f);
			_previewRig.layer = 30;
			GameObject val = new GameObject("Stage");
			val.transform.SetParent(_previewRig.transform, false);
			val.layer = 30;
			_previewStage = val.transform;
			GameObject val2 = new GameObject("Camera");
			val2.transform.SetParent(_previewRig.transform, false);
			val2.layer = 30;
			_previewCamera = val2.AddComponent<Camera>();
			((Behaviour)_previewCamera).enabled = false;
			_previewCamera.orthographic = true;
			_previewCamera.nearClipPlane = 0.05f;
			_previewCamera.farClipPlane = 20f;
			_previewCamera.clearFlags = (CameraClearFlags)2;
			_previewCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
			_previewCamera.cullingMask = 1073741824;
			GameObject val3 = new GameObject("Key Light");
			val3.transform.SetParent(_previewRig.transform, false);
			val3.transform.localRotation = Quaternion.Euler(32f, -28f, 0f);
			val3.layer = 30;
			_previewKeyLight = val3.AddComponent<Light>();
			_previewKeyLight.type = (LightType)1;
			_previewKeyLight.intensity = 1.45f;
			_previewKeyLight.color = new Color(1f, 0.88f, 0.72f);
			_previewKeyLight.cullingMask = 1073741824;
			GameObject val4 = new GameObject("Fill Light");
			val4.transform.SetParent(_previewRig.transform, false);
			val4.transform.localRotation = Quaternion.Euler(-24f, 145f, 0f);
			val4.layer = 30;
			_previewFillLight = val4.AddComponent<Light>();
			_previewFillLight.type = (LightType)1;
			_previewFillLight.intensity = 0.72f;
			_previewFillLight.color = new Color(0.42f, 0.62f, 1f);
			_previewFillLight.cullingMask = 1073741824;
			_selectedPreview = new RenderTexture(640, 400, 24, (RenderTextureFormat)0);
			((Object)_selectedPreview).name = "More Knives Selected Preview";
			((Object)_selectedPreview).hideFlags = (HideFlags)52;
			_selectedPreview.Create();
			_previewCamera.targetTexture = _selectedPreview;
		}
	}

	private void BuildKnifeIcons()
	{
		_icons = (Texture2D[])(object)new Texture2D[KnifeCatalog.Definitions.Count];
		for (int i = 0; i < KnifeCatalog.Definitions.Count; i++)
		{
			if (!KnifeCatalog.Definitions[i].UsesVanillaModel)
			{
				_icons[i] = BuildIconTexture(KnifeCatalog.Definitions[i], 512, 256);
			}
		}
	}

	private Texture2D GetSelectedIcon()
	{
		if (_icons == null || _selected == null)
		{
			return null;
		}
		for (int i = 0; i < KnifeCatalog.Definitions.Count && i < _icons.Length; i++)
		{
			if (KnifeCatalog.Definitions[i] == _selected)
			{
				return _icons[i];
			}
		}
		return null;
	}

	private void SetPreviewKnife(KnifeDefinition definition)
	{
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		if (Object.op_Implicit((Object)(object)_previewRig) && definition != null)
		{
			if (Object.op_Implicit((Object)(object)_previewModel))
			{
				_previewModel.SetActive(false);
				Object.Destroy((Object)(object)_previewModel);
				_previewModel = null;
			}
			if (!definition.UsesVanillaModel)
			{
				_previewModel = CreatePreviewModel(definition, "_Selected");
				_previewModel.transform.localRotation = Quaternion.Euler(10f, 0f, -68f);
				FitPreviewCamera(_previewModel, (float)((Texture)_selectedPreview).width / (float)((Texture)_selectedPreview).height, 1.32f);
				RenderSelectedPreview();
			}
		}
	}

	private GameObject CreatePreviewModel(KnifeDefinition definition, string suffix)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Expected O, but got Unknown
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = new GameObject("Preview - " + definition.DisplayName + suffix);
		((Object)val).hideFlags = (HideFlags)52;
		val.transform.SetParent(_previewStage, false);
		val.layer = 30;
		KnifeAssets.CreateWorldModel(definition, val.transform, suffix + "A").transform.localPosition = (Vector3)(definition.Dual ? new Vector3(-0.13f, 0f, 0f) : Vector3.zero);
		if (definition.Dual)
		{
			GameObject obj = KnifeAssets.CreateWorldModel(definition, val.transform, suffix + "B");
			obj.transform.localPosition = new Vector3(0.13f, 0f, 0f);
			obj.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
		}
		SetLayerRecursively(val, 30);
		return val;
	}

	private void FitPreviewCamera(GameObject model, float aspect, float padding)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		Renderer[] componentsInChildren = model.GetComponentsInChildren<Renderer>(true);
		if (componentsInChildren.Length != 0)
		{
			Bounds bounds = componentsInChildren[0].bounds;
			for (int i = 1; i < componentsInChildren.Length; i++)
			{
				((Bounds)(ref bounds)).Encapsulate(componentsInChildren[i].bounds);
			}
			float y = ((Bounds)(ref bounds)).extents.y;
			float num = ((Bounds)(ref bounds)).extents.x / Mathf.Max(0.1f, aspect);
			_previewCamera.orthographicSize = Mathf.Max(0.18f, Mathf.Max(y, num) * padding);
			((Component)_previewCamera).transform.position = ((Bounds)(ref bounds)).center + new Vector3(0f, 0f, -4f);
			((Component)_previewCamera).transform.rotation = Quaternion.identity;
		}
	}

	private void RenderSelectedPreview()
	{
		if (Object.op_Implicit((Object)(object)_previewCamera) && Object.op_Implicit((Object)(object)_selectedPreview) && Object.op_Implicit((Object)(object)_previewModel) && _previewRig.activeInHierarchy)
		{
			_previewCamera.targetTexture = _selectedPreview;
			((Behaviour)_previewCamera).enabled = true;
		}
	}

	private static Texture2D BuildIconTexture(KnifeDefinition definition, int width, int height)
	{
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Unknown result type (might be due to invalid IL or missing references)
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_0153: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		//IL_0168: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0174: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_040a: Unknown result type (might be due to invalid IL or missing references)
		//IL_040f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0425: Unknown result type (might be due to invalid IL or missing references)
		//IL_042c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0434: Unknown result type (might be due to invalid IL or missing references)
		//IL_043b: Expected O, but got Unknown
		//IL_01c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0219: Unknown result type (might be due to invalid IL or missing references)
		//IL_021e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0235: Unknown result type (might be due to invalid IL or missing references)
		//IL_0224: Unknown result type (might be due to invalid IL or missing references)
		//IL_023a: Unknown result type (might be due to invalid IL or missing references)
		//IL_023e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0245: Unknown result type (might be due to invalid IL or missing references)
		//IL_024c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0251: Unknown result type (might be due to invalid IL or missing references)
		//IL_0256: Unknown result type (might be due to invalid IL or missing references)
		//IL_029d: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_02de: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_0302: Unknown result type (might be due to invalid IL or missing references)
		//IL_0307: Unknown result type (might be due to invalid IL or missing references)
		//IL_030b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0310: Unknown result type (might be due to invalid IL or missing references)
		//IL_0312: Unknown result type (might be due to invalid IL or missing references)
		//IL_0333: Unknown result type (might be due to invalid IL or missing references)
		//IL_0337: Unknown result type (might be due to invalid IL or missing references)
		//IL_033c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0341: Unknown result type (might be due to invalid IL or missing references)
		//IL_034a: Unknown result type (might be due to invalid IL or missing references)
		//IL_034f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0353: Unknown result type (might be due to invalid IL or missing references)
		//IL_0359: Unknown result type (might be due to invalid IL or missing references)
		//IL_035e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0360: Unknown result type (might be due to invalid IL or missing references)
		//IL_0365: Unknown result type (might be due to invalid IL or missing references)
		//IL_0370: Unknown result type (might be due to invalid IL or missing references)
		//IL_0375: Unknown result type (might be due to invalid IL or missing references)
		//IL_0379: Unknown result type (might be due to invalid IL or missing references)
		//IL_037f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0384: Unknown result type (might be due to invalid IL or missing references)
		//IL_0386: Unknown result type (might be due to invalid IL or missing references)
		//IL_038b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0396: Unknown result type (might be due to invalid IL or missing references)
		//IL_039b: Unknown result type (might be due to invalid IL or missing references)
		//IL_039f: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_03bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_03bd: Unknown result type (might be due to invalid IL or missing references)
		if (definition.Shape == KnifeShape.Butterfly)
		{
			Texture2D val = EmbeddedKnifeMesh.LoadButterflyIcon();
			if (Object.op_Implicit((Object)(object)val))
			{
				return val;
			}
		}
		KnifeAssetSet knifeAssetSet = KnifeAssets.Get(definition);
		float num = Mathf.Cos((float)Math.PI * -2f / 5f);
		float num2 = Mathf.Sin((float)Math.PI * -2f / 5f);
		Vector2 val2 = default(Vector2);
		((Vector2)(ref val2))._002Ector(float.MaxValue, float.MaxValue);
		Vector2 val3 = default(Vector2);
		((Vector2)(ref val3))._002Ector(float.MinValue, float.MinValue);
		Vector2 val7 = default(Vector2);
		foreach (KnifePart part in knifeAssetSet.Parts)
		{
			Matrix4x4 val4 = Matrix4x4.TRS(part.Position, part.Rotation, part.Scale);
			Vector3[] vertices = part.Mesh.vertices;
			foreach (Vector3 val5 in vertices)
			{
				Vector3 val6 = ((Matrix4x4)(ref val4)).MultiplyPoint3x4(val5);
				((Vector2)(ref val7))._002Ector(val6.x * num - val6.y * num2, val6.x * num2 + val6.y * num);
				val2 = Vector2.Min(val2, val7);
				val3 = Vector2.Max(val3, val7);
			}
		}
		Vector2 val8 = val3 - val2;
		float scale = Mathf.Min(((float)width - 26f) / Mathf.Max(0.001f, val8.x), ((float)height - 20f) / Mathf.Max(0.001f, val8.y));
		Vector2 center = (val2 + val3) * 0.5f;
		Color32[] array = (Color32[])(object)new Color32[width * height];
		Color32 color = default(Color32);
		for (int j = 0; j < 2; j++)
		{
			foreach (KnifePart part2 in knifeAssetSet.Parts)
			{
				Color val9 = Color.Lerp((Color)(part2.Material switch
				{
					PartMaterial.Grip => definition.GripColor, 
					PartMaterial.Accent => definition.AccentColor, 
					PartMaterial.Dark => Color.Lerp(definition.GripColor, Color.black, 0.82f), 
					_ => definition.BladeColor, 
				}), Color.white, (part2.Material == PartMaterial.Blade) ? 0.2f : 0.08f);
				Vector2 val10 = (Vector2)((j == 0) ? new Vector2(3f, -3f) : Vector2.zero);
				Matrix4x4 transform = Matrix4x4.TRS(part2.Position, part2.Rotation, part2.Scale);
				Vector3[] vertices2 = part2.Mesh.vertices;
				int[] triangles = part2.Mesh.triangles;
				for (int k = 0; k + 2 < triangles.Length; k += 3)
				{
					if (j == 0)
					{
						((Color32)(ref color))._002Ector((byte)0, (byte)0, (byte)0, (byte)165);
					}
					else
					{
						Vector3 val11 = ((Matrix4x4)(ref transform)).MultiplyPoint3x4(vertices2[triangles[k]]);
						Vector3 val12 = ((Matrix4x4)(ref transform)).MultiplyPoint3x4(vertices2[triangles[k + 1]]);
						Vector3 val13 = ((Matrix4x4)(ref transform)).MultiplyPoint3x4(vertices2[triangles[k + 2]]);
						Vector3 val14 = Vector3.Cross(val12 - val11, val13 - val11);
						Vector3 normalized = ((Vector3)(ref val14)).normalized;
						val14 = new Vector3(-0.28f, 0.52f, 0.81f);
						Vector3 normalized2 = ((Vector3)(ref val14)).normalized;
						float num3 = Mathf.Clamp01(Vector3.Dot(normalized, normalized2));
						float num4 = Mathf.Lerp(0.62f, 1.18f, num3);
						color = Color32.op_Implicit(val9 * num4);
					}
					Vector2 a = ProjectIconPoint(vertices2[triangles[k]], transform, num, num2, center, scale, width, height) + val10;
					Vector2 b = ProjectIconPoint(vertices2[triangles[k + 1]], transform, num, num2, center, scale, width, height) + val10;
					Vector2 c = ProjectIconPoint(vertices2[triangles[k + 2]], transform, num, num2, center, scale, width, height) + val10;
					FillTriangle(array, width, height, a, b, c, color, j == 0);
				}
			}
		}
		Texture2D val15 = new Texture2D(width, height, (TextureFormat)4, false)
		{
			name = "More Knives Icon - " + definition.DisplayName,
			filterMode = (FilterMode)1
		};
		val15.SetPixels32(array);
		val15.Apply();
		return val15;
	}

	private static Vector2 ProjectIconPoint(Vector3 vertex, Matrix4x4 transform, float cos, float sin, Vector2 center, float scale, int width, int height)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		Vector3 val = ((Matrix4x4)(ref transform)).MultiplyPoint3x4(vertex);
		Vector2 val2 = default(Vector2);
		((Vector2)(ref val2))._002Ector(val.x * cos - val.y * sin, val.x * sin + val.y * cos);
		return new Vector2((val2.x - center.x) * scale + (float)width * 0.5f, (val2.y - center.y) * scale + (float)height * 0.5f);
	}

	private static void FillTriangle(Color32[] pixels, int width, int height, Vector2 a, Vector2 b, Vector2 c, Color32 color, bool shadow)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Unknown result type (might be due to invalid IL or missing references)
		//IL_0182: Unknown result type (might be due to invalid IL or missing references)
		float num = Edge(a, b, c);
		if (Mathf.Abs(num) < 0.01f)
		{
			return;
		}
		int num2 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))), 0, width - 1);
		int num3 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))), 0, width - 1);
		int num4 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))), 0, height - 1);
		int num5 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))), 0, height - 1);
		bool flag = num > 0f;
		Vector2 point = default(Vector2);
		for (int i = num4; i <= num5; i++)
		{
			for (int j = num2; j <= num3; j++)
			{
				((Vector2)(ref point))._002Ector((float)j + 0.5f, (float)i + 0.5f);
				float num6 = Edge(a, b, point);
				float num7 = Edge(b, c, point);
				float num8 = Edge(c, a, point);
				if ((flag && num6 >= 0f && num7 >= 0f && num8 >= 0f) || (!flag && num6 <= 0f && num7 <= 0f && num8 <= 0f))
				{
					int num9 = i * width + j;
					if (!shadow || pixels[num9].a == 0)
					{
						pixels[num9] = color;
					}
				}
			}
		}
	}

	private static float Edge(Vector2 a, Vector2 b, Vector2 point)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		return (point.x - a.x) * (b.y - a.y) - (point.y - a.y) * (b.x - a.x);
	}

	private static string InspectLabel(InspectStyle style)
	{
		return style switch
		{
			InspectStyle.BayonetPresentation => "blade presentation", 
			InspectStyle.M9BayonetSpin => "M9 palm spin", 
			InspectStyle.FlipKnifeSnap => "snap flip", 
			InspectStyle.GutKnifeRoll => "hooked-blade roll", 
			InspectStyle.KarambitTwirl => "ring twirl", 
			InspectStyle.HuntsmanEdgeCheck => "heavy edge check", 
			InspectStyle.ButterflyFlourish => "multi-stage balisong flourish", 
			InspectStyle.FalchionBalance => "palm balance", 
			InspectStyle.ShadowDaggersFlourish => "mirrored dual flourish", 
			InspectStyle.BowiePresentation => "Bowie presentation", 
			InspectStyle.NavajaFingerFlip => "compact finger flip", 
			InspectStyle.StilettoSnap => "axial snap spin", 
			InspectStyle.UrsusTurnover => "underhand turnover", 
			InspectStyle.TalonRingRoll => "reverse ring roll", 
			InspectStyle.ClassicInspection => "classic side inspection", 
			InspectStyle.ParacordRoll => "overhand roll", 
			InspectStyle.SurvivalReverseGrip => "reverse-grip turnover", 
			InspectStyle.NomadThumbRoll => "thumb roll", 
			InspectStyle.SkeletonRingRoll => "skeleton ring roll", 
			_ => "custom inspect", 
		};
	}

	private void EnsureStyles()
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Expected O, but got Unknown
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Expected O, but got Unknown
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Expected O, but got Unknown
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Expected O, but got Unknown
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Expected O, but got Unknown
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Expected O, but got Unknown
		//IL_017e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0197: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a1: Expected O, but got Unknown
		//IL_01a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b2: Expected O, but got Unknown
		//IL_01d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f4: Expected O, but got Unknown
		//IL_01fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0205: Expected O, but got Unknown
		//IL_0224: Unknown result type (might be due to invalid IL or missing references)
		//IL_023d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0247: Expected O, but got Unknown
		//IL_0252: Unknown result type (might be due to invalid IL or missing references)
		//IL_025c: Expected O, but got Unknown
		//IL_028c: Unknown result type (might be due to invalid IL or missing references)
		//IL_029d: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a7: Expected O, but got Unknown
		//IL_02ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ed: Expected O, but got Unknown
		//IL_031d: Unknown result type (might be due to invalid IL or missing references)
		//IL_032e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0338: Expected O, but got Unknown
		//IL_035f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0374: Unknown result type (might be due to invalid IL or missing references)
		//IL_037e: Expected O, but got Unknown
		//IL_03bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03dc: Expected O, but got Unknown
		//IL_0400: Unknown result type (might be due to invalid IL or missing references)
		//IL_0415: Unknown result type (might be due to invalid IL or missing references)
		//IL_042a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0453: Unknown result type (might be due to invalid IL or missing references)
		//IL_0481: Unknown result type (might be due to invalid IL or missing references)
		//IL_04af: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_04cf: Expected O, but got Unknown
		//IL_04e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f1: Expected O, but got Unknown
		//IL_0524: Unknown result type (might be due to invalid IL or missing references)
		//IL_0543: Unknown result type (might be due to invalid IL or missing references)
		//IL_0567: Unknown result type (might be due to invalid IL or missing references)
		if (_panelStyle == null)
		{
			_panelStyle = new GUIStyle(GUI.skin.box);
			_panelStyle.normal.background = MakeTexture(new Color(0.043f, 0.05f, 0.067f, 0.995f));
			_panelStyle.border = new RectOffset(1, 1, 1, 1);
			_titleStyle = new GUIStyle(GUI.skin.label);
			_titleStyle.fontSize = 32;
			_titleStyle.fontStyle = (FontStyle)1;
			_titleStyle.normal.textColor = new Color(1f, 0.47f, 0.1f);
			_subtitleStyle = new GUIStyle(GUI.skin.label);
			_subtitleStyle.fontSize = 17;
			_subtitleStyle.normal.textColor = new Color(0.72f, 0.77f, 0.84f);
			_sectionStyle = new GUIStyle(GUI.skin.label);
			_sectionStyle.fontSize = 18;
			_sectionStyle.fontStyle = (FontStyle)1;
			_sectionStyle.normal.textColor = new Color(0.9f, 0.92f, 0.96f);
			_cardStyle = new GUIStyle(GUI.skin.box);
			_cardStyle.normal.background = MakeTexture(new Color(0.075f, 0.087f, 0.112f, 1f));
			_cardStyle.border = new RectOffset(1, 1, 1, 1);
			_cardHoverStyle = new GUIStyle(_cardStyle);
			_cardHoverStyle.normal.background = MakeTexture(new Color(0.125f, 0.105f, 0.08f, 1f));
			_cardHoverStyle.border = new RectOffset(2, 2, 2, 2);
			_cardSelectedStyle = new GUIStyle(_cardStyle);
			_cardSelectedStyle.normal.background = MakeTexture(new Color(0.29f, 0.125f, 0.035f, 1f));
			_cardSelectedStyle.border = new RectOffset(2, 2, 2, 2);
			_cardNameStyle = new GUIStyle(GUI.skin.label);
			_cardNameStyle.fontSize = 14;
			_cardNameStyle.fontStyle = (FontStyle)1;
			_cardNameStyle.alignment = (TextAnchor)4;
			_cardNameStyle.normal.textColor = Color.white;
			_cardPriceStyle = new GUIStyle(_cardNameStyle);
			_cardPriceStyle.fontSize = 14;
			_cardPriceStyle.normal.textColor = new Color(1f, 0.55f, 0.16f);
			_previewNameStyle = new GUIStyle(GUI.skin.label);
			_previewNameStyle.fontSize = 26;
			_previewNameStyle.fontStyle = (FontStyle)1;
			_previewNameStyle.alignment = (TextAnchor)4;
			_previewNameStyle.normal.textColor = Color.white;
			_previewPriceStyle = new GUIStyle(_previewNameStyle);
			_previewPriceStyle.fontSize = 22;
			_previewPriceStyle.normal.textColor = new Color(1f, 0.52f, 0.12f);
			_bodyStyle = new GUIStyle(GUI.skin.label);
			_bodyStyle.fontSize = 16;
			_bodyStyle.wordWrap = true;
			_bodyStyle.alignment = (TextAnchor)1;
			_bodyStyle.normal.textColor = new Color(0.75f, 0.8f, 0.87f);
			_buyStyle = new GUIStyle(GUI.skin.button);
			_buyStyle.fontSize = 22;
			_buyStyle.fontStyle = (FontStyle)1;
			_buyStyle.normal.textColor = Color.white;
			_buyStyle.hover.textColor = Color.white;
			_buyStyle.active.textColor = Color.white;
			_buyStyle.normal.background = MakeTexture(new Color(0.8f, 0.3f, 0.055f, 1f));
			_buyStyle.hover.background = MakeTexture(new Color(1f, 0.41f, 0.07f, 1f));
			_buyStyle.active.background = MakeTexture(new Color(0.62f, 0.2f, 0.03f, 1f));
			_closeStyle = new GUIStyle(_buyStyle);
			_closeStyle.fontSize = 18;
			_footerStyle = new GUIStyle(GUI.skin.label);
			_footerStyle.fontSize = 15;
			_footerStyle.alignment = (TextAnchor)4;
			_footerStyle.normal.textColor = new Color(0.6f, 0.65f, 0.72f);
			_accentTexture = MakeTexture(new Color(1f, 0.36f, 0.06f, 1f));
			_dividerTexture = MakeTexture(new Color(0.16f, 0.19f, 0.25f, 1f));
		}
	}

	private static Texture2D MakeTexture(Color color)
	{
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Expected O, but got Unknown
		Texture2D val = new Texture2D(1, 1, (TextureFormat)4, false)
		{
			name = "MoreKnives UI Color"
		};
		val.SetPixel(0, 0, color);
		val.Apply();
		return val;
	}

	private static void SetLayerRecursively(GameObject gameObject, int layer)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		gameObject.layer = layer;
		foreach (Transform item in gameObject.transform)
		{
			SetLayerRecursively(((Component)item).gameObject, layer);
		}
	}
}

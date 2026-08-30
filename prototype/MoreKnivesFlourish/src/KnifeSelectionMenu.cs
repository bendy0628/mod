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
			if ((bool)_instance)
			{
				return _instance._source;
			}
			return false;
		}
	}

	private bool IsVisible
	{
		get
		{
			if (!_source)
			{
				return _previewOnly;
			}
			return true;
		}
	}

	public static int EntryCount => KnifeCatalog.Definitions.Count;

	public static void Create()
	{
		if (!_instance)
		{
			GameObject obj = new GameObject("More Knives - Selection Menu");
			UnityEngine.Object.DontDestroyOnLoad(obj);
			_instance = obj.AddComponent<KnifeSelectionMenu>();
		}
	}

	public static bool TryOpen(ItemPurchasable source, Player player)
	{
		if (!IsVanillaKnifeShop(source) || !player || player != Player.LocalPlayer)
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
		PlayerCamera.ToggleMouse(unlock: true);
		MoreKnivesPlugin.Log.LogInfo("Opened the redesigned knife selection menu.");
		return true;
	}

	public static bool TryGetPurchase(ItemPurchasable source, Player player, out KnifeDefinition definition)
	{
		definition = null;
		if (!_purchaseSource || _purchaseSource != source || !_purchasePlayer || _purchasePlayer != player || _purchaseDefinition == null)
		{
			return false;
		}
		definition = _purchaseDefinition;
		return true;
	}

	public static void Close()
	{
		if ((bool)_instance)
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
		if (!source)
		{
			return false;
		}
		Item item = ReflectionUtil.Get<Item>(source, "_itemToPurchase");
		if ((bool)item)
		{
			return item.ID == 63;
		}
		return false;
	}

	private void Update()
	{
		if (!IsVisible)
		{
			return;
		}
		if (_previewOnly)
		{
			UpdatePreviewModel();
			return;
		}
		if (!_player || !Server.Instance || PauseManager.IsPaused || PlayerThinking.IsThinking)
		{
			CloseInternal(!PauseManager.IsPaused);
			return;
		}
		if (Cursor.lockState != 0 || !Cursor.visible)
		{
			PlayerCamera.ToggleMouse(unlock: true);
		}
		UpdatePreviewModel();
	}

	private void OnGUI()
	{
		if (!IsVisible)
		{
			return;
		}
		EnsureStyles();
		GUI.depth = -10000;
		Color color = GUI.color;
		GUI.color = new Color(0.008f, 0.01f, 0.016f, 0.94f);
		GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
		GUI.color = color;
		float num = Mathf.Min(1360f, (float)Screen.width - 40f);
		float num2 = Mathf.Min(820f, (float)Screen.height - 40f);
		Rect position = new Rect(((float)Screen.width - num) * 0.5f, ((float)Screen.height - num2) * 0.5f, num, num2);
		GUI.Box(position, GUIContent.none, _panelStyle);
		GUI.DrawTexture(new Rect(position.x, position.y, position.width, 4f), _accentTexture);
		GUI.DrawTexture(new Rect(position.x + 28f, position.y + 88f, position.width - 56f, 1f), _dividerTexture);
		float x = position.x + 28f;
		float num3 = position.width - 56f;
		GUI.Label(new Rect(x, position.y + 18f, num3 - 70f, 42f), "KNIFE COLLECTION", _titleStyle);
		GUI.Label(new Rect(x, position.y + 57f, num3, 28f), "Choose a knife, check its model preview, then confirm the purchase", _subtitleStyle);
		if (GUI.Button(new Rect(position.xMax - 70f, position.y + 20f, 40f, 38f), "X", _closeStyle))
		{
			CloseInternal(restoreMouse: true);
			return;
		}
		float num4 = ((position.width >= 1000f) ? 430f : 340f);
		float num5 = 24f;
		float width = num3 - num4 - num5;
		Rect rect = new Rect(x, position.y + 100f, width, position.height - 160f);
		Rect panel = new Rect(rect.xMax + num5, rect.y, num4, rect.height);
		GUI.Label(new Rect(rect.x, rect.y, rect.width - 150f, 28f), KnifeCatalog.Definitions.Count + " AVAILABLE KNIVES", _sectionStyle);
		GUI.Label(new Rect(rect.xMax - 150f, rect.y + 2f, 150f, 24f), "ALL MODELS  /  $45", _footerStyle);
		DrawKnifeGrid(new Rect(rect.x, rect.y + 36f, rect.width, rect.height - 36f));
		DrawSelectedPreview(panel);
		GUI.Label(new Rect(x, position.yMax - 43f, num3, 24f), "Click a card to preview  |  Buy only after confirming  |  Esc closes the menu", _footerStyle);
		Event current = Event.current;
		if (current != null && current.type == EventType.KeyDown && current.keyCode == KeyCode.Escape)
		{
			current.Use();
			CloseInternal(restoreMouse: true);
		}
	}

	private void DrawKnifeGrid(Rect area)
	{
		int num = ((area.width >= 700f) ? 4 : ((area.width >= 480f) ? 3 : 2));
		float num2 = area.width - 18f;
		float num3 = (num2 - 10f * (float)(num - 1)) / (float)num;
		int num4 = Mathf.CeilToInt((float)KnifeCatalog.Definitions.Count / (float)num);
		float num5 = Mathf.Max(area.height - 2f, (float)num4 * 148f + (float)(num4 - 1) * 10f);
		_scroll = GUI.BeginScrollView(viewRect: new Rect(0f, 0f, num2, num5), position: area, scrollPosition: _scroll, alwaysShowHorizontal: false, alwaysShowVertical: num5 > area.height);
		for (int i = 0; i < KnifeCatalog.Definitions.Count; i++)
		{
			KnifeDefinition knifeDefinition = KnifeCatalog.Definitions[i];
			int num6 = i % num;
			int num7 = i / num;
			Rect position = new Rect((float)num6 * (num3 + 10f), (float)num7 * 158f, num3, 148f);
			bool flag = _selected == knifeDefinition;
			bool flag2 = position.Contains(Event.current.mousePosition);
			GUI.Box(position, GUIContent.none, flag ? _cardSelectedStyle : (flag2 ? _cardHoverStyle : _cardStyle));
			if (_icons != null && i < _icons.Length && (bool)_icons[i])
			{
				GUI.DrawTexture(new Rect(position.x + 7f, position.y + 6f, position.width - 14f, 88f), _icons[i], ScaleMode.ScaleToFit, alphaBlend: true);
			}
			GUI.Label(new Rect(position.x + 7f, position.y + 96f, position.width - 14f, 25f), knifeDefinition.DisplayName, _cardNameStyle);
			GUI.Label(new Rect(position.x + 7f, position.y + 121f, position.width - 14f, 22f), "$" + knifeDefinition.Price, _cardPriceStyle);
			if (GUI.Button(position, GUIContent.none, GUIStyle.none))
			{
				_selected = knifeDefinition;
				SetPreviewKnife(knifeDefinition);
			}
		}
		GUI.EndScrollView();
	}

	private void DrawSelectedPreview(Rect panel)
	{
		GUI.Box(panel, GUIContent.none, _cardStyle);
		if (_selected != null)
		{
			GUI.Label(new Rect(panel.x + 22f, panel.y + 18f, panel.width - 44f, 38f), _selected.DisplayName, _previewNameStyle);
			GUI.Label(new Rect(panel.x + 22f, panel.y + 56f, panel.width - 44f, 30f), "$" + _selected.Price, _previewPriceStyle);
			GUI.Label(new Rect(panel.x + 22f, panel.y + 83f, panel.width - 44f, 18f), "INSPECT PREVIEW", _footerStyle);
			Rect position = new Rect(panel.x + 18f, panel.y + 106f, panel.width - 36f, Mathf.Min(292f, panel.height * 0.44f));
			Color color = GUI.color;
			GUI.color = new Color(0.025f, 0.03f, 0.042f, 1f);
			GUI.DrawTexture(position, Texture2D.whiteTexture);
			GUI.color = color;
			if ((bool)_selectedPreview && (bool)_previewModel)
			{
				GUI.DrawTexture(new Rect(position.x + 14f, position.y + 18f, position.width - 28f, position.height - 36f), _selectedPreview, ScaleMode.ScaleToFit, alphaBlend: true);
			}
			else if (_selected.UsesVanillaModel)
			{
				GUI.Label(new Rect(position.x + 28f, position.y + 90f, position.width - 56f, 90f), "ORIGINAL GAME MODEL\n\nUses the detailed M9 Bayonet already built into How to Fish.", _bodyStyle);
			}
			float y = position.yMax + 17f;
			GUI.Label(new Rect(panel.x + 24f, y, panel.width - 48f, 65f), "Unique inspect: " + InspectLabel(_selected.InspectStyle) + (_selected.UsesVanillaModel ? "\nNative mesh  •  Native hands and inspect" : "\nOriginal authored mesh  •  Native hands + safe pivot motion"), _bodyStyle);
			if (GUI.Button(new Rect(panel.x + 24f, panel.yMax - 92f, panel.width - 48f, 60f), "BUY FOR $" + _selected.Price, _buyStyle))
			{
				Buy(_selected);
			}
		}
	}

	private void Buy(KnifeDefinition definition)
	{
		ItemPurchasable source = _source;
		Player player = _player;
		if (!source || !player || definition == null)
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
			source.Interact(player);
		}
		finally
		{
			_purchaseSource = null;
			_purchasePlayer = null;
			_purchaseDefinition = null;
			PlayerCamera.ToggleMouse(unlock: false);
		}
	}

	private void CloseInternal(bool restoreMouse)
	{
		bool num = _source;
		_source = null;
		_player = null;
		_previewOnly = false;
		_scroll = Vector2.zero;
		if ((bool)_previewRig)
		{
			_previewRig.SetActive(value: false);
		}
		if ((bool)_previewCamera)
		{
			_previewCamera.enabled = false;
		}
		if (num && restoreMouse)
		{
			PlayerCamera.ToggleMouse(unlock: false);
		}
	}

	private void UpdatePreviewModel()
	{
		if ((bool)_previewModel)
		{
			float y = Mathf.Sin(Time.unscaledTime * 0.72f) * 18f;
			_previewModel.transform.localRotation = Quaternion.Euler(10f, y, -68f);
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
			MoreKnivesPlugin.Log.LogWarning("Could not build knife UI previews: " + ex);
		}
	}

	private void EnsurePreviewRig()
	{
		if (!_previewRig)
		{
			_previewRig = new GameObject("More Knives - UI Preview Rig");
			_previewRig.hideFlags = HideFlags.DontSave;
			_previewRig.transform.SetParent(base.transform, worldPositionStays: false);
			_previewRig.transform.position = new Vector3(0f, -10000f, 0f);
			_previewRig.layer = 30;
			GameObject gameObject = new GameObject("Stage");
			gameObject.transform.SetParent(_previewRig.transform, worldPositionStays: false);
			gameObject.layer = 30;
			_previewStage = gameObject.transform;
			GameObject gameObject2 = new GameObject("Camera");
			gameObject2.transform.SetParent(_previewRig.transform, worldPositionStays: false);
			gameObject2.layer = 30;
			_previewCamera = gameObject2.AddComponent<Camera>();
			_previewCamera.enabled = false;
			_previewCamera.orthographic = true;
			_previewCamera.nearClipPlane = 0.05f;
			_previewCamera.farClipPlane = 20f;
			_previewCamera.clearFlags = CameraClearFlags.Color;
			_previewCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
			_previewCamera.cullingMask = 1073741824;
			GameObject gameObject3 = new GameObject("Key Light");
			gameObject3.transform.SetParent(_previewRig.transform, worldPositionStays: false);
			gameObject3.transform.localRotation = Quaternion.Euler(32f, -28f, 0f);
			gameObject3.layer = 30;
			_previewKeyLight = gameObject3.AddComponent<Light>();
			_previewKeyLight.type = LightType.Directional;
			_previewKeyLight.intensity = 1.45f;
			_previewKeyLight.color = new Color(1f, 0.88f, 0.72f);
			_previewKeyLight.cullingMask = 1073741824;
			GameObject gameObject4 = new GameObject("Fill Light");
			gameObject4.transform.SetParent(_previewRig.transform, worldPositionStays: false);
			gameObject4.transform.localRotation = Quaternion.Euler(-24f, 145f, 0f);
			gameObject4.layer = 30;
			_previewFillLight = gameObject4.AddComponent<Light>();
			_previewFillLight.type = LightType.Directional;
			_previewFillLight.intensity = 0.72f;
			_previewFillLight.color = new Color(0.42f, 0.62f, 1f);
			_previewFillLight.cullingMask = 1073741824;
			_selectedPreview = new RenderTexture(640, 400, 24, RenderTextureFormat.ARGB32);
			_selectedPreview.name = "More Knives Selected Preview";
			_selectedPreview.hideFlags = HideFlags.DontSave;
			_selectedPreview.Create();
			_previewCamera.targetTexture = _selectedPreview;
		}
	}

	private void BuildKnifeIcons()
	{
		_icons = new Texture2D[KnifeCatalog.Definitions.Count];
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
		if ((bool)_previewRig && definition != null)
		{
			if ((bool)_previewModel)
			{
				_previewModel.SetActive(value: false);
				UnityEngine.Object.Destroy(_previewModel);
				_previewModel = null;
			}
			if (!definition.UsesVanillaModel)
			{
				_previewModel = CreatePreviewModel(definition, "_Selected");
				_previewModel.transform.localRotation = Quaternion.Euler(10f, 0f, -68f);
				FitPreviewCamera(_previewModel, (float)_selectedPreview.width / (float)_selectedPreview.height, 1.32f);
				RenderSelectedPreview();
			}
		}
	}

	private GameObject CreatePreviewModel(KnifeDefinition definition, string suffix)
	{
		GameObject gameObject = new GameObject("Preview - " + definition.DisplayName + suffix);
		gameObject.hideFlags = HideFlags.DontSave;
		gameObject.transform.SetParent(_previewStage, worldPositionStays: false);
		gameObject.layer = 30;
		KnifeAssets.CreateWorldModel(definition, gameObject.transform, suffix + "A").transform.localPosition = (definition.Dual ? new Vector3(-0.13f, 0f, 0f) : Vector3.zero);
		if (definition.Dual)
		{
			GameObject obj = KnifeAssets.CreateWorldModel(definition, gameObject.transform, suffix + "B");
			obj.transform.localPosition = new Vector3(0.13f, 0f, 0f);
			obj.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
		}
		SetLayerRecursively(gameObject, 30);
		return gameObject;
	}

	private void FitPreviewCamera(GameObject model, float aspect, float padding)
	{
		Renderer[] componentsInChildren = model.GetComponentsInChildren<Renderer>(includeInactive: true);
		if (componentsInChildren.Length != 0)
		{
			Bounds bounds = componentsInChildren[0].bounds;
			for (int i = 1; i < componentsInChildren.Length; i++)
			{
				bounds.Encapsulate(componentsInChildren[i].bounds);
			}
			float y = bounds.extents.y;
			float b = bounds.extents.x / Mathf.Max(0.1f, aspect);
			_previewCamera.orthographicSize = Mathf.Max(0.18f, Mathf.Max(y, b) * padding);
			_previewCamera.transform.position = bounds.center + new Vector3(0f, 0f, -4f);
			_previewCamera.transform.rotation = Quaternion.identity;
		}
	}

	private void RenderSelectedPreview()
	{
		if ((bool)_previewCamera && (bool)_selectedPreview && (bool)_previewModel && _previewRig.activeInHierarchy)
		{
			_previewCamera.targetTexture = _selectedPreview;
			_previewCamera.enabled = true;
		}
	}

	private static Texture2D BuildIconTexture(KnifeDefinition definition, int width, int height)
	{
		if (definition.Shape == KnifeShape.Butterfly)
		{
			Texture2D texture2D = EmbeddedKnifeMesh.LoadButterflyIcon();
			if ((bool)texture2D)
			{
				return texture2D;
			}
		}
		KnifeAssetSet knifeAssetSet = KnifeAssets.Get(definition);
		float num = Mathf.Cos(MathF.PI * -2f / 5f);
		float num2 = Mathf.Sin(MathF.PI * -2f / 5f);
		Vector2 vector = new Vector2(float.MaxValue, float.MaxValue);
		Vector2 vector2 = new Vector2(float.MinValue, float.MinValue);
		foreach (KnifePart part in knifeAssetSet.Parts)
		{
			Matrix4x4 matrix4x = Matrix4x4.TRS(part.Position, part.Rotation, part.Scale);
			Vector3[] vertices = part.Mesh.vertices;
			foreach (Vector3 point in vertices)
			{
				Vector3 vector3 = matrix4x.MultiplyPoint3x4(point);
				Vector2 rhs = new Vector2(vector3.x * num - vector3.y * num2, vector3.x * num2 + vector3.y * num);
				vector = Vector2.Min(vector, rhs);
				vector2 = Vector2.Max(vector2, rhs);
			}
		}
		Vector2 vector4 = vector2 - vector;
		float scale = Mathf.Min(((float)width - 26f) / Mathf.Max(0.001f, vector4.x), ((float)height - 20f) / Mathf.Max(0.001f, vector4.y));
		Vector2 center = (vector + vector2) * 0.5f;
		Color32[] array = new Color32[width * height];
		for (int j = 0; j < 2; j++)
		{
			foreach (KnifePart part2 in knifeAssetSet.Parts)
			{
				Color color = Color.Lerp(part2.Material switch
				{
					PartMaterial.Grip => definition.GripColor, 
					PartMaterial.Accent => definition.AccentColor, 
					PartMaterial.Dark => Color.Lerp(definition.GripColor, Color.black, 0.82f), 
					_ => definition.BladeColor, 
				}, Color.white, (part2.Material == PartMaterial.Blade) ? 0.2f : 0.08f);
				Vector2 vector5 = ((j == 0) ? new Vector2(3f, -3f) : Vector2.zero);
				Matrix4x4 matrix4x2 = Matrix4x4.TRS(part2.Position, part2.Rotation, part2.Scale);
				Vector3[] vertices2 = part2.Mesh.vertices;
				int[] triangles = part2.Mesh.triangles;
				for (int k = 0; k + 2 < triangles.Length; k += 3)
				{
					Color32 color2;
					if (j == 0)
					{
						color2 = new Color32(0, 0, 0, 165);
					}
					else
					{
						Vector3 vector6 = matrix4x2.MultiplyPoint3x4(vertices2[triangles[k]]);
						Vector3 vector7 = matrix4x2.MultiplyPoint3x4(vertices2[triangles[k + 1]]);
						Vector3 normalized = Vector3.Cross(rhs: matrix4x2.MultiplyPoint3x4(vertices2[triangles[k + 2]]) - vector6, lhs: vector7 - vector6).normalized;
						Vector3 normalized2 = new Vector3(-0.28f, 0.52f, 0.81f).normalized;
						float t = Mathf.Clamp01(Vector3.Dot(normalized, normalized2));
						float num3 = Mathf.Lerp(0.62f, 1.18f, t);
						color2 = color * num3;
					}
					Vector2 a = ProjectIconPoint(vertices2[triangles[k]], matrix4x2, num, num2, center, scale, width, height) + vector5;
					Vector2 b = ProjectIconPoint(vertices2[triangles[k + 1]], matrix4x2, num, num2, center, scale, width, height) + vector5;
					Vector2 c = ProjectIconPoint(vertices2[triangles[k + 2]], matrix4x2, num, num2, center, scale, width, height) + vector5;
					FillTriangle(array, width, height, a, b, c, color2, j == 0);
				}
			}
		}
		Texture2D texture2D2 = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false);
		texture2D2.name = "More Knives Icon - " + definition.DisplayName;
		texture2D2.filterMode = FilterMode.Bilinear;
		texture2D2.SetPixels32(array);
		texture2D2.Apply();
		return texture2D2;
	}

	private static Vector2 ProjectIconPoint(Vector3 vertex, Matrix4x4 transform, float cos, float sin, Vector2 center, float scale, int width, int height)
	{
		Vector3 vector = transform.MultiplyPoint3x4(vertex);
		Vector2 vector2 = new Vector2(vector.x * cos - vector.y * sin, vector.x * sin + vector.y * cos);
		return new Vector2((vector2.x - center.x) * scale + (float)width * 0.5f, (vector2.y - center.y) * scale + (float)height * 0.5f);
	}

	private static void FillTriangle(Color32[] pixels, int width, int height, Vector2 a, Vector2 b, Vector2 c, Color32 color, bool shadow)
	{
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
		for (int i = num4; i <= num5; i++)
		{
			for (int j = num2; j <= num3; j++)
			{
				Vector2 point = new Vector2((float)j + 0.5f, (float)i + 0.5f);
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
		if (_panelStyle == null)
		{
			_panelStyle = new GUIStyle(GUI.skin.box);
			_panelStyle.normal.background = MakeTexture(new Color(0.043f, 0.05f, 0.067f, 0.995f));
			_panelStyle.border = new RectOffset(1, 1, 1, 1);
			_titleStyle = new GUIStyle(GUI.skin.label);
			_titleStyle.fontSize = 32;
			_titleStyle.fontStyle = FontStyle.Bold;
			_titleStyle.normal.textColor = new Color(1f, 0.47f, 0.1f);
			_subtitleStyle = new GUIStyle(GUI.skin.label);
			_subtitleStyle.fontSize = 17;
			_subtitleStyle.normal.textColor = new Color(0.72f, 0.77f, 0.84f);
			_sectionStyle = new GUIStyle(GUI.skin.label);
			_sectionStyle.fontSize = 18;
			_sectionStyle.fontStyle = FontStyle.Bold;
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
			_cardNameStyle.fontStyle = FontStyle.Bold;
			_cardNameStyle.alignment = TextAnchor.MiddleCenter;
			_cardNameStyle.normal.textColor = Color.white;
			_cardPriceStyle = new GUIStyle(_cardNameStyle);
			_cardPriceStyle.fontSize = 14;
			_cardPriceStyle.normal.textColor = new Color(1f, 0.55f, 0.16f);
			_previewNameStyle = new GUIStyle(GUI.skin.label);
			_previewNameStyle.fontSize = 26;
			_previewNameStyle.fontStyle = FontStyle.Bold;
			_previewNameStyle.alignment = TextAnchor.MiddleCenter;
			_previewNameStyle.normal.textColor = Color.white;
			_previewPriceStyle = new GUIStyle(_previewNameStyle);
			_previewPriceStyle.fontSize = 22;
			_previewPriceStyle.normal.textColor = new Color(1f, 0.52f, 0.12f);
			_bodyStyle = new GUIStyle(GUI.skin.label);
			_bodyStyle.fontSize = 16;
			_bodyStyle.wordWrap = true;
			_bodyStyle.alignment = TextAnchor.UpperCenter;
			_bodyStyle.normal.textColor = new Color(0.75f, 0.8f, 0.87f);
			_buyStyle = new GUIStyle(GUI.skin.button);
			_buyStyle.fontSize = 22;
			_buyStyle.fontStyle = FontStyle.Bold;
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
			_footerStyle.alignment = TextAnchor.MiddleCenter;
			_footerStyle.normal.textColor = new Color(0.6f, 0.65f, 0.72f);
			_accentTexture = MakeTexture(new Color(1f, 0.36f, 0.06f, 1f));
			_dividerTexture = MakeTexture(new Color(0.16f, 0.19f, 0.25f, 1f));
		}
	}

	private static Texture2D MakeTexture(Color color)
	{
		Texture2D texture2D = new Texture2D(1, 1, TextureFormat.RGBA32, mipChain: false);
		texture2D.name = "MoreKnives UI Color";
		texture2D.SetPixel(0, 0, color);
		texture2D.Apply();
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

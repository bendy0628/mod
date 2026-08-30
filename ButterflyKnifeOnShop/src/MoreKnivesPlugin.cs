using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HowToFish.MoreKnives;

[BepInPlugin("local.howtofish.moreknives", "How to Fish - More Knives", "0.1.10")]
public sealed class MoreKnivesPlugin : BaseUnityPlugin
{
	public const string PluginGuid = "local.howtofish.moreknives";

	public const string PluginName = "How to Fish - More Knives";

	public const string PluginVersion = "0.1.10";

	internal static ManualLogSource Log;

	private Harmony _harmony;

	private void Awake()
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Expected O, but got Unknown
		Log = ((BaseUnityPlugin)this).Logger;
		try
		{
			KnifeAssets.WarmUp();
			KnifeSelectionMenu.Create();
			_harmony = new Harmony("local.howtofish.moreknives");
			_harmony.PatchAll(typeof(MoreKnivesPlugin).Assembly);
			((BaseUnityPlugin)this).Logger.LogInfo((object)("Loaded " + KnifeCatalog.Definitions.Count + " knife entries (" + KnifeCatalog.Definitions.Count((KnifeDefinition definition) => !definition.UsesVanillaModel) + " custom, original M9 preserved); every knife costs $" + 45 + "."));
			if (Environment.GetCommandLineArgs().Any((string argument) => argument == "-moreknives-selftest"))
			{
				((MonoBehaviour)this).StartCoroutine(RunSelfTest());
			}
			else if (Environment.GetCommandLineArgs().Any((string argument) => argument == "-moreknives-uiscreenshot"))
			{
				((MonoBehaviour)this).StartCoroutine(RunUiScreenshotTest());
			}
			else if (Environment.GetCommandLineArgs().Any((string argument) => argument == "-moreknives-liveinspecttest"))
			{
				((MonoBehaviour)this).StartCoroutine(RunLiveInspectTest());
			}
		}
		catch (Exception ex)
		{
			((BaseUnityPlugin)this).Logger.LogError((object)("More Knives failed to initialize: " + ex));
		}
	}

	private void OnDestroy()
	{
		if (_harmony != null)
		{
			_harmony.UnpatchSelf();
		}
		KnifeSelectionMenu.Close();
	}

	private IEnumerator RunSelfTest()
	{
		yield return (object)new WaitForSecondsRealtime(3f);
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("How to Fish - More Knives self-test");
		stringBuilder.AppendLine("UTC: " + DateTime.UtcNow.ToString("O"));
		stringBuilder.AppendLine("Game: " + Application.version);
		stringBuilder.AppendLine("Unity: " + Application.unityVersion);
		stringBuilder.AppendLine("Plugin: 0.1.10");
		bool flag = true;
		Item val = Resources.LoadAll<Item>("Items").FirstOrDefault((Item item) => Object.op_Implicit((Object)(object)item) && item.ID == 63);
		stringBuilder.AppendLine("Vanilla knife found: " + (Object.op_Implicit((Object)(object)val) ? "yes" : "no"));
		flag &= Object.op_Implicit((Object)(object)val);
		if (Object.op_Implicit((Object)(object)val))
		{
			stringBuilder.AppendLine("Vanilla knife cost: $" + val.Cost);
			flag &= val.Cost == 45;
		}
		stringBuilder.AppendLine("Definitions: " + KnifeCatalog.Definitions.Count);
		int count = KnifeCatalog.Definitions.Count;
		flag = flag && count == 2;
		int num = KnifeCatalog.Definitions.Count((KnifeDefinition definition) => !definition.UsesVanillaModel);
		stringBuilder.AppendLine("Custom knife definitions: " + num + "/1");
		flag = flag && num == 1;
		stringBuilder.AppendLine("Selection menu entries: " + KnifeSelectionMenu.EntryCount);
		flag &= KnifeSelectionMenu.EntryCount == count;
		int num2 = KnifeCatalog.Definitions.Select((KnifeDefinition definition) => definition.InspectStyle).Distinct().Count();
		stringBuilder.AppendLine("Unique inspect profiles: " + num2 + "/2");
		flag = flag && num2 == count;
		foreach (KnifeDefinition definition in KnifeCatalog.Definitions)
		{
			if (definition.UsesVanillaModel)
			{
				stringBuilder.AppendLine(definition.DisplayName + ": native game asset PASS");
				continue;
			}
			KnifeAssetSet knifeAssetSet = KnifeAssets.Get(definition);
			int num3 = (Object.op_Implicit((Object)(object)knifeAssetSet.InventoryMesh) ? knifeAssetSet.InventoryMesh.vertexCount : 0);
			bool flag2 = definition.Price == 45 && num3 > 0;
			flag = flag && flag2;
			stringBuilder.AppendLine(string.Format("{0}: purchase={1} skin={2} price=${3} vertices={4} {5}", definition.DisplayName, definition.PurchaseId, definition.VariantCode, definition.Price, num3, flag2 ? "PASS" : "FAIL"));
		}
		if (Object.op_Implicit((Object)(object)val))
		{
			Item val2 = null;
			try
			{
				val2 = Object.Instantiate<Item>(val);
				int num4 = 0;
				int num5 = 0;
				int num6 = 0;
				bool flag3 = false;
				int num7 = ((Component)val2).GetComponentsInChildren<SkinnedMeshRenderer>(true).Count((SkinnedMeshRenderer renderer) => Object.op_Implicit((Object)(object)renderer) && ((Renderer)renderer).enabled && (((Object)((Component)renderer).gameObject).name == "Knife" || (Object.op_Implicit((Object)(object)renderer.sharedMesh) && ((Object)renderer.sharedMesh).name.StartsWith("Knife"))));
				stringBuilder.AppendLine("Original M9 renderer visible before custom selection: " + num7);
				flag = flag && num7 > 0;
				foreach (KnifeDefinition definition2 in KnifeCatalog.Definitions)
				{
					if (definition2.UsesVanillaModel)
					{
						continue;
					}
					KnifeAssetSet knifeAssetSet2 = KnifeAssets.Get(definition2);
					KnifeVisualController knifeVisualController = KnifeVisualController.Ensure(val2, definition2);
					knifeVisualController.EnforceVisualState();
					bool flag4 = knifeVisualController.Definition == definition2 && ((Component)val2).GetComponentsInChildren<MeshFilter>(true).Any((MeshFilter filter) => Object.op_Implicit((Object)(object)filter) && Object.op_Implicit((Object)(object)filter.sharedMesh) && (((Object)filter.sharedMesh).name.StartsWith("MoreKnives") || ((Object)filter.sharedMesh).name.StartsWith("Butterfly V4")));
					if (flag4)
					{
						num4++;
					}
					flag = flag && flag4;
					bool flag5 = knifeVisualController.VanillaRendererCount > 0 && knifeVisualController.VisibleVanillaRendererCount == 0;
					if (flag5)
					{
						num5++;
					}
					flag = flag && flag5;
					float rootMotion;
					float handMotion;
					bool flag6 = knifeVisualController.ValidateRigAnimation(out rootMotion, out handMotion);
					if (flag6)
					{
						num6++;
					}
					flag = flag && flag6;
					if (!flag6 && definition2 == KnifeCatalog.Definitions[0])
					{
						stringBuilder.AppendLine("Rig sample diagnostic: root=" + rootMotion.ToString("F6") + " hand=" + handMotion.ToString("F6"));
					}
					if (definition2.Shape == KnifeShape.Butterfly)
					{
						flag3 = knifeVisualController.ButterflyGroupsReady;
						flag = flag && flag3;
						float maximumError;
						bool flag7 = KnifeAssets.ValidateCompatibilityMatrix(definition2, out maximumError);
						flag = flag && flag7;
						stringBuilder.AppendLine("Butterfly attachment compatibility matrix: error=" + maximumError.ToString("F8") + (flag7 ? " PASS" : " FAIL"));
						int num8 = knifeAssetSet2.Parts.Sum((KnifePart part) => Object.op_Implicit((Object)(object)part.Mesh) ? part.Mesh.vertexCount : 0);
						bool flag8 = num8 >= 60000;
						flag = flag && flag8;
						stringBuilder.AppendLine("Butterfly V4 rendered vertices: " + num8 + (flag8 ? " PASS" : " FAIL"));
					}
				}
				stringBuilder.AppendLine("World models attached to vanilla knife hierarchy: " + num4 + "/1");
				flag = flag && num4 == 1;
				stringBuilder.AppendLine("Vanilla held renderer suppressed for custom knives: " + num5 + "/1");
				flag = flag && num5 == 1;
				stringBuilder.AppendLine("Rig-driven hand inspect curves: " + num6 + "/1");
				flag = flag && num6 == 1;
				stringBuilder.AppendLine("Butterfly blade/handle pivot groups: " + (flag3 ? "PASS" : "FAIL"));
			}
			catch (Exception ex)
			{
				flag = false;
				stringBuilder.AppendLine("World model test exception: " + ex);
			}
			finally
			{
				if (Object.op_Implicit((Object)(object)val2))
				{
					Collider val3 = ReflectionUtil.Get<Collider>(val2, "_pickUpCollider");
					Collider[] array = ReflectionUtil.Get<Collider[]>(val2, "_worldColliders");
					ItemManager.Remove(val2, val3, array);
					Object.Destroy((Object)(object)((Component)val2).gameObject);
				}
			}
		}
		stringBuilder.AppendLine("RESULT: " + (flag ? "PASS" : "FAIL"));
		string text = Path.Combine(Paths.BepInExRootPath, "more-knives-selftest.txt");
		File.WriteAllText(text, stringBuilder.ToString());
		((BaseUnityPlugin)this).Logger.LogInfo((object)("More Knives self-test " + (flag ? "passed" : "failed") + ": " + text));
		Application.Quit((!flag) ? 1 : 0);
	}

	private IEnumerator RunUiScreenshotTest()
	{
		yield return (object)new WaitForSecondsRealtime(3f);
		KnifeSelectionMenu.OpenPreviewForTest();
		yield return (object)new WaitForSecondsRealtime(2f);
		string text = Path.Combine(Paths.BepInExRootPath, "more-knives-ui.png");
		ScreenCapture.CaptureScreenshot(text, 1);
		((BaseUnityPlugin)this).Logger.LogInfo((object)("Captured More Knives UI preview: " + text));
		yield return (object)new WaitForSecondsRealtime(2f);
		KnifeSelectionMenu.Close();
		Application.Quit(0);
	}

	private IEnumerator RunLiveInspectTest()
	{
		yield return (object)new WaitForSecondsRealtime(5f);
		Button[] array = Resources.FindObjectsOfTypeAll<Button>();
		Scene scene;
		foreach (Button val in array)
		{
			if (Object.op_Implicit((Object)(object)val))
			{
				scene = ((Component)val).gameObject.scene;
				if (((Scene)(ref scene)).IsValid() && ((Component)val).gameObject.activeInHierarchy && ((Object)((Component)val).gameObject).name.IndexOf("Host", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					((UnityEvent)val.onClick).Invoke();
					Log.LogInfo((object)("Live inspect test invoked host button: " + ((Object)((Component)val).gameObject).name));
					break;
				}
			}
		}
		ScreenCapture.CaptureScreenshot(Path.Combine(Paths.BepInExRootPath, "more-knives-live-after-host.png"), 1);
		yield return (object)new WaitForSecondsRealtime(2f);
		InputField[] array2 = Resources.FindObjectsOfTypeAll<InputField>();
		foreach (InputField val2 in array2)
		{
			if (Object.op_Implicit((Object)(object)val2))
			{
				scene = ((Component)val2).gameObject.scene;
				if (((Scene)(ref scene)).IsValid() && ((Component)val2).gameObject.activeInHierarchy)
				{
					val2.text = "MoreKnivesRigTest";
					break;
				}
			}
		}
		array = Resources.FindObjectsOfTypeAll<Button>();
		foreach (Button val3 in array)
		{
			if (Object.op_Implicit((Object)(object)val3))
			{
				scene = ((Component)val3).gameObject.scene;
				if (((Scene)(ref scene)).IsValid() && ((Component)val3).gameObject.activeInHierarchy && ((Object)((Component)val3).gameObject).name.IndexOf("Create", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					((UnityEvent)val3.onClick).Invoke();
					Log.LogInfo((object)("Live inspect test invoked create button: " + ((Object)((Component)val3).gameObject).name));
					break;
				}
			}
		}
		float waitStart = Time.unscaledTime;
		while (!Object.op_Implicit((Object)(object)Player.LocalPlayer) && Time.unscaledTime - waitStart < 40f)
		{
			yield return (object)new WaitForSecondsRealtime(1f);
		}
		string output = Path.Combine(Paths.BepInExRootPath, "more-knives-liveinspect.txt");
		StringBuilder report = new StringBuilder();
		report.AppendLine("How to Fish - More Knives live inspect test");
		report.AppendLine("UTC: " + DateTime.UtcNow.ToString("O"));
		Player player = Player.LocalPlayer;
		if (Object.op_Implicit((Object)(object)player) && Object.op_Implicit((Object)(object)player.Inventory))
		{
			for (int slot = 0; slot < 9; slot++)
			{
				if (Object.op_Implicit((Object)(object)player.ToolMovement.CurrentTool))
				{
					break;
				}
				player.Inventory.LocalTrySelectSlot(slot);
				yield return (object)new WaitForSecondsRealtime(1f);
			}
		}
		Tool tool = ((Object.op_Implicit((Object)(object)player) && Object.op_Implicit((Object)(object)player.ToolMovement)) ? player.ToolMovement.CurrentTool : null);
		report.AppendLine("Local player: " + (Object.op_Implicit((Object)(object)player) ? "yes" : "no"));
		report.AppendLine("Held tool: " + (Object.op_Implicit((Object)(object)tool) ? ((Object)tool).name : "<none>"));
		if (!Object.op_Implicit((Object)(object)tool))
		{
			if (Object.op_Implicit((Object)(object)player) && Object.op_Implicit((Object)(object)player.Inventory))
			{
				foreach (KeyValuePair<byte, Item> item in player.Inventory._items)
				{
					report.AppendLine("Inventory slot " + item.Key + ": " + (Object.op_Implicit((Object)(object)item.Value) ? ((Object)item.Value).name : "<empty>"));
				}
			}
			File.WriteAllText(output, report.AppendLine("RESULT: FAIL").ToString());
			Application.Quit(1);
			yield break;
		}
		KnifeDefinition definition = KnifeCatalog.Definitions.First((KnifeDefinition candidate) => candidate.Shape == KnifeShape.Butterfly);
		KnifeVisualController controller = KnifeVisualController.Ensure((Item)(object)tool, definition);
		int audioBefore = KnifeVisualController.InspectAudioDispatchCount;
		KnifeVisualController.SetFingerAccentsForDevelopmentTest(enabled: true);
		ReflectionUtil.Invoke(tool, "PlayInspectAnim", true);
		yield return (object)new WaitForSecondsRealtime(0.8f);
		ScreenCapture.CaptureScreenshot(Path.Combine(Paths.BepInExRootPath, "more-knives-liveinspect-accent-on-mid.png"), 1);
		yield return (object)new WaitForSecondsRealtime(1.25f);
		ScreenCapture.CaptureScreenshot(Path.Combine(Paths.BepInExRootPath, "more-knives-liveinspect-accent-on-late.png"), 1);
		yield return (object)new WaitForSecondsRealtime(2.6f);
		KnifeVisualController.SetFingerAccentsForDevelopmentTest(enabled: false);
		ReflectionUtil.Invoke(tool, "PlayInspectAnim", true);
		yield return (object)new WaitForSecondsRealtime(0.8f);
		ScreenCapture.CaptureScreenshot(Path.Combine(Paths.BepInExRootPath, "more-knives-liveinspect-accent-off-mid.png"), 1);
		yield return (object)new WaitForSecondsRealtime(1.25f);
		ScreenCapture.CaptureScreenshot(Path.Combine(Paths.BepInExRootPath, "more-knives-liveinspect-accent-off-late.png"), 1);
		yield return (object)new WaitForSecondsRealtime(2.6f);
		KnifeVisualController.SetFingerAccentsForDevelopmentTest(enabled: true);
		report.AppendLine("Butterfly groups: " + (controller.ButterflyGroupsReady ? "PASS" : "FAIL"));
		report.AppendLine("Vanilla renderers visible: " + controller.VisibleVanillaRendererCount);
		report.AppendLine("Native inspect audio dispatches: " + (KnifeVisualController.InspectAudioDispatchCount - audioBefore));
		report.AppendLine("Finger-accent A/B: ON captured, OFF captured");
		bool flag = controller.ButterflyGroupsReady && controller.VisibleVanillaRendererCount == 0 && KnifeVisualController.InspectAudioDispatchCount > audioBefore;
		report.AppendLine("RESULT: " + (flag ? "PASS" : "FAIL"));
		File.WriteAllText(output, report.ToString());
		Application.Quit((!flag) ? 1 : 0);
	}
}

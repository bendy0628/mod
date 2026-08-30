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
		Log = base.Logger;
		try
		{
			KnifeAssets.WarmUp();
			KnifeSelectionMenu.Create();
			_harmony = new Harmony("local.howtofish.moreknives");
			_harmony.PatchAll(typeof(MoreKnivesPlugin).Assembly);
			base.Logger.LogInfo("Loaded " + KnifeCatalog.Definitions.Count + " knife entries (" + KnifeCatalog.Definitions.Count((KnifeDefinition definition) => !definition.UsesVanillaModel) + " custom, original M9 preserved); every knife costs $" + 45 + ".");
			if (Environment.GetCommandLineArgs().Any((string argument) => argument == "-moreknives-selftest"))
			{
				StartCoroutine(RunSelfTest());
			}
			else if (Environment.GetCommandLineArgs().Any((string argument) => argument == "-moreknives-uiscreenshot"))
			{
				StartCoroutine(RunUiScreenshotTest());
			}
			else if (Environment.GetCommandLineArgs().Any((string argument) => argument == "-moreknives-liveinspecttest"))
			{
				StartCoroutine(RunLiveInspectTest());
			}
		}
		catch (Exception ex)
		{
			base.Logger.LogError("More Knives failed to initialize: " + ex);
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
		yield return new WaitForSecondsRealtime(3f);
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("How to Fish - More Knives self-test");
		stringBuilder.AppendLine("UTC: " + DateTime.UtcNow.ToString("O"));
		stringBuilder.AppendLine("Game: " + Application.version);
		stringBuilder.AppendLine("Unity: " + Application.unityVersion);
		stringBuilder.AppendLine("Plugin: 0.1.10");
		bool flag = true;
		Item item2 = Resources.LoadAll<Item>("Items").FirstOrDefault((Item item) => (bool)item && item.ID == 63);
		stringBuilder.AppendLine("Vanilla knife found: " + (item2 ? "yes" : "no"));
		flag &= (bool)item2;
		if ((bool)item2)
		{
			stringBuilder.AppendLine("Vanilla knife cost: $" + item2.Cost);
			flag &= item2.Cost == 45;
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
			int num3 = (knifeAssetSet.InventoryMesh ? knifeAssetSet.InventoryMesh.vertexCount : 0);
			bool flag2 = definition.Price == 45 && num3 > 0;
			flag = flag && flag2;
			stringBuilder.AppendLine(string.Format("{0}: purchase={1} skin={2} price=${3} vertices={4} {5}", definition.DisplayName, definition.PurchaseId, definition.VariantCode, definition.Price, num3, flag2 ? "PASS" : "FAIL"));
		}
		if ((bool)item2)
		{
			Item item3 = null;
			try
			{
				item3 = UnityEngine.Object.Instantiate(item2);
				int num4 = 0;
				int num5 = 0;
				int num6 = 0;
				bool flag3 = false;
				int num7 = item3.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true).Count((SkinnedMeshRenderer renderer) => (bool)renderer && renderer.enabled && (renderer.gameObject.name == "Knife" || ((bool)renderer.sharedMesh && renderer.sharedMesh.name.StartsWith("Knife"))));
				stringBuilder.AppendLine("Original M9 renderer visible before custom selection: " + num7);
				flag = flag && num7 > 0;
				foreach (KnifeDefinition definition2 in KnifeCatalog.Definitions)
				{
					if (definition2.UsesVanillaModel)
					{
						continue;
					}
					KnifeAssetSet knifeAssetSet2 = KnifeAssets.Get(definition2);
					KnifeVisualController knifeVisualController = KnifeVisualController.Ensure(item3, definition2);
					knifeVisualController.EnforceVisualState();
					bool flag4 = knifeVisualController.Definition == definition2 && item3.GetComponentsInChildren<MeshFilter>(includeInactive: true).Any((MeshFilter filter) => (bool)filter && (bool)filter.sharedMesh && (filter.sharedMesh.name.StartsWith("MoreKnives") || filter.sharedMesh.name.StartsWith("Butterfly V4")));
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
						int num8 = knifeAssetSet2.Parts.Sum((KnifePart part) => part.Mesh ? part.Mesh.vertexCount : 0);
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
				if ((bool)item3)
				{
					Collider pickupCol = ReflectionUtil.Get<Collider>(item3, "_pickUpCollider");
					Collider[] cols = ReflectionUtil.Get<Collider[]>(item3, "_worldColliders");
					ItemManager.Remove(item3, pickupCol, cols);
					UnityEngine.Object.Destroy(item3.gameObject);
				}
			}
		}
		stringBuilder.AppendLine("RESULT: " + (flag ? "PASS" : "FAIL"));
		string text = Path.Combine(Paths.BepInExRootPath, "more-knives-selftest.txt");
		File.WriteAllText(text, stringBuilder.ToString());
		base.Logger.LogInfo("More Knives self-test " + (flag ? "passed" : "failed") + ": " + text);
		Application.Quit((!flag) ? 1 : 0);
	}

	private IEnumerator RunUiScreenshotTest()
	{
		yield return new WaitForSecondsRealtime(3f);
		KnifeSelectionMenu.OpenPreviewForTest();
		yield return new WaitForSecondsRealtime(2f);
		string text = Path.Combine(Paths.BepInExRootPath, "more-knives-ui.png");
		ScreenCapture.CaptureScreenshot(text, 1);
		base.Logger.LogInfo("Captured More Knives UI preview: " + text);
		yield return new WaitForSecondsRealtime(2f);
		KnifeSelectionMenu.Close();
		Application.Quit(0);
	}

	private IEnumerator RunLiveInspectTest()
	{
		yield return new WaitForSecondsRealtime(5f);
		Button[] array = Resources.FindObjectsOfTypeAll<Button>();
		foreach (Button button in array)
		{
			if ((bool)button && button.gameObject.scene.IsValid() && button.gameObject.activeInHierarchy && button.gameObject.name.IndexOf("Host", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				button.onClick.Invoke();
				Log.LogInfo("Live inspect test invoked host button: " + button.gameObject.name);
				break;
			}
		}
		ScreenCapture.CaptureScreenshot(Path.Combine(Paths.BepInExRootPath, "more-knives-live-after-host.png"), 1);
		yield return new WaitForSecondsRealtime(2f);
		InputField[] array2 = Resources.FindObjectsOfTypeAll<InputField>();
		foreach (InputField inputField in array2)
		{
			if ((bool)inputField && inputField.gameObject.scene.IsValid() && inputField.gameObject.activeInHierarchy)
			{
				inputField.text = "MoreKnivesRigTest";
				break;
			}
		}
		array = Resources.FindObjectsOfTypeAll<Button>();
		foreach (Button button2 in array)
		{
			if ((bool)button2 && button2.gameObject.scene.IsValid() && button2.gameObject.activeInHierarchy && button2.gameObject.name.IndexOf("Create", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				button2.onClick.Invoke();
				Log.LogInfo("Live inspect test invoked create button: " + button2.gameObject.name);
				break;
			}
		}
		float waitStart = Time.unscaledTime;
		while (!Player.LocalPlayer && Time.unscaledTime - waitStart < 40f)
		{
			yield return new WaitForSecondsRealtime(1f);
		}
		string output = Path.Combine(Paths.BepInExRootPath, "more-knives-liveinspect.txt");
		StringBuilder report = new StringBuilder();
		report.AppendLine("How to Fish - More Knives live inspect test");
		report.AppendLine("UTC: " + DateTime.UtcNow.ToString("O"));
		Player player = Player.LocalPlayer;
		if ((bool)player && (bool)player.Inventory)
		{
			for (int slot = 0; slot < 9; slot++)
			{
				if ((bool)player.ToolMovement.CurrentTool)
				{
					break;
				}
				player.Inventory.LocalTrySelectSlot(slot);
				yield return new WaitForSecondsRealtime(1f);
			}
		}
		Tool tool = (((bool)player && (bool)player.ToolMovement) ? player.ToolMovement.CurrentTool : null);
		report.AppendLine("Local player: " + (player ? "yes" : "no"));
		report.AppendLine("Held tool: " + (tool ? tool.name : "<none>"));
		if (!tool)
		{
			if ((bool)player && (bool)player.Inventory)
			{
				foreach (KeyValuePair<byte, Item> item in player.Inventory._items)
				{
					report.AppendLine("Inventory slot " + item.Key + ": " + (item.Value ? item.Value.name : "<empty>"));
				}
			}
			File.WriteAllText(output, report.AppendLine("RESULT: FAIL").ToString());
			Application.Quit(1);
			yield break;
		}
		KnifeDefinition definition = KnifeCatalog.Definitions.First((KnifeDefinition candidate) => candidate.Shape == KnifeShape.Butterfly);
		KnifeVisualController controller = KnifeVisualController.Ensure(tool, definition);
		int audioBefore = KnifeVisualController.InspectAudioDispatchCount;
		KnifeVisualController.SetFingerAccentsForDevelopmentTest(enabled: true);
		ReflectionUtil.Invoke(tool, "PlayInspectAnim", true);
		yield return new WaitForSecondsRealtime(0.8f);
		ScreenCapture.CaptureScreenshot(Path.Combine(Paths.BepInExRootPath, "more-knives-liveinspect-accent-on-mid.png"), 1);
		yield return new WaitForSecondsRealtime(1.25f);
		ScreenCapture.CaptureScreenshot(Path.Combine(Paths.BepInExRootPath, "more-knives-liveinspect-accent-on-late.png"), 1);
		yield return new WaitForSecondsRealtime(2.6f);
		KnifeVisualController.SetFingerAccentsForDevelopmentTest(enabled: false);
		ReflectionUtil.Invoke(tool, "PlayInspectAnim", true);
		yield return new WaitForSecondsRealtime(0.8f);
		ScreenCapture.CaptureScreenshot(Path.Combine(Paths.BepInExRootPath, "more-knives-liveinspect-accent-off-mid.png"), 1);
		yield return new WaitForSecondsRealtime(1.25f);
		ScreenCapture.CaptureScreenshot(Path.Combine(Paths.BepInExRootPath, "more-knives-liveinspect-accent-off-late.png"), 1);
		yield return new WaitForSecondsRealtime(2.6f);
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

using System;
using HarmonyLib;

namespace HowToFish.MoreKnives;

[HarmonyPatch(typeof(Tool), "PlayInspectAnim")]
internal static class ToolInspectPatch
{
	private static bool Prefix(Tool __instance, bool __0)
	{
		if (!__instance.Holder || !KnifeCatalog.TryGetByVariantCode(__instance.CurSkin, out var definition))
		{
			return true;
		}
		if (__0 && (bool)Server.Instance)
		{
			Server.Instance.InspectTool(__instance);
		}
		if (!__instance.Holder.Owner.IsLocalClient || __0)
		{
			try
			{
				AudioSequenceManager.PlayPlayerSequence(ReflectionUtil.Get<AudioSequence>(__instance, "_inspectAudioSeq"), __instance.Holder, __instance.gameObject);
				KnifeVisualController.NotifyNativeInspectAudioDispatched();
			}
			catch (Exception ex)
			{
				MoreKnivesPlugin.Log.LogWarning("Could not dispatch native inspect audio: " + ex.Message);
			}
			KnifeVisualController.Ensure(__instance, definition).PlayInspect();
		}
		return false;
	}
}

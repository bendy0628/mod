using System;
using FishNet.Object;
using HarmonyLib;
using UnityEngine;

namespace HowToFish.MoreKnives;

[HarmonyPatch(typeof(Tool), "PlayInspectAnim")]
internal static class ToolInspectPatch
{
	private static bool Prefix(Tool __instance, bool __0)
	{
		if (!Object.op_Implicit((Object)(object)((Item)__instance).Holder) || !KnifeCatalog.TryGetByVariantCode(((Item)__instance).CurSkin, out var definition))
		{
			return true;
		}
		if (__0 && Object.op_Implicit((Object)(object)Server.Instance))
		{
			Server.Instance.InspectTool(__instance);
		}
		if (!((NetworkBehaviour)((Item)__instance).Holder).Owner.IsLocalClient || __0)
		{
			try
			{
				AudioSequenceManager.PlayPlayerSequence(ReflectionUtil.Get<AudioSequence>(__instance, "_inspectAudioSeq"), ((Item)__instance).Holder, ((Component)__instance).gameObject);
				KnifeVisualController.NotifyNativeInspectAudioDispatched();
			}
			catch (Exception ex)
			{
				MoreKnivesPlugin.Log.LogWarning((object)("Could not dispatch native inspect audio: " + ex.Message));
			}
			KnifeVisualController.Ensure((Item)(object)__instance, definition).PlayInspect();
		}
		return false;
	}
}

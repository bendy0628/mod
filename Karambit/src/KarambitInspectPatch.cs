using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HowToFish.Karambit
{
    /// <summary>
    /// Keeps Tool.PlayInspectAnim's server RPC and audio/event path intact,
    /// then stops only the local Karambit's native M9 visual Animation before
    /// starting the controller. Other tools and remote observers are not
    /// intercepted.
    /// </summary>
    [HarmonyPatch(typeof(Tool), "PlayInspectAnim")]
    internal static class KarambitNativeInspectPatch
    {
        private static void Postfix(Tool __instance, bool input)
        {
            KarambitVisualProvider.KarambitVisualInstance instance;
            if (!TryGetLocalKarambit(__instance, out instance)) return;
            if (!instance.IsControllerReady) return;

            // An ObserverPlayInspectAnim(false) can arrive at the local client
            // after the owner's input. Stop its visual clip too, but only the
            // input=true path starts/restarts the local presentation timeline.
            if (!KarambitNativeAnimation.Stop(__instance)) return;
            if (input)
            {
                instance.StartInspect();
                Log("[KARAMBIT] native M9 visual Inspect suppressed for Karambit.");
            }
        }

        private static bool TryGetLocalKarambit(Tool tool, out KarambitVisualProvider.KarambitVisualInstance instance)
        {
            instance = null;
            if (!KarambitInspectController.IsLocalKarambit(tool)) return false;
            return KarambitVisualProvider.TryGet(tool, out instance) && instance != null;
        }

        private static void Log(string message)
        {
            if (KarambitPlugin.Log != null) KarambitPlugin.Log.LogInfo(message);
        }
    }

    /// <summary>
    /// Native Idle is also stopped for the local Karambit so it cannot become
    /// a second writer after pickup/equip. The original method still handles
    /// all normal game state, audio, and transitions.
    /// </summary>
    [HarmonyPatch(typeof(Tool), "PlayIdleAnim")]
    internal static class KarambitNativeIdlePatch
    {
        private static void Postfix(Tool __instance)
        {
            KarambitVisualProvider.KarambitVisualInstance instance;
            if (!KarambitInspectController.IsLocalKarambit(__instance) ||
                !KarambitVisualProvider.TryGet(__instance, out instance) || instance == null || !instance.IsControllerReady)
                return;

            if (!KarambitNativeAnimation.Stop(__instance)) return;
            instance.ApplyIdle();
        }
    }

    internal static class KarambitNativeAnimation
    {
        private static readonly FieldInfo AnimationField =
            typeof(Tool).GetField("_anim", BindingFlags.Instance | BindingFlags.NonPublic);
        private static bool _reflectionWarningLogged;

        internal static bool Stop(Tool tool)
        {
            if (!tool) return false;
            if (AnimationField == null)
            {
                WarnReflection("Tool._anim field was not found.");
                return false;
            }
            try
            {
                Animation animation = AnimationField.GetValue(tool) as Animation;
                if (!animation) return false;
                animation.Stop();
                return true;
            }
            catch (Exception exception)
            {
                WarnReflection("Could not stop native visual Animation: " + exception.Message);
                return false;
            }
        }

        private static void WarnReflection(string message)
        {
            if (_reflectionWarningLogged) return;
            _reflectionWarningLogged = true;
            if (KarambitPlugin.Log != null) KarambitPlugin.Log.LogWarning("[KARAMBIT] " + message);
        }
    }
}

using System;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HowToFish.KnifeFramework
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class KnifeFrameworkPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "local.howtofish.knifeframework";
        public const string PluginName = "How to Fish - Knife Framework";
        public const string PluginVersion = KnifeFrameworkApi.Version;
        internal static ManualLogSource Log;
        internal static KnifeSelector Selector;
        private Harmony _harmony;

        private void Awake()
        {
            Log = Logger;
            try
            {
                _harmony = new Harmony(PluginGuid);
                _harmony.PatchAll(typeof(KnifeFrameworkPlugin).Assembly);
                Selector = gameObject.AddComponent<KnifeSelector>();
                SceneManager.activeSceneChanged += OnSceneChanged;
                Log.LogInfo("KnifeFramework " + PluginVersion + " initialized successfully; Harmony patches active.");
            }
            catch (Exception exception)
            {
                SceneManager.activeSceneChanged -= OnSceneChanged;
                PurchaseBridge.Clear();
                if (Selector != null) Destroy(Selector);
                Selector = null;
                if (_harmony != null) _harmony.UnpatchSelf();
                Logger.LogError("KnifeFramework initialization failed; framework patches and state were cleaned up: " + exception);
            }
        }

        private void OnDestroy()
        {
            SceneManager.activeSceneChanged -= OnSceneChanged;
            PurchaseBridge.Clear();
            if (_harmony != null) _harmony.UnpatchSelf();
        }
        private static void OnSceneChanged(Scene oldScene, Scene newScene) { if (Selector != null) Selector.Close(); PurchaseBridge.Clear(); }
    }
}

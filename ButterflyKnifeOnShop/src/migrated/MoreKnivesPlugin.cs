using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using HowToFish.KnifeFramework;
using UnityEngine;

namespace HowToFish.MoreKnives
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency(KnifeFrameworkPlugin.PluginGuid, BepInDependency.DependencyFlags.HardDependency)]
    public sealed class MoreKnivesPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "local.howtofish.moreknives";
        public const string PluginName = "How to Fish - More Knives";
        public const string PluginVersion = "0.3.0";
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> InspectMechanicsDiagnostics;
        private Harmony _harmony;
        private bool _registered;

        private void Awake()
        {
            Log = Logger;
            try
            {
                InspectMechanicsDiagnostics = Config.Bind("Developer", "LogInspectMechanics", false, "Log one Butterfly mechanical-pose sample per Inspect.");
                if (KnifeFrameworkApi.Version != "0.1.0") throw new InvalidOperationException("KnifeFramework 0.1.0 is required; found " + KnifeFrameworkApi.Version + ".");
                KnifeAssets.WarmUp(ButterflyContent.Definition);
                KnifeRegistrationResult result = KnifeRegistry.Shared.Register(new KnifeRegistration
                {
                    ContentId = new KnifeContentId(PluginGuid, "butterfly"),
                    DisplayName = ButterflyContent.Definition.DisplayName,
                    Description = "Butterfly Knife",
                    PurchaseProxyId = ButterflyContent.PurchaseProxyId,
                    SkinCode = ButterflyContent.SkinCode,
                    Price = ButterflyContent.Price,
                    SortOrder = 10,
                    GripPose = new KnifeGripPose(ButterflyContent.AcceptedGripPosition, Quaternion.identity, 1f),
                    StaticThumbnail = EmbeddedKnifeMesh.LoadButterflyIcon(),
                    InventoryPresentation = new KnifeInventoryPresentation
                    {
                        Mesh = KnifeAssets.Get(ButterflyContent.Definition).InventoryMesh,
                        Material = KnifeAssets.Get(ButterflyContent.Definition).BladeMaterial,
                        MeshScale = 0.58f
                    },
                    VisualProvider = new ButterflyVisualProvider()
                });
                if (!result.Succeeded) throw new InvalidOperationException("KnifeFramework registration rejected: " + result);
                _registered = true;
                _harmony = new Harmony(PluginGuid);
                _harmony.PatchAll(typeof(MoreKnivesPlugin).Assembly);
                Logger.LogInfo("Butterfly Knife registered with KnifeFramework as local.howtofish.moreknives/butterfly (proxy 206, skin 134).");
            }
            catch (Exception exception)
            {
                if (_harmony != null) _harmony.UnpatchSelf();
                if (_registered) KnifeRegistry.Shared.Unregister(new KnifeContentId(PluginGuid, "butterfly"));
                _registered = false;
                Logger.LogError("Butterfly content initialization failed cleanly: " + exception);
            }
        }

        private void OnDestroy()
        {
            if (_harmony != null) _harmony.UnpatchSelf();
            if (_registered) KnifeRegistry.Shared.Unregister(new KnifeContentId(PluginGuid, "butterfly"));
            ButterflyVisualProvider.ClearInstances();
        }
    }
}

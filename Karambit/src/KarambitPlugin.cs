using System;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using HowToFish.KnifeFramework;
using UnityEngine;

namespace HowToFish.Karambit
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency("local.howtofish.knifeframework", BepInDependency.DependencyFlags.HardDependency)]
    public sealed class KarambitPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = KarambitContent.OwnerGuid;
        public const string PluginName = "How to Fish - Karambit";
        public const string PluginVersion = "0.2.0";

        private static readonly KnifeContentId ContentId = new KnifeContentId(KarambitContent.OwnerGuid, KarambitContent.ContentKey);
        internal static ManualLogSource Log;
        private bool _registered;
        private Harmony _harmony;

        private void Awake()
        {
            Log = Logger;
            try
            {
                KarambitGltfAsset.WarmUp();
                KnifeRegistrationResult result = KnifeRegistry.Shared.Register(new KnifeRegistration
                {
                    ContentId = ContentId,
                    DisplayName = KarambitContent.DisplayName,
                    Description = "Karambit | Rubi",
                    PurchaseProxyId = KarambitContent.PurchaseProxyId,
                    SkinCode = KarambitContent.SkinCode,
                    Price = KarambitContent.Price,
                    SortOrder = KarambitContent.SortOrder,
                    GripPose = new KnifeGripPose(KarambitContent.GripPosition, KarambitContent.GripRotation, KarambitContent.GripScale),
                    StaticThumbnail = KarambitThumbnail.Get(),
                    InventoryPresentation = new KnifeInventoryPresentation
                    {
                        Mesh = KarambitGltfAsset.GetInventoryMesh(),
                        Material = KarambitGltfAsset.GetInventoryMaterial(),
                        MeshScale = KarambitContent.InventoryMeshScale
                    },
                    VisualProvider = new KarambitVisualProvider()
                });
                if (!result.Succeeded) throw new InvalidOperationException("KnifeFramework registration rejected: " + result);
                _registered = true;
                _harmony = new Harmony(PluginGuid);
                _harmony.PatchAll(typeof(KarambitPlugin).Assembly);
                Logger.LogInfo("Karambit registered as " + ContentId + " (proxy=" + KarambitContent.PurchaseProxyId + ", skin=" + KarambitContent.SkinCode + ").");
                Logger.LogInfo("Karambit presentation loaded: local custom Idle/Inspect owns Karambit bones; native networking/audio remain active.");
            }
            catch (Exception exception)
            {
                if (_harmony != null) _harmony.UnpatchSelf();
                if (_registered) KnifeRegistry.Shared.Unregister(ContentId);
                _registered = false;
                Logger.LogError("Karambit initialization failed: " + exception);
            }
        }

        private void OnDestroy()
        {
            if (_harmony != null) _harmony.UnpatchSelf();
            if (_registered) KnifeRegistry.Shared.Unregister(ContentId);
            _registered = false;
            Log = null;
        }
    }
}

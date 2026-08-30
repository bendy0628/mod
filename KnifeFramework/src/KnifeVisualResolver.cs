using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace HowToFish.KnifeFramework
{
    /// <summary>Internal per-item presentation resolver. It only creates client-side visual children and never replaces the native network item.</summary>
    internal sealed class KnifeVisualResolver : MonoBehaviour
    {
        private Transform _attachmentRoot;
        private Transform _gripPose;
        private Transform _inspectRoot;
        private Transform _nativeKnifeAnimated;
        private Transform _nativeKnifeBone;
        private Renderer[] _nativeRenderers;
        private bool[] _nativeRendererStates;
        private IKnifeVisualInstance _instance;
        private GameObject _instanceRoot;
        private byte _resolvedSkin;
        private long _resolvedRevision = -1;

        internal static void ApplyOrFallback(Item item)
        {
            if (!item || item.ID != KnifeFrameworkApi.VanillaKnifeItemId) return;
            KnifeVisualResolver resolver = item.GetComponent<KnifeVisualResolver>();
            if (!resolver) resolver = item.gameObject.AddComponent<KnifeVisualResolver>();
            resolver.Resolve();
        }
        internal static void Notify(Item item, KnifeLifecycleEvent lifecycleEvent)
        {
            KnifeVisualResolver resolver = item ? item.GetComponent<KnifeVisualResolver>() : null;
            if (resolver != null) resolver.Notify(lifecycleEvent);
        }
        private void Update()
        {
            Item item = GetComponent<Item>();
            if (!item || item.ID != KnifeFrameworkApi.VanillaKnifeItemId) { Clear(); return; }
            Transform animated = FindNativeKnifeAnimated(transform);
            Transform knifeBone = FindNativeKnifeBone(animated);
            if (_instance != null && (_nativeKnifeAnimated != animated || _nativeKnifeBone != knifeBone)) { Resolve(); return; }
            if (_resolvedSkin != item.CurSkin || _resolvedRevision != KnifeRegistry.Shared.Revision) Resolve();
        }
        private void OnDisable() { Notify(KnifeLifecycleEvent.Disabled); Clear(); }
        private void OnDestroy() { Clear(); }

        private void Resolve()
        {
            Item item = GetComponent<Item>();
            if (!item || item.ID != KnifeFrameworkApi.VanillaKnifeItemId) { Clear(); return; }
            _resolvedSkin = item.CurSkin; _resolvedRevision = KnifeRegistry.Shared.Revision;
            KnifeRegistrationSnapshot registration;
            if (item.CurSkin == 0 || !KnifeRegistry.Shared.TryGetBySkinCode(item.CurSkin, out registration))
            {
                if (item.CurSkin != 0) KnifeFrameworkPlugin.Log.LogWarning("Knife skin transport " + item.CurSkin + " is unresolved; using native M9 fallback.");
                Clear(); return;
            }
            Apply(registration, item);
        }
        private void Apply(KnifeRegistrationSnapshot registration, Item item)
        {
            Clear(); // Dispose old content before any replacement, and restore native geometry during construction.
            try
            {
                Transform animated = FindNativeKnifeAnimated(transform);
                Transform knifeBone = FindNativeKnifeBone(animated);
                if (!knifeBone) { KnifeFrameworkPlugin.Log.LogWarning("Knife visual attachment point is not available yet; retaining native M9."); return; }
                CacheNativeRenderers(animated, knifeBone);
                _attachmentRoot = NewChild("KnifeFrameworkAttachmentRoot", knifeBone);
                _gripPose = NewChild("GripPose", _attachmentRoot);
                _inspectRoot = NewChild("InspectRoot", _gripPose);
                _gripPose.localPosition = registration.GripPose.LocalPosition;
                _gripPose.localRotation = registration.GripPose.LocalRotation;
                _gripPose.localScale = Vector3.one * registration.GripPose.UniformScale;
                KnifeVisualContext context = new KnifeVisualContext(item, KnifePresentationKind.FirstPersonHeld, _inspectRoot, registration.ContentId, registration.DisplayName, registration.GripPose);
                IKnifeVisualInstance instance = registration.VisualProvider.Create(context);
                GameObject root = VisualRootContract.ReadOnceAndValidate(instance, _inspectRoot); // Root is read exactly once and must remain stable for the instance lifetime.
                if (root == null) { if (instance != null) instance.Dispose(); throw new InvalidOperationException("Visual provider must return one stable Root created directly beneath PresentationRoot."); }
                _instance = instance; _instanceRoot = root;
                int disabled = NativeKnifeRendererSuppression.Suppress(_nativeRenderers); // Native geometry is suppressed only after a complete provider result exists.
                if (_nativeRenderers.Length == 0)
                    KnifeFrameworkPlugin.Log.LogWarning("Native knife renderer suppression found=0 while a custom FirstPersonHeld visual is active.");
                else
                    KnifeFrameworkPlugin.Log.LogInfo("Native knife renderer suppression: found=" + _nativeRenderers.Length + " disabled=" + disabled);
            }
            catch (Exception exception)
            {
                KnifeFrameworkPlugin.Log.LogError("Knife visual provider failed for " + registration.ContentId + ": " + exception);
                Clear();
            }
        }
        private void Notify(KnifeLifecycleEvent lifecycleEvent)
        {
            if (_inspectRoot && (lifecycleEvent == KnifeLifecycleEvent.AttackStarted || lifecycleEvent == KnifeLifecycleEvent.Dropped || lifecycleEvent == KnifeLifecycleEvent.Disabled || lifecycleEvent == KnifeLifecycleEvent.IdentityChanged))
            { _inspectRoot.localPosition = Vector3.zero; _inspectRoot.localRotation = Quaternion.identity; _inspectRoot.localScale = Vector3.one; }
            if (_instance == null) return;
            try { _instance.OnLifecycleEvent(lifecycleEvent); }
            catch (Exception exception) { KnifeFrameworkPlugin.Log.LogError("Knife visual lifecycle callback failed: " + exception); Clear(); }
        }
        private void Clear()
        {
            IKnifeVisualInstance instance = _instance; _instance = null; _instanceRoot = null;
            if (instance != null) { try { instance.Dispose(); } catch (Exception exception) { KnifeFrameworkPlugin.Log.LogError("Knife visual disposal failed: " + exception); } }
            if (_attachmentRoot) Destroy(_attachmentRoot.gameObject);
            _attachmentRoot = null; _gripPose = null; _inspectRoot = null;
            RestoreAndForgetNativeRenderers();
        }
        private void CacheNativeRenderers(Transform animated, Transform knifeBone)
        {
            _nativeKnifeAnimated = animated;
            _nativeKnifeBone = knifeBone;
            List<Renderer> nativeRenderers = new List<Renderer>();
            foreach (SkinnedMeshRenderer renderer in animated.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!renderer) continue;
                string meshName = renderer.sharedMesh ? renderer.sharedMesh.name : string.Empty;
                if (NativeKnifeRendererRules.IsNativeKnifeRenderer(true, true, renderer.gameObject.name, meshName)) nativeRenderers.Add(renderer);
            }
            _nativeRenderers = nativeRenderers.ToArray();
            _nativeRendererStates = new bool[_nativeRenderers.Length];
            for (int i = 0; i < _nativeRenderers.Length; i++) _nativeRendererStates[i] = _nativeRenderers[i] != null && _nativeRenderers[i].enabled;
        }
        private void RestoreAndForgetNativeRenderers()
        {
            NativeKnifeRendererSuppression.Restore(_nativeRenderers, _nativeRendererStates);
            _nativeRenderers = null; _nativeRendererStates = null; _nativeKnifeAnimated = null; _nativeKnifeBone = null;
        }
        private static Transform FindNativeKnifeAnimated(Transform root) { return FindDeep(root, "KnifeAnimated"); }
        private static Transform FindNativeKnifeBone(Transform animated)
        {
            Transform rightIk = animated ? FindDeep(animated, "r_IK") : null;
            return rightIk ? FindDirect(rightIk, "Knife") : null;
        }
        private static Transform NewChild(string name, Transform parent) { GameObject child = new GameObject(name); child.hideFlags = HideFlags.DontSave; child.transform.SetParent(parent, false); return child.transform; }
        private static Transform FindDeep(Transform root, string name) { if (!root) return null; if (root.name == name) return root; foreach (Transform child in root) { Transform found = FindDeep(child, name); if (found) return found; } return null; }
        private static Transform FindDirect(Transform root, string name) { if (!root) return null; foreach (Transform child in root) if (child.name == name) return child; return null; }
    }

    [HarmonyPatch(typeof(Item), "GetName")]
    internal static class ItemNamePatch { private static void Postfix(Item __instance, ref string __result) { KnifeRegistrationSnapshot registration; if (__instance && __instance.ID == KnifeFrameworkApi.VanillaKnifeItemId && KnifeRegistry.Shared.TryGetBySkinCode(__instance.CurSkin, out registration)) __result = registration.DisplayName; } }
    [HarmonyPatch(typeof(Item), "OnStartClient")]
    internal static class ItemStartClientPatch { private static void Postfix(Item __instance) { KnifeVisualResolver.ApplyOrFallback(__instance); } }
    [HarmonyPatch(typeof(Item), "OnCurSkinChange")]
    internal static class ItemSkinPatch { private static void Postfix(Item __instance) { KnifeVisualResolver.Notify(__instance, KnifeLifecycleEvent.IdentityChanged); KnifeVisualResolver.ApplyOrFallback(__instance); } }
    [HarmonyPatch(typeof(Tool), "LoadFromSave")]
    internal static class ToolLoadPatch { private static void Postfix(Tool __instance) { KnifeVisualResolver.ApplyOrFallback(__instance); } }
    [HarmonyPatch(typeof(Tool), "OnPickUp")]
    internal static class ToolPickupPatch { private static void Postfix(Tool __instance) { KnifeVisualResolver.ApplyOrFallback(__instance); KnifeVisualResolver.Notify(__instance, KnifeLifecycleEvent.PickedUp); } }
    [HarmonyPatch(typeof(Melee), "StartAttacking")]
    internal static class MeleeAttackPatch { private static void Prefix(Melee __instance) { KnifeVisualResolver.Notify(__instance, KnifeLifecycleEvent.AttackStarted); } }
    [HarmonyPatch(typeof(Tool), "OnDrop")]
    internal static class ToolDropPatch { private static void Postfix(Tool __instance) { KnifeVisualResolver.Notify(__instance, KnifeLifecycleEvent.Dropped); } }
}

using System;
using System.Collections.Generic;
using HowToFish.KnifeFramework;
using UnityEngine;

namespace HowToFish.MoreKnives
{
    internal sealed class ButterflyVisualProvider : IKnifeVisualProvider
    {
        private static readonly Dictionary<Item, ButterflyVisualInstance> Instances = new Dictionary<Item, ButterflyVisualInstance>();

        public IKnifeVisualInstance Create(KnifeVisualContext context)
        {
            if (context == null) throw new ArgumentNullException("context");
            if (context.PresentationKind != KnifePresentationKind.FirstPersonHeld)
                throw new NotSupportedException("Butterfly presentation is verified only for FirstPersonHeld.");
            GameObject root = KnifeAssets.CreateWorldModel(ButterflyContent.Definition, context.PresentationRoot, string.Empty);
            root.name = "ButterflyRoot";
            // CreateWorldModel applies a preview socket offset; Framework's InspectRoot is the attached-runtime path, which the golden rig resets to identity.
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.Euler(ButterflyContent.CanonicalBasisEuler);
            root.transform.localScale = Vector3.one * ButterflyContent.IntendedModelScale;
            ButterflyPresentation presentation = root.AddComponent<ButterflyPresentation>();
            presentation.Initialize(context.Item);
            ButterflyVisualInstance instance = new ButterflyVisualInstance(context.Item, root, presentation);
            Instances[context.Item] = instance;
            return instance;
        }

        internal static bool TryGet(Item item, out ButterflyVisualInstance instance) { return Instances.TryGetValue(item, out instance); }
        internal static void ClearInstances() { Instances.Clear(); }

        internal sealed class ButterflyVisualInstance : IKnifeVisualInstance
        {
            private readonly Item _item;
            private readonly GameObject _root;
            private readonly ButterflyPresentation _presentation;
            internal ButterflyVisualInstance(Item item, GameObject root, ButterflyPresentation presentation) { _item = item; _root = root; _presentation = presentation; }
            public GameObject Root { get { return _root; } }
            public void OnLifecycleEvent(KnifeLifecycleEvent lifecycleEvent)
            {
                if (lifecycleEvent == KnifeLifecycleEvent.AttackStarted || lifecycleEvent == KnifeLifecycleEvent.Dropped || lifecycleEvent == KnifeLifecycleEvent.Disabled || lifecycleEvent == KnifeLifecycleEvent.IdentityChanged)
                    _presentation.CancelInspect();
            }
            internal void PlayInspect() { _presentation.PlayInspect(); }
            public void Dispose()
            {
                Instances.Remove(_item);
                if (_root != null) UnityEngine.Object.Destroy(_root);
            }
        }
    }

    internal sealed class ButterflyPresentation : MonoBehaviour
    {
        private Transform _blade;
        private Transform _safeHandle;
        private Transform _biteHandle;
        private Quaternion _bladeStart;
        private Quaternion _safeStart;
        private Quaternion _biteStart;
        private Coroutine _inspect;
        private Animation _nativeAnimation;
        private float _inspectDuration;
        private bool _inspectDiagnosticLogged;

        internal void Initialize(Item item)
        {
            _blade = Find(transform, "BladePivot");
            _safeHandle = Find(transform, "SafeHandlePivot");
            _biteHandle = Find(transform, "BiteHandlePivot");
            if (_blade == null || _safeHandle == null || _biteHandle == null) throw new InvalidOperationException("Accepted Butterfly mechanical pivot hierarchy was not created.");
            _bladeStart = _blade.localRotation; _safeStart = _safeHandle.localRotation; _biteStart = _biteHandle.localRotation;
            Transform animated = item != null ? Find(item.transform, "KnifeAnimated") : null;
            _nativeAnimation = animated != null ? animated.GetComponent<Animation>() : null;
        }
        internal void PlayInspect()
        {
            CancelInspect();
            _inspectDiagnosticLogged = false;
            _inspectDuration = 4.45f;
            if (_nativeAnimation != null)
            {
                _nativeAnimation.Stop();
                AnimationState nativeInspect = _nativeAnimation["Inspect"];
                if (nativeInspect != null && nativeInspect.length > 0.01f) _inspectDuration = nativeInspect.length;
                _nativeAnimation.Play("Inspect");
            }
            _inspect = StartCoroutine(InspectRoutine());
        }
        internal void CancelInspect()
        {
            if (_inspect != null) StopCoroutine(_inspect);
            _inspect = null;
            if (_blade != null) _blade.localRotation = _bladeStart;
            if (_safeHandle != null) _safeHandle.localRotation = _safeStart;
            if (_biteHandle != null) _biteHandle.localRotation = _biteStart;
            if (_nativeAnimation != null)
            {
                _nativeAnimation.Stop();
                if (_nativeAnimation.GetClip("Idle") != null) _nativeAnimation.Play("Idle");
            }
        }
        private System.Collections.IEnumerator InspectRoutine()
        {
            for (float elapsed = 0f; elapsed < _inspectDuration; elapsed += Time.unscaledDeltaTime)
            {
                float t = elapsed / _inspectDuration;
                float safe; float blade; float safeClearance; float bladeClearance;
                ButterflyInspectMechanics.Evaluate(t, out safe, out blade, out safeClearance, out bladeClearance);
                _blade.localRotation = _bladeStart * ComposeMechanicalRotation(bladeClearance, blade);
                _safeHandle.localRotation = _safeStart * ComposeMechanicalRotation(safeClearance, safe);
                _biteHandle.localRotation = _biteStart;
                LogInspectDiagnosticOnce(t, safe, blade, safeClearance, bladeClearance);
                yield return null;
            }
            CancelInspect();
        }
        // This matches the prior Quaternion.Euler(clearanceX, 0, hingeZ) order: hinge about local Z, then clearance about local X.
        private static Quaternion ComposeMechanicalRotation(float clearance, float signedHinge)
        {
            return Quaternion.AngleAxis(clearance, Vector3.right) * Quaternion.AngleAxis(signedHinge, Vector3.forward);
        }
        private void LogInspectDiagnosticOnce(float normalizedTime, float safe, float blade, float safeClearance, float bladeClearance)
        {
            if (_inspectDiagnosticLogged || MoreKnivesPlugin.InspectMechanicsDiagnostics == null || !MoreKnivesPlugin.InspectMechanicsDiagnostics.Value || normalizedTime < 0.44f) return;
            _inspectDiagnosticLogged = true;
            MoreKnivesPlugin.Log.LogInfo("Butterfly inspect mechanics: t=" + normalizedTime.ToString("F3") +
                " safeHinge=" + safe.ToString("F1") + " bladeHinge=" + blade.ToString("F1") +
                " safeClearance=" + safeClearance.ToString("F1") + " bladeClearance=" + bladeClearance.ToString("F1"));
        }
        private static Transform Find(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform child in root) { Transform found = Find(child, name); if (found != null) return found; }
            return null;
        }
        private void OnDisable() { CancelInspect(); }
    }
}

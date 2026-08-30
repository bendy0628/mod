using System;
using System.Collections.Generic;
using HowToFish.KnifeFramework;
using UnityEngine;

namespace HowToFish.Karambit
{
    internal sealed class KarambitVisualProvider : IKnifeVisualProvider
    {
        private static readonly Dictionary<Item, KarambitVisualInstance> Instances = new Dictionary<Item, KarambitVisualInstance>();

        public IKnifeVisualInstance Create(KnifeVisualContext context)
        {
            if (context == null || context.PresentationKind != KnifePresentationKind.FirstPersonHeld || !context.PresentationRoot)
                throw new InvalidOperationException("Karambit only supplies the Framework FirstPersonHeld presentation.");
            GameObject root = NewChild("KarambitVisualRoot", context.PresentationRoot);
            KarambitGltfAsset.CreateFirstPersonRoot(root.transform);
            KarambitInspectController controller = root.AddComponent<KarambitInspectController>();
            controller.Initialize(context.Item);
            KarambitVisualInstance instance = new KarambitVisualInstance(context.Item, root, controller);
            Instances[context.Item] = instance;
            return instance;
        }

        internal static bool TryGet(Item item, out KarambitVisualInstance instance) { return Instances.TryGetValue(item, out instance); }
        private static GameObject NewChild(string name, Transform parent) { GameObject child = new GameObject(name); child.hideFlags = HideFlags.DontSave; child.transform.SetParent(parent, false); return child; }

        internal sealed class KarambitVisualInstance : IKnifeVisualInstance
        {
            private readonly Item _item;
            private GameObject _root;
            private readonly KarambitInspectController _controller;
            internal KarambitVisualInstance(Item item, GameObject root, KarambitInspectController controller)
            {
                _item = item;
                _root = root;
                _controller = controller;
            }
            public GameObject Root { get { return _root; } }
            internal bool IsControllerReady { get { return _controller != null && _controller.IsInitialized; } }
            internal void StartInspect() { if (IsControllerReady) _controller.StartInspect(); }
            internal void ApplyIdle() { if (IsControllerReady) _controller.ApplyIdle(); }
            public void OnLifecycleEvent(KnifeLifecycleEvent lifecycleEvent)
            {
                if (_controller == null) return;
                switch (lifecycleEvent)
                {
                    case KnifeLifecycleEvent.Equipped:
                    case KnifeLifecycleEvent.PickedUp:
                        if (KarambitInspectController.IsLocalKarambit(_item)) _controller.ApplyIdle();
                        break;
                    case KnifeLifecycleEvent.AttackStarted:
                        if (_controller.IsInspecting || KarambitInspectController.IsLocalKarambit(_item))
                            _controller.CancelAndRestore("attack");
                        break;
                    case KnifeLifecycleEvent.Dropped:
                        if (_controller.IsInspecting || KarambitInspectController.IsLocalKarambit(_item))
                            _controller.CancelAndRestore("drop");
                        break;
                    case KnifeLifecycleEvent.IdentityChanged:
                        if (_controller.IsInspecting || KarambitInspectController.IsLocalKarambit(_item))
                            _controller.CancelAndRestore("identity changed");
                        break;
                    case KnifeLifecycleEvent.Disabled:
                        if (_controller.IsInspecting || KarambitInspectController.IsLocalKarambit(_item))
                            _controller.CancelAndRestore("disabled");
                        break;
                }
            }
            public void Dispose()
            {
                if (_controller != null) _controller.Shutdown();
                Instances.Remove(_item);
                if (_root) UnityEngine.Object.Destroy(_root);
                _root = null;
            }
        }
    }
}

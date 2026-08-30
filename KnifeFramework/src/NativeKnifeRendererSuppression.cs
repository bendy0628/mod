using UnityEngine;

namespace HowToFish.KnifeFramework
{
    /// <summary>Applies and restores the native renderer state transaction without assuming enabled=true on cleanup.</summary>
    internal static class NativeKnifeRendererSuppression
    {
        internal static int Suppress(Renderer[] renderers)
        {
            if (renderers == null) return 0;
            int changed = 0;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer && renderer.enabled) { renderer.enabled = false; changed++; }
            }
            return changed;
        }

        internal static void Restore(Renderer[] renderers, bool[] originalStates)
        {
            if (renderers == null || originalStates == null) return;
            for (int i = 0; i < renderers.Length; i++) if (renderers[i]) renderers[i].enabled = originalStates[i];
        }
    }
}

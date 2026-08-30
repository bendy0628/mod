using System;

namespace HowToFish.KnifeFramework
{
    /// <summary>Content-neutral identification rule for the game's native first-person knife presentation.</summary>
    internal static class NativeKnifeRendererRules
    {
        internal static bool IsNativeKnifeRenderer(bool isUnderKnifeAnimated, bool isSkinnedMeshRenderer, string gameObjectName, string meshName)
        {
            if (!isUnderKnifeAnimated || !isSkinnedMeshRenderer || IsHandOrArm(gameObjectName) || IsHandOrArm(meshName)) return false;
            return string.Equals(gameObjectName, "Knife", StringComparison.Ordinal) ||
                   string.Equals(meshName, "Knife", StringComparison.Ordinal) ||
                   (!string.IsNullOrEmpty(meshName) && meshName.StartsWith("Knife ", StringComparison.Ordinal));
        }

        private static bool IsHandOrArm(string value)
        {
            return !string.IsNullOrEmpty(value) &&
                (value.IndexOf("hand", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 value.IndexOf("arm", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 value.IndexOf("finger", StringComparison.OrdinalIgnoreCase) >= 0);
        }
    }
}

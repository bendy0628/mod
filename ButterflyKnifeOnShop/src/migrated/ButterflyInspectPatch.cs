using HarmonyLib;

namespace HowToFish.MoreKnives
{
    /// <summary>Butterfly-only mechanical flourish; Framework deliberately owns no custom inspect behavior.</summary>
    [HarmonyPatch(typeof(Tool), "PlayInspectAnim")]
    internal static class ButterflyInspectPatch
    {
        private static bool Prefix(Tool __instance, bool __0)
        {
            ButterflyVisualProvider.ButterflyVisualInstance instance;
            if (!ButterflyVisualProvider.TryGet(__instance, out instance)) return true;
            if (__0 && Server.Instance) Server.Instance.InspectTool(__instance);
            // Preserve the accepted owner/observer Inspect gate and RPC path, but do not add client-side Inspect audio.
            if (!__instance.Holder.Owner.IsLocalClient || __0)
            {
                instance.PlayInspect();
            }
            return false;
        }
    }
}

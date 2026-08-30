using HarmonyLib;

namespace HowToFish.MoreKnives;

[HarmonyPatch(typeof(Player), "BlockInputs", MethodType.Getter)]
internal static class PlayerBlockInputsPatch
{
	private static void Postfix(ref bool __result)
	{
		if (KnifeSelectionMenu.IsOpen)
		{
			__result = true;
		}
	}
}

using HarmonyLib;

namespace HowToFish.MoreKnives;

[HarmonyPatch(/*Could not decode attribute arguments.*/)]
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

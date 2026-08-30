using HarmonyLib;

namespace HowToFish.MoreKnives;

[HarmonyPatch(typeof(PauseManager), "PauseInput")]
internal static class PauseInputPatch
{
	private static bool Prefix()
	{
		if (!KnifeSelectionMenu.IsOpen)
		{
			return true;
		}
		KnifeSelectionMenu.Close();
		return false;
	}
}

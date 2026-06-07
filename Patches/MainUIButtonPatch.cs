using HarmonyLib;

namespace RhythmSproutAPClient;

[HarmonyPatch(typeof(MainUIButton))]
public class MainUIButtonPatch
{
    [HarmonyPatch(nameof(MainUIButton.PlaySingleCoroutine))]
    [HarmonyPrefix]
    private static bool PlaySingleCoroutine(MainUIButton __instance, int index)
    {
        return true;
    }
}
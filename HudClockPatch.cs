using HarmonyLib;
using SpaceCraft;

namespace CheatMenu.BuildTest
{
    [HarmonyPatch(typeof(BaseHudHandler), "UpdateHud")]
    public static class HudClockPatch
    {
        [HarmonyPostfix]
        static void Postfix(BaseHudHandler __instance)
        {
            if (__instance.textPositionDecoration == null) return;
            string text = __instance.textPositionDecoration.text;
            if (string.IsNullOrEmpty(text)) return;
            __instance.textPositionDecoration.text = text + "<space=50>" + MiscModule.GetClockString();
        }
    }
}

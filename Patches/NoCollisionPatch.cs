using HarmonyLib;
using SpaceCraft;

namespace CheatMenu.BuildTest
{
    [HarmonyPatch]
    internal static class NoCollisionPatch
    {
        [HarmonyPatch(typeof(GhostPlacementChecker), "GetPositioningStatus")]
        [HarmonyPostfix]
        private static void Postfix_GetPositioningStatus(ref bool __result)
        {
            if (ModFramework.NoCollision) __result = true;
        }
    }
}

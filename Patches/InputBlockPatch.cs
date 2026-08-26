using HarmonyLib;
using SpaceCraft;

namespace CheatMenu.BuildTest
{
    [HarmonyPatch]
    internal static class InputBlockPatch
    {
        [HarmonyPatch(typeof(PlayerInputDispatcher), "Update")]
        [HarmonyPrefix]
        private static bool Prefix_Update()
        {
            return !ModFramework.Visible && !PositionManager.AnyWindowVisible && !ItemInfoWindow.Visible;
        }

        [HarmonyPatch(typeof(PlayerInputDispatcher), "OnActionPerformed")]
        [HarmonyPrefix]
        private static bool Prefix_OnActionPerformed()
        {
            return !ModFramework.Visible && !PositionManager.AnyWindowVisible && !ItemInfoWindow.Visible;
        }
    }
}

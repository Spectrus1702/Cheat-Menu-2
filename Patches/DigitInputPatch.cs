using HarmonyLib;
using UnityEngine;

namespace CheatMenu.BuildTest
{
    [HarmonyPatch]
    internal static class DigitInputPatch
    {
        private static bool MenuOpen => ModFramework.Visible || PositionManager.AnyWindowVisible || ItemInfoWindow.Visible;

        [HarmonyPatch(typeof(Input), "GetKeyDown", typeof(KeyCode))]
        [HarmonyPrefix]
        private static bool Prefix_GetKeyDown(KeyCode key, ref bool __result)
        {
            if (!MenuOpen) return true;
            if (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9) { __result = false; return false; }
            return true;
        }

        [HarmonyPatch(typeof(Input), "GetKeyUp", typeof(KeyCode))]
        [HarmonyPrefix]
        private static bool Prefix_GetKeyUp(KeyCode key, ref bool __result)
        {
            if (!MenuOpen) return true;
            if (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9) { __result = false; return false; }
            return true;
        }

        [HarmonyPatch(typeof(Input), "GetKey", typeof(KeyCode))]
        [HarmonyPrefix]
        private static bool Prefix_GetKey(KeyCode key, ref bool __result)
        {
            if (!MenuOpen) return true;
            if (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9) { __result = false; return false; }
            return true;
        }
    }
}

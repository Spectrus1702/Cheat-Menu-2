using HarmonyLib;
using SpaceCraft;
using UnityEngine;

namespace CheatMenu.BuildTest
{
    [HarmonyPatch]
    public static class InfoWindowHoverPatch
    {
        public static Group CurrentHoveredGroup;

        [HarmonyPostfix]
        [HarmonyPatch(typeof(GroupInfosDisplayer), "Show")]
        static void OnShow(Vector2 pointerPosition, Group group,
            GroupInfosDisplayerBlocksSwitches blocksSwitches,
            WorldObject worldObject, GameObject go)
        {
            CurrentHoveredGroup = group;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(GroupInfosDisplayer), "Hide")]
        static void OnHide()
        {
            CurrentHoveredGroup = null;
        }
    }
}

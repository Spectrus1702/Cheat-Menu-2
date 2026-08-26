using HarmonyLib;
using SpaceCraft;
using UnityEngine;

namespace CheatMenu.BuildTest
{
    internal static class CancelGhostPatch
    {
        public static ConstructibleGhost ActiveGhost;

        [HarmonyPatch(typeof(PlayerBuilder), "InputOnAction")]
        [HarmonyPrefix]
        private static bool Prefix_InputOnAction()
        {
            if (!ActiveGhost) return true;
            var group = SpawnModule.LastSpawnedGroup;
            if (ActiveGhost.Place(null))
            {
                if (group != null)
                {
                    var player = Managers.GetManager<PlayersManager>()?.GetActivePlayerController();
                    if (player != null)
                    {
                        var pf = group.GetAssociatedGameObject();
                        if (pf != null)
                        {
                            var go = UnityEngine.Object.Instantiate(pf);
                            var gh = go.AddComponent<ConstructibleGhost>();
                            gh.InitGhost(group, player.GetComponent<PlayerAimController>(), null, null);
                            ActiveGhost = gh;
                            return false;
                        }
                    }
                    SpawnModule.LastSpawnedGroup = null;
                }
                ActiveGhost = null;
                CursorStateManager.SetLockCursorStatus(true);
            }
            return false;
        }

        [HarmonyPatch(typeof(PlayerBuilder), "InputOnCancelAction")]
        [HarmonyPostfix]
        private static void Postfix_InputOnCancelAction()
        {
            if (!ActiveGhost) return;
            ActiveGhost.DestroyGhost();
            ActiveGhost = null;
            SpawnModule.LastSpawnedGroup = null;
            CursorStateManager.SetLockCursorStatus(true);
        }

        [HarmonyPatch(typeof(PlayerInputDispatcher), "OnRotateObjectDispatcher")]
        [HarmonyPrefix]
        private static bool Prefix_OnRotateObjectDispatcher(PlayerInputDispatcher __instance, Vector2 mouseScroll)
        {
            if (!ActiveGhost) return true;
            if (Mathf.Abs(mouseScroll.y) < 0.01f) return false;
            if (__instance.IsPressingAccessibilityKey())
                ActiveGhost.transform.Rotate(0, 90f * (mouseScroll.y > 0f ? 1f : -1f), 0);
            else
                ActiveGhost.transform.Rotate(0, mouseScroll.y * 0.05f, 0);
            return false;
        }
    }
}

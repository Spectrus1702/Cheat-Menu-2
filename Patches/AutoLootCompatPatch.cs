using HarmonyLib;
using SpaceCraft;
using Unity.Netcode;
using UnityEngine;

namespace CheatMenu.BuildTest
{
    [HarmonyPatch]
    internal static class AutoLootCompatPatch
    {
        [HarmonyPatch(typeof(ActionGrabable), "OnAction")]
        [HarmonyPostfix]
        private static void Postfix_OnAction(ActionGrabable __instance)
        {
            var woa = __instance?.GetComponent<WorldObjectAssociated>();
            if (woa == null) return;
            var wo = woa.GetWorldObject();
            if (wo == null) return;

            bool isInInventory = false;
            foreach (var kvp in InventoriesHandler.Instance.GetAllInventories())
            {
                if (kvp.Value.ContainWorldObject(wo))
                {
                    isInInventory = true;
                    break;
                }
            }
            if (!isInInventory) return;

            int id = wo.GetId();

            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
            {
                WorldObjectsHandler.Instance.DestroyWorldObjectGOOnAllClients(id);
            }

            WorldObjectsHandler.Instance.DestroyWorldObject(id, false);
        }
    }
}

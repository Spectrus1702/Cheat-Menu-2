using System.Collections.Generic;
using HarmonyLib;
using SpaceCraft;
using UnityEngine;

namespace CheatMenu.BuildTest
{
    [HarmonyPatch]
    internal static class AlwaysDeconstructPatch
    {
        [HarmonyPatch(typeof(ActionDeconstructible), "CheckDeconstructOnServer")]
        [HarmonyPrefix]
        private static bool Prefix_Check(ActionDeconstructible __instance, ref DeconstructStatus __result)
        {
            if (ModFramework.AlwaysDeconstruct)
            {
                __result = DeconstructStatus.Ok;
                return false;
            }
            return true;
        }

        [HarmonyPatch(typeof(ActionDeconstructible), "Deconstruct")]
        [HarmonyPrefix]
        private static bool Prefix_Deconstruct(ActionDeconstructible __instance)
        {
            if (!ModFramework.AlwaysDeconstruct) return true;

            var root = __instance.gameObjectRoot;
            if (root == null) return true;
            var invAssoc = root.GetComponent<InventoryAssociated>();
            if (invAssoc == null) return true;

            var handler = InventoriesHandler.Instance;
            var woh = WorldObjectsHandler.Instance;
            var mainInv = handler.GetInventoryById(invAssoc.GetInventoryId());

            // Collect all items from main + secondary inventories
            var items = new List<WorldObject>();
            items.AddRange(mainInv.GetInsideWorldObjects());

            var woAssoc = root.GetComponent<WorldObjectAssociated>();
            var secIds = woAssoc?.GetWorldObject()?.GetSecondaryInventoriesId();
            var secInvs = new List<Inventory>();
            if (secIds != null)
                foreach (int sid in secIds)
                {
                    var inv = handler.GetInventoryById(sid);
                    secInvs.Add(inv);
                    items.AddRange(inv.GetInsideWorldObjects());
                }

            if (items.Count == 0) return true;

            var player = Managers.GetManager<PlayersManager>()?.GetActivePlayerController();
            var backpack = player?.GetPlayerBackpack()?.GetInventory();
            var displayer = Managers.GetManager<DisplayersHandler>()?.GetInformationsDisplayer();
            var dropPos = root.transform.position + Vector3.up;

            // Process main inventory
            for (int i = mainInv.GetInsideWorldObjects().Count - 1; i >= 0; i--)
            {
                var oldWo = mainInv.GetInsideWorldObjects()[i];
                MoveOne(woh, mainInv, oldWo, backpack, displayer, dropPos);
            }

            // Process secondary inventories
            foreach (var inv in secInvs)
                for (int i = inv.GetInsideWorldObjects().Count - 1; i >= 0; i--)
                {
                    var oldWo = inv.GetInsideWorldObjects()[i];
                    MoveOne(woh, inv, oldWo, backpack, displayer, dropPos);
                }

            return true;
        }

        private static void MoveOne(WorldObjectsHandler woh, Inventory inv, WorldObject oldWo, Inventory backpack, InformationsDisplayer displayer, Vector3 dropPos)
        {
            var g = oldWo.GetGroup();
            inv.RemoveItem(oldWo);
            var newWo = woh.CreateNewWorldObject(g);
            if (newWo == null) return;

            if (backpack != null && !backpack.IsFull() && backpack.AddItem(newWo))
            {
                displayer?.AddInformation(2.5f, Readable.GetGroupName(g), DataConfig.UiInformationsType.InInventory, g.GetImage());
            }
            else
            {
                woh.DropOnFloor(newWo, dropPos, 1f);
                displayer?.AddInformation(2.5f, Readable.GetGroupName(g), DataConfig.UiInformationsType.DropOnFloor, g.GetImage());
            }
        }
    }
}

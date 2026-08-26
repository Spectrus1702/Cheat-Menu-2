using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using SpaceCraft;
using UnityEngine;

namespace CheatMenu.BuildTest
{
    [HarmonyPatch]
    internal static class CraftFromContainersPatch
    {
        private static InventoryAssociated[] _cachedInventories;
        private static float _lastCacheTime;
        private static bool _skip;
        private static bool _countChecked;
        private static bool _hasCountMethod;
        private static MethodInfo _getCountMethod;

        private static int GetItemCount(WorldObject wo)
        {
            if (!_countChecked)
            {
                _getCountMethod = typeof(WorldObject).GetMethod("GetCount");
                _hasCountMethod = _getCountMethod != null;
                _countChecked = true;
            }
            if (_hasCountMethod)
            {
                var vec = (Vector2Int)_getCountMethod.Invoke(wo, null);
                return vec.x > 0 ? vec.x : 1;
            }
            return 1;
        }

        [HarmonyPatch(typeof(Inventory), "ItemsContainsStatus")]
        [HarmonyPostfix]
        private static void Postfix_ItemsContainsStatus(Inventory __instance, List<bool> __result, List<Group> groups)
        {
            if (!MiscModule.CraftFromContainersEnabled) return;
            if (_skip) return;
            var player = Managers.GetManager<PlayersManager>()?.GetActivePlayerController();
            if (player == null) return;
            if (__instance != player.GetPlayerBackpack()?.GetInventory()) return;
            if (!__result.Contains(false)) return;

            var containers = GetNearbyContainers(player.transform.position, MiscModule.CraftFromContainersRange);
            if (containers.Length == 0) return;

            _skip = true;
            var pool = GetContainerItemPool(containers);
            for (int i = 0; i < groups.Count; i++)
            {
                if (__result[i]) continue;
                if (pool.TryGetValue(groups[i], out var count) && count > 0)
                {
                    __result[i] = true;
                    pool[groups[i]] = count - 1;
                }
            }
            _skip = false;
        }

        [HarmonyPatch(typeof(Inventory), "RemoveItems", new System.Type[] { typeof(List<Group>) })]
        [HarmonyPrefix]
        private static void Prefix_RemoveItems(Inventory __instance, List<Group> groups)
        {
            if (!MiscModule.CraftFromContainersEnabled) return;
            if (_skip) return;
            var player = Managers.GetManager<PlayersManager>()?.GetActivePlayerController();
            if (player == null) return;
            if (__instance != player.GetPlayerBackpack()?.GetInventory()) return;

            _skip = true;

            var bpCounts = new Dictionary<Group, int>();
            foreach (var wo in __instance.GetInsideWorldObjects())
            {
                var g = wo.GetGroup();
                bpCounts.TryGetValue(g, out var c);
                bpCounts[g] = c + GetItemCount(wo);
            }

            var needFromContainers = new Dictionary<Group, int>();
            foreach (var g in groups)
            {
                bpCounts.TryGetValue(g, out var c);
                if (c > 0)
                    bpCounts[g] = c - 1;
                else
                {
                    needFromContainers.TryGetValue(g, out var n);
                    needFromContainers[g] = n + 1;
                }
            }

            if (needFromContainers.Count == 0) { _skip = false; return; }

            var containers = GetNearbyContainers(player.transform.position, MiscModule.CraftFromContainersRange);
            if (containers.Length == 0) { _skip = false; return; }

            foreach (var kv in needFromContainers)
            {
                int need = kv.Value;
                foreach (var c in containers)
                {
                    var inv = InventoriesHandler.Instance.GetInventoryById(c.GetInventoryId());
                    if (inv == null) continue;
                    while (need > 0)
                    {
                        var items = inv.GetInsideWorldObjects();
                        bool found = false;
                        for (int j = items.Count - 1; j >= 0; j--)
                        {
                            if (items[j].GetGroup() == kv.Key)
                            {
                                inv.RemoveItem(items[j]);
                                need--;
                                found = true;
                                break;
                            }
                        }
                        if (!found) break;
                    }
                    if (need <= 0) break;
                }
            }

            _skip = false;
        }

        private static Dictionary<Group, int> GetContainerItemPool(InventoryAssociated[] containers)
        {
            var pool = new Dictionary<Group, int>();
            foreach (var c in containers)
            {
                var inv = InventoriesHandler.Instance.GetInventoryById(c.GetInventoryId());
                if (inv == null) continue;
                foreach (var wo in inv.GetInsideWorldObjects())
                {
                    var g = wo.GetGroup();
                    pool.TryGetValue(g, out var count);
                    pool[g] = count + GetItemCount(wo);
                }
            }
            return pool;
        }

        private static InventoryAssociated[] GetNearbyContainers(Vector3 pos, float range)
        {
            if (_cachedInventories == null || Time.time - _lastCacheTime > 2f)
            {
                _cachedInventories = Object.FindObjectsByType<InventoryAssociated>(FindObjectsSortMode.None);
                _lastCacheTime = Time.time;
            }

            var near = new List<InventoryAssociated>();
            float rangeSqr = range * range;
            foreach (var invAssoc in _cachedInventories)
            {
                if (invAssoc == null) continue;
                if (invAssoc.name.Contains("Golden Container")) continue;
                if ((invAssoc.transform.position - pos).sqrMagnitude > rangeSqr) continue;
                if (invAssoc.GetInventoryId() <= 0) continue;
                near.Add(invAssoc);
            }
            return near.ToArray();
        }
    }
}

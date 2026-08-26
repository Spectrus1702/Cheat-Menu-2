using System.Collections.Generic;
using System;
using System.Text;
using HarmonyLib;
using SpaceCraft;
using UnityEngine;
using UnityEngine.UI;

namespace CheatMenu.BuildTest
{
    [HarmonyPatch]
    internal static class QuickDepositPatch
    {
        private static readonly Dictionary<int, bool> _depositContainers = new Dictionary<int, bool>();
        private static bool _prefsLoaded;
        private static InventoryAssociated[] _cachedDepositInventories;
        private static float _lastDepositCacheTime;
        private const int PersistWOId = 250228;

        public static bool IsDeposit(int invId) => _depositContainers.TryGetValue(invId, out var v) && v;

        public static void ToggleDeposit(int invId)
        {
            if (!_prefsLoaded) { LoadFromPrefs(); _prefsLoaded = true; }
            _depositContainers[invId] = !IsDeposit(invId);
            SaveToPrefs();
        }

        /// <summary>
        /// Injects a deposit toggle button near the top-right of container windows.
        /// </summary>
        [HarmonyPatch(typeof(UiWindowContainer), "SetInventories", typeof(Inventory), typeof(Inventory), typeof(bool))]
        [HarmonyPostfix]
        private static void Postfix_SetInventories(UiWindowContainer __instance)
        {
            var rightInv = Traverse.Create(__instance).Field<Inventory>("_inventoryRight").Value;
            if (rightInv == null) return;
            int invId = rightInv.GetId();

            // Destroy old button
            foreach (var t in __instance.GetComponentsInChildren<Transform>())
                if (t.name == "__DepositToggle") { UnityEngine.Object.Destroy(t.gameObject); break; }

            // Find iconMoveAll in the container panel's InventoryDisplayer
            if (!MiscModule.DepositEnabled) return;

            InventoryDisplayer displayer = null;
            if (__instance.containerInventoryContainer != null)
                displayer = __instance.containerInventoryContainer.GetComponentInChildren<InventoryDisplayer>();
            if (displayer == null || displayer.iconMoveAll == null) return;

            var srcImg = displayer.iconMoveAll.GetComponent<Image>();
			var srcBtn = displayer.iconMoveAll.GetComponent<Button>();
			var srcRt = displayer.iconMoveAll.GetComponent<RectTransform>();

            // Fresh GameObject — no clone, no inherited behavior
            var go = new GameObject("__DepositToggle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(displayer.iconMoveAll.transform.parent, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = srcRt.anchorMin; rt.anchorMax = srcRt.anchorMax;
            rt.pivot = srcRt.pivot; rt.sizeDelta = new Vector2(50, 50);
            rt.anchoredPosition = new Vector2(srcRt.anchoredPosition.x, srcRt.anchoredPosition.y - 115f);

            var layout = go.GetComponent<LayoutElement>();
            layout.preferredWidth = 50;
            layout.preferredHeight = 50;
            layout.minWidth = 50;
            layout.minHeight = 50;

            
			var img = go.GetComponent<Image>();
			if (srcImg != null) img.sprite = srcImg.sprite;
			img.color = Color.clear;
			var btn = go.GetComponent<Button>();
			if (srcBtn != null) btn.colors = srcBtn.colors;
			btn.targetGraphic = img;
			btn.onClick.AddListener(() => { ToggleDeposit(invId); UpdateState(go, invId); });

            // Icon on top
            var iconGo = new GameObject("DepositIcon", typeof(RectTransform));
            iconGo.transform.SetParent(go.transform, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = Vector2.zero; iconRt.anchorMax = Vector2.one;
            iconRt.sizeDelta = Vector2.zero;
            var rawImg = iconGo.AddComponent<RawImage>();
            var tex = TextureDumper.FindTexture("icon_logistics_in");
            if (tex != null) { rawImg.texture = tex; rawImg.uvRect = new Rect(0, 0, 1, 1); }
            rawImg.raycastTarget = false;

            UpdateState(go, invId);
        }

        private static void UpdateState(GameObject go, int invId)
        {
            bool on = IsDeposit(invId);
            var icon = go.transform.Find("DepositIcon")?.GetComponent<RawImage>();
            if (icon != null)
                //icon.color = on ? Color.white : new Color(0.35f, 0.35f, 0.35f, 1f);
				icon.color = on ? new Color(0.25f, 0.70f, 0.0f, 1f) : Color.white;
        }

        /// <summary>
        /// Deposits all matching items from player backpack to nearby deposit-enabled containers.
        /// </summary>
        public static void DepositAll()
        {
            var player = Managers.GetManager<PlayersManager>()?.GetActivePlayerController();
            if (player == null) return;
            var backpack = player.GetPlayerBackpack()?.GetInventory();
            if (backpack == null) return;

            float range = MiscModule.DepositRange;
            var containers = GetDepositContainers(player.transform.position, range);
            if (containers.Length == 0) return;

            var backpackItems = new List<WorldObject>(backpack.GetInsideWorldObjects());
            var woh = WorldObjectsHandler.Instance;
            var handler = InventoriesHandler.Instance;

            for (int i = 0; i < backpackItems.Count; i++)
            {
                var wo = backpackItems[i];
                if (!backpack.GetInsideWorldObjects().Contains(wo)) continue;

                var g = wo.GetGroup();
                foreach (var c in containers)
                {
                    var inv = handler.GetInventoryById(c.GetInventoryId());
                    if (inv == null || inv.IsFull()) continue;
                    bool hasType = false;
                    foreach (var ci in inv.GetInsideWorldObjects())
                        if (ci.GetGroup() == g) { hasType = true; break; }
                    if (!hasType) continue;

                    backpack.RemoveItem(wo);
                    var newWo = woh.CreateNewWorldObject(g);
                    if (newWo != null && inv.AddItem(newWo))
                    {
                        if (backpack.GetInsideWorldObjects().Contains(wo))
                            i--;
                        break;
                    }
                    if (!backpack.GetInsideWorldObjects().Contains(wo))
                    {
                        var cnt = wo.GetCount();
                        if (cnt.x <= 0)
                            wo.SetCount(new Vector2Int(1, cnt.y > 0 ? cnt.y : 10));
                        backpack.AddItem(wo);
                    }
                }
            }
        }

        private static InventoryAssociated[] GetDepositContainers(Vector3 pos, float range)
        {
            if (_cachedDepositInventories == null || Time.time - _lastDepositCacheTime > 2f)
            {
                var all = UnityEngine.Object.FindObjectsByType<InventoryAssociated>(FindObjectsSortMode.None);
                var filtered = new List<InventoryAssociated>();
                foreach (var ia in all)
                {
                    if (ia == null || ia.GetInventoryId() <= 0) continue;
                    if (_depositContainers.TryGetValue(ia.GetInventoryId(), out var v) && v)
                        filtered.Add(ia);
                }
                _cachedDepositInventories = filtered.ToArray();
                _lastDepositCacheTime = Time.time;
            }

            var near = new List<InventoryAssociated>();
            float rangeSqr = range * range;
            foreach (var ia in _cachedDepositInventories)
            {
                if (ia == null) continue;
                if ((ia.transform.position - pos).sqrMagnitude > rangeSqr) continue;
                near.Add(ia);
            }
            return near.ToArray();
        }

        public static void InvalidateCache()
        {
            _cachedDepositInventories = null;
        }

        // ---- Persistence via WorldObject ----

        private static void SaveToPrefs()
        {
            try
            {
                var wo = GetOrCreateStorage();
                if (wo == null) return;
                var sb = new StringBuilder();
                foreach (var kv in _depositContainers)
                    if (kv.Value) sb.Append(kv.Key).Append(';');
                wo.SetText(Convert.ToBase64String(Encoding.UTF8.GetBytes(sb.ToString())));
            }
            catch { }
        }

        public static void LoadFromPrefs()
        {
            try
            {
                var wo = GetOrCreateStorage();
                if (wo == null) return;
                string enc = wo.GetText();
                if (string.IsNullOrEmpty(enc)) return;
                string data = Encoding.UTF8.GetString(Convert.FromBase64String(enc));
                _depositContainers.Clear();
                foreach (var part in data.Split(';'))
                {
                    if (int.TryParse(part, out int id))
                        _depositContainers[id] = true;
                }
            }
            catch { }
        }

        private static WorldObject GetOrCreateStorage()
        {
            if (WorldObjectsHandler.Instance == null) return null;
            var wo = WorldObjectsHandler.Instance.GetWorldObjectViaId(PersistWOId);
            if (wo != null) return wo;
            var iron = GroupsHandler.GetGroupViaId("Iron");
            if (iron == null) return null;
            wo = WorldObjectsHandler.Instance.CreateNewWorldObject(iron, PersistWOId);
            if (wo == null) return null;
            wo.SetDontSaveMe(false);
            return wo;
        }
    }
}

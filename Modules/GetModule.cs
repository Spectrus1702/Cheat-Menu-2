using System;
using System.Collections.Generic;
using System.Linq;
using SpaceCraft;
using UnityEngine;

namespace CheatMenu.BuildTest
{
    public partial class GetModule : IModModule
    {
        public string TabName => "GET";
        public int TabPriority => 0;

        private List<(string, List<Group>)> _categories;
        private int _selectedCategory;
        private int _selectedIndex = -1;
        private Group _selectedItem;
        private Vector2 _scrollPos;
        private string _searchText = "";

        public void EnsureData()
        {
            try
            {
                ModFramework.Logger?.LogInfo("[GetModule] EnsureData called");
                var items = GroupsHandler.GetGroupsItem();
                if (items == null)
                {
                    ModFramework.Logger?.LogInfo("[GetModule] GroupsHandler.GetGroupsItem() returned null");
                    return;
                }

                _categories = new List<(string, List<Group>)>();
                foreach (DataConfig.ItemCategory c in Enum.GetValues(typeof(DataConfig.ItemCategory)))
                {
                    if (c == DataConfig.ItemCategory.Null) continue;
                    var list = items.Where(g => g != null && g.GetItemCategory() == c).Cast<Group>().ToList();
                    if (list.Count > 0) _categories.Add((c.ToString(), list));
                }

                var nullItems = items.Where(g => g != null && g.GetItemCategory() == DataConfig.ItemCategory.Null).Cast<Group>().ToList();
                if (nullItems.Count > 0) _categories.Add(("Items", nullItems));
                ModFramework.Logger?.LogInfo($"[GetModule] Loaded {_categories.Count} categories");
            }
            catch (Exception e)
            {
                ModFramework.Logger?.LogInfo($"[GetModule] EnsureData error: {e.Message}");
                _categories = null;
            }

            if (_selectedCategory >= (_categories?.Count ?? 0))
                _selectedCategory = 0;
        }

        public void OnSelected()
        {
            _selectedItem = null;
            _selectedIndex = -1;
            _scrollPos = Vector2.zero;
        }

        public void OnDeselected()
        {
            _selectedItem = null;
            _selectedIndex = -1;
        }

        public void AddItems(int count)
        {
            if (_selectedItem == null) return;
            try
            {
                var p = Managers.GetManager<PlayersManager>()?.GetActivePlayerController();
                if (p == null) return;
                var bp = p.GetPlayerBackpack()?.GetInventory();
                if (bp == null || InventoriesHandler.Instance == null) return;
                for (int i = 0; i < count; i++)
                    InventoriesHandler.Instance.AddItemToInventory(_selectedItem, bp, null);
            }
            catch { }
        }

    }
}

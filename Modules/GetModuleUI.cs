using System.Collections.Generic;
using SpaceCraft;
using UnityEngine;

namespace CheatMenu.BuildTest
{
    public partial class GetModule
    {
        private static readonly List<int> _searchIndices = new List<int>();

        public void Draw()
        {
            if (_categories == null) EnsureData();
            if (_categories == null || _categories.Count == 0)
            {
                ModFramework.Logger?.LogInfo($"[GetModule] Draw: _categories={_categories?.Count ?? -1}, calling EnsureData again");
                EnsureData();
                if (_categories == null || _categories.Count == 0)
                { UIFramework.Label("Loading... (enter a game world first)", "labelDim"); return; }
            }

            DrawCategoryTabs();
            DrawSearchAndList();
            DrawActionButtons();
        }

        private void DrawCategoryTabs()
        {
            UIFramework.DrawCategoryTabs(_categories, ref _selectedCategory, ref _selectedIndex, ref _selectedItem, ref _scrollPos);
        }

        private void DrawSearchAndList()
        {
            _searchText = UIFramework.SearchField(_searchText);

            var cat = _categories[_selectedCategory];
            _searchIndices.Clear();
            for (int idx = 0; idx < cat.Item2.Count; idx++)
            {
                var g = cat.Item2[idx];
                if (g == null) continue;
                if (string.IsNullOrEmpty(_searchText) ||
                    Readable.GetGroupName(g).ToLower().Contains(_searchText.ToLower()))
                    _searchIndices.Add(idx);
            }

            UIFramework.BeginScrollView(ref _scrollPos);
            string tipText = null;
            Vector2 tipMouse = Vector2.zero;

            foreach (int i in _searchIndices)
            {
                var g = cat.Item2[i];
                UIFramework.DrawSearchRow(i, _selectedIndex, g, 44, false, ModFramework.ShowRawIds,
                    ref tipText, ref tipMouse,
                    (idx, grp) => {
                        _selectedIndex = _selectedIndex == idx ? -1 : idx;
                        _selectedItem = _selectedIndex >= 0 && _selectedIndex < cat.Item2.Count ? cat.Item2[_selectedIndex] : null;
                    },
                    (grp) => ItemInfoWindow.Show(grp));
            }

            UIFramework.DrawTooltip(ref tipText, ref tipMouse);
            UIFramework.EndScrollView();
        }

        private void DrawActionButtons()
        {
            UIFramework.Space(6);
            UIFramework.BeginHorizontal();
            GUI.enabled = _selectedItem != null;
            if (UIFramework.Button("GET 1", "buttonWide")) AddItems(1);
            if (UIFramework.Button("GET X10", "buttonWide")) AddItems(10);
            GUI.enabled = true;
            UIFramework.FlexibleSpace();
            if (UIFramework.Button("CLOSE", "buttonWide")) ModFramework.Toggle();
            UIFramework.EndHorizontal();
        }
    }
}

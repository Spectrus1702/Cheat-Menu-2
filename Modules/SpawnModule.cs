using System;
using System.Collections.Generic;
using System.Linq;
using SpaceCraft;
using UnityEngine;

namespace CheatMenu.BuildTest
{
    public partial class SpawnModule : IModModule
    {
        public string TabName => "SPAWN";
        public int TabPriority => 1;

        private List<(string, List<Group>)> _categories;
        private int _selectedCategory;
        private int _selectedIndex = -1;
        private Group _selectedItem;
        private Vector2 _scrollPos;
        private string _searchText = "";
        public static Group LastSpawnedGroup;

        public void EnsureData()
        {
            try
            {
                var constrs = GroupsHandler.GetGroupsConstructible();
                if (constrs == null) return;

                _categories = new List<(string, List<Group>)>();
                foreach (DataConfig.GroupCategory c in Enum.GetValues(typeof(DataConfig.GroupCategory)))
                {
                    if (c == DataConfig.GroupCategory.Null) continue;
                    var list = constrs.Where(g => g != null && g.GetGroupCategory() == c).Cast<Group>().ToList();
                    if (list.Count > 0) _categories.Add((c.ToString(), list));
                }

                var miscItems = constrs.Where(g => g != null && g.GetGroupCategory() == DataConfig.GroupCategory.Null).Cast<Group>().ToList();
                if (miscItems.Count > 0) _categories.Add(("Misc", miscItems));
            }
            catch { _categories = null; }

            if (_selectedCategory >= (_categories?.Count ?? 0))
                _selectedCategory = 0;
        }

        public void OnSelected()
        {
            _selectedItem = null; _selectedIndex = -1; _scrollPos = Vector2.zero;
        }

        public void OnDeselected()
        {
            _selectedItem = null; _selectedIndex = -1;
        }

        public void SpawnObject()
        {
            if (_selectedItem == null) return;
            try
            {
                var p = Managers.GetManager<PlayersManager>()?.GetActivePlayerController();
                if (p == null) return;
                var pf = _selectedItem.GetAssociatedGameObject();
                if (pf != null)
                {
                    if (CancelGhostPatch.ActiveGhost) CancelGhostPatch.ActiveGhost.DestroyGhost();
                    var go = UnityEngine.Object.Instantiate(pf);
                    var gh = go.AddComponent<ConstructibleGhost>();
                    gh.InitGhost(_selectedItem, p.GetComponent<PlayerAimController>(), null, null);
                    CancelGhostPatch.ActiveGhost = gh;
                    LastSpawnedGroup = _selectedItem;
                    ModFramework.Toggle();
                }
                else
                {
                    var woh = WorldObjectsHandler.Instance;
                    if (woh == null) return;
                    var pt = p.transform; var fwd = pt.forward; fwd.y = 0;
                    if (fwd.magnitude < 0.01f) fwd = Vector3.forward;
                    fwd.Normalize();
                    woh.CreateAndDropOnFloor(_selectedItem, pt.position + fwd * 3f);
                }
            }
            catch { }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using SpaceCraft;
using UnityEngine;

namespace CheatMenu.BuildTest
{
    public partial class BlueprintsModule : IModModule
    {
        public string TabName => "BLUEPRINTS";
        public int TabPriority => 3;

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
                _categories = new List<(string, List<Group>)>();
                var items = GroupsHandler.GetGroupsItem();
                if (items != null)
                {
                    foreach (DataConfig.ItemCategory c in Enum.GetValues(typeof(DataConfig.ItemCategory)))
                    {
                        if (c == DataConfig.ItemCategory.Null || c == DataConfig.ItemCategory.KeyCard) continue;
                        var list = items.Where(g => g != null && g.GetItemCategory() == c)
                            .Where(HasIngredients).Where(HasLocalization).Where(HasCraftStation)
                            .Cast<Group>().ToList();
                        if (list.Count > 0) _categories.Add((c.ToString(), list));
                    }
                    var nullItems = items.Where(g => g != null && g.GetItemCategory() == DataConfig.ItemCategory.Null)
                        .Where(HasIngredients).Where(HasLocalization).Where(HasCraftStation).Cast<Group>().ToList();
                    if (nullItems.Count > 0) _categories.Add(("Items", nullItems));
                }

                var constrs = GroupsHandler.GetGroupsConstructible();
                if (constrs != null)
                {
                    foreach (DataConfig.GroupCategory c in Enum.GetValues(typeof(DataConfig.GroupCategory)))
                    {
                        if (c == DataConfig.GroupCategory.Null) continue;
                        var list = constrs.Where(g => g != null && g.GetGroupCategory() == c)
                            .Where(HasIngredients).Where(HasLocalization).Cast<Group>().ToList();
                        if (list.Count > 0) _categories.Add((c.ToString(), list));
                    }
                }
                if (_categories.Count == 0)
                    _categories = null;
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

        public void UnlockBlueprint()
        {
            if (_selectedItem == null) return;
            try { UnlockedGroupsHandler.Instance.UnlockGroupGlobally(_selectedItem); }
            catch { }
        }

        public void UnlockAllBlueprints()
        {
            try
            {
                foreach (var g in GroupsHandler.GetAllGroups())
                    UnlockedGroupsHandler.Instance.UnlockGroupGlobally(g, false, false);
            }
            catch { }
        }

        private static bool HasIngredients(Group g)
        {
            var r = g?.GetRecipe();
            return r != null && r.GetIngredientsGroupInRecipe() != null && r.GetIngredientsGroupInRecipe().Count > 0;
        }

        private static bool HasLocalization(Group g)
        {
            var name = Readable.GetGroupName(g);
            return !string.IsNullOrEmpty(name) && name != g.GetId();
        }

        private static bool HasCraftStation(Group g)
        {
            if (!(g is GroupItem gi)) return true;
            foreach (DataConfig.CraftableIn s in Enum.GetValues(typeof(DataConfig.CraftableIn)))
            { if (s == DataConfig.CraftableIn.Null) continue; if (gi.CanBeCraftedIn(s)) return true; }
            return false;
        }

        internal static readonly Dictionary<string, string> StationIdMap = new Dictionary<string, string>
        {
            {"CraftStationT1", "CraftStation1"}, {"CraftStationT2", "CraftStation1"}, {"CraftStationT3", "CraftStation2"},
            {"CraftGeneticT1", "GeneticManipulator1"}, {"CraftIncubatorT1", "Incubator1"},
            {"CraftQuartzT1", "QuartzCraftStation1"}, {"CraftToxicRefinementT1", "ToxicRefinementCraftStation1"},
            {"CraftBioLab", "Biolab"}, {"CraftOvenT1", "CookingStation1"},
            {"CraftRocket", "LaunchPlatform"}, {"CraftDroneT1", "DroneStation1"},
            {"CraftVehicleT1", "VehicleCrafter1"}, {"CraftDeparturePlatform", "DeparturePlatform"},
        };

        internal static List<Group> GetStationIcons(Group g)
        {
            var seen = new HashSet<string>();
            var list = new List<Group>();
            if (!(g is GroupItem gi)) return list;
            foreach (DataConfig.CraftableIn s in Enum.GetValues(typeof(DataConfig.CraftableIn)))
            {
                if (s == DataConfig.CraftableIn.Null) continue;
                if (gi.CanBeCraftedIn(s))
                {
                    string mid = StationIdMap.TryGetValue(s.ToString(), out var m) ? m : s.ToString();
                    if (!seen.Add(mid)) continue;
                    var st = GroupsHandler.GetGroupViaId(mid);
                    if (st != null) list.Add(st);
                }
            }
            return list;
        }

    }
}

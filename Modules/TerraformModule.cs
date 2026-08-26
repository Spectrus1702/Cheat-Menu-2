using System;
using System.Collections.Generic;
using SpaceCraft;
using UnityEngine;

namespace CheatMenu.BuildTest
{
    public partial class TerraformModule : IModModule
    {
        public string TabName => "TERRAFORM";
        public int TabPriority => 4;

        private string _l3Tab = "Multipliers";
        private int _selectedIndex = -1;
        private Group _selectedGroup;
        private Vector2 _scrollPos;

        internal static readonly string[] MultiplierRockets = {
            "RocketPressure1", "RocketPressure2", "RocketHeat1", "RocketHeat2",
            "RocketOxygen1", "RocketBiomass1", "RocketBiomass2",
            "RocketInsects1", "RocketInsects2", "RocketAnimals1", "RocketPurification1"
        };

        internal static readonly string[] MapRockets = {
            "RocketMap1", "RocketMap2", "RocketMap3", "RocketMap4",
            "RocketInformations1", "RocketInformations2",
            "RocketDrones1", "RocketToxicInformations1"
        };

        private List<Group> _currentList;

        public void EnsureData()
        {
            _currentList = new List<Group>();
            var list = _l3Tab == "Maps" ? MapRockets : MultiplierRockets;
            foreach (var id in list)
            {
                var g = GroupsHandler.GetGroupViaId(id);
                if (g != null) _currentList.Add(g);
            }
        }

        public void OnSelected()
        {
            _selectedGroup = null; _selectedIndex = -1; _scrollPos = Vector2.zero;
        }

        public void OnDeselected()
        {
            _selectedGroup = null; _selectedIndex = -1;
        }

        private void LaunchSelected()
        {
            var group = _selectedGroup;
            if (group == null) return;

            try
            {
                var woh = WorldObjectsHandler.Instance;
                if (woh == null) return;

                // Create rocket WorldObject (needed for HasObjectInWorldObjects via construction)
                var wo = woh.CreateNewWorldObject(group);
                if (wo == null) return;

                // Multiplier logic — same as ActionSendInSpace.HandleRocketMultiplier
                var gItem = group as GroupItem;
                if (gItem != null)
                {
                    var wuh = Managers.GetManager<WorldUnitsHandler>();
                    var pl = Managers.GetManager<PlanetLoader>();
                    var pd = pl?.GetCurrentPlanetData();
                    if (wuh != null && pd != null && wuh.AreUnitsInited())
                    {
                        int planetHash = pd.GetPlanetHash();
                        var units = wuh.GetAllPlanetUnits();
                        if (units != null)
                        {
                            foreach (var unit in units)
                            {
                                var ut = unit.GetUnitType();
                                float mult = gItem.GetGroupUnitMultiplier(ut);
                                if (mult == 0f) continue;
                                if (!GameConfig.spaceGlobalMultipliersGroupIds.TryGetValue(ut, out string smId)) continue;
                                var smGroup = GroupsHandler.GetGroupViaId(smId);
                                if (smGroup == null) continue;

                                WorldObject smWo = null;
                                foreach (var w in woh.GetConstructedWorldObjects())
                                {
                                    if (w.GetGroup() == smGroup && w.GetPlanetHash() == planetHash)
                                    { smWo = w; break; }
                                }

                                if (smWo == null)
                                {
                                    smWo = woh.CreateNewWorldObject(smGroup);
                                    smWo.SetPositionAndRotation(GameConfig.spaceLocation, Quaternion.identity, planetHash);
                                    woh.InstantiateWorldObject(smWo, false, 0uL);
                                }

                                var copyWo = woh.CreateNewWorldObject(group);
                                var capturedUt = ut;
                                InventoriesHandler.Instance.AddItemToInventory(copyWo, smWo.GetLinkedInventoryId(),
                                    true, (bool _) => { wuh.GetUnit(capturedUt)?.ForceResetValues(); });
                            }
                        }
                    }
                }
            }
            catch { }
        }
    }
}

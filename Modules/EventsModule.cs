using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using SpaceCraft;
using Unity.Netcode;
using UnityEngine;

namespace CheatMenu.BuildTest
{
    public partial class EventsModule : IModModule
    {
        public string TabName => "EVENTS";
        public int TabPriority => 2;

        private List<(string, List<ScriptableObject>)> _evCats, _evStoryCats;
        private int _selectedCategory;
        private int _selectedIndex = -1;
        private ScriptableObject _selectedItem;
        private int _selectedStoryCat;
        private Vector2 _scrollPos;

        public void EnsureData()
        {
            RefreshEventCategories();
        }

        public void OnSelected()
        {
            _selectedItem = null; _selectedIndex = -1; _scrollPos = Vector2.zero;
        }

        public void OnDeselected()
        {
            _selectedItem = null; _selectedIndex = -1;
        }

        public void StartEvent()
        {
            var so = _selectedItem;
            if (so == null) return;
            try
            {
                if (so is StoryEventData s)
                    Managers.GetManager<StoryEventsHandler>()?.LaunchSpecificStoryEventEvent(s);
                else if (so is MeteoEventData m)
                {
                    var info = GetActiveMeteoInfo();
                    if (info.activeData == m) return;
                    var h = Managers.GetManager<MeteoHandler>(); if (h == null) return;
                    CancelActiveMeteo(info);
                    h.LaunchSpecificMeteoEvent(m, null);
                }
            }
            catch { }
        }

        private void RefreshEventCategories()
        {
            try
            {
                _evCats = new List<(string, List<ScriptableObject>)>();
                var pl = Managers.GetManager<PlanetLoader>();
                if (pl?.planetList == null) return;

                var allWeather = new HashSet<ScriptableObject>();
                var allAsteroids = new HashSet<ScriptableObject>();
                foreach (var pd in pl.planetList.GetPlanetList(true))
                {
                    if (pd == null) continue;
                    var w = pd.GetPlanetMeteoEvents();
                    if (w != null) foreach (var m in w) allWeather.Add(m);
                    var a = pd.GetPlanetMeteoEventsWithAsteroids();
                    if (a != null) foreach (var m in a) allAsteroids.Add(m);
                }

                var handler = Managers.GetManager<MeteoHandler>();
                var sendInSpace = handler?.GetComponent<MeteoSendInSpace>();
                var spaceEvents = sendInSpace?.GetSendInSpaceMeteoEventDatas();
                if (spaceEvents != null)
                {
                    foreach (var se in spaceEvents)
                    {
                        if (se == null) continue;
                        if (se.name == "SpaceEvent-MossSpread") allWeather.Add(se);
                        else allAsteroids.Add(se);
                    }
                }

                _evStoryCats = new List<(string, List<ScriptableObject>)>();
                foreach (var pd in pl.planetList.GetPlanetList(true))
                {
                    if (pd == null) continue;
                    var ps = new List<ScriptableObject>();
                    if (pd.availableStoryEvents != null) foreach (var s in pd.availableStoryEvents) ps.Add(s);
                    if (pd.manualStoryEvents != null) foreach (var s in pd.manualStoryEvents) ps.Add(s);
                    if (pd.sharedManualEvents?.storyEventDatas != null) foreach (var s in pd.sharedManualEvents.storyEventDatas) ps.Add(s);
                    if (ps.Count > 0) _evStoryCats.Add((pd.id, ps));
                }

                var all = new HashSet<ScriptableObject>();
                foreach (var sc in _evStoryCats) foreach (var s in sc.Item2) all.Add(s);
                if (allWeather.Count > 0) _evCats.Add(("Weather", allWeather.ToList()));
                if (allAsteroids.Count > 0) _evCats.Add(("Asteroids", allAsteroids.ToList()));
                if (all.Count > 0) _evCats.Add(("Story", all.ToList()));
            }
            catch { _evCats = null; }

            if (_selectedCategory >= (_evCats?.Count ?? 0)) _selectedCategory = 0;
        }

        private class ActiveMeteoInfo { public string activeName; public MeteoEventData activeData; public float progress; }

        private static readonly ActiveMeteoInfo _cachedActiveInfo = new ActiveMeteoInfo();
        private static FieldInfo _timeField;
        private static bool _timeFieldInited;

        private ActiveMeteoInfo GetActiveMeteoInfo()
        {
            try
            {
                var handler = Managers.GetManager<MeteoHandler>();
                if (handler == null) { ClearActiveInfo(); return _cachedActiveInfo; }

                if (!_timeFieldInited)
                {
                    _timeField = typeof(MeteoHandler).GetField("_timeNewMeteoSet", BindingFlags.NonPublic | BindingFlags.Instance);
                    _timeFieldInited = true;
                }

                var idxField = typeof(MeteoHandler).GetField("_selectedDataMeteoEventIndex", BindingFlags.NonPublic | BindingFlags.Instance);
                var listField = typeof(MeteoHandler).GetField("_meteoEvents", BindingFlags.NonPublic | BindingFlags.Instance);
                if (idxField == null || listField == null) { ClearActiveInfo(); return _cachedActiveInfo; }
                var idx = (NetworkVariable<int>)idxField.GetValue(handler);
                var list = (List<MeteoEventData>)listField.GetValue(handler);
                int i = idx.Value;
                if (i < 0 || i >= list.Count) { ClearActiveInfo(); return _cachedActiveInfo; }
                var d = list[i];
                if (d != null)
                {
                    _cachedActiveInfo.activeName = FormatEventName(d);
                    _cachedActiveInfo.activeData = d;

                    double start = _timeField != null
                        ? ((NetworkVariable<double>)_timeField.GetValue(handler)).Value
                        : 0.0;
                    double elapsed = NetworkManager.Singleton.ServerTime.Time - start;
                    _cachedActiveInfo.progress = d.duration > 0f
                        ? Mathf.Clamp01((float)(elapsed / d.duration))
                        : 1f;
                }
                else ClearActiveInfo();
                return _cachedActiveInfo;
            }
            catch { ClearActiveInfo(); return _cachedActiveInfo; }
        }

        private static void ClearActiveInfo()
        {
            _cachedActiveInfo.activeName = null;
            _cachedActiveInfo.activeData = null;
            _cachedActiveInfo.progress = 0f;
        }

        private void CancelActiveMeteo(ActiveMeteoInfo info)
        {
            try
            {
                var h = Managers.GetManager<MeteoHandler>();
                if (h == null || !h.IsServer) return;
                var f = typeof(MeteoHandler).GetField("_selectedDataMeteoEventIndex", BindingFlags.NonPublic | BindingFlags.Instance);
                if (f == null) return;
                var idx = (NetworkVariable<int>)f.GetValue(h);
                idx.Value = -1;
            }
            catch { }
        }

        private static string FormatEventName(ScriptableObject so)
        {
            string r = so?.name ?? "???";
            if (r.StartsWith("SpaceEvent-")) r = r.Substring("SpaceEvent-".Length);
            else if (r.StartsWith("MeteoEvent-")) r = r.Substring("MeteoEvent-".Length);
            return AddSpacesCamel(r);
        }

        private static readonly StringBuilder _cachedSb = new StringBuilder();

        private static string AddSpacesCamel(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            s = s.Replace('-', ' ');
            _cachedSb.Clear(); _cachedSb.Append(s[0]);
            for (int i = 1; i < s.Length; i++)
            {
                if (s[i] != ' ' && s[i - 1] != ' ' && char.IsUpper(s[i]) &&
                    (char.IsLower(s[i - 1]) || (i + 1 < s.Length && char.IsLower(s[i + 1]))))
                    _cachedSb.Append(' ');
                _cachedSb.Append(s[i]);
            }
            return _cachedSb.ToString();
        }

        private bool IsExactEventActive(ScriptableObject so) =>
            so is MeteoEventData m && GetActiveMeteoInfo()?.activeName == FormatEventName(so);

        private bool IsMeteoAvailableOnCurrentPlanet(ScriptableObject so)
        {
            if (so is StoryEventData) return true;
            if (!(so is MeteoEventData m)) return true;
            var wuh = Managers.GetManager<WorldUnitsHandler>();
            if (wuh == null) return false;
            return wuh.IsWorldValuesAreBetweenStages(m.GetMeteoStartTerraformStage(), m.GetMeteoStopTerraformStage());
        }
    }
}

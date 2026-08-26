using System;
using System.Collections.Generic;
using SpaceCraft;
using UnityEngine;

namespace CheatMenu.BuildTest
{
    public partial class EventsModule
    {
        private static readonly GUIContent _tmpEvGc = new GUIContent();

        public void Draw()
        {
            if (_evCats == null) EnsureData();
            if (_evCats == null || _evCats.Count == 0)
            {
                EnsureData();
                if (_evCats == null || _evCats.Count == 0)
                { UIFramework.Label("No events found.", "labelDim"); return; }
            }

            DrawMainCategoryTabs();

            bool isStoryTab = _evCats[_selectedCategory].Item1 == "Story";
            if (isStoryTab) DrawStorySubTabs();
            else UIFramework.Space(26);
            DrawActiveEventDisplay();
			UIFramework.Space(5);
            var cat = isStoryTab ? _evStoryCats[_selectedStoryCat] : _evCats[_selectedCategory];
            DrawEventList(cat, isStoryTab);
            DrawActionButtons(isStoryTab);
        }

        private void DrawActiveEventDisplay()
        {
            float rowH = 34, insetY = 4;
            var info = GetActiveMeteoInfo();

            Rect r = GUILayoutUtility.GetRect(UIFramework.SpaceGc, ThemeManager.GetStyle("label"),
                GUILayout.Height(rowH), GUILayout.ExpandWidth(true));
            GUI.DrawTexture(r, ThemeManager.GetTexture("winBg"));

            string icon = info.activeData != null ? GetEventIcon(info.activeData) : "";
            GUI.Label(new Rect(r.x + 8, r.y, 80, r.height), "EVENT", ThemeManager.GetStyle("section"));

            float fieldX = r.x + 92, fieldW = r.width - 92 - 34;
            Rect fr = new Rect(fieldX, r.y + insetY, fieldW, rowH - insetY * 2);

            if (info.activeName != null)
            {
                GUI.DrawTexture(fr, ThemeManager.GetTexture("sel"));
                ThemeManager.DrawRowCorners(fr);

                if (info.progress > 0f)
                {
                    float barW = fr.width * info.progress;
                    var c = GUI.color;
                    GUI.color = new Color(0.55f, 0.85f, 0.55f, 0.5f);
                    GUI.DrawTexture(new Rect(fr.x, fr.y, barW, fr.height), Texture2D.whiteTexture);
                    GUI.color = c;
                }

                GUI.Label(new Rect(fr.x + 6, fr.y, fr.width - 8, fr.height),
                    icon + "Active: " + info.activeName, ThemeManager.GetStyle("label"));

                var bSmall = ThemeManager.GetStyle("buttonSmall");
                if (GUI.Button(new Rect(r.x + r.width - 30, r.y + insetY, 26, rowH - insetY * 2), "\u2715", bSmall))
                    CancelActiveMeteo(info);
            }
            else
            {
                GUI.DrawTexture(fr, ThemeManager.GetTexture("dark"));
                GUI.Label(new Rect(fr.x + 6, fr.y, fr.width - 8, fr.height),
                    "No active event", ThemeManager.GetStyle("labelMuted"));
            }
        }

        private void DrawMainCategoryTabs()
        {
            if (_evCats == null || _evCats.Count == 0) return;
            float btnH = 26, pad = 3, availW = UIFramework.WindowWidth - 20;
            int n = _evCats.Count;

            float maxCatW = 0;
            foreach (var c in _evCats) { _tmpEvGc.text = c.Item1; float w = GUI.skin.button.CalcSize(_tmpEvGc).x; if (w > maxCatW) maxCatW = w; }
            float btnW = maxCatW + 16;

            int rows = 1;
            if (btnW * n + pad * (n - 1) > availW)
            {
                float curX = 0; rows = 1;
                for (int i = 0; i < n; i++)
                {
                    if (curX + btnW + (curX > 0 ? pad : 0) > availW) { rows++; curX = 0; }
                    curX += btnW + pad;
                }
            }

            float totalH = rows * btnH + (rows - 1) * pad;
            Rect area = GUILayoutUtility.GetRect(availW, totalH + 2);
            float x = area.x, y = area.y;
            for (int i = 0; i < n; i++)
            {
                if (x + btnW > area.x + availW && i > 0) { x = area.x; y += btnH + pad; }
                if (GUI.Button(new Rect(x, y, btnW, btnH), _evCats[i].Item1,
                    i == _selectedCategory ? ThemeManager.GetStyle("tab2On") : ThemeManager.GetStyle("tab2Off")))
                { _selectedCategory = i; _selectedIndex = -1; _selectedItem = null; _scrollPos = Vector2.zero; }
                x += btnW + pad;
            }
        }

        private void DrawStorySubTabs()
        {
            if (_evStoryCats == null || _evStoryCats.Count <= 1) return;
            float btnH = 22, pad = 3, availW = UIFramework.WindowWidth - 20;
            int n = _evStoryCats.Count;

            float maxW = 60;
            for (int i = 0; i < n; i++)
            {
                _tmpEvGc.text = _evStoryCats[i].Item1;
                float w = ThemeManager.GetStyle("tab3Off").CalcSize(_tmpEvGc).x + 16;
                if (w > maxW) maxW = w;
            }
            float btnW = maxW;

            int rows = 1;
            if (btnW * n + pad * (n - 1) > availW)
            {
                float curX = 0; rows = 1;
                for (int i = 0; i < n; i++)
                {
                    if (curX + btnW + (curX > 0 ? pad : 0) > availW) { rows++; curX = 0; }
                    curX += btnW + pad;
                }
            }
            float totalH = rows * btnH + (rows - 1) * pad;
            Rect area = GUILayoutUtility.GetRect(availW, totalH + 2);
            float x = area.x, y = area.y;
            for (int i = 0; i < n; i++)
            {
                if (x + btnW > area.x + availW && i > 0) { x = area.x; y += btnH + pad; }
                if (GUI.Button(new Rect(x, y, btnW, btnH), _evStoryCats[i].Item1,
                    i == _selectedStoryCat ? ThemeManager.GetStyle("tab3On") : ThemeManager.GetStyle("tab3Off")))
                { _selectedStoryCat = i; _selectedIndex = -1; _selectedItem = null; }
                x += btnW + pad;
            }
        }

        private void DrawEventList((string, List<ScriptableObject>) cat, bool isStoryTab)
        {
            UIFramework.BeginScrollView(ref _scrollPos);
            for (int i = 0; i < cat.Item2.Count; i++)
            {
                var so = cat.Item2[i];
                if (so == null) continue;

                Rect r = GUILayoutUtility.GetRect(UIFramework.SpaceGc, ThemeManager.GetStyle("label"),
                    GUILayout.Height(32), GUILayout.ExpandWidth(true));
                bool active = IsExactEventActive(so);
                bool available = isStoryTab || IsMeteoAvailableOnCurrentPlanet(so);
                bool triggered = isStoryTab && so is StoryEventData s &&
                    Managers.GetManager<StoryEventsHandler>()?.EventHasBeenTriggered(s) == true;

                Color tc;
                if (isStoryTab && triggered) tc = ThemeManager.GetColor("txtMuted");
                else if (active) tc = ThemeManager.GetColor("txtGold");
                else if (!available) tc = ThemeManager.GetColor("txtMuted");
                else tc = ThemeManager.GetColor("txt");

                bool canSel = !isStoryTab || !triggered;
                bool hovered = !WindowStack.SuppressMain && r.Contains(Event.current.mousePosition / UIFramework.Scale) && canSel;
                Texture2D rowBg = i == _selectedIndex && canSel ? ThemeManager.GetTexture("sel") :
                    active ? ThemeManager.GetTexture("amber") :
                    hovered ? ThemeManager.GetTexture("hover") :
                    i % 2 == 0 ? ThemeManager.GetTexture("dark") : ThemeManager.GetTexture("darkAlt");
                GUI.DrawTexture(r, rowBg);
                if ((i == _selectedIndex && canSel) || hovered)
                    ThemeManager.DrawRowCorners(r, 4);

                if (isStoryTab)
                    DrawStoryRow(r, so, triggered);
                else
                    GUI.Label(new Rect(r.x + 6, r.y, r.width - 10, 32),
                        GetEventIcon(so) + FormatEventName(so) + (ModFramework.ShowRawIds ? " <" + so.name + ">" : ""),
                        tc == ThemeManager.GetColor("txtMuted") ? ThemeManager.GetStyle("labelMuted") : ThemeManager.GetStyle("label"));

                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition / UIFramework.Scale))
                {
                    if (Event.current.button == 0 && canSel)
                    { _selectedIndex = _selectedIndex == i ? -1 : i; _selectedItem = _selectedIndex >= 0 && _selectedIndex < cat.Item2.Count ? cat.Item2[_selectedIndex] : null; }
                    else if (Event.current.button == 1)
                    {
                        if (active && so is MeteoEventData m) CancelActiveMeteo(new ActiveMeteoInfo { activeData = m });
                        else GUIUtility.systemCopyBuffer = so.name;
                    }
                    Event.current.Use();
                }
            }
            UIFramework.EndScrollView();
        }

        private void DrawStoryRow(Rect r, ScriptableObject so, bool triggered)
        {
            string fmt = FormatStoryName(so);
            int brEnd = fmt.IndexOf(']');
            if (brEnd < 0) { GUI.Label(r, fmt, triggered ? ThemeManager.GetStyle("labelMuted") : ThemeManager.GetStyle("label")); return; }

            string prefix = fmt.Substring(0, brEnd + 1);
            string rest = fmt.Substring(brEnd + 1);
            if (ModFramework.ShowRawIds) rest += " <" + so.name + ">";

            float colW = 130;
            float sepX = r.x + 6 + colW + 2;
            var boldStyle = ThemeManager.GetStyle("storyBold");
            boldStyle.normal.textColor = GetStoryPrefixColor(so, triggered);
            var restStyle = triggered ? ThemeManager.GetStyle("storyNormMuted") : ThemeManager.GetStyle("storyNorm");
            GUI.Label(new Rect(r.x + 6, r.y, colW, r.height), prefix, boldStyle);
            GUI.DrawTexture(new Rect(sepX, r.y, 1, r.height), ThemeManager.GetTexture("borderLight"));
            GUI.Label(new Rect(sepX + 6, r.y, r.width - colW - 22, r.height), rest, restStyle);
        }

        private string FormatStoryName(ScriptableObject so)
        {
            string raw = so.name;
            if (raw.StartsWith("StoryEvent-")) return "[StoryEvent] " + raw.Substring("StoryEvent-".Length).Replace('-', ' ');
            if (raw.StartsWith("ManualEvent-")) return "[ManualEvent] " + raw.Substring("ManualEvent-".Length).Replace('-', ' ');
            if (raw.StartsWith("UiEvent-")) return "[UiEvent] " + raw.Substring("UiEvent-".Length).Replace('-', ' ');
            return raw.Replace('-', ' ');
        }

        private Color GetStoryPrefixColor(ScriptableObject so, bool triggered)
        {
            if (triggered) return ThemeManager.GetColor("txtMuted");
            string raw = so.name;
            if (raw.StartsWith("StoryEvent-")) return new Color(0.3f, 0.8f, 0.8f);
            if (raw.StartsWith("ManualEvent-")) return new Color(0.7f, 0.55f, 0.85f);
            if (raw.StartsWith("UiEvent-")) return new Color(1f, 0.65f, 0.3f);
            return Color.white;
        }

        private string GetEventIcon(ScriptableObject so)
        {
            if (_evCats == null) return "";
            foreach (var c in _evCats)
                if (c.Item2.Contains(so))
                    return c.Item1 == "Weather" ? "☁ " : c.Item1 == "Asteroids" ? "☄ " : "";
            return "";
        }

        private void DrawActionButtons(bool isStoryTab)
        {
            UIFramework.Space(6);
            UIFramework.BeginHorizontal();
            bool canStart = _selectedItem != null && (!isStoryTab ||
                (_selectedItem is StoryEventData s2 && Managers.GetManager<StoryEventsHandler>()?.EventHasBeenTriggered(s2) != true));
            GUI.enabled = canStart && !IsExactEventActive(_selectedItem as ScriptableObject);
            if (UIFramework.Button("START", "buttonWide")) StartEvent();
            GUI.backgroundColor = Color.white;
            GUI.enabled = true;
            UIFramework.FlexibleSpace();
            if (UIFramework.Button("CLOSE", "buttonWide")) ModFramework.Toggle();
            UIFramework.EndHorizontal();
        }
    }
}

using System.Collections.Generic;
using SpaceCraft;
using UnityEngine;

namespace CheatMenu.BuildTest
{
    public partial class TerraformModule
    {
        private static readonly GUIContent _tmpTerraGc = new GUIContent();
        private static readonly string[] _l2Tabs = { "Rockets" };
        private static readonly string[] _l3Tabs = { "Multipliers", "Maps" };
        private int _selectedL3;
        private string _tipText;
        private Vector2 _tipMouse;

        public void Draw()
        {
            _tipText = null;

            if (_currentList == null) EnsureData();
            if (_currentList == null || _currentList.Count == 0)
            {
                EnsureData();
                if (_currentList == null || _currentList.Count == 0)
                { UIFramework.Label("No rockets found. (enter a game world first)", "labelDim"); return; }
            }

            DrawLevel2Tabs();
            DrawLevel3Tabs();
            UIFramework.Space(4);
            DrawRocketList();
            DrawActionButtons();
        }

        private void DrawLevel2Tabs()
        {
            float btnH = 26, pad = 3, availW = UIFramework.WindowWidth - 20;
            int n = _l2Tabs.Length;

            float maxW = 0;
            foreach (var t in _l2Tabs) { _tmpTerraGc.text = t; float w = GUI.skin.button.CalcSize(_tmpTerraGc).x; if (w > maxW) maxW = w; }
            float btnW = maxW + 16;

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
                if (GUI.Button(new Rect(x, y, btnW, btnH), _l2Tabs[i],
                    i == 0 ? ThemeManager.GetStyle("tab2On") : ThemeManager.GetStyle("tab2Off")))
                { _selectedL3 = 0; _selectedIndex = -1; _selectedGroup = null; _scrollPos = Vector2.zero; }
                x += btnW + pad;
            }
        }

        private void DrawLevel3Tabs()
        {
            int n = _l3Tabs.Length;
            float btnH = 22, pad = 3, availW = UIFramework.WindowWidth - 20;

            float maxW = 60;
            for (int i = 0; i < n; i++)
            {
                _tmpTerraGc.text = _l3Tabs[i];
                float w = ThemeManager.GetStyle("tab3Off").CalcSize(_tmpTerraGc).x + 16;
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
                if (GUI.Button(new Rect(x, y, btnW, btnH), _l3Tabs[i],
                    i == _selectedL3 ? ThemeManager.GetStyle("tab3On") : ThemeManager.GetStyle("tab3Off")))
                {
                    _selectedL3 = i;
                    _l3Tab = _l3Tabs[i];
                    _selectedIndex = -1; _selectedGroup = null; _scrollPos = Vector2.zero;
                    EnsureData();
                }
                x += btnW + pad;
            }
        }

        private void DrawRocketList()
        {
            UIFramework.BeginScrollView(ref _scrollPos);
            for (int i = 0; i < _currentList.Count; i++)
            {
                var g = _currentList[i];
                if (g == null) continue;

                Rect r = GUILayoutUtility.GetRect(UIFramework.SpaceGc, ThemeManager.GetStyle("label"),
                    GUILayout.Height(36), GUILayout.ExpandWidth(true));

                bool sel = i == _selectedIndex;
                bool isMap = _l3Tab == "Maps";
                bool unlocked = g.GetUnlockingInfos().GetIsUnlocked();
                bool launched = isMap && WorldObjectsHandler.Instance != null && WorldObjectsHandler.Instance.HasObjectInWorldObjects(g.GetGroupData());
                bool canSel = !launched;
                bool muted = !unlocked || launched;

                bool hovered = !WindowStack.SuppressMain && r.Contains(Event.current.mousePosition / UIFramework.Scale) && canSel;
                Texture2D bg = sel && canSel ? ThemeManager.GetTexture("sel") :
                    launched ? ThemeManager.GetTexture("dark") :
                    hovered ? ThemeManager.GetTexture("hover") :
                    i % 2 == 0 ? ThemeManager.GetTexture("dark") : ThemeManager.GetTexture("darkAlt");
                GUI.DrawTexture(r, bg);
                if ((sel && canSel) || hovered) ThemeManager.DrawRowCorners(r, 4);

                // Icon
                float iconSz = 32;
                float iconCX = r.x + 4 + iconSz / 2f;
                float iconCY = r.y + 2 + iconSz / 2f;
                var baseIconRect = new Rect(r.x + 4, r.y + 2, iconSz, iconSz);
                bool iconHovered = !WindowStack.SuppressMain && baseIconRect.Contains(Event.current.mousePosition / UIFramework.Scale);
                float sz = iconHovered ? iconSz * 1.4f : iconSz;

                Sprite ic = g.GetImage();
                if (ic != null)
                {
                    var (dw, dh) = ThemeManager.FitSprite(sz, ic);
                    ThemeManager.DrawSprite(new Rect(iconCX - dw / 2f, iconCY - dh / 2f, dw, dh), ic);

                    if (iconHovered)
                    {
                        _tipText = "?";
                        _tipMouse = Event.current.mousePosition / UIFramework.Scale;
                    }
                    if (Event.current.type == EventType.MouseDown && Event.current.button == 1 &&
                        baseIconRect.Contains(Event.current.mousePosition / UIFramework.Scale))
                    {
                        ItemInfoWindow.Show(g);
                        Event.current.Use();
                    }
                }

                // Name
                GUI.Label(new Rect(r.x + iconSz + 10, r.y, r.width - iconSz - 16, 36),
                    Readable.GetGroupName(g), muted ? ThemeManager.GetStyle("labelMuted") : ThemeManager.GetStyle("label"));

                // Click to select
                if (canSel && Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition / UIFramework.Scale))
                {
                    if (Event.current.button == 0)
                    {
                        _selectedIndex = _selectedIndex == i ? -1 : i;
                        _selectedGroup = _selectedIndex >= 0 ? _currentList[_selectedIndex] : null;
                    }
                    Event.current.Use();
                }
            }
            UIFramework.DrawTooltip(ref _tipText, ref _tipMouse);
            UIFramework.EndScrollView();
        }

        private void DrawActionButtons()
        {
            UIFramework.Space(6);
            UIFramework.BeginHorizontal();
            bool canLaunch = _selectedGroup != null;
            if (_l3Tab == "Maps" && _selectedGroup != null && WorldObjectsHandler.Instance != null)
                canLaunch = !WorldObjectsHandler.Instance.HasObjectInWorldObjects(_selectedGroup.GetGroupData());
            GUI.enabled = canLaunch;
            if (UIFramework.Button("LAUNCH", "buttonWide")) LaunchSelected();
            GUI.enabled = true;
            UIFramework.FlexibleSpace();
            if (UIFramework.Button("CLOSE", "buttonWide")) ModFramework.Toggle();
            UIFramework.EndHorizontal();
        }
    }
}

using System.Collections.Generic;
using SpaceCraft;
using UnityEngine;

namespace CheatMenu.BuildTest
{
    public partial class BlueprintsModule
    {
        private static readonly List<int> _searchIndices = new List<int>();
        private static Texture2D _iconBgNormal;
        private static Texture2D _iconBgHovered;
        private static readonly Rect _iconBgUv = new Rect(0, 0, 1, 1);

        public void Draw()
        {
            if (_categories == null) EnsureData();
            if (_categories == null || _categories.Count == 0)
            {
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
            float rowH = 44;

            foreach (int i in _searchIndices)
            {
                var g = cat.Item2[i];
                if (g == null) continue;
                bool unlocked = g.GetIsGloballyUnlocked() || g.GetUnlockingInfos().GetIsUnlocked();
                bool sel = i == _selectedIndex && !unlocked;
                Rect r = GUILayoutUtility.GetRect(UIFramework.SpaceGc, ThemeManager.GetStyle("label"),
                    GUILayout.Height(rowH), GUILayout.ExpandWidth(true));

                bool hovered = !WindowStack.SuppressMain && r.Contains(Event.current.mousePosition / UIFramework.Scale) && !unlocked;
                Texture2D bg;
                if (sel) bg = ThemeManager.GetTexture("sel");
                else if (hovered) bg = ThemeManager.GetTexture("hover");
                else bg = i % 2 == 0 ? ThemeManager.GetTexture("dark") : ThemeManager.GetTexture("darkAlt");
                GUI.DrawTexture(r, bg);
                if (sel || hovered) ThemeManager.DrawRowCorners(r);

                float ia = rowH - 4;
                float iconCX = r.x + 4 + ia / 2f;
                float iconCY = r.y + 2 + ia / 2f;
                var baseIconRect = new Rect(r.x + 4, r.y + 2, ia, ia);
                bool iconHovered = !WindowStack.SuppressMain && baseIconRect.Contains(Event.current.mousePosition / UIFramework.Scale);
                float sz = iconHovered ? ia * 1.4f : ia;

                Sprite ic = g.GetImage();
                if (_iconBgNormal == null) { _iconBgNormal = TextureDumper.FindTexture("Btn_Item06_White2"); _iconBgHovered = TextureDumper.FindTexture("Btn_Item03_White3"); }
                var itemBg = iconHovered && _iconBgHovered != null ? _iconBgHovered : _iconBgNormal;
                if (itemBg != null)
                    GUI.DrawTextureWithTexCoords(new Rect(iconCX - sz / 2f, iconCY - sz / 2f, sz, sz), itemBg, _iconBgUv);

                if (ic != null)
                {
                    var (dw, dh) = ThemeManager.FitSprite(sz, ic);
                    ThemeManager.DrawSprite(new Rect(iconCX - dw / 2f, iconCY - dh / 2f, dw, dh), ic);
                }
                else GUI.Label(new Rect(iconCX - sz / 2f, iconCY - sz / 2f, sz, sz), "?");

                if (iconHovered)
                { tipText = "?"; tipMouse = Event.current.mousePosition / UIFramework.Scale; }
                if (Event.current.type == EventType.MouseDown && Event.current.button == 1 &&
                    baseIconRect.Contains(Event.current.mousePosition / UIFramework.Scale))
                {
                    ItemInfoWindow.Show(g);
                    Event.current.Use();
                }

                string n = Readable.GetGroupName(g);
                if (unlocked) n += "  [Unlocked]";
                if (ModFramework.ShowRawIds && !string.IsNullOrEmpty(g.GetId())) n += " <" + g.GetId() + ">";
                var nameStyle = unlocked ? "labelMuted" : "label";
                GUI.Label(new Rect(r.x + ia + 8, r.y, 250, rowH), n, ThemeManager.GetStyle(nameStyle));

                DrawBlueprintExtras(g, r, rowH, ref tipText, ref tipMouse);

                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition / UIFramework.Scale))
                {
                    if (Event.current.button == 0 && !unlocked)
                    { _selectedIndex = _selectedIndex == i ? -1 : i; _selectedItem = _selectedIndex >= 0 && _selectedIndex < cat.Item2.Count ? cat.Item2[_selectedIndex] : null; }
                    else if (Event.current.button == 1) { GUIUtility.systemCopyBuffer = g.GetId(); }
                    Event.current.Use();
                }
            }

            UIFramework.DrawTooltip(ref tipText, ref tipMouse);
            UIFramework.EndScrollView();
        }

        private void DrawBlueprintExtras(Group g, Rect r, float rowH, ref string tip, ref Vector2 tipMouse)
        {
            float ia = rowH - 4;
            float nameW = 250;
            float stationW = 0;

            var icons = GetStationIcons(g);
            float ss = ia;
            float sx = r.x + r.width - 18;
            if (icons.Count == 1) sx -= ss + 3;
            foreach (var st in icons)
            {
                Sprite sp = st.GetImage();
                string stName = Readable.GetGroupName(st);
                if (sp != null)
                {
                    float px = sx - ss;
                    var stBaseRect = new Rect(px, r.y, ss, rowH);
                    bool stHovered = !WindowStack.SuppressMain && stBaseRect.Contains(Event.current.mousePosition / UIFramework.Scale);
                    float stSz = stHovered ? ss * 1.4f : ss;
                    float stCX = px + ss / 2f;
                    float stCY = r.y + rowH / 2f;

                    if (_iconBgNormal == null) { _iconBgNormal = TextureDumper.FindTexture("Btn_Item06_White2"); _iconBgHovered = TextureDumper.FindTexture("Btn_Item03_White3"); }
                    var stBg = stHovered && _iconBgHovered != null ? _iconBgHovered : _iconBgNormal;
                    if (stBg != null)
                        GUI.DrawTextureWithTexCoords(new Rect(stCX - stSz / 2f, stCY - stSz / 2f, stSz, stSz), stBg, _iconBgUv);

                    var (dw, dh) = ThemeManager.FitSprite(stSz, sp);
                    ThemeManager.DrawSprite(new Rect(stCX - dw / 2f, stCY - dh / 2f, dw, dh), sp);
                    if (stHovered)
                    { tip = stName; tipMouse = Event.current.mousePosition / UIFramework.Scale; }
                    if (Event.current.type == EventType.MouseDown && Event.current.button == 1 && stBaseRect.Contains(Event.current.mousePosition / UIFramework.Scale))
                    { ItemInfoWindow.Show(st); Event.current.Use(); }
                    sx -= ss + 3;
                }
            }
            stationW = 0;
            if (icons.Count > 0)
                stationW = r.x + r.width - 8 - sx;

            GUI.DrawTexture(new Rect(r.x + ia + 8 + nameW + 2, r.y, 1, rowH), ThemeManager.GetTexture("borderLight"));
            if (stationW > 0)
                GUI.DrawTexture(new Rect(r.x + r.width - stationW - 10, r.y, 1, rowH), ThemeManager.GetTexture("borderLight"));

            var recipe = g.GetRecipe();
            if (recipe == null) return;
            float ix = r.x + ia + 8 + nameW + 10;
            float maxIx = r.x + r.width - stationW - 4;
            UIFramework.DrawIngredientIcons(recipe, r, rowH, ix, maxIx, ref tip, ref tipMouse, (ing) => ItemInfoWindow.Show(ing));
        }

        private void DrawActionButtons()
        {
            UIFramework.Space(6);
            UIFramework.BeginHorizontal();
            GUI.enabled = _selectedItem != null;
            if (UIFramework.Button("UNLOCK", "buttonWide")) UnlockBlueprint();
            GUI.enabled = true;
			UIFramework.Space(100);
            if (UIFramework.Button("UNLOCK ALL !", "buttonWide")) UnlockAllBlueprints();
            UIFramework.FlexibleSpace();
            if (UIFramework.Button("CLOSE", "buttonWide")) ModFramework.Toggle();
            UIFramework.EndHorizontal();
        }
    }
}

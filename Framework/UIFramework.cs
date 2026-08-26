using System;
using System.Collections.Generic;
using SpaceCraft;
using UnityEngine;

namespace CheatMenu.BuildTest
{
    public static class UIFramework
    {
        public static float WindowWidth { get; set; } = 750;
        public static float Scale { get; set; } = 1f;

        public static void BeginHorizontal() { GUILayout.BeginHorizontal(); }

        public static void EndHorizontal() { GUILayout.EndHorizontal(); }

        public static void FlexibleSpace() { GUILayout.FlexibleSpace(); }

        public static void Space(float px) { GUILayout.Space(px); }

        public static void Label(string text, string style = "label")
        {
            GUILayout.Label(text, ThemeManager.GetStyle(style));
        }

        private static Texture2D _closeIcon;

        private static void EnsureCloseIcon()
        {
            if (_closeIcon != null) return;
            _closeIcon = TextureDumper.FindTexture("Icon_Quit_L");
        }

        public static bool Button(string text, string style = "button", params GUILayoutOption[] options)
        {
            if (text == "CLOSE")
            {
                EnsureCloseIcon();
                if (_closeIcon != null)
                    return GUILayout.Button(new GUIContent(text, _closeIcon),
                        ThemeManager.GetStyle("buttonClose"), options);
            }
            return GUILayout.Button(text, ThemeManager.GetStyle(style), options);
        }

        public static bool TabButton(Rect r, string text, string style)
        {
            return GUI.Button(r, text, ThemeManager.GetStyle(style));
        }

        public static bool TabButton(string text, string style, params GUILayoutOption[] options)
        {
            return GUILayout.Button(text, ThemeManager.GetStyle(style), options);
        }

        public static string TextField(string text, string style = "searchField", params GUILayoutOption[] options)
        {
            return GUILayout.TextField(text, ThemeManager.GetStyle(style), options);
        }

        public static void Section(string title)
        {
            Space(4);
            GUILayout.Label(title, ThemeManager.GetStyle("section"), GUILayout.Height(28));
            GUI.DrawTexture(new Rect(12, GUILayoutUtility.GetLastRect().yMax, WindowWidth - 24, 1),
                ThemeManager.GetTexture("borderLight"));
            Space(4);
        }

        public static string SearchField(string text)
        {
            BeginHorizontal();
            GUILayout.Label("SEARCH", ThemeManager.GetStyle("searchLabel"));
            text = GUILayout.TextField(text, ThemeManager.GetStyle("searchField"));
            if (Button("\u2715", "buttonSmall", GUILayout.Width(24), GUILayout.Height(26)))
            {
                text = "";
                GUI.FocusControl(null);
            }
            EndHorizontal();
            return text;
        }

        public static void DrawCategoryTabs(
            List<(string, List<Group>)> categories,
            ref int selectedCategory,
            ref int selectedIndex,
            ref Group selectedItem,
            ref Vector2 scrollPos)
        {
            if (categories == null || categories.Count == 0) return;
            float btnH = 26, pad = 3, availW = WindowWidth - 20;
            int n = categories.Count;

            float maxCatW = 0;
            foreach (var c in categories) { _tmpCatGc.text = c.Item1; float w = GUI.skin.button.CalcSize(_tmpCatGc).x; if (w > maxCatW) maxCatW = w; }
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
                var s = i == selectedCategory ? ThemeManager.GetStyle("tab2On") : ThemeManager.GetStyle("tab2Off");
                if (GUI.Button(new Rect(x, y, btnW, btnH), categories[i].Item1, s))
                { selectedCategory = i; selectedIndex = -1; selectedItem = null; scrollPos = Vector2.zero; }
                x += btnW + pad;
            }
        }

        private static readonly GUIContent _tmpCatGc = new GUIContent();
        private static GUIStyle _vScrollStyle;
        private static GUIStyle _vScrollThumbStyle;
        private static bool _scrollStylesInit;

        private static void EnsureScrollStyles()
        {
            if (_scrollStylesInit) return;
            _scrollStylesInit = true;
            _vScrollStyle = new GUIStyle
            {
                normal = { background = ThemeManager.GetTexture("scrollBg") },
                hover = { background = ThemeManager.GetTexture("scrollBg") },
                active = { background = ThemeManager.GetTexture("scrollBg") },
                focused = { background = ThemeManager.GetTexture("scrollBg") },
                fixedWidth = 10
            };
            _vScrollThumbStyle = new GUIStyle
            {
                normal = { background = ThemeManager.GetTexture("scrollThumb") },
                hover = { background = ThemeManager.GetTexture("scrollThumb") },
                active = { background = ThemeManager.GetTexture("scrollThumb") },
                focused = { background = ThemeManager.GetTexture("scrollThumb") },
                fixedWidth = 10
            };
        }

        public static void BeginScrollView(ref Vector2 scroll)
        {
            EnsureScrollStyles();
            GUI.skin.verticalScrollbar = _vScrollStyle;
            GUI.skin.verticalScrollbarThumb = _vScrollThumbStyle;
            scroll = GUILayout.BeginScrollView(scroll, false, false,
                GUILayout.ExpandHeight(true));
        }

        public static void EndScrollView()
        {
            GUILayout.EndScrollView();
            if (Event.current.type == EventType.Repaint)
            {
                Rect r = GUILayoutUtility.GetLastRect();
                if (r.width <= 0 || r.height <= 0) return;
                var tex = ThemeManager.GetTexture("border");
                GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1), tex);
                GUI.DrawTexture(new Rect(r.x, r.y + r.height - 1, r.width, 1), tex);
                GUI.DrawTexture(new Rect(r.x, r.y, 1, r.height), tex);
                GUI.DrawTexture(new Rect(r.x + r.width - 1, r.y, 1, r.height), tex);
            }
        }

        public static void DrawSearchRow(int index, int selectedIndex, Group group, float rowHeight,
            bool isBlueprint, bool showRawIds, ref string tipText, ref Vector2 tipMouse,
            Action<int, Group> onSelect, System.Action<Group> onIconRightClick = null)
        {
            if (group == null) return;
            bool unlocked = isBlueprint && (group.GetIsGloballyUnlocked() || group.GetUnlockingInfos().GetIsUnlocked());
            bool sel = index == selectedIndex && (!isBlueprint || !unlocked);
            Rect r = GUILayoutUtility.GetRect(SpaceGc, ThemeManager.GetStyle("label"),
                GUILayout.Height(rowHeight), GUILayout.ExpandWidth(true));

            bool hovered = !WindowStack.SuppressMain && r.Contains(Event.current.mousePosition / UIFramework.Scale) && (!isBlueprint || !unlocked);
            Texture2D bg;
            if (sel) bg = ThemeManager.GetTexture("sel");
            else if (hovered) bg = ThemeManager.GetTexture("hover");
            else bg = index % 2 == 0 ? ThemeManager.GetTexture("dark") : ThemeManager.GetTexture("darkAlt");
            GUI.DrawTexture(r, bg);
            if (sel || hovered) ThemeManager.DrawRowCorners(r);

            float ia = rowHeight - 4;
            float iconCX = r.x + 4 + ia / 2f;
            float iconCY = r.y + 2 + ia / 2f;
            var baseIconRect = new Rect(r.x + 4, r.y + 2, ia, ia);
            bool iconHovered = !WindowStack.SuppressMain && baseIconRect.Contains(Event.current.mousePosition / UIFramework.Scale);
            float sz = iconHovered ? ia * 1.4f : ia;

            Sprite ic = group.GetImage();
            if (_iconBgNormal == null) { _iconBgNormal = TextureDumper.FindTexture("Btn_Item06_White2"); _iconBgHovered = TextureDumper.FindTexture("Btn_Item03_White3"); }
            var itemBg = iconHovered && _iconBgHovered != null ? _iconBgHovered : _iconBgNormal;
            if (itemBg != null)
                GUI.DrawTextureWithTexCoords(new Rect(iconCX - sz / 2f, iconCY - sz / 2f, sz, sz), itemBg, _iconBgUv);

            if (ic != null)
            {
                var (dw, dh) = ThemeManager.FitSprite(sz, ic);
                ThemeManager.DrawSprite(new Rect(iconCX - dw / 2f, iconCY - dh / 2f, dw, dh), ic);
            }
            else
                GUI.Label(new Rect(iconCX - sz / 2f, iconCY - sz / 2f, sz, sz), "?");

            if (iconHovered)
            {
                tipText = "?";
                tipMouse = Event.current.mousePosition / UIFramework.Scale;
            }
            if (onIconRightClick != null && Event.current.type == EventType.MouseDown &&
                Event.current.button == 1 && baseIconRect.Contains(Event.current.mousePosition / UIFramework.Scale))
            {
                onIconRightClick(group);
                Event.current.Use();
            }

            var name = Readable.GetGroupName(group);
            if (showRawIds && !string.IsNullOrEmpty(group.GetId()))
                name += " <" + group.GetId() + ">";
            var style = isBlueprint && unlocked ? "labelMuted" : "label";
            GUI.Label(new Rect(r.x + ia + 8, r.y, r.width - ia - 12, rowHeight),
                name, ThemeManager.GetStyle(style));

            if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition / UIFramework.Scale))
            {
                if (Event.current.button == 0 && (!isBlueprint || !unlocked))
                    onSelect(index, group);
                else if (Event.current.button == 1)
                    GUIUtility.systemCopyBuffer = group.GetId();
                Event.current.Use();
            }
        }

        private static GUIStyle _tipStyle;
        private static readonly GUIContent _tipGc = new GUIContent();
        public static readonly GUIContent SpaceGc = new GUIContent(" ");
        private static Texture2D _iconBgNormal;
        private static Texture2D _iconBgHovered;
        private static readonly Rect _iconBgUv = new Rect(0, 0, 1, 1);
        private static Texture2D _ingredientBgTex;
        private static readonly Rect _ingredientBgUv = new Rect(0, 0, 1, 1);

        public static void DrawTooltip(ref string tipText, ref Vector2 tipMouse)
        {
            if (tipText == null || Event.current.type != EventType.Repaint) return;
            if (_tipStyle == null)
            {
                _tipStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 11,
                    padding = new RectOffset(6, 6, 2, 2)
                };
            }
            _tipStyle.normal.background = ThemeManager.GetTexture("dark");
            _tipStyle.normal.textColor = ThemeManager.GetColor("txt");
            _tipGc.text = tipText;
            Vector2 sz = _tipStyle.CalcSize(_tipGc);
            float tx = tipMouse.x + 16;
            if (tx + sz.x > WindowWidth - 10)
                tx = tipMouse.x - sz.x - 16;
            GUI.Box(new Rect(tx, tipMouse.y - 10, sz.x, sz.y), _tipGc, _tipStyle);
        }

        public static void DrawIngredientIcons(Recipe recipe, Rect r, float rowHeight,
            float startX, float maxX, ref string tipText, ref Vector2 tipMouse,
            System.Action<Group> onRightClick = null, bool skipSuppressMain = false)
        {
            if (recipe == null) return;
            var ings = recipe.GetIngredientsGroupInRecipe();
            float isz = rowHeight - 8;
            float ix = startX;
            foreach (var ing in ings)
            {
                if (ing == null) continue;
                if (ix + isz > maxX) break;

                var slotRect = new Rect(ix, r.y + 2, isz, isz);
                bool hovered = (skipSuppressMain || !WindowStack.SuppressMain) && !WindowStack.SuppressItemInfo &&
                    slotRect.Contains(Event.current.mousePosition / UIFramework.Scale);
                float sz = hovered ? isz * 1.4f : isz;
                float cx = ix + isz / 2f;
                float cy = r.y + 2 + isz / 2f;

                if (_ingredientBgTex == null)
                    _ingredientBgTex = TextureDumper.FindTexture("Btn_IconButton04_White3");
                if (_ingredientBgTex != null)
                    GUI.DrawTextureWithTexCoords(new Rect(cx - sz / 2f, cy - sz / 2f, sz, sz), _ingredientBgTex, _ingredientBgUv);

                Sprite ii = ing.GetImage();
                if (ii != null)
                {
                    var (dw, dh) = ThemeManager.FitSprite(sz, ii);
                    ThemeManager.DrawSprite(new Rect(cx - dw / 2f, cy - dh / 2f, dw, dh), ii);
                }
                if (hovered)
                {
                    tipText = Readable.GetGroupName(ing);
                    tipMouse = Event.current.mousePosition / UIFramework.Scale;
                }
                if (onRightClick != null && Event.current.type == EventType.MouseDown &&
                    Event.current.button == 1 && slotRect.Contains(Event.current.mousePosition / UIFramework.Scale))
                {
                    onRightClick(ing);
                    Event.current.Use();
                }
                ix += isz + 2;
            }
        }
    }
}

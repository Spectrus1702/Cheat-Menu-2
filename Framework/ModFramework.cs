using System;
using System.Collections.Generic;
using SpaceCraft;
using UnityEngine;

namespace CheatMenu.BuildTest
{
    public static class ModFramework
    {
        public static BepInEx.Logging.ManualLogSource Logger { get; set; }

        public static bool Visible { get; private set; }
        public static bool NoCollision { get; set; }
        public static bool AutoLoot { get; set; }
        public static bool AlwaysDeconstruct { get; set; }
        public static float LootRange = 15f;
        public static float LootInterval = 1f;

        private static List<IModModule> _modules;
        private static int _selectedTab;
        public static bool ShowRawIds { get; set; }
        private static Rect _windowRect = new Rect(0, 60, 1100, 780);
        private static bool _rectInitialized;

        private static int _resizeDir;
        private static Vector2 _resizeStartMouse;
        private static Rect _resizeStartRect;

        public static string PluginDirectory { get; set; }

        // Cached cloned skin and window style (recreated on theme change)
        private static GUISkin _clonedSkin;
        private static GUIStyle _mainWinStyle;
        private static Texture2D[] _tabIcons = new Texture2D[6];
        private static readonly string[] _tabIconNames = { "icon_logistics_in", "icon_logistics_out", "icon_pin", "UiHammer", "icon_terracomplete", "Icon_Classification" };
        private static readonly float[] _tabIconScales = { 0.85f, 0.85f, 1.1f, 0.75f, 1.1f, 1.2f };
        private static readonly string[] _tabStylePrefixes = { "tabGET", "tabSPAWN", "tabEVENT", "tabBLUEPRINTS", "tabTERRAFORM", "tabMISC" };
        private static bool _tabIconsInit;

        public static void Initialize()
        {
            _modules = ModuleRegistry.DiscoverModules();
            Logger?.LogInfo($"[ModFramework] Discovered {_modules.Count} modules");
            foreach (var m in _modules)
                Logger?.LogInfo($"[ModFramework]   Module: {m.TabName} (priority {m.TabPriority})");
        }

        public static void Toggle()
        {
            Visible = !Visible;
            if (Visible)
            {
                if (!_rectInitialized)
                {
                    _windowRect.x = (Screen.width / UIFramework.Scale) - _windowRect.width - 30;
                    _rectInitialized = true;
                }
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
                GUI.FocusControl(null);
                if (_modules != null && _selectedTab < _modules.Count)
                    _modules[_selectedTab].OnSelected();
            }
            else
            {
                if (_modules != null && _selectedTab < _modules.Count)
                    _modules[_selectedTab].OnDeselected();
                var wh = Managers.GetManager<WindowsHandler>();
                if (wh == null || !wh.GetHasUiOpen())
                    CursorStateManager.SetLockCursorStatus(true);
                ItemInfoWindow.Visible = false;
                PositionManager.SaveWindowVisible = false;
                PositionManager.CreateWindowVisible = false;
                PositionManager.EditingIndex = -1;
            }
        }

        public static void Draw()
        {
            if (!Visible) return;
            if (!ThemeManager.Ready) return;

            UIFramework.WindowWidth = _windowRect.width;
            ThemeManager.EnsureStyles();

            // Cache cloned skin once per theme; destroy old before re-clone on theme change
            if (_clonedSkin == null)
            {
                _clonedSkin = ScriptableObject.Instantiate(GUI.skin);
                ConfigureSkin(_clonedSkin);
            }

            var prevSkin = GUI.skin;
            GUI.skin = _clonedSkin;

            if (_mainWinStyle == null)
            {
                _mainWinStyle = new GUIStyle(GUI.skin.window)
                {
                    normal = { background = ThemeManager.GetTexture("winBg") },
                    onNormal = { background = ThemeManager.GetTexture("winBg") },
                    border = new RectOffset(0, 0, 0, 0),
                    padding = new RectOffset(14, 14, 58, 14)
                };
            }

            _windowRect = GUI.Window(987654, _windowRect, DrawWindow, "", _mainWinStyle);
            WindowStack.MainRect = _windowRect;

            GUI.skin = prevSkin;
        }

        private static void ConfigureSkin(GUISkin skin)
        {
            skin.verticalScrollbar = new GUIStyle(GUI.skin.verticalScrollbar)
            {
                normal = { background = ThemeManager.GetTexture("scrollBg") },
                hover = { background = ThemeManager.GetTexture("scrollBg") },
                active = { background = ThemeManager.GetTexture("scrollBg") },
                focused = { background = ThemeManager.GetTexture("scrollBg") },
                fixedWidth = 10
            };
            skin.verticalScrollbarThumb = new GUIStyle(GUI.skin.verticalScrollbarThumb)
            {
                normal = { background = ThemeManager.GetTexture("scrollThumb") },
                hover = { background = ThemeManager.GetTexture("scrollThumb") },
                active = { background = ThemeManager.GetTexture("scrollThumb") },
                focused = { background = ThemeManager.GetTexture("scrollThumb") },
                fixedWidth = 10
            };
            skin.horizontalScrollbar = new GUIStyle { fixedHeight = 0, margin = new RectOffset(0, 0, 0, 0), normal = { background = ThemeManager.GetTexture("btnBg") } };
            skin.horizontalScrollbarThumb = new GUIStyle { fixedHeight = 0 };
            skin.verticalScrollbarUpButton = new GUIStyle { fixedHeight = 0 };
            skin.verticalScrollbarDownButton = new GUIStyle { fixedHeight = 0 };
            skin.horizontalScrollbarLeftButton = new GUIStyle { fixedWidth = 0 };
            skin.horizontalScrollbarRightButton = new GUIStyle { fixedWidth = 0 };
        }

        private static void DrawWindow(int id)
        {
            float bw = _windowRect.width, bh = _windowRect.height;
            GUI.DrawTexture(new Rect(0, 0, bw, 1), ThemeManager.GetTexture("border"));
            GUI.DrawTexture(new Rect(0, bh - 1, bw, 1), ThemeManager.GetTexture("border"));
            GUI.DrawTexture(new Rect(0, 0, 1, bh), ThemeManager.GetTexture("border"));
            GUI.DrawTexture(new Rect(bw - 1, 0, 1, bh), ThemeManager.GetTexture("border"));

            GUI.Label(new Rect(0, 8, bw, 28), "CHEAT MENU", ThemeManager.GetStyle("title"));
            GUI.Label(new Rect(0, 34, bw, 20),
                PluginInfo.PLUGIN_VERSION + "  (by Spectrus)", ThemeManager.GetStyle("titleSub"));
            GUI.DrawTexture(new Rect(12, 54, bw - 24, 1), ThemeManager.GetTexture("borderLight"));

            if (WindowStack.SuppressMain)
                GUI.enabled = false;

            DrawTopBar();
            _modules[_selectedTab].Draw();

            GUI.enabled = true;
            GUI.DragWindow(new Rect(0, 0, bw, 56));
            HandleResize();
        }

        private static void DrawTopBar()
        {
            UIFramework.BeginHorizontal();
            float tabMinW = 160;
            float tabW = Mathf.Max(tabMinW, (_windowRect.width - 140) / _modules.Count - 4);

            if (!_tabIconsInit)
            {
                _tabIconsInit = true;
                for (int i = 0; i < _tabIconNames.Length && i < 6; i++)
                    _tabIcons[i] = TextureDumper.FindTexture(_tabIconNames[i]);
            }

            for (int i = 0; i < _modules.Count; i++)
            {
                var prefix = _tabStylePrefixes[i];
                var style = i == _selectedTab ? prefix + "On" : prefix + "Off";
                string tabLabel = _modules[i].TabName;
                if (GUILayout.Button(new GUIContent(tabLabel), ThemeManager.GetStyle(style), GUILayout.Width(tabW), GUILayout.Height(30)))
                {
                    _modules[_selectedTab].OnDeselected();
                    _selectedTab = i;
                    _modules[_selectedTab].OnSelected();
                }
                if (Event.current.type == EventType.Repaint && _tabIcons[i] != null)
                {
                    var btnRect = GUILayoutUtility.GetLastRect();
                    var s = ThemeManager.GetStyle(style);
                    float textW = s.CalcSize(new GUIContent(tabLabel)).x;
                    float textStart = btnRect.center.x - textW / 2f;
                    float sz = (btnRect.height - 4) * _tabIconScales[i];
                    float iconX = textStart - sz - 4;

                    bool hovered = btnRect.Contains(Event.current.mousePosition / UIFramework.Scale);
                    bool isOn = i == _selectedTab;
                    Color tint;
                    if (isOn)
                        tint = hovered ? Color.white : ThemeManager.GetColor("icon");
                    else
                        tint = hovered ? Color.white : ThemeManager.GetColor("iconDim");

                    GUI.color = tint;
                    GUI.DrawTexture(new Rect(iconX, btnRect.y + (btnRect.height - sz) / 2f, sz, sz), _tabIcons[i]);
                    GUI.color = Color.white;
                }
            }
            var rawStyle = ShowRawIds ? "rawOn" : "rawOff";
            if (UIFramework.Button("RawID", rawStyle))
                ShowRawIds = !ShowRawIds;
            UIFramework.EndHorizontal();
            float topBarBottom = GUILayoutUtility.GetLastRect().yMax;

            GUI.DrawTexture(new Rect(12, topBarBottom + 2, _windowRect.width - 24, 1),
                ThemeManager.GetTexture("borderLight"));
            UIFramework.Space(4);
        }

        private static void HandleResize()
        {
            float bw = _windowRect.width, bh = _windowRect.height;
            Vector2 mp = Event.current.mousePosition / UIFramework.Scale;

            if (_resizeDir != 0)
            {
                if (Event.current.type == EventType.MouseDrag || Event.current.type == EventType.Repaint)
                {
                    Vector2 delta = mp - _resizeStartMouse;
                    switch (_resizeDir)
                    {
                        case 1:
                            float nw = _resizeStartRect.width - delta.x;
                            if (nw >= 450) { _windowRect.x = _resizeStartRect.x + delta.x; _windowRect.width = nw; }
                            break;
                        case 2: _windowRect.width = Mathf.Max(450, _resizeStartRect.width + delta.x); break;
                        case 3:
                            float nh = _resizeStartRect.height - delta.y;
                            if (nh >= 380) { _windowRect.y = _resizeStartRect.y + delta.y; _windowRect.height = nh; }
                            break;
                        case 4: _windowRect.height = Mathf.Max(380, _resizeStartRect.height + delta.y); break;
                        case 5:
                            nw = _resizeStartRect.width - delta.x;
                            if (nw >= 450) { _windowRect.x = _resizeStartRect.x + delta.x; _windowRect.width = nw; }
                            nh = _resizeStartRect.height - delta.y;
                            if (nh >= 380) { _windowRect.y = _resizeStartRect.y + delta.y; _windowRect.height = nh; }
                            break;
                        case 6:
                            _windowRect.width = Mathf.Max(450, _resizeStartRect.width + delta.x);
                            nh = _resizeStartRect.height - delta.y;
                            if (nh >= 380) { _windowRect.y = _resizeStartRect.y + delta.y; _windowRect.height = nh; }
                            break;
                        case 7:
                            nw = _resizeStartRect.width - delta.x;
                            if (nw >= 450) { _windowRect.x = _resizeStartRect.x + delta.x; _windowRect.width = nw; }
                            _windowRect.height = Mathf.Max(380, _resizeStartRect.height + delta.y);
                            break;
                        case 8:
                            _windowRect.width = Mathf.Max(450, _resizeStartRect.width + delta.x);
                            _windowRect.height = Mathf.Max(380, _resizeStartRect.height + delta.y);
                            break;
                    }
                    Event.current.Use();
                }
                if (Event.current.rawType == EventType.MouseUp) { _resizeDir = 0; Event.current.Use(); }
                return;
            }

            float margin = 8;
            bool nearL = mp.x < margin, nearR = mp.x > bw - margin;
            bool nearT = mp.y < margin, nearB = mp.y > bh - margin;
            int dir = nearL && nearT ? 5 : nearR && nearT ? 6
                : nearL && nearB ? 7 : nearR && nearB ? 8
                : nearL ? 1 : nearR ? 2 : nearT ? 3 : nearB ? 4 : 0;

            if (dir != 0 && Event.current.type == EventType.MouseDown)
            {
                _resizeDir = dir;
                _resizeStartMouse = mp;
                _resizeStartRect = _windowRect;
                Event.current.Use();
            }


        }
    }
}

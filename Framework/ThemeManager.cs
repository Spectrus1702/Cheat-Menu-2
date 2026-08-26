using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace CheatMenu.BuildTest
{
    public static class ThemeManager
    {
        public static BepInEx.Logging.ManualLogSource Logger { get; set; }

        private static readonly Dictionary<string, Color> _colors = new Dictionary<string, Color>();
        private static readonly Dictionary<string, GUIStyle> _styles = new Dictionary<string, GUIStyle>();
        private static readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>();
        private static string _currentThemeName = "Default";
        private static string _pluginDir;
        private static bool _stylesBuilt;

        public static bool Ready { get; private set; }

        public static string ThemesSubfolder { get; set; } = "";
        public static string CurrentThemeKey { get; private set; } = "";

        public static void Load(string pluginDirectory, string themeName)
        {
            _pluginDir = pluginDirectory;
            CurrentThemeKey = themeName;
            _colors.Clear();
            _styles.Clear();
            _textures.Clear();
            _stylesBuilt = false;
            Ready = false;

            string path = string.IsNullOrEmpty(ThemesSubfolder)
                ? Path.Combine(pluginDirectory, themeName + ".theme")
                : Path.Combine(pluginDirectory, ThemesSubfolder, themeName + ".theme");
            Logger?.LogInfo($"[ThemeManager] Looking for theme at: {path}");

            if (!File.Exists(path))
            {
                Logger?.LogInfo("[ThemeManager] Theme file not found, loading defaults");
                LoadDefaults();
                return;
            }

            try
            {
                Logger?.LogInfo("[ThemeManager] Loading theme file...");
                var lines = File.ReadAllLines(path);
                string section = "";
                foreach (var raw in lines)
                {
                    var line = raw.Trim();
                    if (string.IsNullOrEmpty(line) || line.StartsWith("//") || line.StartsWith("#"))
                        continue;
                    if (line.StartsWith("[") && line.EndsWith("]"))
                    {
                        section = line.Substring(1, line.Length - 2).ToLower();
                        continue;
                    }
                    int eq = line.IndexOf('=');
                    if (eq < 0) continue;
                    var key = line.Substring(0, eq).Trim();
                    var val = line.Substring(eq + 1).Trim();
                    if (string.IsNullOrEmpty(key)) continue;

                    switch (section)
                    {
                        case "info":
                            if (key == "name") _currentThemeName = val;
                            break;
                        case "color":
                            ParseHexColor(val, out var col);
                            _colors[key] = col;
                            break;
                    }
                }

                GenerateTextures();
                Ready = true;
                Logger?.LogInfo($"[ThemeManager] Theme '{_currentThemeName}' loaded ({_colors.Count} colors, {_textures.Count} textures)");
            }
            catch (Exception e)
            {
                Logger?.LogInfo("[ThemeManager] Failed to load theme: " + e.Message);
                LoadDefaults();
            }
        }

        private static bool ParseHexColor(string hex, out Color color)
        {
            color = Color.white;
            hex = hex.TrimStart('#');
            if (hex.Length < 6) return false;
            if (!uint.TryParse(hex.Substring(0, 6), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb))
                return false;
            float r = ((rgb >> 16) & 0xFF) / 255f;
            float g = ((rgb >> 8) & 0xFF) / 255f;
            float b = (rgb & 0xFF) / 255f;
            float a = 1f;
            if (hex.Length >= 8 && uint.TryParse(hex.Substring(6, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var alpha))
                a = alpha / 255f;
            color = new Color(r, g, b, a);
            return true;
        }

        private static void LoadDefaults()
        {
            _currentThemeName = "Default";
            if (string.IsNullOrEmpty(CurrentThemeKey)) CurrentThemeKey = "Default";
            SetColor("winBg", 0.10f, 0.11f, 0.14f);
            SetColor("dark", 0.14f, 0.15f, 0.17f);
            SetColor("darkAlt", 0.16f, 0.17f, 0.19f);
            SetColor("hover", 0.22f, 0.24f, 0.28f);
            SetColor("sel", 0.15f, 0.35f, 0.55f);
            SetColor("btnBg", 0.12f, 0.13f, 0.15f);
            SetColor("accent", 0.2f, 0.55f, 0.9f);
            SetColor("border", 0.35f, 0.38f, 0.42f);
            SetColor("borderLight", 0.22f, 0.24f, 0.27f);
            SetColor("txt", 0.85f, 0.85f, 0.85f);
			SetColor("icon", 0.75f, 0.75f, 0.75f);
            SetColor("txtDim", 0.6f, 0.6f, 0.6f);
			SetColor("iconDim", 0.45f, 0.45f, 0.45f);
            SetColor("txtMuted", 0.66f, 0.66f, 0.66f);
            SetColor("txtGold", 1f, 0.85f, 0.5f);
            SetColor("toggleOn", 0.45f, 0.75f, 1.0f);
            SetColor("amber", 0.5f, 0.3f, 0.1f);
            SetColor("scrollBg", 0.08f, 0.09f, 0.10f);
            SetColor("scrollThumb", 0.40f, 0.42f, 0.45f);
            GenerateTextures();
            Ready = true;
        }

        private static void SetColor(string name, float r, float g, float b, float a = 1f)
        {
            _colors[name] = new Color(r, g, b, a);
        }

        private static void GenerateTextures()
        {
            _textures["dark"] = Make1(GetColor("dark"));
            _textures["darkAlt"] = Make1(GetColor("darkAlt"));
            _textures["hover"] = Make1(GetColor("hover"));
            _textures["sel"] = Make1(GetColor("sel"));
            _textures["btnBg"] = Make1(GetColor("btnBg"));
            _textures["winBg"] = Make1(GetColor("winBg"));
            _textures["accent"] = Make1(GetColor("accent"));
            _textures["border"] = Make1(GetColor("border"));
            _textures["borderLight"] = Make1(GetColor("borderLight"));
            _textures["amber"] = Make1(GetColor("amber"));
            _textures["scrollBg"] = Make1(GetColor("scrollBg"));
            _textures["scrollThumb"] = Make1(GetColor("scrollThumb"));
            _textures["btnB"] = Make3(GetColor("btnBg"), GetColor("borderLight"));
            _textures["hoverB"] = Make3(GetColor("hover"), GetColor("borderLight"));
            _textures["selB"] = Make3(GetColor("sel"), GetColor("borderLight"));
        }

        private static void BuildStyles()
        {
            var btn = new GUIStyle(GUI.skin.button)
            {
                fontSize = 13, fontStyle = FontStyle.Bold, fixedHeight = 28,
                alignment = TextAnchor.MiddleCenter, padding = new RectOffset(0, 0, 0, 0),
                normal = { background = GetTexture("btnB"), textColor = GetColor("txt") },
                hover = { background = GetTexture("hoverB"), textColor = Color.white },
                active = { background = GetTexture("selB"), textColor = Color.white },
                border = new RectOffset(1, 1, 1, 1), margin = new RectOffset(5, 5, 5, 5)
            };
            _styles["button"] = btn;
            _styles["buttonWide"] = new GUIStyle(btn) { fixedWidth = 110 };
            _styles["buttonSmall"] = new GUIStyle(btn) { fontSize = 13, fixedHeight = 26, fixedWidth = 26 };
            _styles["buttonClose"] = new GUIStyle(btn) { fixedWidth = 110, imagePosition = ImagePosition.ImageLeft, padding = new RectOffset(0, 10, 0, 0) };
            _styles["toggleOn"] = new GUIStyle(btn) { normal = { background = GetTexture("selB"), textColor = GetColor("txt") }, hover = { background = GetTexture("selB"), textColor = Color.white } };

            var tab1Off = new GUIStyle(btn) { fontSize = 14, fixedHeight = 30, normal = { textColor = GetColor("txtDim") } };
            var tab1On = new GUIStyle(btn) { fontSize = 14, fixedHeight = 30, normal = { background = GetTexture("selB"), textColor = GetColor("txt") }, hover = { background = GetTexture("selB"), textColor = Color.white } };
            _styles["tab1Off"] = tab1Off;
            _styles["tab1On"] = tab1On;
			
			var tabGETOff = new GUIStyle(tab1Off) { padding = new RectOffset(0, -21, 0, 0) };
			var tabGETOn = new GUIStyle(tab1On) { padding = new RectOffset(0, -21, 0, 0) };
			var tabSPAWNOff = new GUIStyle(tab1Off) { padding = new RectOffset(0, -27, 0, 0) };
			var tabSPAWNOn = new GUIStyle(tab1On) { padding = new RectOffset(0, -27, 0, 0) };
			var tabEVENTOff = new GUIStyle(tab1Off) { padding = new RectOffset(0, -25, 0, 0) };
			var tabEVENTOn = new GUIStyle(tab1On) { padding = new RectOffset(0, -25, 0, 0) };
			var tabBLUEPRINTSOff = new GUIStyle(tab1Off) { padding = new RectOffset(0, -20, 0, 0) };
			var tabBLUEPRINTSOn = new GUIStyle(tab1On) { padding = new RectOffset(0, -20, 0, 0) };
			var tabTERRAFORMOff = new GUIStyle(tab1Off) { padding = new RectOffset(0, -32, 0, 0) };
			var tabTERRAFORMOn = new GUIStyle(tab1On) { padding = new RectOffset(0, -32, 0, 0) };
			var tabMISCOff = new GUIStyle(tab1Off) { padding = new RectOffset(0, -27, 0, 0) };
			var tabMISCOn = new GUIStyle(tab1On) { padding = new RectOffset(0, -27, 0, 0) };
            _styles["tabGETOff"] = tabGETOff;
            _styles["tabGETOn"] = tabGETOn;
            _styles["tabSPAWNOff"] = tabSPAWNOff;
            _styles["tabSPAWNOn"] = tabSPAWNOn;
            _styles["tabEVENTOff"] = tabEVENTOff;
            _styles["tabEVENTOn"] = tabEVENTOn;
            _styles["tabBLUEPRINTSOff"] = tabBLUEPRINTSOff;
            _styles["tabBLUEPRINTSOn"] = tabBLUEPRINTSOn;
            _styles["tabTERRAFORMOff"] = tabTERRAFORMOff;
            _styles["tabTERRAFORMOn"] = tabTERRAFORMOn;
            _styles["tabMISCOff"] = tabMISCOff;
            _styles["tabMISCOn"] = tabMISCOn;

            var tab2Off = new GUIStyle(tab1Off) { fontSize = 13, fixedHeight = 26, margin = new RectOffset(0, 0, 0, 0) };
            var tab2On = new GUIStyle(tab1On) { fontSize = 13, fixedHeight = 26, margin = new RectOffset(0, 0, 0, 0) };
            _styles["tab2Off"] = tab2Off;
            _styles["tab2On"] = tab2On;

            var tab3Off = new GUIStyle(tab1Off) { fontSize = 12, fixedHeight = 22, margin = new RectOffset(0, 0, 0, 0) };
            var tab3On = new GUIStyle(tab1On) { fontSize = 12, fixedHeight = 22, margin = new RectOffset(0, 0, 0, 0) };
            _styles["tab3Off"] = tab3Off;
            _styles["tab3On"] = tab3On;

            _styles["label"] = new GUIStyle(GUI.skin.label)
            { alignment = TextAnchor.MiddleLeft, fontSize = 13, normal = { textColor = GetColor("txt") } };
            _styles["labelDim"] = new GUIStyle(GUI.skin.label)
            { alignment = TextAnchor.MiddleLeft, fontSize = 13, normal = { textColor = GetColor("txtDim") } };
            _styles["labelMuted"] = new GUIStyle(GUI.skin.label)
            { alignment = TextAnchor.MiddleLeft, fontSize = 13, normal = { textColor = GetColor("txtMuted") } };
            _styles["section"] = new GUIStyle(GUI.skin.label)
            { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = GetColor("accent") } };
            _styles["title"] = new GUIStyle(GUI.skin.label)
            { alignment = TextAnchor.MiddleCenter, fontSize = 22, fontStyle = FontStyle.Bold, normal = { textColor = GetColor("txt") } };
            _styles["titleSub"] = new GUIStyle(GUI.skin.label)
            { alignment = TextAnchor.MiddleCenter, fontSize = 13, normal = { textColor = GetColor("txtDim") } };

            _styles["rawOff"] = new GUIStyle(btn) { fontSize = 11, fixedHeight = 30, fixedWidth = 78, normal = { background = GetTexture("btnB"), textColor = GetColor("txtDim") } };
            _styles["rawOn"] = new GUIStyle(_styles["rawOff"]) { normal = { background = GetTexture("selB"), textColor = GetColor("txt") } };

            var toggleBtn = new GUIStyle(_styles["rawOff"])
            {
                fontSize = 12,
                hover = { background = GetTexture("hoverB"), textColor = GetColor("txt") },
                active = { background = GetTexture("selB"), textColor = GetColor("txt") },
                onNormal = { background = GetTexture("selB"), textColor = GetColor("txt") },
                onHover = { background = GetTexture("selB"), textColor = GetColor("txt") },
            };
            toggleBtn.onActive = toggleBtn.active;
            _styles["toggleBtn"] = toggleBtn;

            _styles["searchField"] = new GUIStyle(GUI.skin.textField)
            {
                fontSize = 13, fixedHeight = 26, alignment = TextAnchor.MiddleCenter, padding = new RectOffset(0, 0, 0, 0),
                normal = { background = GetTexture("btnBg"), textColor = GetColor("txt") },
                hover = { background = GetTexture("btnBg"), textColor = GetColor("txt") },
                active = { background = GetTexture("btnBg"), textColor = GetColor("txt") },
                focused = { background = GetTexture("btnBg"), textColor = GetColor("txt") },
                onNormal = { background = GetTexture("btnBg"), textColor = GetColor("txt") },
                onHover = { background = GetTexture("btnBg"), textColor = GetColor("txt") },
                onActive = { background = GetTexture("btnBg"), textColor = GetColor("txt") },
                onFocused = { background = GetTexture("btnBg"), textColor = GetColor("txt") },
                border = new RectOffset(1, 1, 1, 1)
            };
            _styles["searchLabel"] = new GUIStyle(GUI.skin.label)
            { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, normal = { textColor = GetColor("txtDim") }, fixedWidth = 62, fixedHeight = 26 };

            _styles["storyBold"] = new GUIStyle(GUI.skin.label)
            { fontStyle = FontStyle.Bold, fontSize = 13, alignment = TextAnchor.MiddleLeft, normal = { textColor = GetColor("txt") } };
            _styles["storyNorm"] = new GUIStyle(GUI.skin.label)
            { fontSize = 13, alignment = TextAnchor.MiddleLeft, normal = { textColor = GetColor("txt") } };
            _styles["storyNormMuted"] = new GUIStyle(GUI.skin.label)
            { fontSize = 13, alignment = TextAnchor.MiddleLeft, normal = { textColor = GetColor("txtMuted") } };

            // --- Shared popup window styles ---
            _styles["popupWindow"] = new GUIStyle(GUI.skin.window)
            {
                normal = { background = GetTexture("winBg"), textColor = GetColor("txt") },
                onNormal = { background = GetTexture("winBg"), textColor = GetColor("txt") },
                border = new RectOffset(0, 0, 0, 0),
                padding = new RectOffset(10, 10, 36, 10),
                fontSize = 14, fontStyle = FontStyle.Bold
            };

            _styles["popupTitle"] = new GUIStyle(GUI.skin.label)
            { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = GetColor("txt") } };

            _styles["popupLabel"] = new GUIStyle(GUI.skin.label)
            { fontSize = 13, normal = { textColor = GetColor("txtDim") }, alignment = TextAnchor.MiddleLeft };

            _styles["popupField"] = new GUIStyle(GUI.skin.textField)
            {
                fontSize = 13, fixedHeight = 24,
                normal = { background = GetTexture("btnBg"), textColor = GetColor("txt") },
                hover = { background = GetTexture("btnBg"), textColor = GetColor("txt") },
                active = { background = GetTexture("btnBg"), textColor = GetColor("txt") },
                focused = { background = GetTexture("btnBg"), textColor = GetColor("txt") },
                onNormal = { background = GetTexture("btnBg"), textColor = GetColor("txt") },
                onHover = { background = GetTexture("btnBg"), textColor = GetColor("txt") },
                onActive = { background = GetTexture("btnBg"), textColor = GetColor("txt") },
                onFocused = { background = GetTexture("btnBg"), textColor = GetColor("txt") },
                border = new RectOffset(1, 1, 1, 1)
            };

            _styles["popupFieldBox"] = new GUIStyle(GUI.skin.box)
            {
                fontSize = 13, alignment = TextAnchor.MiddleLeft, fixedHeight = 24,
                padding = new RectOffset(6, 6, 0, 0),
                normal = { background = GetTexture("dark"), textColor = GetColor("txt") },
                hover = { background = GetTexture("hover"), textColor = GetColor("txt") },
                border = new RectOffset(1, 1, 1, 1)
            };

            _styles["popupBtn"] = new GUIStyle(GUI.skin.button)
            {
                fontSize = 13, fontStyle = FontStyle.Bold, fixedHeight = 24,
                alignment = TextAnchor.MiddleCenter,
                normal = { background = GetTexture("btnB"), textColor = GetColor("txtDim") },
                hover = { background = GetTexture("hoverB"), textColor = Color.white },
                active = { background = GetTexture("selB"), textColor = Color.white },
                border = new RectOffset(1, 1, 1, 1), margin = new RectOffset(2, 2, 2, 2)
            };

            _styles["popupDrpBg"] = new GUIStyle(GUI.skin.box)
            { normal = { background = GetTexture("darkAlt") }, border = new RectOffset(1, 1, 1, 1) };

            _styles["popupDrpItem"] = new GUIStyle(GUI.skin.box)
            {
                fontSize = 12, alignment = TextAnchor.MiddleLeft, fixedHeight = 22,
                padding = new RectOffset(6, 6, 0, 0),
                normal = { background = GetTexture("darkAlt"), textColor = GetColor("txt") },
                border = new RectOffset(0, 0, 0, 0)
            };

            _styles["popupDrpHover"] = new GUIStyle(GUI.skin.box)
            {
                fontSize = 12, alignment = TextAnchor.MiddleLeft, fixedHeight = 22,
                padding = new RectOffset(6, 6, 0, 0),
                normal = { background = GetTexture("hover"), textColor = Color.white },
                border = new RectOffset(0, 0, 0, 0)
            };

            _styles["popupDrpSel"] = new GUIStyle(GUI.skin.box)
            {
                fontSize = 12, alignment = TextAnchor.MiddleLeft, fixedHeight = 22,
                padding = new RectOffset(6, 6, 0, 0),
                normal = { background = GetTexture("sel"), textColor = Color.white },
                border = new RectOffset(0, 0, 0, 0)
            };
        }

        private static Texture2D Make1(Color c)
        {
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        private static Texture2D Make3(Color fill, Color border)
        {
            var t = new Texture2D(3, 3);
            var px = new Color[9];
            for (int i = 0; i < 9; i++)
                px[i] = i == 4 ? fill : border;
            t.SetPixels(px);
            t.Apply();
            t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        public static void EnsureStyles()
        {
            if (_stylesBuilt) return;
            BuildStyles();
            _stylesBuilt = true;
            Logger?.LogInfo($"[ThemeManager] Styles built ({_styles.Count} styles)");
        }

        public static Color GetColor(string name) =>
            _colors.TryGetValue(name, out var c) ? c : Color.white;

        public static GUIStyle GetStyle(string name)
        {
            EnsureStyles();
            return _styles.TryGetValue(name, out var s) ? s : GUI.skin.label;
        }

        public static Texture2D GetTexture(string name) =>
            _textures.TryGetValue(name, out var t) ? t : null;

        public static void DrawSprite(Rect r, Sprite s)
        {
            if (s?.texture == null) return;
            var t = s.texture;
            var sr = s.rect;
            GUI.DrawTextureWithTexCoords(r, t, new Rect(
                sr.x / t.width, sr.y / t.height,
                sr.width / t.width, sr.height / t.height));
        }

        public static (float w, float h) FitSprite(float area, Sprite s)
        {
            float asp = s.rect.width / Mathf.Max(1, s.rect.height);
            return asp > 1f ? (area - 2, (area - 2) / asp) : ((area - 2) * asp, area - 2);
        }

        public static void DrawCorner(float x, float y, float len, bool flipX = false, bool flipY = false)
        {
            var tex = GetTexture("accent");
            GUI.DrawTexture(new Rect(flipX ? x - len : x, y, len, 1), tex);
            GUI.DrawTexture(new Rect(x, flipY ? y - len : y, 1, len), tex);
        }

        public static void DrawRowCorners(Rect r, float len = 5)
        {
            DrawCorner(r.x + 2, r.y + 2, len);
            DrawCorner(r.x + r.width - 2, r.y + 2, len, true);
            DrawCorner(r.x + 2, r.y + r.height - 2, len, false, true);
            DrawCorner(r.x + r.width - 2, r.y + r.height - 2, len, true, true);
        }
    }
}

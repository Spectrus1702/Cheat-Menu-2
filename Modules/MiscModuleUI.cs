using SpaceCraft;
using Unity.Netcode;
using UnityEngine;

namespace CheatMenu.BuildTest
{
    public partial class MiscModule
    {
        private GUIStyle _tpPlanetStyle, _tpTextStyle, _tpCoordStyle;
        private int _activeMiscTab;
        private static readonly string[] _miscTabNames = { "Player", "Time", "Teleport" };
        private static GUIStyle _clockStyle;

        public void Draw()
        {
            _instance = this;

            DrawMiscTabBar();

            UIFramework.BeginScrollView(ref _scrollPos);

            switch (_activeMiscTab)
            {
                case 0: DrawPlayerSection(); break;
                case 1: DrawTimeSection(); break;
                case 2: DrawTeleportSection(); break;
            }

            UIFramework.EndScrollView();

            SaveState();

            UIFramework.Space(6);
            UIFramework.BeginHorizontal();
            UIFramework.FlexibleSpace();
            if (UIFramework.Button("CLOSE", "buttonWide")) ModFramework.Toggle();
            UIFramework.EndHorizontal();
        }

        private static readonly GUIContent _tmpTabGc = new GUIContent();

        private void DrawMiscTabBar()
        {
            float btnH = 26, pad = 3, availW = UIFramework.WindowWidth - 20;
            int n = _miscTabNames.Length;

            float maxW = 0;
            for (int i = 0; i < n; i++)
            {
                _tmpTabGc.text = _miscTabNames[i];
                float w = GUI.skin.button.CalcSize(_tmpTabGc).x;
                if (w > maxW) maxW = w;
            }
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
                if (GUI.Button(new Rect(x, y, btnW, btnH), _miscTabNames[i],
                    ThemeManager.GetStyle(i == _activeMiscTab ? "tab2On" : "tab2Off")))
                {
                    _activeMiscTab = i;
                    _scrollPos = Vector2.zero;
                }
                x += btnW + pad;
            }
        }

        private void DrawPlayerSection()
        {
            InitAutoCrafterDefaults();

            float rowH = 34, insetY = 4;
            var winBg = ThemeManager.GetTexture("winBg");
            int rowIdx = 0;

            // GOD MODE
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                string desc = _godMode ? "Stats frozen at max" : "Stats normal";
                GUI.Label(new Rect(r.x + 8, r.y, 120, r.height), "GOD MODE", ThemeManager.GetStyle("label"));
                if (GUI.Button(new Rect(r.x + 150, r.y + insetY, 54, 26), _godMode ? "ON" : "OFF", ThemeManager.GetStyle(_godMode ? "toggleOn" : "button"))) { _godMode = !_godMode; ApplyGodMode(); }
                GUI.Label(new Rect(r.x + 238, r.y, r.width - 226, r.height), desc, ThemeManager.GetStyle("labelDim"));
            }

            // NO FALL DAMAGE
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                string desc = _noFallDamage ? "Fall damage disabled" : "Fall damage normal";
                GUI.Label(new Rect(r.x + 8, r.y, 140, r.height), "NO FALL DMG", ThemeManager.GetStyle("label"));
                if (GUI.Button(new Rect(r.x + 150, r.y + insetY, 54, 26), _noFallDamage ? "ON" : "OFF", ThemeManager.GetStyle(_noFallDamage ? "toggleOn" : "button"))) { _noFallDamage = !_noFallDamage; ApplyNoFallDamage(); }
                GUI.Label(new Rect(r.x + 238, r.y, r.width - 226, r.height), desc, ThemeManager.GetStyle("labelDim"));
            }

            // FREE CRAFT
            {
                var gs = Managers.GetManager<GameSettingsHandler>()?.GetCurrentGameSettings();
                if (gs == null) return;
                _freeCraft = gs.GetFreeCraft();
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                string desc = _freeCraft ? "Craft without ingredients" : "Normal crafting";
                var gsHandler = Managers.GetManager<GameSettingsHandler>();
                bool gsIsServer = gsHandler != null && gsHandler.IsServer;
                GUI.Label(new Rect(r.x + 8, r.y, 120, r.height), "FREE CRAFT", ThemeManager.GetStyle("label"));
                GUI.enabled = gsIsServer;
                if (GUI.Button(new Rect(r.x + 150, r.y + insetY, 54, 26), _freeCraft ? "ON" : "OFF", ThemeManager.GetStyle(_freeCraft ? "toggleOn" : "button")))
                { _freeCraft = !_freeCraft; gs.SetFreeCraft(_freeCraft); }
                GUI.enabled = true;
                GUI.Label(new Rect(r.x + 238, r.y, r.width - 226, r.height), gsIsServer ? desc : "(Host only)", ThemeManager.GetStyle("labelDim"));
            }

            // ALWAYS DECONSTRUCT
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                bool ad = ModFramework.AlwaysDeconstruct;
                string desc = ad ? "Containers deconstruct with items" : "Normal deconstruct rules";
                GUI.Label(new Rect(r.x + 8, r.y, 160, r.height), "DECONSTRUCT", ThemeManager.GetStyle("label"));
                if (GUI.Button(new Rect(r.x + 150, r.y + insetY, 54, 26), ad ? "ON" : "OFF", ThemeManager.GetStyle(ad ? "toggleOn" : "button"))) { ModFramework.AlwaysDeconstruct = !ad; }
                GUI.Label(new Rect(r.x + 238, r.y, r.width - 226, r.height), desc, ThemeManager.GetStyle("labelDim"));
            }

            // NO COLLISION
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                bool nc = ModFramework.NoCollision;
                string desc = nc ? "Ghosts ignore collisions" : "Normal placement";
                GUI.Label(new Rect(r.x + 8, r.y, 120, r.height), "NO COLLISION", ThemeManager.GetStyle("label"));
                if (GUI.Button(new Rect(r.x + 150, r.y + insetY, 54, 26), nc ? "ON" : "OFF", ThemeManager.GetStyle(nc ? "toggleOn" : "button"))) { ModFramework.NoCollision = !nc; }
                GUI.Label(new Rect(r.x + 238, r.y, r.width - 226, r.height), desc, ThemeManager.GetStyle("labelDim"));
            }

            // AUTO LOOT
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                var b = ThemeManager.GetStyle("buttonSmall");
                var s = ThemeManager.GetStyle("searchField");
                var l = ThemeManager.GetStyle("labelDim");
                float cy = r.y + insetY, g = 2;
                float sepX = r.x + 400;

                bool al = ModFramework.AutoLoot;
                GUI.Label(new Rect(r.x + 8, r.y, 120, r.height), "AUTO LOOT", ThemeManager.GetStyle("label"));
                if (GUI.Button(new Rect(r.x + 150, cy, 54, 26), al ? "ON" : "OFF", ThemeManager.GetStyle(al ? "toggleOn" : "button"))) { ModFramework.AutoLoot = !al; }
                string desc = al ? "Auto-loot enabled" : "Auto-loot disabled";
                GUI.Label(new Rect(r.x + 238, r.y, sepX - 246, r.height), desc, l);

                float cx = sepX + 8;
                GUI.Label(new Rect(cx, r.y, 48, r.height), "Range:", l); cx += 48 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) ModFramework.LootRange = Mathf.Max(1f, ModFramework.LootRange - 1f); cx += 24 + g;
                string rt = GUI.TextField(new Rect(cx, cy, 36, 26), ((int)ModFramework.LootRange).ToString(), s);
                if (int.TryParse(rt, out int rv) && rv >= 1 && rv <= 500) ModFramework.LootRange = rv; cx += 34 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) ModFramework.LootRange = Mathf.Min(500f, ModFramework.LootRange + 1f); cx += 22 + g;
                cx += 5; GUI.Label(new Rect(cx, r.y, 16, r.height), "m", l); cx += 16 + g;

                cx += 15;GUI.Label(new Rect(cx, r.y, 54, r.height), "Interval:", l); cx += 54 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) ModFramework.LootInterval = Mathf.Max(0.1f, Mathf.Round((ModFramework.LootInterval - 0.1f) * 10f) / 10f); cx += 24 + g;
                string it = GUI.TextField(new Rect(cx, cy, 36, 26), ModFramework.LootInterval.ToString("F1"), s);
                if (float.TryParse(it, out float f) && f >= 0.1f && f <= 60f) ModFramework.LootInterval = f; cx += 34 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) ModFramework.LootInterval = Mathf.Min(60f, Mathf.Round((ModFramework.LootInterval + 0.1f) * 10f) / 10f); cx += 27 + g;
                GUI.Label(new Rect(cx, r.y, 16, r.height), "s", l);
            }

            // FLY MODE
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                var b = ThemeManager.GetStyle("buttonSmall");
                var s = ThemeManager.GetStyle("searchField");
                var l = ThemeManager.GetStyle("labelDim");
                float cy = r.y + insetY, g = 2;
                float sepX = r.x + 400;

                GUI.Label(new Rect(r.x + 8, r.y, 100, r.height), "FLY MODE", ThemeManager.GetStyle("label"));
                if (GUI.Button(new Rect(r.x + 150, cy, 54, 26), _flyMode ? "ON" : "OFF", ThemeManager.GetStyle(_flyMode ? "toggleOn" : "button"))) { _flyMode = !_flyMode; ApplyFlyMode(); }
                if (Event.current.type == EventType.MouseDown && Event.current.button == 1 && new Rect(r.x + 150, cy, 54, 26).Contains(Event.current.mousePosition / UIFramework.Scale))
                { _flyMode = false; ApplyFlyMode(); Event.current.Use(); }
                //{ _flyMode = false; ApplyFlyMode(); Event.current.Use(); }
                string desc = _flyMode ? "Free flight enabled" : "Flight disabled";
                GUI.Label(new Rect(r.x + 238, r.y, sepX - 246, r.height), desc, l);

                float cx = sepX + 8;
                GUI.Label(new Rect(cx, r.y, 48, r.height), "Speed:", l); cx += 48 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) _flySpeed = Mathf.Max(10f, _flySpeed - 10f); cx += 24 + g;
                string fs = GUI.TextField(new Rect(cx, cy, 36, 26), _flySpeed.ToString("F0"), s);
                if (float.TryParse(fs, out float fv) && fv >= 10f && fv <= 500f) _flySpeed = fv; cx += 34 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) _flySpeed = Mathf.Min(500f, _flySpeed + 10f); cx += 22 + g;
                cx += 5; GUI.Label(new Rect(cx, r.y, 16, r.height), "x", l);
            }

            // JETPACK
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                var b = ThemeManager.GetStyle("buttonSmall");
                var s = ThemeManager.GetStyle("searchField");
                var l = ThemeManager.GetStyle("labelDim");
                float cy = r.y + insetY, g = 2;
                float sepX = r.x + 400;

                GUI.Label(new Rect(r.x + 8, r.y, 100, r.height), "JETPACK", ThemeManager.GetStyle("label"));
                if (GUI.Button(new Rect(r.x + 150, cy, 54, 26), _jetpackOverride ? "ON" : "OFF", ThemeManager.GetStyle(_jetpackOverride ? "toggleOn" : "button"))) { _jetpackOverride = !_jetpackOverride; }
                string desc = _jetpackOverride ? "Overridden" : "Normal";
                GUI.Label(new Rect(r.x + 238, r.y, sepX - 246, r.height), desc, l);

                float cx = sepX + 8;
                GUI.Label(new Rect(cx, r.y, 48, r.height), "Speed:", l); cx += 48 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) _jetpackSpeed = Mathf.Max(1f, _jetpackSpeed - 1f); cx += 24 + g;
                string js = GUI.TextField(new Rect(cx, cy, 36, 26), _jetpackSpeed.ToString("F0"), s);
                if (float.TryParse(js, out float jsv) && jsv >= 1f && jsv <= 20f) _jetpackSpeed = jsv; cx += 34 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) _jetpackSpeed = Mathf.Min(20f, _jetpackSpeed + 1f); cx += 22 + g;
                cx += 5; GUI.Label(new Rect(cx, r.y, 16, r.height), "x", l); cx += 16 + g;

                cx += 15;GUI.Label(new Rect(cx, r.y, 48, r.height), "Height:", l); cx += 48 + g;
                cx += 6;if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) _jetpackHeight = Mathf.Max(1f, _jetpackHeight - 1f); cx += 24 + g;
                string jh = GUI.TextField(new Rect(cx, cy, 36, 26), _jetpackHeight.ToString("F0"), s);
                if (float.TryParse(jh, out float jhv) && jhv >= 1f && jhv <= 20f) _jetpackHeight = jhv; cx += 34 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) _jetpackHeight = Mathf.Min(20f, _jetpackHeight + 1f); cx += 27 + g;
                GUI.Label(new Rect(cx, r.y, 16, r.height), "x", l);
            }

            // BOOTS SPEED
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                var b = ThemeManager.GetStyle("buttonSmall");
                var s = ThemeManager.GetStyle("searchField");
                var l = ThemeManager.GetStyle("labelDim");
                float cy = r.y + insetY, g = 2;
                float sepX = r.x + 400;

                GUI.Label(new Rect(r.x + 8, r.y, 120, r.height), "BOOTS SPEED", ThemeManager.GetStyle("label"));
                if (GUI.Button(new Rect(r.x + 150, cy, 54, 26), _bootsOverride ? "ON" : "OFF", ThemeManager.GetStyle(_bootsOverride ? "toggleOn" : "button"))) { _bootsOverride = !_bootsOverride; }
                string desc = _bootsOverride ? "Running speed boosted" : "Normal speed";
                GUI.Label(new Rect(r.x + 238, r.y, sepX - 246, r.height), desc, l);

                float cx = sepX + 8;
                GUI.Label(new Rect(cx, r.y, 48, r.height), "Speed:", l); cx += 48 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) _bootsSpeed = Mathf.Max(0f, _bootsSpeed - 10f); cx += 24 + g;
                string bs = GUI.TextField(new Rect(cx, cy, 36, 26), _bootsSpeed.ToString("F0"), s);
                if (float.TryParse(bs, out float bsv) && bsv >= 0f && bsv <= 500f) _bootsSpeed = bsv; cx += 34 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) _bootsSpeed = Mathf.Min(500f, _bootsSpeed + 10f); cx += 22 + g;
                cx += 5; GUI.Label(new Rect(cx, r.y, 16, r.height), "%", l);
            }

            // CRAFT FROM CONTAINERS
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                var b = ThemeManager.GetStyle("buttonSmall");
                var s = ThemeManager.GetStyle("searchField");
                var l = ThemeManager.GetStyle("labelDim");
                float cy = r.y + insetY, g = 2;
                float sepX = r.x + 400;

                GUI.Label(new Rect(r.x + 8, r.y, 160, r.height), "CRAFT CONTAINER", ThemeManager.GetStyle("label"));
                if (GUI.Button(new Rect(r.x + 150, cy, 54, 26), _craftFromContainers ? "ON" : "OFF", ThemeManager.GetStyle(_craftFromContainers ? "toggleOn" : "button"))) { _craftFromContainers = !_craftFromContainers; }
                string desc = _craftFromContainers ? "Pulling from nearby containers" : "Normal crafting";
                GUI.Label(new Rect(r.x + 238, r.y, sepX - 246, r.height), desc, l);

                float cx = sepX + 8;
                GUI.Label(new Rect(cx, r.y, 48, r.height), "Range:", l); cx += 48 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) _craftRange = Mathf.Max(5f, _craftRange - 5f); cx += 24 + g;
                string cr = GUI.TextField(new Rect(cx, cy, 36, 26), _craftRange.ToString("F0"), s);
                if (float.TryParse(cr, out float crv) && crv >= 5f && crv <= 200f) _craftRange = crv; cx += 34 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) _craftRange = Mathf.Min(200f, _craftRange + 5f); cx += 24 + g;
                GUI.Label(new Rect(cx + 3, r.y, 16, r.height), "m", l);
            }

            // DEPOSIT RANGE
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                var b = ThemeManager.GetStyle("buttonSmall");
                var s = ThemeManager.GetStyle("searchField");
                var l = ThemeManager.GetStyle("labelDim");
                float cy = r.y + insetY, g = 2;
                float sepX = r.x + 400;

                GUI.Label(new Rect(r.x + 8, r.y, 120, r.height), "DEPOSIT", ThemeManager.GetStyle("label"));
                if (GUI.Button(new Rect(r.x + 150, cy, 54, 26), _depositEnabled ? "ON" : "OFF", ThemeManager.GetStyle(_depositEnabled ? "toggleOn" : "button")))
                {
                    _depositEnabled = !_depositEnabled;
                    if (_depositEnabled) QuickDepositPatch.LoadFromPrefs();
                    QuickDepositPatch.InvalidateCache();
                }
                string desc = _depositEnabled ? ModConfig.GetKeyDisplayName(ModConfig.QuickDepositKey) + " key deposits to marked containers" : "Quick deposit disabled";
                GUI.Label(new Rect(r.x + 238, r.y, sepX - 246, r.height), desc, l);

                float cx = sepX + 8;
                GUI.Label(new Rect(cx, r.y, 48, r.height), "Range:", l); cx += 48 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) _depositRange = Mathf.Max(5f, _depositRange - 5f); cx += 24 + g;
                string dr = GUI.TextField(new Rect(cx, cy, 36, 26), _depositRange.ToString("F0"), s);
                if (float.TryParse(dr, out float drv) && drv >= 5f && drv <= 200f) _depositRange = drv; cx += 34 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) _depositRange = Mathf.Min(200f, _depositRange + 5f); cx += 24 + g;
                GUI.Label(new Rect(cx + 3, r.y, 16, r.height), "m", l);
            }

            // AUTOCRAFTER OVERRIDE
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                var b = ThemeManager.GetStyle("buttonSmall");
                var s = ThemeManager.GetStyle("searchField");
                var l = ThemeManager.GetStyle("labelDim");
                float cy = r.y + insetY, g = 2;
                float sepX = r.x + 400;

                GUI.Label(new Rect(r.x + 8, r.y, 150, r.height), "AUTOCRAFTER", ThemeManager.GetStyle("label"));
                if (GUI.Button(new Rect(r.x + 150, cy, 54, 26), _autoCrafterOverride ? "ON" : "OFF",
                    ThemeManager.GetStyle(_autoCrafterOverride ? "toggleOn" : "button")))
                {
                    _autoCrafterOverride = !_autoCrafterOverride;
                    if (_autoCrafterOverride) ApplyAutoCrafterSpeed();
                }
                string desc = _autoCrafterOverride ? "Custom range and speed" : "Normal range and speed";
                GUI.Label(new Rect(r.x + 238, r.y, sepX - 246, r.height), desc, l);

                float cx = sepX + 8;
                GUI.Label(new Rect(cx, r.y, 48, r.height), "Range:", l); cx += 48 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) _autoCrafterRange = Mathf.Max(1f, _autoCrafterRange - 1f); cx += 24 + g;
                string rt = GUI.TextField(new Rect(cx, cy, 36, 26), _autoCrafterRange.ToString("F0"), s);
                if (int.TryParse(rt, out int rrv) && rrv >= 1 && rrv <= 500) _autoCrafterRange = rrv; cx += 34 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) _autoCrafterRange = Mathf.Min(500f, _autoCrafterRange + 1f); cx += 22 + g;
                cx += 5; GUI.Label(new Rect(cx, r.y, 16, r.height), "m", l); cx += 16 + g;

                cx += 15; GUI.Label(new Rect(cx, r.y, 48, r.height), "Speed:", l); cx += 48 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) _autoCrafterSpeed = Mathf.Max(0.5f, Mathf.Round((_autoCrafterSpeed - 0.5f) * 10f) / 10f); cx += 24 + g;
                string st = GUI.TextField(new Rect(cx, cy, 36, 26), _autoCrafterSpeed.ToString("F1"), s);
                if (float.TryParse(st, out float sfv) && sfv >= 0.5f && sfv <= 30f) _autoCrafterSpeed = sfv; cx += 34 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) _autoCrafterSpeed = Mathf.Min(30f, Mathf.Round((_autoCrafterSpeed + 0.5f) * 10f) / 10f); cx += 27 + g;
                GUI.Label(new Rect(cx, r.y, 16, r.height), "s", l);
            }
        }

        private static Rect GetRowRect(float height)
        {
            return GUILayoutUtility.GetRect(UIFramework.SpaceGc, ThemeManager.GetStyle("label"),
                GUILayout.Height(height), GUILayout.ExpandWidth(true));
        }

        private void DrawTimeSection()
        {
            if (CelestialCycleIntegration.IsLoaded)
            {
                DrawCelestialCycleSection();
                return;
            }

            var b = ThemeManager.GetStyle("buttonSmall");
            var s = ThemeManager.GetStyle("searchField");
            var l = ThemeManager.GetStyle("labelDim");
            var winBg = ThemeManager.GetTexture("winBg");
            float rowH = 34, insetY = 4, g = 2;
            int rowIdx = 0;

            var cycle = Managers.GetManager<EnvironmentDayNightCycle>();
            if (cycle == null) return;

            {
                string clockText = MiscModule.GetClockString();

                Rect cr = GUILayoutUtility.GetRect(UIFramework.SpaceGc, ThemeManager.GetStyle("label"),
                    GUILayout.Height(48), GUILayout.ExpandWidth(true));
                GUI.DrawTexture(cr, ThemeManager.GetTexture("dark"));
                if (_clockStyle == null)
                    _clockStyle = new GUIStyle(ThemeManager.GetStyle("popupTitle"))
                        { fontSize = 36, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                GUI.Label(cr, clockText, _clockStyle);
                GUILayout.Space(4);
            }

            bool isServer = cycle.IsServer;

            // Apply saved time values (from state file) after game loaded its own save data
            if (_savedDayTimeLength > 0)
            {
                Logger?.LogInfo($"[MiscModule] Applying saved dayTimeLength={_savedDayTimeLength} (was {cycle.fullDayStayTime})");
                cycle.fullDayStayTime = _savedDayTimeLength;
            }
            if (_savedSunsetSpeed > 0)
            {
                Logger?.LogInfo($"[MiscModule] Applying saved sunsetSpeed={_savedSunsetSpeed} (was {cycle.nightFallSpeed})");
                cycle.nightFallSpeed = _savedSunsetSpeed;
            }

            var pongField = typeof(EnvironmentDayNightCycle).GetField("_pongValue",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var lockField = typeof(EnvironmentDayNightCycle).GetField("_fullPhaseTimeReached",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var lerpField = typeof(EnvironmentDayNightCycle).GetField("_dayNightLerpValue",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            // SET DAY/NIGHT
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                GUI.Label(new Rect(r.x + 8, r.y, 150, r.height), "SET", ThemeManager.GetStyle("label"));
                float curLerp = cycle.GetDayNightLerpValue();
                bool isDay = curLerp < 50f;
                string btnLabel = isDay ? "NIGHT" : "DAY";
                string desc = isServer ? (isDay ? "Toggles to night" : "Toggles to day") : "(Host only)";
                GUI.enabled = isServer;
                if (GUI.Button(new Rect(r.x + 150, r.y + insetY, 80, 26), btnLabel, ThemeManager.GetStyle("button")))
                {
                    if (isDay)
                    {
                        if (lockField != null) lockField.SetValue(cycle, Time.time - cycle.fullDayStayTime * 60f - 1f);
                        if (pongField != null) pongField.SetValue(cycle, 100f);
                        if (lerpField != null)
                        {
                            var nv = (NetworkVariable<float>)lerpField.GetValue(cycle);
                            nv.Value = 100f;
                        }
                    }
                    else
                    {
                        cycle.ResetToFullDay();
                    }
                }
                GUI.enabled = true;
                GUI.Label(new Rect(r.x + 238, r.y, r.width - 226, r.height), desc, l);
            }

            // DAYTIME LENGTH
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                float cy = r.y + insetY;
                GUI.Label(new Rect(r.x + 8, r.y, 150, r.height), "DAYTIME LENGTH", ThemeManager.GetStyle("label"));
                GUI.enabled = isServer;
                float cx = r.x + 150;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) cycle.fullDayStayTime = Mathf.Max(1f, cycle.fullDayStayTime - 1f);
                cx += 24 + g;
                string txtL = GUI.TextField(new Rect(cx, cy, 36, 26), cycle.fullDayStayTime.ToString("F0"), s);
                if (float.TryParse(txtL, out float nvL) && nvL >= 1f && nvL <= 60f) cycle.fullDayStayTime = nvL;
                cx += 36 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) cycle.fullDayStayTime = Mathf.Min(60f, cycle.fullDayStayTime + 1f);
                cx += 34 + g;
                GUI.Label(new Rect(cx, r.y, 22, r.height), "min", l);
                GUI.enabled = true;
            }

            // NIGHT LENGTH
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                float cy = r.y + insetY;
                GUI.Label(new Rect(r.x + 8, r.y, 150, r.height), "NIGHT LENGTH", ThemeManager.GetStyle("label"));
                GUI.enabled = isServer;
                float cx = r.x + 150;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) _nightLengthMinutes = Mathf.Max(0f, _nightLengthMinutes - 1f);
                cx += 24 + g;
                string txtN = GUI.TextField(new Rect(cx, cy, 36, 26), _nightLengthMinutes.ToString("F0"), s);
                if (float.TryParse(txtN, out float nvN) && nvN >= 0f && nvN <= 30f) _nightLengthMinutes = nvN;
                cx += 36 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) _nightLengthMinutes = Mathf.Min(30f, _nightLengthMinutes + 1f);
                cx += 34 + g;
                GUI.Label(new Rect(cx, r.y, 22, r.height), "min", l);
                GUI.enabled = true;
            }

            // SUNSET SPEED
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                float cy = r.y + insetY;
                GUI.Label(new Rect(r.x + 8, r.y, 150, r.height), "SUNSET SPEED", ThemeManager.GetStyle("label"));
                GUI.enabled = isServer;
                float cx = r.x + 150;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) cycle.nightFallSpeed = Mathf.Max(0.1f, Mathf.Round((cycle.nightFallSpeed - 0.1f) * 10f) / 10f);
                cx += 24 + g;
                string txtS = GUI.TextField(new Rect(cx, cy, 36, 26), cycle.nightFallSpeed.ToString("F1"), s);
                if (float.TryParse(txtS, out float nvS) && nvS >= 0.1f && nvS <= 10f) cycle.nightFallSpeed = nvS;
                cx += 36 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) cycle.nightFallSpeed = Mathf.Min(10f, Mathf.Round((cycle.nightFallSpeed + 0.1f) * 10f) / 10f);
                cx += 34 + g;
                GUI.Label(new Rect(cx, r.y, 16, r.height), "x", l);
                GUI.enabled = true;
            }

            // CURRENT DAYTIME
            {
                Rect r = GetRowRect(rowH + 10); rowIdx++;
                GUI.DrawTexture(r, winBg);
                GUI.Label(new Rect(r.x + 8, r.y, 150, r.height - 10), "CURRENT DAYTIME", ThemeManager.GetStyle("label"));

                if (pongField == null || lockField == null) return;
                float pong = (float)pongField.GetValue(cycle);
                float lerpVal = cycle.GetDayNightLerpValue();

                float phaseW = 70;
                float sliderX = r.x + 150;
                float sliderW = r.width - 150 - 16 - phaseW - 10;
                float sliderY = r.y + (r.height - 10) / 2f;
                Rect sliderRect = new Rect(sliderX - 8, r.y, sliderW + 16, r.height);

                bool mpIn = sliderRect.Contains(Event.current.mousePosition / UIFramework.Scale);
                if (mpIn && isServer && Event.current.type == EventType.MouseDown && Event.current.button == 0)
                {
                    _sliderDragging = true;
                    Event.current.Use();
                }
                if (_sliderDragging)
                {
                    if (Event.current.type == EventType.MouseDrag || Event.current.type == EventType.Repaint)
                    {
                        float t = Mathf.Clamp01(((Event.current.mousePosition / UIFramework.Scale).x - sliderX) / sliderW);
                        // Unlock day-lock so the coroutine accepts the new value
                        if (lockField != null) lockField.SetValue(cycle, Time.time - cycle.fullDayStayTime * 60f - 1f);
                        // Set pong based on half
                        float oldPong = (float)pongField.GetValue(cycle);
                        if (t <= 0.5f)
                            pongField.SetValue(cycle, Mathf.Floor(oldPong / 200f) * 200f + 100f + t * 200f);
                        else
                            pongField.SetValue(cycle, Mathf.Floor(oldPong / 200f) * 200f + (t - 0.5f) * 200f);
                        // Immediately update the lerp value so visuals change right away
                        if (lerpField != null)
                        {
                            var nv = (NetworkVariable<float>)lerpField.GetValue(cycle);
                            nv.Value = Mathf.PingPong((float)pongField.GetValue(cycle), 100f);
                        }
                    }
                    if (Event.current.rawType == EventType.MouseUp) { _sliderDragging = false; Event.current.Use(); }
                }
                pong = (float)pongField.GetValue(cycle);

                float halfW = sliderW / 2f;
                float sliderCX = sliderX + halfW;
                float cyclePos = pong % 200f;
                float thumbX;
                if (cyclePos <= 100f)
                    thumbX = sliderCX + (cyclePos / 100f) * halfW;
                else
                    thumbX = sliderX + ((cyclePos - 100f) / 100f) * halfW;

                // Phase label
                lerpVal = cycle.GetDayNightLerpValue();
                bool isRight = cyclePos <= 100f;
                string phase;
                if (lerpVal < 10f) phase = "DAYTIME";
                else if (lerpVal > 90f) phase = "MIDNIGHT";
                else if (isRight) phase = "SUNSET";
                else phase = "DAWN";

                GUI.Label(new Rect(sliderX + sliderW + 14, r.y, phaseW, r.height - 10), phase, l);

                // Track left half
                GUI.DrawTexture(new Rect(sliderX, sliderY - 1.5f, halfW, 3), ThemeManager.GetTexture("borderLight"));
                // Track right half
                GUI.DrawTexture(new Rect(sliderCX, sliderY - 1.5f, halfW, 3), ThemeManager.GetTexture("borderLight"));
                // Fill
                float fillX = Mathf.Min(thumbX, sliderCX);
                float fillW = Mathf.Abs(thumbX - sliderCX);
                GUI.DrawTexture(new Rect(fillX, sliderY - 1.5f, fillW, 3), ThemeManager.GetTexture("accent"));
                // Thumb
                Rect thumbR = new Rect(thumbX - 6, r.y + (r.height - 10) / 2f - 6, 12, 12);
                GUI.DrawTexture(thumbR, ThemeManager.GetTexture("accent"));
                ThemeManager.DrawRowCorners(thumbR, 4);
                // Center mark
                GUI.DrawTexture(new Rect(sliderCX - 1, sliderY - 5, 2, 10), ThemeManager.GetTexture("txt"));
            }
        }

        private void DrawTeleportSection()
        {
            UIFramework.BeginHorizontal();
            if (UIFramework.Button("+ CREATE MARKER", "button"))
                PositionManager.ToggleCreateWindow();
            UIFramework.EndHorizontal();
            UIFramework.Space(2);

            if (PositionManager.Positions.Count == 0)
            { var sk = ModConfig.GetKeyDisplayName(ModConfig.SavePositionKey); UIFramework.Label("No saved positions. Press " + sk + " to save, or Create Marker.", "labelDim"); return; }

            string currentPlanet = Managers.GetManager<PlanetLoader>()?.GetCurrentPlanetData()?.id ?? "";

            for (int i = 0; i < PositionManager.Positions.Count; i++)
            {
                var sp = PositionManager.Positions[i];
                bool same = sp.planet == currentPlanet;
                bool sel = i == _selectedTpIndex && same;
                Rect r = GUILayoutUtility.GetRect(UIFramework.SpaceGc, ThemeManager.GetStyle("label"),
                    GUILayout.Height(32), GUILayout.ExpandWidth(true));
                Texture2D bg = sel ? ThemeManager.GetTexture("sel") :
                    r.Contains(Event.current.mousePosition / UIFramework.Scale) && same ? ThemeManager.GetTexture("hover") :
                    i % 2 == 0 ? ThemeManager.GetTexture("dark") : ThemeManager.GetTexture("darkAlt");
                GUI.DrawTexture(r, bg);
                if (sel || (r.Contains(Event.current.mousePosition / UIFramework.Scale) && same))
                    ThemeManager.DrawRowCorners(r, 4);

                Color pc = Color.white;
                switch (sp.planet)
                {
                    case "Prime": pc = new Color(1f, 0.65f, 0.2f); break;
                    case "Humble": pc = new Color(0.3f, 0.8f, 0.8f); break;
                    case "Toxicity": pc = new Color(0.3f, 0.85f, 0.3f); break;
                    case "Selenea": pc = new Color(0.7f, 0.55f, 0.85f); break;
                    case "Aqualis": pc = new Color(0.3f, 0.7f, 1f); break;
                }
                Color pcLabel = same ? pc : ThemeManager.GetColor("txtMuted");
                string coordText = (int)sp.x + " : " + (int)sp.y + " : " + (int)sp.z;

                if (_tpPlanetStyle == null)
                {
                    _tpPlanetStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 13, alignment = TextAnchor.MiddleLeft };
                    _tpTextStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleLeft };
                    _tpCoordStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleRight };
                }
                _tpPlanetStyle.normal.textColor = pcLabel;
                _tpTextStyle.normal.textColor = same ? ThemeManager.GetColor("txt") : ThemeManager.GetColor("txtMuted");
                _tpCoordStyle.normal.textColor = same ? ThemeManager.GetColor("txtDim") : new Color(0.5f, 0.5f, 0.5f);

                GUI.Label(new Rect(r.x + 6, r.y, 110, 32), "[" + sp.planet + "]", _tpPlanetStyle);
                GUI.Label(new Rect(r.x + 118, r.y, r.width - 118 - 170, 32), sp.name, _tpTextStyle);
                GUI.Label(new Rect(r.x + r.width - 166, r.y, 160, 32), coordText, _tpCoordStyle);

                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition / UIFramework.Scale))
                {
                    if (Event.current.button == 0 && same) _selectedTpIndex = _selectedTpIndex == i ? -1 : i;
                    if (Event.current.button == 1)
                    { PositionManager.DeletePosition(i); _selectedTpIndex = -1; GUIUtility.systemCopyBuffer = coordText; }
                    Event.current.Use();
                }
            }

            UIFramework.Space(2);
            UIFramework.BeginHorizontal();
            bool hasSel = _selectedTpIndex >= 0 && _selectedTpIndex < PositionManager.Positions.Count;
            GUI.enabled = hasSel;
            if (UIFramework.Button("TELEPORT", "button"))
            { PositionManager.Teleport(PositionManager.Positions[_selectedTpIndex]); _selectedTpIndex = -1; ModFramework.Toggle(); }
            if (UIFramework.Button("EDIT", "button")) PositionManager.ToggleCreateWindow(_selectedTpIndex);
            if (UIFramework.Button("DELETE", "button")) { PositionManager.DeletePosition(_selectedTpIndex); _selectedTpIndex = -1; }
            if (hasSel)
            {
                var sp = PositionManager.Positions[_selectedTpIndex];
                if (UIFramework.Button("COPY", "button"))
                    GUIUtility.systemCopyBuffer = sp.planet + "|" + sp.name + "|" + sp.x + "|" + sp.y + "|" + sp.z;
            }
            GUI.enabled = true;
            UIFramework.EndHorizontal();
        }
    }
}

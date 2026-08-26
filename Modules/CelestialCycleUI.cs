using SpaceCraft;
using UnityEngine;

namespace CheatMenu.BuildTest
{
    public partial class MiscModule
    {
        private static readonly string[] _ccSpinModes = { "Auto", "SkyRig", "Independent", "Off" };
        private static GUIStyle _ccClockStyle;

        private void DrawCelestialCycleSection()
        {
            float rowH = 34, insetY = 4, g = 2;
            var b = ThemeManager.GetStyle("buttonSmall");
            var s = ThemeManager.GetStyle("searchField");
            var l = ThemeManager.GetStyle("labelDim");
            var winBg = ThemeManager.GetTexture("winBg");
            int rowIdx = 0;

            // CLOCK DISPLAY
            {
                float phase = CelestialCycleIntegration.GetPhase();
                float hours = phase * 24f;
                int h = Mathf.FloorToInt(hours) % 24;
                int m = Mathf.FloorToInt((hours - Mathf.Floor(hours)) * 60f) % 60;
                string clockText = $"{h:D2}:{m:D2}";

                Rect cr = GUILayoutUtility.GetRect(UIFramework.SpaceGc, ThemeManager.GetStyle("label"),
                    GUILayout.Height(48), GUILayout.ExpandWidth(true));
                GUI.DrawTexture(cr, ThemeManager.GetTexture("dark"));
                if (_ccClockStyle == null)
                    _ccClockStyle = new GUIStyle(ThemeManager.GetStyle("popupTitle"))
                        { fontSize = 36, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                GUI.Label(cr, clockText, _ccClockStyle);
                GUILayout.Space(4);
            }

            // SECTION: CYCLE
            UIFramework.Section("CYCLE");

            // MasterEnabled
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                bool val = CelestialCycleIntegration.GetBool("MasterEnabled");
                GUI.Label(new Rect(r.x + 8, r.y, 120, r.height), "MASTER", ThemeManager.GetStyle("label"));
                if (GUI.Button(new Rect(r.x + 150, r.y + insetY, 54, 26), val ? "ON" : "OFF",
                    ThemeManager.GetStyle(val ? "toggleOn" : "button")))
                    CelestialCycleIntegration.SetBool("MasterEnabled", !val);
                GUI.Label(new Rect(r.x + 238, r.y, r.width - 226, r.height),
                    val ? "CelestialCycle active" : "Vanilla cycle restored", l);
            }

            // CycleEnabled
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                bool val = CelestialCycleIntegration.GetBool("CycleEnabled");
                GUI.Label(new Rect(r.x + 8, r.y, 120, r.height), "CYCLE", ThemeManager.GetStyle("label"));
                if (GUI.Button(new Rect(r.x + 150, r.y + insetY, 54, 26), val ? "ON" : "OFF",
                    ThemeManager.GetStyle(val ? "toggleOn" : "button")))
                    CelestialCycleIntegration.SetBool("CycleEnabled", !val);
                GUI.Label(new Rect(r.x + 238, r.y, r.width - 226, r.height),
                    val ? "Custom day/night cycle" : "Vanilla cycle", l);
            }

            // MinutesPerDay
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                float cy = r.y + insetY;
                GUI.Label(new Rect(r.x + 8, r.y, 150, r.height), "DAY LENGTH", ThemeManager.GetStyle("label"));
                float val = CelestialCycleIntegration.GetFloat("MinutesPerDay");
                float cx = r.x + 150;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) val = Mathf.Max(1f, val - 1f); cx += 24 + g;
                string txt = GUI.TextField(new Rect(cx, cy, 36, 26), val.ToString("F0"), s);
                if (float.TryParse(txt, out float fv) && fv >= 1f && fv <= 600f) val = fv; cx += 36 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) val = Mathf.Min(600f, val + 1f); cx += 34 + g;
                CelestialCycleIntegration.SetFloat("MinutesPerDay", val);
                GUI.Label(new Rect(cx, r.y, 22, r.height), "min", l);
            }

            // PHASE SLIDER
            {
                float phase = CelestialCycleIntegration.GetPhase();
                Rect r = GetRowRect(rowH + 10); rowIdx++;
                GUI.DrawTexture(r, winBg);
                GUI.Label(new Rect(r.x + 8, r.y, 150, r.height - 10), "TIME OF DAY", ThemeManager.GetStyle("label"));

                float phaseW = 70;
                float sliderX = r.x + 150;
                float sliderW = r.width - 150 - 16 - phaseW - 10;
                float sliderY = r.y + (r.height - 10) / 2f;
                Rect sliderRect = new Rect(sliderX - 8, r.y, sliderW + 16, r.height);
                bool serverOrClient = CelestialCycleIntegration.GetBool("MasterEnabled");

                bool mpIn = sliderRect.Contains(Event.current.mousePosition / UIFramework.Scale);
                if (mpIn && serverOrClient && Event.current.type == EventType.MouseDown && Event.current.button == 0)
                {
                    _sliderDragging = true;
                    Event.current.Use();
                }
                if (_sliderDragging)
                {
                    if (Event.current.type == EventType.MouseDrag || Event.current.type == EventType.Repaint)
                    {
                        float t = Mathf.Clamp01(((Event.current.mousePosition / UIFramework.Scale).x - sliderX) / sliderW);
                        CelestialCycleIntegration.SetPhase(t);
                    }
                    if (Event.current.rawType == EventType.MouseUp) { _sliderDragging = false; Event.current.Use(); }
                }

                float halfW = sliderW / 2f;
                float sliderCX = sliderX + halfW;
                float thumbX = sliderX + phase * sliderW;

                float phaseLabelX = sliderX + sliderW + 14;
                float hours = phase * 24f;
                int hh = Mathf.FloorToInt(hours) % 24;
                int mm = Mathf.FloorToInt((hours - Mathf.Floor(hours)) * 60f) % 60;
                GUI.Label(new Rect(phaseLabelX, r.y, phaseW, r.height - 10), $"{hh:D2}:{mm:D2}", l);

                GUI.DrawTexture(new Rect(sliderX, sliderY - 1.5f, halfW, 3), ThemeManager.GetTexture("borderLight"));
                GUI.DrawTexture(new Rect(sliderCX, sliderY - 1.5f, halfW, 3), ThemeManager.GetTexture("borderLight"));
                float fillX = Mathf.Min(thumbX, sliderCX);
                float fillW = Mathf.Abs(thumbX - sliderCX);
                GUI.DrawTexture(new Rect(fillX, sliderY - 1.5f, fillW, 3), ThemeManager.GetTexture("accent"));
                Rect thumbR = new Rect(thumbX - 6, r.y + (r.height - 10) / 2f - 6, 12, 12);
                GUI.DrawTexture(thumbR, ThemeManager.GetTexture("accent"));
                ThemeManager.DrawRowCorners(thumbR, 4);
                GUI.DrawTexture(new Rect(sliderCX - 1, sliderY - 5, 2, 10), ThemeManager.GetTexture("txt"));
            }

            // SECTION: DAY / NIGHT
            UIFramework.Section("DAY / NIGHT");

            // DayHoldFraction
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                float cy = r.y + insetY;
                GUI.Label(new Rect(r.x + 8, r.y, 150, r.height), "DAY HOLD", ThemeManager.GetStyle("label"));
                float val = CelestialCycleIntegration.GetFloat("DayHoldFraction");
                float cx = r.x + 150;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) val = Mathf.Max(0f, val - 0.01f); cx += 24 + g;
                string txt = GUI.TextField(new Rect(cx, cy, 36, 26), (val * 100f).ToString("F0"), s);
                if (float.TryParse(txt, out float fv) && fv >= 0f && fv <= 90f) val = fv / 100f; cx += 36 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) val = Mathf.Min(0.9f, val + 0.01f); cx += 34 + g;
                CelestialCycleIntegration.SetFloat("DayHoldFraction", val);
                GUI.Label(new Rect(cx, r.y, 16, r.height), "%", l);
            }

            // NightHoldFraction
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                float cy = r.y + insetY;
                GUI.Label(new Rect(r.x + 8, r.y, 150, r.height), "NIGHT HOLD", ThemeManager.GetStyle("label"));
                float val = CelestialCycleIntegration.GetFloat("NightHoldFraction");
                float cx = r.x + 150;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) val = Mathf.Max(0f, val - 0.01f); cx += 24 + g;
                string txt = GUI.TextField(new Rect(cx, cy, 36, 26), (val * 100f).ToString("F0"), s);
                if (float.TryParse(txt, out float fv) && fv >= 0f && fv <= 90f) val = fv / 100f; cx += 36 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) val = Mathf.Min(0.9f, val + 0.01f); cx += 34 + g;
                CelestialCycleIntegration.SetFloat("NightHoldFraction", val);
                GUI.Label(new Rect(cx, r.y, 16, r.height), "%", l);
            }

            // MorningPhase
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                float cy = r.y + insetY;
                GUI.Label(new Rect(r.x + 8, r.y, 150, r.height), "MORNING PHASE", ThemeManager.GetStyle("label"));
                float val = CelestialCycleIntegration.GetFloat("MorningPhase");
                float cx = r.x + 150;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) val = Mathf.Max(0f, val - 0.05f); cx += 24 + g;
                string txt = GUI.TextField(new Rect(cx, cy, 36, 26), val.ToString("F2"), s);
                if (float.TryParse(txt, out float fv) && fv >= 0f && fv <= 1f) val = fv; cx += 36 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) val = Mathf.Min(1f, val + 0.05f); cx += 34 + g;
                CelestialCycleIntegration.SetFloat("MorningPhase", val);
                float mHours = val * 24f;
                int mH = Mathf.FloorToInt(mHours) % 24;
                int mM = Mathf.FloorToInt((mHours - Mathf.Floor(mHours)) * 60f) % 60;
                GUI.Label(new Rect(cx + 3, r.y, 50, r.height), $"{mH:D2}:{mM:D2}", l);
            }

            // DarkerNight
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                bool val = CelestialCycleIntegration.GetBool("DarkerNight");
                GUI.Label(new Rect(r.x + 8, r.y, 120, r.height), "DARKER NIGHT", ThemeManager.GetStyle("label"));
                if (GUI.Button(new Rect(r.x + 150, r.y + insetY, 54, 26), val ? "ON" : "OFF",
                    ThemeManager.GetStyle(val ? "toggleOn" : "button")))
                    CelestialCycleIntegration.SetBool("DarkerNight", !val);
                GUI.Label(new Rect(r.x + 238, r.y, r.width - 226, r.height),
                    val ? "Night darkness reduced" : "Vanilla night brightness", l);
            }

            // NightDarkness
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                float cy = r.y + insetY;
                GUI.Label(new Rect(r.x + 8, r.y, 150, r.height), "NIGHT DARKNESS", ThemeManager.GetStyle("label"));
                float val = CelestialCycleIntegration.GetFloat("NightDarkness");
                float cx = r.x + 150;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) val = Mathf.Max(0f, val - 0.01f); cx += 24 + g;
                string txt = GUI.TextField(new Rect(cx, cy, 36, 26), (val * 100f).ToString("F0"), s);
                if (float.TryParse(txt, out float fv) && fv >= 0f && fv <= 100f) val = fv / 100f; cx += 36 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) val = Mathf.Min(1f, val + 0.01f); cx += 34 + g;
                CelestialCycleIntegration.SetFloat("NightDarkness", val);
                GUI.Label(new Rect(cx + 3, r.y, 16, r.height), "%", l);
            }

            // SleepSkipsToMorning
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                bool val = CelestialCycleIntegration.GetBool("SleepSkipsToMorning");
                GUI.Label(new Rect(r.x + 8, r.y, 180, r.height), "SLEEP TO MORNING", ThemeManager.GetStyle("label"));
                if (GUI.Button(new Rect(r.x + 150, r.y + insetY, 54, 26), val ? "ON" : "OFF",
                    ThemeManager.GetStyle(val ? "toggleOn" : "button")))
                    CelestialCycleIntegration.SetBool("SleepSkipsToMorning", !val);
                GUI.Label(new Rect(r.x + 238, r.y, r.width - 226, r.height),
                    val ? "Sleep jumps to morning" : "Sleep behaves normally", l);
            }

            // SECTION: SUN
            UIFramework.Section("SUN");

            // ShowSun
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                bool val = CelestialCycleIntegration.GetBool("ShowSun");
                GUI.Label(new Rect(r.x + 8, r.y, 100, r.height), "SUN DISC", ThemeManager.GetStyle("label"));
                if (GUI.Button(new Rect(r.x + 150, r.y + insetY, 54, 26), val ? "ON" : "OFF",
                    ThemeManager.GetStyle(val ? "toggleOn" : "button")))
                    CelestialCycleIntegration.SetBool("ShowSun", !val);
                GUI.Label(new Rect(r.x + 238, r.y, r.width - 226, r.height),
                    val ? "Sun disc visible" : "Sun disc hidden", l);
            }

            // MoveSun
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                bool val = CelestialCycleIntegration.GetBool("MoveSun");
                GUI.Label(new Rect(r.x + 8, r.y, 100, r.height), "MOVE SUN", ThemeManager.GetStyle("label"));
                if (GUI.Button(new Rect(r.x + 150, r.y + insetY, 54, 26), val ? "ON" : "OFF",
                    ThemeManager.GetStyle(val ? "toggleOn" : "button")))
                    CelestialCycleIntegration.SetBool("MoveSun", !val);
                GUI.Label(new Rect(r.x + 238, r.y, r.width - 226, r.height),
                    val ? "Sun moves across sky" : "Sun stays fixed", l);
            }

            // SunSize
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                float cy = r.y + insetY;
                GUI.Label(new Rect(r.x + 8, r.y, 100, r.height), "SUN SIZE", ThemeManager.GetStyle("label"));
                float val = CelestialCycleIntegration.GetFloat("SunSize");
                float cx = r.x + 150;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) val = Mathf.Max(0.1f, val - 0.2f); cx += 24 + g;
                string txt = GUI.TextField(new Rect(cx, cy, 36, 26), val.ToString("F1"), s);
                if (float.TryParse(txt, out float fv) && fv >= 0.1f && fv <= 10f) val = fv; cx += 36 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) val = Mathf.Min(10f, val + 0.2f); cx += 34 + g;
                CelestialCycleIntegration.SetFloat("SunSize", val);
                GUI.Label(new Rect(cx + 3, r.y, 16, r.height), "x", l);
            }

            // SunBrightness
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                float cy = r.y + insetY;
                GUI.Label(new Rect(r.x + 8, r.y, 130, r.height), "SUN BRIGHTNESS", ThemeManager.GetStyle("label"));
                float val = CelestialCycleIntegration.GetFloat("SunBrightness");
                float cx = r.x + 150;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) val = Mathf.Max(1f, val - 2f); cx += 24 + g;
                string txt = GUI.TextField(new Rect(cx, cy, 36, 26), val.ToString("F0"), s);
                if (float.TryParse(txt, out float fv) && fv >= 1f && fv <= 80f) val = fv; cx += 36 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) val = Mathf.Min(80f, val + 2f); cx += 34 + g;
                CelestialCycleIntegration.SetFloat("SunBrightness", val);
                GUI.Label(new Rect(cx + 3, r.y, 16, r.height), "x", l);
            }

            // SunWhiteness
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                float cy = r.y + insetY;
                GUI.Label(new Rect(r.x + 8, r.y, 120, r.height), "SUN WHITENESS", ThemeManager.GetStyle("label"));
                float val = CelestialCycleIntegration.GetFloat("SunWhiteness");
                float cx = r.x + 150;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) val = Mathf.Max(0f, val - 0.01f); cx += 24 + g;
                string txt = GUI.TextField(new Rect(cx, cy, 36, 26), (val * 100f).ToString("F0"), s);
                if (float.TryParse(txt, out float fv) && fv >= 0f && fv <= 100f) val = fv / 100f; cx += 36 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) val = Mathf.Min(1f, val + 0.01f); cx += 34 + g;
                CelestialCycleIntegration.SetFloat("SunWhiteness", val);
                GUI.Label(new Rect(cx + 3, r.y, 16, r.height), "%", l);
            }

            // SECTION: SKY
            UIFramework.Section("SKY");

            // SpinMode
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                float cy = r.y + insetY;
                GUI.Label(new Rect(r.x + 8, r.y, 100, r.height), "SPIN MODE", ThemeManager.GetStyle("label"));
                string mode = CelestialCycleIntegration.GetString("SpinMode");
                float cx = r.x + 150;
                for (int i = 0; i < _ccSpinModes.Length; i++)
                {
                    bool isOn = mode == _ccSpinModes[i];
                    if (GUI.Button(new Rect(cx, cy, 60, 26), _ccSpinModes[i],
                        ThemeManager.GetStyle(isOn ? "toggleOn" : "button")))
                    {
                        CelestialCycleIntegration.SetString("SpinMode", _ccSpinModes[i]);
                        mode = _ccSpinModes[i];
                    }
                    cx += 62 + g;
                }
            }

            // AxialTilt
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                float cy = r.y + insetY;
                GUI.Label(new Rect(r.x + 8, r.y, 100, r.height), "AXIAL TILT", ThemeManager.GetStyle("label"));
                float val = CelestialCycleIntegration.GetFloat("AxialTilt");
                float cx = r.x + 150;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) val = Mathf.Max(-89f, val - 5f); cx += 24 + g;
                string txt = GUI.TextField(new Rect(cx, cy, 36, 26), val.ToString("F0"), s);
                if (float.TryParse(txt, out float fv) && fv >= -89f && fv <= 89f) val = fv; cx += 36 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) val = Mathf.Min(89f, val + 5f); cx += 34 + g;
                CelestialCycleIntegration.SetFloat("AxialTilt", val);
                GUI.Label(new Rect(cx + 3, r.y, 16, r.height), "°", l);
            }

            // SkyYaw
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                float cy = r.y + insetY;
                GUI.Label(new Rect(r.x + 8, r.y, 100, r.height), "SKY YAW", ThemeManager.GetStyle("label"));
                float val = CelestialCycleIntegration.GetFloat("SkyYaw");
                float cx = r.x + 150;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) val = Mathf.Max(0f, val - 15f); cx += 24 + g;
                string txt = GUI.TextField(new Rect(cx, cy, 36, 26), val.ToString("F0"), s);
                if (float.TryParse(txt, out float fv) && fv >= 0f && fv <= 360f) val = fv; cx += 36 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) val = Mathf.Min(360f, val + 15f); cx += 34 + g;
                CelestialCycleIntegration.SetFloat("SkyYaw", val);
                GUI.Label(new Rect(cx + 3, r.y, 16, r.height), "°", l);
            }

            // RealisticPlacement
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                bool val = CelestialCycleIntegration.GetBool("RealisticPlacement");
                GUI.Label(new Rect(r.x + 8, r.y, 160, r.height), "REALISTIC PLACEMENT", ThemeManager.GetStyle("label"));
                if (GUI.Button(new Rect(r.x + 150, r.y + insetY, 54, 26), val ? "ON" : "OFF",
                    ThemeManager.GetStyle(val ? "toggleOn" : "button")))
                    CelestialCycleIntegration.SetBool("RealisticPlacement", !val);
                GUI.Label(new Rect(r.x + 238, r.y, r.width - 226, r.height),
                    val ? "Bodies at true bearing" : "Simple rotation", l);
            }

            // EclipticTilt
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                float cy = r.y + insetY;
                GUI.Label(new Rect(r.x + 8, r.y, 100, r.height), "ECLIPTIC TILT", ThemeManager.GetStyle("label"));
                float val = CelestialCycleIntegration.GetFloat("EclipticTilt");
                float cx = r.x + 150;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) val = Mathf.Max(-89f, val - 5f); cx += 24 + g;
                string txt = GUI.TextField(new Rect(cx, cy, 36, 26), val.ToString("F0"), s);
                if (float.TryParse(txt, out float fv) && fv >= -89f && fv <= 89f) val = fv; cx += 36 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) val = Mathf.Min(89f, val + 5f); cx += 34 + g;
                CelestialCycleIntegration.SetFloat("EclipticTilt", val);
                GUI.Label(new Rect(cx + 3, r.y, 16, r.height), "°", l);
            }

            // SECTION: BODIES
            UIFramework.Section("BODIES");

            // RealisticSizes
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                bool val = CelestialCycleIntegration.GetBool("RealisticSizes");
                GUI.Label(new Rect(r.x + 8, r.y, 140, r.height), "REALISTIC SIZES", ThemeManager.GetStyle("label"));
                if (GUI.Button(new Rect(r.x + 150, r.y + insetY, 54, 26), val ? "ON" : "OFF",
                    ThemeManager.GetStyle(val ? "toggleOn" : "button")))
                    CelestialCycleIntegration.SetBool("RealisticSizes", !val);
                GUI.Label(new Rect(r.x + 238, r.y, r.width - 226, r.height),
                    val ? "Bodies scale by distance" : "Fixed body sizes", l);
            }

            // SizeMultiplier
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                float cy = r.y + insetY;
                GUI.Label(new Rect(r.x + 8, r.y, 130, r.height), "BODY SIZE MULT", ThemeManager.GetStyle("label"));
                float val = CelestialCycleIntegration.GetFloat("SizeMultiplier");
                float cx = r.x + 150;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) val = Mathf.Max(0.05f, val - 0.1f); cx += 24 + g;
                string txt = GUI.TextField(new Rect(cx, cy, 36, 26), val.ToString("F2"), s);
                if (float.TryParse(txt, out float fv) && fv >= 0.05f && fv <= 3f) val = fv; cx += 36 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) val = Mathf.Min(3f, val + 0.1f); cx += 34 + g;
                CelestialCycleIntegration.SetFloat("SizeMultiplier", val);
                GUI.Label(new Rect(cx + 3, r.y, 16, r.height), "x", l);
            }

            // SizeDistanceExponent
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                float cy = r.y + insetY;
                GUI.Label(new Rect(r.x + 8, r.y, 160, r.height), "DISTANCE EXPONENT", ThemeManager.GetStyle("label"));
                float val = CelestialCycleIntegration.GetFloat("SizeDistanceExponent");
                float cx = r.x + 150;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) val = Mathf.Max(0f, val - 0.5f); cx += 24 + g;
                string txt = GUI.TextField(new Rect(cx, cy, 36, 26), val.ToString("F1"), s);
                if (float.TryParse(txt, out float fv) && fv >= 0f && fv <= 10f) val = fv; cx += 36 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) val = Mathf.Min(10f, val + 0.5f); cx += 34 + g;
                CelestialCycleIntegration.SetFloat("SizeDistanceExponent", val);
                GUI.Label(new Rect(cx + 3, r.y, 16, r.height), "x", l);
            }

            // MinBodyScale
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                float cy = r.y + insetY;
                GUI.Label(new Rect(r.x + 8, r.y, 120, r.height), "MIN BODY SCALE", ThemeManager.GetStyle("label"));
                float val = CelestialCycleIntegration.GetFloat("MinBodyScale");
                float cx = r.x + 150;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) val = Mathf.Max(0.005f, val - 0.01f); cx += 24 + g;
                string txt = GUI.TextField(new Rect(cx, cy, 36, 26), (val * 100f).ToString("F0"), s);
                if (float.TryParse(txt, out float fv) && fv >= 0.5f && fv <= 100f) val = fv / 100f; cx += 36 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) val = Mathf.Min(1f, val + 0.01f); cx += 34 + g;
                CelestialCycleIntegration.SetFloat("MinBodyScale", val);
                GUI.Label(new Rect(cx + 3, r.y, 16, r.height), "%", l);
            }

            // CelestialLights
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                bool val = CelestialCycleIntegration.GetBool("CelestialLights");
                GUI.Label(new Rect(r.x + 8, r.y, 140, r.height), "PLANET LIGHTS", ThemeManager.GetStyle("label"));
                if (GUI.Button(new Rect(r.x + 150, r.y + insetY, 54, 26), val ? "ON" : "OFF",
                    ThemeManager.GetStyle(val ? "toggleOn" : "button")))
                    CelestialCycleIntegration.SetBool("CelestialLights", !val);
                GUI.Label(new Rect(r.x + 238, r.y, r.width - 226, r.height),
                    val ? "Planets cast coloured light" : "No celestial lights", l);
            }

            // CelestialIntensity
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                float cy = r.y + insetY;
                GUI.Label(new Rect(r.x + 8, r.y, 160, r.height), "LIGHT INTENSITY", ThemeManager.GetStyle("label"));
                float val = CelestialCycleIntegration.GetFloat("CelestialIntensity");
                float cx = r.x + 150;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) val = Mathf.Max(0f, val - 0.5f); cx += 24 + g;
                string txt = GUI.TextField(new Rect(cx, cy, 36, 26), val.ToString("F1"), s);
                if (float.TryParse(txt, out float fv) && fv >= 0f && fv <= 10f) val = fv; cx += 36 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) val = Mathf.Min(10f, val + 0.5f); cx += 34 + g;
                CelestialCycleIntegration.SetFloat("CelestialIntensity", val);
                GUI.Label(new Rect(cx + 3, r.y, 16, r.height), "x", l);
            }

            // MaxCelestialLights
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                float cy = r.y + insetY;
                GUI.Label(new Rect(r.x + 8, r.y, 150, r.height), "MAX LIGHTS", ThemeManager.GetStyle("label"));
                float val = CelestialCycleIntegration.GetInt("MaxCelestialLights");
                float cx = r.x + 150;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) val = Mathf.Max(0, (int)val - 1); cx += 24 + g;
                string txt = GUI.TextField(new Rect(cx, cy, 36, 26), val.ToString("F0"), s);
                if (float.TryParse(txt, out float fv) && fv >= 0f && fv <= 8f) val = (int)fv; cx += 36 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) val = Mathf.Min(8, (int)val + 1); cx += 34 + g;
                CelestialCycleIntegration.SetInt("MaxCelestialLights", (int)val);
                GUI.Label(new Rect(cx + 3, r.y, 16, r.height), "", l);
            }

            // IndependentSeed
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                float cy = r.y + insetY;
                GUI.Label(new Rect(r.x + 8, r.y, 150, r.height), "INDEPENDENT SEED", ThemeManager.GetStyle("label"));
                float val = CelestialCycleIntegration.GetInt("IndependentSeed");
                float cx = r.x + 150;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) val = Mathf.Max(1, (int)val - 1); cx += 24 + g;
                string txt = GUI.TextField(new Rect(cx, cy, 44, 26), val.ToString("F0"), s);
                if (float.TryParse(txt, out float fv) && fv >= 1f) val = (int)fv; cx += 40 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) val = (int)val + 1; cx += 34 + g;
                CelestialCycleIntegration.SetInt("IndependentSeed", (int)val);
            }

            // IndependentSpeedVariation
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                float cy = r.y + insetY;
                GUI.Label(new Rect(r.x + 8, r.y, 180, r.height), "SPEED VARIATION", ThemeManager.GetStyle("label"));
                float val = CelestialCycleIntegration.GetFloat("IndependentSpeedVariation");
                float cx = r.x + 150;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) val = Mathf.Max(0f, val - 0.01f); cx += 24 + g;
                string txt = GUI.TextField(new Rect(cx, cy, 36, 26), (val * 100f).ToString("F0"), s);
                if (float.TryParse(txt, out float fv) && fv >= 0f && fv <= 100f) val = fv / 100f; cx += 36 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) val = Mathf.Min(1f, val + 0.01f); cx += 34 + g;
                CelestialCycleIntegration.SetFloat("IndependentSpeedVariation", val);
                GUI.Label(new Rect(cx + 3, r.y, 16, r.height), "%", l);
            }

            // IndependentInclinationVariation
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                float cy = r.y + insetY;
                GUI.Label(new Rect(r.x + 8, r.y, 190, r.height), "INCLINATION VAR.", ThemeManager.GetStyle("label"));
                float val = CelestialCycleIntegration.GetFloat("IndependentInclinationVariation");
                float cx = r.x + 150;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) val = Mathf.Max(0f, val - 5f); cx += 24 + g;
                string txt = GUI.TextField(new Rect(cx, cy, 36, 26), val.ToString("F0"), s);
                if (float.TryParse(txt, out float fv) && fv >= 0f && fv <= 90f) val = fv; cx += 36 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) val = Mathf.Min(90f, val + 5f); cx += 34 + g;
                CelestialCycleIntegration.SetFloat("IndependentInclinationVariation", val);
                GUI.Label(new Rect(cx + 3, r.y, 16, r.height), "°", l);
            }

            // SECTION: CLOCK
            UIFramework.Section("ON-SCREEN CLOCK");

            // ShowClock
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                bool val = CelestialCycleIntegration.GetBool("ShowClock");
                GUI.Label(new Rect(r.x + 8, r.y, 120, r.height), "SHOW CLOCK", ThemeManager.GetStyle("label"));
                if (GUI.Button(new Rect(r.x + 150, r.y + insetY, 54, 26), val ? "ON" : "OFF",
                    ThemeManager.GetStyle(val ? "toggleOn" : "button")))
                    CelestialCycleIntegration.SetBool("ShowClock", !val);
                GUI.Label(new Rect(r.x + 238, r.y, r.width - 226, r.height),
                    val ? "Clock displayed on screen" : "Clock hidden", l);
            }

            // Clock24Hour
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                bool val = CelestialCycleIntegration.GetBool("Clock24Hour");
                GUI.Label(new Rect(r.x + 8, r.y, 120, r.height), "24H FORMAT", ThemeManager.GetStyle("label"));
                if (GUI.Button(new Rect(r.x + 150, r.y + insetY, 54, 26), val ? "ON" : "OFF",
                    ThemeManager.GetStyle(val ? "toggleOn" : "button")))
                    CelestialCycleIntegration.SetBool("Clock24Hour", !val);
                GUI.Label(new Rect(r.x + 238, r.y, r.width - 226, r.height),
                    val ? "24-hour clock" : "12-hour AM/PM", l);
            }

            // ClockFontSize
            {
                Rect r = GetRowRect(rowH); rowIdx++;
                GUI.DrawTexture(r, winBg);
                float cy = r.y + insetY;
                GUI.Label(new Rect(r.x + 8, r.y, 100, r.height), "FONT SIZE", ThemeManager.GetStyle("label"));
                float val = CelestialCycleIntegration.GetFloat("ClockFontSize");
                float cx = r.x + 150;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "-", b)) val = Mathf.Max(8f, val - 2f); cx += 24 + g;
                string txt = GUI.TextField(new Rect(cx, cy, 36, 26), val.ToString("F0"), s);
                if (float.TryParse(txt, out float fv) && fv >= 8f && fv <= 120f) val = fv; cx += 36 + g;
                if (GUI.Button(new Rect(cx, cy, 22, 26), "+", b)) val = Mathf.Min(120f, val + 2f); cx += 34 + g;
                CelestialCycleIntegration.SetFloat("ClockFontSize", val);
                GUI.Label(new Rect(cx + 3, r.y, 16, r.height), "px", l);
            }

            GUILayout.Space(6);
        }
    }
}

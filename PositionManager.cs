using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using SpaceCraft;
using UnityEngine;

namespace CheatMenu.BuildTest
{
    [Serializable]
    public class SavedPosition
    {
        public string name;
        public float x, y, z;
        public string planet;
    }

    public static class PositionManager
    {
        public static bool SaveWindowVisible;
        public static bool CreateWindowVisible;
        public static int EditingIndex = -1;
        public static readonly List<SavedPosition> Positions = new List<SavedPosition>();

        private static string _saveInput = "";
        private static Rect _saveWinRect = new Rect(0, 200, 300, 170);
        private static bool _saveInit;
        private static string _crName = "", _crX = "", _crY = "", _crZ = "";
        private static Rect _crWinRect = new Rect(0, 250, 300, 190);
        private static bool _crInit;

        private static string _currentSaveFile = "";
        public static BepInEx.Logging.ManualLogSource Logger { get; set; }

        public static bool AnyWindowVisible => SaveWindowVisible || CreateWindowVisible;

        public static void ToggleSaveWindow()
        {
            SaveWindowVisible = !SaveWindowVisible;
            if (SaveWindowVisible)
            {
                _saveInput = "";
                if (!_saveInit) { _saveWinRect.x = (Screen.width / UIFramework.Scale - _saveWinRect.width) / 2; _saveInit = true; }
                Cursor.visible = true; Cursor.lockState = CursorLockMode.None;
            }
        }

        public static void ToggleCreateWindow(int editIndex = -1)
        {
            EditingIndex = editIndex;
            CreateWindowVisible = !CreateWindowVisible;
            if (CreateWindowVisible)
            {
                if (editIndex >= 0 && editIndex < Positions.Count)
                {
                    var sp = Positions[editIndex];
                    _crName = sp.name; _crX = sp.x.ToString("F0"); _crY = sp.y.ToString("F0"); _crZ = sp.z.ToString("F0");
                }
                else { _crName = ""; _crX = ""; _crY = ""; _crZ = ""; }
                if (!_crInit) { _crWinRect.x = (Screen.width / UIFramework.Scale - _crWinRect.width) / 2; _crInit = true; }
                Cursor.visible = true; Cursor.lockState = CursorLockMode.None;
            }
        }

        public static void DrawSaveWindow()
        {
            if (!SaveWindowVisible) return;
            EnsureStyles();
            _saveWinRect = GUI.Window(987655, _saveWinRect, DrawSaveWin, "", ThemeManager.GetStyle("popupWindow"));
            WindowStack.SaveRect = _saveWinRect;
        }

        public static void DrawCreateWindow()
        {
            if (!CreateWindowVisible) return;
            EnsureStyles();
            _crWinRect = GUI.Window(987656, _crWinRect, DrawCreateWin, "", ThemeManager.GetStyle("popupWindow"));
            WindowStack.CreateRect = _crWinRect;
        }

        public static void Teleport(SavedPosition sp)
        {
            var player = Managers.GetManager<PlayersManager>()?.GetActivePlayerController();
            if (player == null) return;
            player.SetPlayerPlacement(new Vector3(sp.x, sp.y, sp.z), Quaternion.identity, true);
        }

        public static void DeletePosition(int index)
        {
            if (index < 0 || index >= Positions.Count) return;
            Positions.RemoveAt(index);
            SaveToFile();
        }

        // --- Per-save file storage ---

        private static string GetMarkerFilePath()
        {
            try
            {
                var sdh = Managers.GetManager<SavedDataHandler>();
                if (sdh == null) return null;
                var saveName = sdh.GetCurrentSaveFileName();
                if (string.IsNullOrEmpty(saveName)) return null;
                var dir = Path.Combine(Application.persistentDataPath, "CheatMenu");
                Directory.CreateDirectory(dir);
                return Path.Combine(dir, saveName + "_markers.dat");
            }
            catch { return null; }
        }

        public static void ReloadIfNeeded()
        {
            var newSave = "";
            try
            {
                var sdh = Managers.GetManager<SavedDataHandler>();
                if (sdh != null) newSave = sdh.GetCurrentSaveFileName() ?? "";
            }
            catch { }

            if (newSave != _currentSaveFile)
            {
                _currentSaveFile = newSave;
                Logger?.LogInfo($"[PositionManager] Save changed to '{newSave}', loading markers...");
                LoadFromFile();
            }
        }

        public static void LoadFromFile()
        {
            try
            {
                var path = GetMarkerFilePath();
                Logger?.LogInfo($"[PositionManager] LoadFromFile path: {path}");
                if (path == null || !File.Exists(path))
                {
                    Logger?.LogInfo("[PositionManager] No marker file found, starting fresh");
                    Positions.Clear();
                    return;
                }
                string enc = File.ReadAllText(path).Trim();
                Logger?.LogInfo($"[PositionManager] Raw file content ({enc.Length} chars): '{(enc.Length > 80 ? enc.Substring(0, 80) + "..." : enc)}'");
                if (string.IsNullOrEmpty(enc) || enc == "{}")
                {
                    Logger?.LogInfo("[PositionManager] Empty marker file, clearing");
                    Positions.Clear();
                    return;
                }
                string data = Encoding.UTF8.GetString(Convert.FromBase64String(enc));
                Positions.Clear();
                foreach (var part in data.Split(';'))
                {
                    if (string.IsNullOrEmpty(part)) continue;
                    var segs = part.Split('|');
                    if (segs.Length == 5 && float.TryParse(segs[2], out var x) && float.TryParse(segs[3], out var y) && float.TryParse(segs[4], out var z))
                        Positions.Add(new SavedPosition { planet = segs[0], name = segs[1], x = x, y = y, z = z });
                    else if (segs.Length == 4 && float.TryParse(segs[1], out x) && float.TryParse(segs[2], out y) && float.TryParse(segs[3], out z))
                        Positions.Add(new SavedPosition { planet = "", name = segs[0], x = x, y = y, z = z });
                }
                Logger?.LogInfo($"[PositionManager] Loaded {Positions.Count} markers");
            }
            catch (Exception ex)
            {
                Logger?.LogWarning($"[PositionManager] LoadFromFile error: {ex.Message}");
                Positions.Clear();
            }
        }

        public static void SaveToFile()
        {
            try
            {
                var path = GetMarkerFilePath();
                Logger?.LogInfo($"[PositionManager] SaveToFile path: {path}, markers: {Positions.Count}");
                if (path == null) return;
                var sb = new StringBuilder();
                foreach (var sp in Positions)
                    sb.Append(sp.planet).Append('|').Append(sp.name).Append('|').Append(sp.x).Append('|').Append(sp.y).Append('|').Append(sp.z).Append(';');
                string raw = sb.ToString();
                string enc = Convert.ToBase64String(Encoding.UTF8.GetBytes(raw));
                File.WriteAllText(path, enc);
                Logger?.LogInfo($"[PositionManager] Saved {Positions.Count} markers ({enc.Length} bytes)");
            }
            catch (Exception ex)
            {
                Logger?.LogWarning($"[PositionManager] SaveToFile error: {ex.Message}");
            }
        }

        // --- UI ---

        private static void EnsureStyles()
        {
            ThemeManager.EnsureStyles();
        }

        private static void DrawBorders(Rect r)
        {
            float bw = r.width, bh = r.height;
            GUI.DrawTexture(new Rect(0, 0, bw, 1), ThemeManager.GetTexture("border"));
            GUI.DrawTexture(new Rect(0, bh - 1, bw, 1), ThemeManager.GetTexture("border"));
            GUI.DrawTexture(new Rect(0, 0, 1, bh), ThemeManager.GetTexture("border"));
            GUI.DrawTexture(new Rect(bw - 1, 0, 1, bh), ThemeManager.GetTexture("border"));
        }

        private static void DrawTitle(string title, float bw)
        {
            GUI.Label(new Rect(0, 8, bw, 20), title, ThemeManager.GetStyle("popupTitle"));
            GUI.DrawTexture(new Rect(10, 32, bw - 20, 1), ThemeManager.GetTexture("borderLight"));
        }

        private static bool TryHideCursor()
        {
            if (ModFramework.Visible) return false;
            var wh = Managers.GetManager<WindowsHandler>();
            if (wh != null && wh.GetHasUiOpen()) return false;
            CursorStateManager.SetLockCursorStatus(true);
            return true;
        }

        private static void DrawSaveWin(int id)
        {
            DrawBorders(_saveWinRect);
            DrawTitle("SAVE POSITION", _saveWinRect.width);
            var player = Managers.GetManager<PlayersManager>()?.GetActivePlayerController();
            if (player == null) { GUILayout.Label("Player not found", ThemeManager.GetStyle("popupLabel")); return; }

            if (WindowStack.SuppressSave)
                GUI.enabled = false;

            Vector3 pos = player.transform.position;
            GUILayout.Space(4);
            GUILayout.Label("POSITION  " + (int)pos.x + " : " + (int)pos.y + " : " + (int)pos.z, ThemeManager.GetStyle("popupLabel"));
            GUILayout.Space(4);
            GUILayout.Label("NAME", ThemeManager.GetStyle("popupLabel"));
            _saveInput = GUILayout.TextField(_saveInput, ThemeManager.GetStyle("popupField"));
            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("SAVE", ThemeManager.GetStyle("buttonWide")))
            {
                string planetId = Managers.GetManager<PlanetLoader>()?.GetCurrentPlanetData()?.id ?? "";
                Positions.Add(new SavedPosition { planet = planetId, name = _saveInput, x = pos.x, y = pos.y, z = pos.z });
                SaveToFile(); SaveWindowVisible = false;
                TryHideCursor();
            }
            if (GUILayout.Button("CANCEL", ThemeManager.GetStyle("buttonWide"))) { SaveWindowVisible = false; TryHideCursor(); }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUI.enabled = true;
            GUI.DragWindow(new Rect(0, 0, _saveWinRect.width, 30));
        }

        private static void DrawCreateWin(int id)
        {
            DrawBorders(_crWinRect);
            DrawTitle(EditingIndex >= 0 ? "EDIT MARKER" : "CREATE MARKER", _crWinRect.width);
            GUILayout.Space(4);

            if (WindowStack.SuppressCreate)
                GUI.enabled = false;

            GUILayout.Label("NAME", ThemeManager.GetStyle("popupLabel"));
            _crName = GUILayout.TextField(_crName, ThemeManager.GetStyle("popupField"));
            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            GUILayout.Label("X", ThemeManager.GetStyle("popupLabel"), GUILayout.Width(20)); _crX = GUILayout.TextField(_crX, ThemeManager.GetStyle("popupField"));
            GUILayout.Label("Y", ThemeManager.GetStyle("popupLabel"), GUILayout.Width(20)); _crY = GUILayout.TextField(_crY, ThemeManager.GetStyle("popupField"));
            GUILayout.Label("Z", ThemeManager.GetStyle("popupLabel"), GUILayout.Width(20)); _crZ = GUILayout.TextField(_crZ, ThemeManager.GetStyle("popupField"));
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("SAVE", ThemeManager.GetStyle("buttonWide")))
            {
                if (float.TryParse(_crX, out var x) && float.TryParse(_crY, out var y) && float.TryParse(_crZ, out var z))
                {
                    string planetId = Managers.GetManager<PlanetLoader>()?.GetCurrentPlanetData()?.id ?? "";
                    if (EditingIndex >= 0 && EditingIndex < Positions.Count)
                        Positions[EditingIndex] = new SavedPosition { planet = planetId, name = _crName, x = x, y = y, z = z };
                    else
                        Positions.Add(new SavedPosition { planet = planetId, name = _crName, x = x, y = y, z = z });
                    SaveToFile();
                }
                CreateWindowVisible = false; EditingIndex = -1;
                TryHideCursor();
            }
            if (GUILayout.Button("CANCEL", ThemeManager.GetStyle("buttonWide"))) { CreateWindowVisible = false; EditingIndex = -1;
                TryHideCursor(); }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUI.enabled = true;
            GUI.DragWindow(new Rect(0, 0, _crWinRect.width, 30));
        }
    }
}

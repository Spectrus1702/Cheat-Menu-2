using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text;
using HarmonyLib;
using SpaceCraft;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CheatMenu.BuildTest
{
    public partial class MiscModule : IModModule
    {
        public string TabName => "MISC";
        public int TabPriority => 5;

        private bool _godMode;
        private bool _noFallDamage;
        private bool _freeCraft;
        private bool _flyMode;
        private float _flySpeed = 100f;
        private bool _jetpackOverride;
        private float _jetpackSpeed = 1f;
        private float _jetpackHeight = 1f;
        private bool _bootsOverride;
        private float _bootsSpeed = 50f;
        private bool _craftFromContainers;
        private float _craftRange = 50f;
        private bool _depositEnabled;
        private float _depositRange = 50f;
        private bool _autoCrafterOverride;
        private float _autoCrafterRange = 20f;
        private float _autoCrafterSpeed = 5f;
        private bool _autoCrafterDefaultsInited;
        private Vector2 _scrollPos;
        private int _selectedTpIndex = -1;
        private bool _sliderDragging;
        private float _nightLengthMinutes = 0f;
        private float _nightOriginalDayLength;
        private bool _nightFrozen;
        private float _nightStartTime;
        private bool _nightCanReFreeze = true;
        private float _savedDayTimeLength = -1f;
        private float _savedSunsetSpeed = -1f;

        public MiscModule()
        {
            _instance = this;
        }

        public static BepInEx.Logging.ManualLogSource Logger { get; set; }

        private static string _currentStateSaveFile = "";

        private static string GetModuleFilePath()
        {
            try
            {
                var sdh = Managers.GetManager<SavedDataHandler>();
                if (sdh == null) return null;
                var saveName = sdh.GetCurrentSaveFileName();
                if (string.IsNullOrEmpty(saveName)) return null;
                var dir = Path.Combine(Application.persistentDataPath, "CheatMenu");
                Directory.CreateDirectory(dir);
                return Path.Combine(dir, saveName + "_state.dat");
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

            if (newSave != _currentStateSaveFile)
            {
                _currentStateSaveFile = newSave;
                Logger?.LogInfo($"[MiscModule] Save changed to '{newSave}', loading state...");
                _instance?.LoadState();
            }
        }

        private void SaveState()
        {
            try
            {
                var path = GetModuleFilePath();
                Logger?.LogInfo($"[MiscModule] SaveState path: {path}");
                if (path == null) return;
                var raw = CollectState();
                var enc = Convert.ToBase64String(Encoding.UTF8.GetBytes(raw));
                File.WriteAllText(path, enc);
                Logger?.LogInfo($"[MiscModule] State saved ({enc.Length} bytes)");

                // Sync in-memory time values so they apply on next Draw (same session)
                var cycle = Managers.GetManager<EnvironmentDayNightCycle>();
                if (cycle != null)
                {
                    _savedDayTimeLength = cycle.fullDayStayTime;
                    _savedSunsetSpeed = cycle.nightFallSpeed;
                }
            }
            catch (Exception ex)
            {
                Logger?.LogWarning($"[MiscModule] SaveState error: {ex.Message}");
            }
        }

        private void LoadState()
        {
            try
            {
                var path = GetModuleFilePath();
                Logger?.LogInfo($"[MiscModule] LoadState path: {path}");
                if (path == null || !File.Exists(path))
                {
                    Logger?.LogInfo("[MiscModule] No state file found");
                    return;
                }
                var enc = File.ReadAllText(path).Trim();
                if (string.IsNullOrEmpty(enc) || enc == "{}")
                {
                    Logger?.LogInfo("[MiscModule] Empty state file");
                    return;
                }
                var raw = Encoding.UTF8.GetString(Convert.FromBase64String(enc));
                Logger?.LogInfo($"[MiscModule] Loaded state ({raw.Length} chars)");
                ApplyState(raw);
                Logger?.LogInfo("[MiscModule] State applied");
                _autoCrafterDefaultsInited = true;
                if (_autoCrafterOverride) ApplyAutoCrafterSpeed();
            }
            catch (Exception ex)
            {
                Logger?.LogWarning($"[MiscModule] LoadState error: {ex.Message}");
            }
        }

        private string CollectState()
        {
            var sb = new StringBuilder();
            sb.Append("godMode").Append('=').Append(_godMode ? "1" : "0").Append('|');
            sb.Append("noFallDamage").Append('=').Append(_noFallDamage ? "1" : "0").Append('|');
            sb.Append("flyMode").Append('=').Append(_flyMode ? "1" : "0").Append('|');
            sb.Append("flySpeed").Append('=').Append(_flySpeed).Append('|');
            sb.Append("jetpackOverride").Append('=').Append(_jetpackOverride ? "1" : "0").Append('|');
            sb.Append("jetpackSpeed").Append('=').Append(_jetpackSpeed).Append('|');
            sb.Append("jetpackHeight").Append('=').Append(_jetpackHeight).Append('|');
            sb.Append("bootsOverride").Append('=').Append(_bootsOverride ? "1" : "0").Append('|');
            sb.Append("bootsSpeed").Append('=').Append(_bootsSpeed).Append('|');
            sb.Append("craftFromContainers").Append('=').Append(_craftFromContainers ? "1" : "0").Append('|');
            sb.Append("craftRange").Append('=').Append(_craftRange).Append('|');
            sb.Append("depositEnabled").Append('=').Append(_depositEnabled ? "1" : "0").Append('|');
            sb.Append("depositRange").Append('=').Append(_depositRange).Append('|');
            sb.Append("nightLengthMinutes").Append('=').Append(_nightLengthMinutes).Append('|');
            sb.Append("alwaysDeconstruct").Append('=').Append(ModFramework.AlwaysDeconstruct ? "1" : "0").Append('|');
            sb.Append("noCollision").Append('=').Append(ModFramework.NoCollision ? "1" : "0").Append('|');
            sb.Append("autoLoot").Append('=').Append(ModFramework.AutoLoot ? "1" : "0").Append('|');
            sb.Append("lootRange").Append('=').Append(ModFramework.LootRange).Append('|');
            sb.Append("lootInterval").Append('=').Append(ModFramework.LootInterval).Append('|');
            sb.Append("autoCrafterOverride").Append('=').Append(_autoCrafterOverride ? "1" : "0").Append('|');
            sb.Append("autoCrafterRange").Append('=').Append(_autoCrafterRange).Append('|');
            sb.Append("autoCrafterSpeed").Append('=').Append(_autoCrafterSpeed).Append('|');

            var cycle = Managers.GetManager<EnvironmentDayNightCycle>();
            if (cycle != null)
            {
                sb.Append("dayTimeLength").Append('=').Append(cycle.fullDayStayTime).Append('|');
                sb.Append("sunsetSpeed").Append('=').Append(cycle.nightFallSpeed).Append('|');
            }

            return sb.ToString();
        }

        private void ApplyState(string raw)
        {
            foreach (var pair in raw.Split('|'))
            {
                if (string.IsNullOrEmpty(pair)) continue;
                var parts = pair.Split('=');
                if (parts.Length != 2) continue;
                var key = parts[0];
                var val = parts[1];
                switch (key)
                {
                    case "godMode": _godMode = val == "1"; break;
                    case "noFallDamage": _noFallDamage = val == "1"; break;
                    case "flyMode": _flyMode = val == "1"; break;
                    case "flySpeed": float.TryParse(val, out _flySpeed); break;
                    case "jetpackOverride": _jetpackOverride = val == "1"; break;
                    case "jetpackSpeed": float.TryParse(val, out _jetpackSpeed); break;
                    case "jetpackHeight": float.TryParse(val, out _jetpackHeight); break;
                    case "bootsOverride": _bootsOverride = val == "1"; break;
                    case "bootsSpeed": float.TryParse(val, out _bootsSpeed); break;
                    case "craftFromContainers": _craftFromContainers = val == "1"; break;
                    case "craftRange": float.TryParse(val, out _craftRange); break;
                    case "depositEnabled": _depositEnabled = val == "1"; break;
                    case "depositRange": float.TryParse(val, out _depositRange); break;
                    case "nightLengthMinutes": float.TryParse(val, out _nightLengthMinutes); break;
                    case "alwaysDeconstruct": ModFramework.AlwaysDeconstruct = val == "1"; break;
                    case "noCollision": ModFramework.NoCollision = val == "1"; break;
                    case "autoLoot": ModFramework.AutoLoot = val == "1"; break;
                    case "lootRange": { float f; float.TryParse(val, out f); ModFramework.LootRange = f; } break;
                    case "lootInterval": { float f; float.TryParse(val, out f); ModFramework.LootInterval = f; } break;
                    case "autoCrafterOverride": _autoCrafterOverride = val == "1"; break;
                    case "autoCrafterRange": float.TryParse(val, out _autoCrafterRange); break;
                    case "autoCrafterSpeed": float.TryParse(val, out _autoCrafterSpeed); break;
                    case "dayTimeLength": float.TryParse(val, out _savedDayTimeLength); break;
                    case "sunsetSpeed": float.TryParse(val, out _savedSunsetSpeed); break;
                }
            }

            ApplyGodMode();
            ApplyNoFallDamage();
            ApplyFlyMode();
        }

        public void EnsureData() { }

        public void OnSelected() { _scrollPos = Vector2.zero; _selectedTpIndex = -1; }

        public void OnDeselected() { }

        public void InitAutoCrafterDefaults()
        {
            if (_autoCrafterDefaultsInited) return;
            _autoCrafterDefaultsInited = true;
            var ac = Object.FindAnyObjectByType<MachineAutoCrafter>();
            if (ac != null)
            {
                _autoCrafterRange = ac.range;
                _autoCrafterSpeed = ac.craftEveryXSec;
            }
        }

        public void ApplyGodMode()
        {
            var p = Managers.GetManager<PlayersManager>()?.GetActivePlayerController();
            if (p == null) return;
            var g = p.GetComponent<PlayerGaugesHandler>();
            if (g == null) return;
            if (_godMode) { g.AddHealth(99999f); g.AddOxygen(99999f); g.AddWater(99999f); g.RemoveToxic(99999f); g.SetPauseConsumption(true); if (!_noFallDamage) { _noFallDamage = true; ApplyNoFallDamage(); } }
            else { g.SetPauseConsumption(false); if (_noFallDamage) { _noFallDamage = false; ApplyNoFallDamage(); } }
        }

        public void ApplyNoFallDamage()
        {
            var player = Managers.GetManager<PlayersManager>()?.GetActivePlayerController();
            if (player == null) return;
            var fall = player.GetComponent<PlayerFallDamage>();
            if (fall == null) return;
            if (_noFallDamage)
                typeof(PlayerFallDamage).GetField("distanceMinForDamage", BindingFlags.NonPublic | BindingFlags.Instance)
                    ?.SetValue(fall, float.MaxValue);
            else
                typeof(PlayerFallDamage).GetField("distanceMinForDamage", BindingFlags.NonPublic | BindingFlags.Instance)
                    ?.SetValue(fall, 25f);
        }

        public void ApplyFlyMode()
        {
            if (_instance == null) _instance = this;
            var player = Managers.GetManager<PlayersManager>()?.GetActivePlayerController();
            if (player == null) return;
            var movable = player.GetComponent<PlayerMovable>();
            if (movable == null) return;
            movable.SetFlyMode(_flyMode);
        }

        public static void DisableFlyMode()
        {
            if (_instance == null) return;
            _instance._flyMode = false;
            _instance.ApplyFlyMode();
        }

        public static bool ReapplyGodMode()
        {
            if (_instance == null || !_instance._godMode) return true;
            var p = Managers.GetManager<PlayersManager>()?.GetActivePlayerController();
            if (p == null) return false;
            _instance.ApplyGodMode();
            return true;
        }

        public static void ReapplyAll()
        {
            if (_instance == null) return;

            var player = Managers.GetManager<PlayersManager>()?.GetActivePlayerController();
            if (player == null) return;

            ReapplyGodMode();
            _instance.ApplyNoFallDamage();
            _instance.ApplyFlyMode();

            var gs = Managers.GetManager<GameSettingsHandler>()?.GetCurrentGameSettings();
            if (gs != null)
                gs.SetFreeCraft(_instance._freeCraft);

            QuickDepositPatch.LoadFromPrefs();
            QuickDepositPatch.InvalidateCache();
        }

        public static float FlySpeedOverride => _instance?._flyMode == true ? _instance._flySpeed : 250f;
        public static float BootsSpeedOverride => _instance?._bootsOverride == true ? _instance._bootsSpeed : -1f;
        public static float JetpackSpeedMult => _instance?._jetpackOverride == true ? _instance._jetpackSpeed : 1f;
        public static float JetpackHeightMult => _instance?._jetpackOverride == true ? _instance._jetpackHeight : 1f;
        public static float JetpackUpforceMult => (_instance?._jetpackOverride == true ? _instance._jetpackHeight : 1f) * 1.5f;
        public static bool CraftFromContainersEnabled => _instance?._craftFromContainers == true;
        public static float CraftFromContainersRange => _instance?._craftRange ?? 50f;
        public static float DepositRange => _instance?._depositRange ?? 50f;
        public static bool DepositEnabled => _instance?._depositEnabled == true;
        public static bool AutoCrafterOverride => _instance?._autoCrafterOverride == true;
        public static float AutoCrafterRange => _instance?._autoCrafterRange ?? 20f;
        public static float AutoCrafterSpeed => _instance?._autoCrafterSpeed ?? 5f;

        private static FieldInfo _acCoroutineField;
        private static MethodInfo _acTryToCraftMethod;

        public static void ApplyAutoCrafterSpeed()
        {
            if (_acCoroutineField == null)
                _acCoroutineField = AccessTools.Field(typeof(MachineAutoCrafter), "_coroutine");
            if (_acTryToCraftMethod == null)
                _acTryToCraftMethod = AccessTools.Method(typeof(MachineAutoCrafter), "TryToCraft", new[] { typeof(float) });

            float speed = AutoCrafterSpeed;

            foreach (var ac in Object.FindObjectsByType<MachineAutoCrafter>(FindObjectsSortMode.None))
            {
                var oldCoroutine = (Coroutine)_acCoroutineField.GetValue(ac);
                if (oldCoroutine != null && CoroutineHandler.Instance != null)
                    CoroutineHandler.Instance.StopCoroutine(oldCoroutine);

                ac.craftEveryXSec = speed;

                var newCoroutine = CoroutineHandler.Instance.StartCoroutine(
                    (IEnumerator)_acTryToCraftMethod.Invoke(ac, new object[] { speed }));
                _acCoroutineField.SetValue(ac, newCoroutine);
            }
        }

        private static MiscModule _instance;

        private static bool _clockRefInit;
        private static System.Reflection.FieldInfo _clockPongField;
        private static System.Reflection.FieldInfo _clockFullPhaseField;

        public static float GetCycleProgress()
        {
            var inst = _instance;
            if (inst == null) return 0f;
            var cycle = Managers.GetManager<EnvironmentDayNightCycle>();
            if (cycle == null) return 0f;

            if (!_clockRefInit)
            {
                var t = typeof(EnvironmentDayNightCycle);
                _clockPongField = t.GetField("_pongValue", BindingFlags.NonPublic | BindingFlags.Instance);
                _clockFullPhaseField = t.GetField("_fullPhaseTimeReached", BindingFlags.NonPublic | BindingFlags.Instance);
                _clockRefInit = true;
            }

            float ns = Mathf.Max(cycle.nightFallSpeed, 0.01f);
            float daySec = cycle.fullDayStayTime * 60f;
            float sunsetSec = 100f / ns * 0.5f;
            float nightSec = inst._nightLengthMinutes * 60f;
            float dawnSec = sunsetSec;
            float totalSec = daySec + sunsetSec + nightSec + dawnSec;

            float pong = (float)_clockPongField.GetValue(cycle);
            float lerp = cycle.GetDayNightLerpValue();

            if (inst._nightFrozen && lerp >= 80f)
            {
                float nightElapsed = Time.time - inst._nightStartTime;
                float posInNight = Mathf.Min(nightElapsed, nightSec) / nightSec;
                return (daySec + sunsetSec + posInNight * nightSec) / totalSec;
            }

            if (pong <= 0f)
            {
                float dayElapsed = Time.time - (float)_clockFullPhaseField.GetValue(cycle);
                return Mathf.Clamp01(dayElapsed / daySec) * (daySec / totalSec);
            }

            float transitionElapsed = (pong / ns) * 0.5f;

            if (nightSec <= 0f || transitionElapsed <= sunsetSec)
                return (daySec + Mathf.Min(transitionElapsed, sunsetSec + dawnSec)) / totalSec;

            float dawnElapsed = (pong - 100f) / ns * 0.5f;
            return (daySec + sunsetSec + nightSec + Mathf.Min(dawnElapsed, dawnSec)) / totalSec;
        }

        public static string GetClockString()
        {
            float p = GetCycleProgress();
            var cycle = Managers.GetManager<EnvironmentDayNightCycle>();
            if (cycle == null) return "00:00";

            float ns = Mathf.Max(cycle.nightFallSpeed, 0.01f);
            float daySec = cycle.fullDayStayTime * 60f;
            float sunsetSec = 100f / ns * 0.5f;
            float nightSec = (_instance?._nightLengthMinutes ?? 0f) * 60f;
            float totalSec = daySec + sunsetSec + nightSec + sunsetSec;

            float dayFrac = daySec / totalSec;
            float sunsetFrac = sunsetSec / totalSec;
            float nightFrac = nightSec / totalSec;
            float dawnFrac = sunsetFrac;

            float dayHours = dayFrac * 24f;
            float sunsetHours = sunsetFrac * 24f;
            float nightHours = nightFrac * 24f;
            float dawnHours = dawnFrac * 24f;

            float hours;
            if (p < dayFrac)
                hours = (p / dayFrac) * dayHours;
            else if (p < dayFrac + sunsetFrac)
                hours = dayHours + ((p - dayFrac) / sunsetFrac) * sunsetHours;
            else if (nightFrac > 0f && p < dayFrac + sunsetFrac + nightFrac)
                hours = dayHours + sunsetHours + ((p - dayFrac - sunsetFrac) / nightFrac) * nightHours;
            else
                hours = dayHours + sunsetHours + nightHours + ((p - dayFrac - sunsetFrac - nightFrac) / dawnFrac) * dawnHours;

            hours = (hours + 12f - dayHours / 2f) % 24f;
            if (hours < 0f) hours += 24f;

            int totalMin = Mathf.FloorToInt(hours * 60f);
            return $"{totalMin / 60:D2}:{totalMin % 60:D2}";
        }

        public static void NightWatcherTick()
        {
            var inst = _instance;
            if (inst == null || inst._nightLengthMinutes <= 0f) return;
            var cycle = Managers.GetManager<EnvironmentDayNightCycle>();
            if (cycle == null) return;

            float lerp = cycle.GetDayNightLerpValue();
            var fullPhaseField = typeof(EnvironmentDayNightCycle).GetField("_fullPhaseTimeReached",
                BindingFlags.NonPublic | BindingFlags.Instance);
            var pongField = typeof(EnvironmentDayNightCycle).GetField("_pongValue",
                BindingFlags.NonPublic | BindingFlags.Instance);

            if (!inst._nightFrozen && inst._nightCanReFreeze && lerp >= 98f)
            {
                inst._nightFrozen = true;
                inst._nightStartTime = Time.time;
                inst._nightOriginalDayLength = cycle.fullDayStayTime;
                cycle.fullDayStayTime = inst._nightLengthMinutes;
                fullPhaseField?.SetValue(cycle, Time.time);
                pongField?.SetValue(cycle, 100f);
            }

            if (inst._nightFrozen && Time.time - inst._nightStartTime >= inst._nightLengthMinutes * 60f)
            {
                cycle.fullDayStayTime = inst._nightOriginalDayLength;
                float rewind = cycle.fullDayStayTime * 60f + 0.5f;
                fullPhaseField?.SetValue(cycle, Time.time - rewind);
                inst._nightFrozen = false;
                inst._nightCanReFreeze = false;
            }

            if (!inst._nightFrozen && !inst._nightCanReFreeze && lerp < 50f)
                inst._nightCanReFreeze = true;
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using HarmonyLib;
using SpaceCraft;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CheatMenu.BuildTest
{
    [BepInPlugin(PluginInfo.PLUGIN_GUID, PluginInfo.PLUGIN_NAME, PluginInfo.PLUGIN_VERSION)]
    public class Plugin : BaseUnityPlugin
    {
        private Harmony _harmony;
        private Coroutine _scanRoutine;
        private static PlayerInputDispatcher _cachedDispatcher;
        private static bool _inputDisabled;
        private static bool _godModeApplied;
        private bool _reapplyDone;
        private string _lastSaveForReapply = "";
        private bool _wasUiOpen;
        private float _uiClosedAt;

        private void Awake()
        {
            if (ModConfig.EnableLogging) Logger.LogInfo($"Plugin {PluginInfo.PLUGIN_GUID} is loaded!");

            var pluginDir = System.IO.Path.GetDirectoryName(Info.Location);
            if (ModConfig.EnableLogging) Logger.LogInfo($"[Plugin] Plugin directory: {pluginDir}");

            ThemeManager.ThemesSubfolder = "Themes";
            ModFramework.PluginDirectory = pluginDir;
            ThemeManager.Load(pluginDir, ModConfig.ThemeKey);
            if (ModConfig.EnableLogging) Logger.LogInfo($"[Plugin] ThemeManager ready: {ThemeManager.Ready}");

            var bepinDir = System.IO.Path.GetDirectoryName(System.IO.Path.GetDirectoryName(System.IO.Path.GetDirectoryName(Info.Location)));
            var configPath = System.IO.Path.Combine(bepinDir, "config", PluginInfo.PLUGIN_GUID + ".cfg");
            ModConfig.Init(configPath);
            var log = ModConfig.EnableLogging ? Logger : null;
            ModFramework.Logger = log;
            ThemeManager.Logger = log;
            PositionManager.Logger = log;
            MiscModule.Logger = log;
            if (ModConfig.EnableLogging) Logger.LogInfo($"[Plugin] Key bindings loaded from {configPath}");

            ModFramework.Initialize();

            QuickDepositPatch.LoadFromPrefs();

            _harmony = new Harmony(PluginInfo.PLUGIN_GUID);
            _harmony.PatchAll(typeof(InputBlockPatch));
            _harmony.PatchAll(typeof(PlayerOverridesPatch));
            _harmony.PatchAll(typeof(CraftFromContainersPatch));
            _harmony.PatchAll(typeof(QuickDepositPatch));
            _harmony.PatchAll(typeof(AlwaysDeconstructPatch));
            _harmony.PatchAll(typeof(AutoCrafterOverridePatch));
            _harmony.PatchAll(typeof(AutoLootCompatPatch));
            _harmony.PatchAll(typeof(CancelGhostPatch));
            _harmony.PatchAll(typeof(NoCollisionPatch));
            _harmony.PatchAll(typeof(DigitInputPatch));
            _harmony.PatchAll(typeof(InfoWindowHoverPatch));
            _harmony.PatchAll(typeof(HudClockPatch));
            if (ModConfig.EnableLogging) Logger.LogInfo("[CheatMenu] Patches applied.");
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb[ModConfig.ToggleMenuKey].wasPressedThisFrame)
            {
                if (ModConfig.EnableLogging) Logger.LogInfo($"[Plugin] Toggle menu key pressed");
                if (!IsTypingInGameUI())
                {
                    if (ModConfig.EnableLogging) Logger.LogInfo("[Plugin] Calling ModFramework.Toggle()");
                    ModFramework.Toggle();
                }
                else
                    if (ModConfig.EnableLogging) Logger.LogInfo("[Plugin] Ignored: typing in game UI");
            }

            if (kb[ModConfig.SavePositionKey].wasPressedThisFrame)
            {
                if (!IsTypingInGameUI() && !ModFramework.Visible)
                    PositionManager.ToggleSaveWindow();
            }

            if (kb[ModConfig.QuickDepositKey].wasPressedThisFrame)
            {
                var wh = Managers.GetManager<WindowsHandler>();
                if (wh != null && !wh.GetHasUiOpen() && !ModFramework.Visible && MiscModule.DepositEnabled)
                    QuickDepositPatch.DepositAll();
            }

            if (kb[ModConfig.InspectItemKey].wasPressedThisFrame)
            {
                if (!IsTypingInGameUI() && !ModFramework.Visible && !ItemInfoWindow.Visible)
                {
                    Group target = null;
                    var wh = Managers.GetManager<WindowsHandler>();
                    if (wh != null && wh.GetHasUiOpen())
                        target = GetHoveredUIGroup();
                    if (target == null)
                    {
                        var pac = FindAnyObjectByType<PlayerAimController>();
                        if (pac != null)
                        {
                            foreach (var a in pac.GetAimedActionnables())
                            {
                                if (a == null) continue;
                                var woa = a.GetComponentInParent<WorldObjectAssociated>();
                                if (woa == null) continue;
                                var wo = woa.GetWorldObject();
                                if (wo == null) continue;
                                target = wo.GetGroup();
                                break;
                            }
                        }
                    }
                    if (target != null)
                        ItemInfoWindow.Show(target);
                }
            }

            if (ModFramework.AutoLoot && _scanRoutine == null)
                _scanRoutine = StartCoroutine(ScanLoop());
            else if (!ModFramework.AutoLoot && _scanRoutine != null)
            {
                StopCoroutine(_scanRoutine);
                _scanRoutine = null;
            }

            var wHandler = Managers.GetManager<WindowsHandler>();
            if (wHandler != null)
            {
                bool open = wHandler.GetHasUiOpen();
                if (_wasUiOpen && !open)
                    _uiClosedAt = Time.time;
                _wasUiOpen = open;
            }

            MiscModule.NightWatcherTick();
        }

        private IEnumerator ScanLoop()
        {
            while (ModFramework.AutoLoot)
            {
                yield return DoScan();
                yield return new WaitForSeconds(ModFramework.LootInterval);
            }
            _scanRoutine = null;
        }

        private static bool _icCountChecked;
        private static MethodInfo _icGetCount;
        private static bool _willItemFitChecked;
        private static MethodInfo _willItemFit;

        private static bool IsInventoryFull(Inventory inv)
        {
            int count = inv.GetInsideWorldObjects().Count;
            int size = inv.GetSize();
            if (count < size) return false;

            if (!_icCountChecked)
            {
                _icGetCount = typeof(WorldObject).GetMethod("GetCount");
                _icCountChecked = true;
            }

            if (_icGetCount != null)
            {
                foreach (var wo in inv.GetInsideWorldObjects())
                {
                    var c = (Vector2Int)_icGetCount.Invoke(wo, null);
                    if (c.x <= 0) return false;
                    if (c.y > 0 && c.x < c.y)
                        return false;
                }
            }

            return true;
        }

        private IEnumerator DoScan()
        {
            var player = Managers.GetManager<PlayersManager>()?.GetActivePlayerController();
            if (player == null) yield break;
            var bp = player.GetPlayerBackpack()?.GetInventory();
            if (bp == null) yield break;

            var wh = Managers.GetManager<WindowsHandler>();
            if (wh != null && wh.GetHasUiOpen()) yield break;

            if (Time.time - _uiClosedAt < 3f) yield break;

            var collectedIds = new HashSet<int>();
            foreach (var existing in bp.GetInsideWorldObjects())
                collectedIds.Add(existing.GetId());

            Vector3 pos = player.transform.position;
            float rangeSqr = ModFramework.LootRange * ModFramework.LootRange;

            foreach (var ag in UnityEngine.Object.FindObjectsByType<ActionGrabable>(FindObjectsSortMode.None))
            {
                if (Vector3.Distance(ag.transform.position, pos) > ModFramework.LootRange) continue;
                if (!ag.GetCanGrab()) continue;
                var wuid = ag.GetComponent<WorldUniqueId>();
                if (wuid == null || wuid.GetWorldUniqueId() <= 0) continue;
                var wo = ag.GetComponent<WorldObjectAssociated>()?.GetWorldObject();
                if (wo == null) continue;
                if (wo.GetGroup() is GroupConstructible) continue;
                if (collectedIds.Contains(wo.GetId())) continue;
                if (IsInventoryFull(bp)) yield break;

                ag.OnAction();
                collectedIds.Add(wo.GetId());
                yield return null;
            }

            yield return null;

            foreach (var am in UnityEngine.Object.FindObjectsByType<ActionMinable>(FindObjectsSortMode.None))
            {
                if (Vector3.Distance(am.transform.position, pos) > ModFramework.LootRange) continue;
                var wo = am.GetComponent<WorldObjectAssociated>()?.GetWorldObject();
                if (wo == null) continue;
                if (wo.GetGroup() is GroupConstructible) continue;
                if (collectedIds.Contains(wo.GetId())) continue;
                if (IsInventoryFull(bp)) yield break;

                var group = wo.GetGroup();

                if (!_willItemFitChecked)
                {
                    _willItemFitChecked = true;
                    try
                    {
                        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                        {
                            var t = asm.GetType("ItemCount.Patches_Config.ContainerRules");
                            if (t == null) continue;
                            _willItemFit = t.GetMethod("WillItemFit", BindingFlags.Public | BindingFlags.Static);
                            break;
                        }
                    }
                    catch { }
                }
                if (_willItemFit != null && !(bool)_willItemFit.Invoke(null, new object[] { bp, group }))
                    continue;

                WorldObjectsHandler.Instance.DestroyWorldObjectGOOnAllClients(wo.GetId());
                WorldObjectsHandler.Instance.DestroyWorldObject(wo.GetId(), false);
                InventoriesHandler.Instance.AddItemToInventory(group, bp, null);
                collectedIds.Add(wo.GetId());
                yield return null;
            }
        }

        private void LateUpdate()
        {
            PositionManager.ReloadIfNeeded();
            MiscModule.ReloadIfNeeded();

            string curSave = "";
            try { curSave = Managers.GetManager<SavedDataHandler>()?.GetCurrentSaveFileName() ?? ""; }
            catch { }
            if (curSave != _lastSaveForReapply)
            {
                _lastSaveForReapply = curSave;
                _godModeApplied = false;
                _reapplyDone = false;
            }

            if (!_godModeApplied && WorldObjectsHandler.Instance != null)
            {
                if (MiscModule.ReapplyGodMode())
                    _godModeApplied = true;
            }

            if (!_reapplyDone && WorldObjectsHandler.Instance != null)
            {
                var player = Managers.GetManager<PlayersManager>()?.GetActivePlayerController();
                if (player != null)
                {
                    MiscModule.ReapplyAll();
                    _reapplyDone = true;
                }
            }

            if (_cachedDispatcher == null)
            {
                _cachedDispatcher = FindAnyObjectByType<PlayerInputDispatcher>();
                if (_cachedDispatcher == null || _cachedDispatcher.inputMap == null) return;
            }
            bool anyOpen = ModFramework.Visible || PositionManager.AnyWindowVisible || ItemInfoWindow.Visible;
            if (anyOpen && !_inputDisabled)
            {
                _cachedDispatcher.inputMap.Disable();
                _inputDisabled = true;
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }
            else if (!anyOpen && _inputDisabled)
            {
                _cachedDispatcher.inputMap.Enable();
                _inputDisabled = false;
                var wh = Managers.GetManager<WindowsHandler>();
                if (wh == null || !wh.GetHasUiOpen())
                {
                    CursorStateManager.SetLockCursorStatus(true);
                }
            }
        }

        private void OnGUI()
        {
            float scale = Mathf.Max(1f, Screen.height / 1080f);
            UIFramework.Scale = scale;
            var prevMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);

            WindowStack.HandleEvents();
            WindowStack.Compute();

            ModFramework.Draw();
            PositionManager.DrawSaveWindow();
            PositionManager.DrawCreateWindow();
            ItemInfoWindow.Draw();

            GUI.matrix = prevMatrix;
        }

        private static bool IsTypingInGameUI()
        {
            try
            {
                var wh = Managers.GetManager<WindowsHandler>();
                if (wh == null) return false;
                var ui = wh.GetOpenedUi();
                return ui == DataConfig.UiType.Chat ||
                       ui == DataConfig.UiType.Feedback ||
                       ui == DataConfig.UiType.TextInput;
            }
            catch { return false; }
        }

        private static Group GetHoveredUIGroup() => InfoWindowHoverPatch.CurrentHoveredGroup;
    }
}

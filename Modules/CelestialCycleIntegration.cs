using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using UnityEngine;

namespace CheatMenu.BuildTest
{
    internal static class CelestialCycleIntegration
    {
        private static bool _resolved;
        private static bool _isLoaded;

        private static Type _managerType;
        private static PropertyInfo _instanceProp;
        private static MethodInfo _jumpToPhase;
        private static FieldInfo _phaseField;
        private static readonly Dictionary<string, FieldInfo> _configFields = new();

        public static bool IsLoaded
        {
            get
            {
                if (!_resolved) Resolve();
                return _isLoaded;
            }
        }

        public static bool ManagerReady
        {
            get
            {
                if (!IsLoaded) return false;
                try { return _instanceProp?.GetValue(null) != null; }
                catch { return false; }
            }
        }

        private static void Resolve()
        {
            _resolved = true;
            try
            {
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    var t = asm.GetType("CelestialCycle.CelestialCycleManager");
                    if (t == null) continue;
                    _managerType = t;
                    var pluginType = asm.GetType("CelestialCycle.Plugin");
                    if (pluginType != null)
                    {
                        foreach (var f in pluginType.GetFields(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static))
                        {
                            if (typeof(ConfigEntryBase).IsAssignableFrom(f.FieldType))
                                _configFields[f.Name] = f;
                        }
                    }
                    break;
                }
                if (_managerType == null) return;

                _instanceProp = _managerType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
                _jumpToPhase = _managerType.GetMethod("JumpToPhase", BindingFlags.Public | BindingFlags.Instance);
                _phaseField = _managerType.GetField("_phase", BindingFlags.NonPublic | BindingFlags.Instance);

                _isLoaded = _instanceProp != null && _jumpToPhase != null && _phaseField != null;
            }
            catch { _isLoaded = false; }
        }

        public static float GetPhase()
        {
            if (!ManagerReady) return 0f;
            return (float)_phaseField.GetValue(_instanceProp.GetValue(null));
        }

        public static void SetPhase(float phase)
        {
            if (!ManagerReady) return;
            _jumpToPhase.Invoke(_instanceProp.GetValue(null), new object[] { Mathf.Repeat(phase, 1f) });
        }

        private static ConfigEntryBase GetConfigEntry(string fieldName)
        {
            if (!_configFields.TryGetValue(fieldName, out var fi)) return null;
            return (ConfigEntryBase)fi.GetValue(null);
        }

        public static bool GetBool(string fieldName) => (bool)(GetConfigEntry(fieldName)?.BoxedValue ?? false);
        public static float GetFloat(string fieldName) => (float)(GetConfigEntry(fieldName)?.BoxedValue ?? 0f);
        public static int GetInt(string fieldName) => (int)(GetConfigEntry(fieldName)?.BoxedValue ?? 0);
        public static string GetString(string fieldName) => GetConfigEntry(fieldName)?.BoxedValue?.ToString() ?? "";

        public static void SetBool(string fieldName, bool val) { var e = GetConfigEntry(fieldName); if (e != null) e.BoxedValue = val; }
        public static void SetFloat(string fieldName, float val) { var e = GetConfigEntry(fieldName); if (e != null) e.BoxedValue = val; }
        public static void SetInt(string fieldName, int val) { var e = GetConfigEntry(fieldName); if (e != null) e.BoxedValue = val; }
        public static void SetString(string fieldName, string val) { var e = GetConfigEntry(fieldName); if (e != null) e.BoxedValue = val; }
    }
}

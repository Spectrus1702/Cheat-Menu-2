using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using SpaceCraft;
using UnityEngine;

namespace CheatMenu.BuildTest
{
    [HarmonyPatch(typeof(MachineAutoCrafter))]
    internal static class AutoCrafterOverridePatch
    {
        [HarmonyPatch("SetItemsInRange")]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> TranspileRange(IEnumerable<CodeInstruction> instructions)
        {
            var list = new List<CodeInstruction>(instructions);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].opcode == OpCodes.Ldfld && list[i].operand is FieldInfo fi
                    && fi.Name == "range" && fi.DeclaringType == typeof(MachineAutoCrafter))
                {
                    list.Insert(i + 1, new CodeInstruction(OpCodes.Call,
                        typeof(AutoCrafterOverridePatch).GetMethod(nameof(GetRange),
                            BindingFlags.NonPublic | BindingFlags.Static)));
                    break;
                }
            }
            return list;
        }

        [HarmonyPatch("Awake")]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> TranspileSpeed(IEnumerable<CodeInstruction> instructions)
        {
            var list = new List<CodeInstruction>(instructions);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].opcode == OpCodes.Ldfld && list[i].operand is FieldInfo fi
                    && fi.Name == "craftEveryXSec" && fi.DeclaringType == typeof(MachineAutoCrafter))
                {
                    list.Insert(i + 1, new CodeInstruction(OpCodes.Call,
                        typeof(AutoCrafterOverridePatch).GetMethod(nameof(GetSpeed),
                            BindingFlags.NonPublic | BindingFlags.Static)));
                    break;
                }
            }
            return list;
        }

        [HarmonyPatch("GetRange")]
        [HarmonyPrefix]
        private static bool Prefix_GetRange(ref float __result)
        {
            if (MiscModule.AutoCrafterOverride)
            {
                __result = MiscModule.AutoCrafterRange;
                return false;
            }
            return true;
        }

        private static FieldInfo _timeField;

        [HarmonyPatch("GetLoaderStatus")]
        [HarmonyPrefix]
        private static bool Prefix_LoaderStatus(MachineAutoCrafter __instance, ref float __result)
        {
            if (!MiscModule.AutoCrafterOverride) return true;

            if (_timeField == null)
                _timeField = AccessTools.Field(typeof(MachineAutoCrafter), "_timeHasCrafted");

            float t = (float)_timeField.GetValue(__instance);
            __result = Mathf.InverseLerp(t, t + MiscModule.AutoCrafterSpeed, Time.time);
            return false;
        }

        private static float GetRange(float original)
        {
            if (MiscModule.AutoCrafterOverride)
                return MiscModule.AutoCrafterRange;
            return original;
        }

        private static float GetSpeed(float original)
        {
            if (MiscModule.AutoCrafterOverride)
                return MiscModule.AutoCrafterSpeed;
            return original;
        }
    }
}

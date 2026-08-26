using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using SpaceCraft;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CheatMenu.BuildTest
{
    [HarmonyPatch]
    internal static class PlayerOverridesPatch
    {
        private static FieldInfo _jetpackFactorField;
        private static FieldInfo _moveSpeedField;

        [HarmonyPatch(typeof(PlayerMovable), "UpdatePlayerMovement")]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var list = new List<CodeInstruction>(instructions);
            bool speedMultInserted = false;
            bool heightMultInserted = false;
            bool upforceInserted = false;

            for (int i = 0; i < list.Count; i++)
            {
                // Fly speed: replace 250f constant with GetFlySpeed()
                if (list[i].opcode == OpCodes.Ldc_R4 && list[i].operand is float fv && fv == 250f)
                {
                    list[i] = new CodeInstruction(OpCodes.Call,
                        typeof(PlayerOverridesPatch).GetMethod(nameof(GetFlySpeed), BindingFlags.NonPublic | BindingFlags.Static));
                }

                // jetpackFactor patterns
                if (list[i].opcode == OpCodes.Ldfld && list[i].operand is FieldInfo fi && fi.Name == "jetpackFactor")
                {
                    // Height: jetpackFactor * 2f → * 2f * heightMult
                    if (!heightMultInserted && i + 2 < list.Count
                        && list[i + 1].opcode == OpCodes.Ldc_R4 && list[i + 1].operand is float f2 && f2 == 2f
                        && list[i + 2].opcode == OpCodes.Mul)
                    {
                        list.Insert(i + 3, new CodeInstruction(OpCodes.Call,
                            typeof(PlayerOverridesPatch).GetMethod(nameof(GetJetpackHeightMult), BindingFlags.NonPublic | BindingFlags.Static)));
                        list.Insert(i + 4, new CodeInstruction(OpCodes.Mul));
                        heightMultInserted = true;
                    }
                    // Speed: num *= jetpackFactor → * jetpackFactor * speedMult
                    else if (!speedMultInserted && i + 1 < list.Count && list[i + 1].opcode == OpCodes.Mul)
                    {
                        list.Insert(i + 2, new CodeInstruction(OpCodes.Call,
                            typeof(PlayerOverridesPatch).GetMethod(nameof(GetJetpackSpeedMult), BindingFlags.NonPublic | BindingFlags.Static)));
                        list.Insert(i + 3, new CodeInstruction(OpCodes.Mul));
                        speedMultInserted = true;
                    }
                }

                // Upforce: Lerp(0, 20, ...) → Lerp(0, 20 * upforceMult, ...)
                if (!upforceInserted && list[i].opcode == OpCodes.Ldc_R4 && list[i].operand is float f0 && f0 == 0f
                    && i + 2 < list.Count
                    && list[i + 1].opcode == OpCodes.Ldc_R4 && list[i + 1].operand is float f20 && f20 == 20f
                    && list[i + 2].opcode == OpCodes.Ldc_R4 && list[i + 2].operand is float f02 && f02 == 0f)
                {
                    list.Insert(i + 2, new CodeInstruction(OpCodes.Call,
                        typeof(PlayerOverridesPatch).GetMethod(nameof(GetJetpackUpforce), BindingFlags.NonPublic | BindingFlags.Static)));
                    list.Insert(i + 3, new CodeInstruction(OpCodes.Mul));
                    upforceInserted = true;
                }
            }

            return list;
        }

        private static float GetFlySpeed() => MiscModule.FlySpeedOverride;
        private static float GetJetpackSpeedMult() => MiscModule.JetpackSpeedMult;
        private static float GetJetpackHeightMult() => MiscModule.JetpackHeightMult;
        private static float GetJetpackUpforce() => MiscModule.JetpackUpforceMult;

        [HarmonyPatch(typeof(PlayerMovable), "UpdatePlayerMovement")]
        [HarmonyPrefix]
        private static void Prefix(PlayerMovable __instance)
        {
            if (__instance.GetFlyMode() && Mouse.current != null)
            {
                var btn = ModConfig.GetMouseButtonControl(Mouse.current, ModConfig.DisableFlyButton);
                if (btn != null && btn.wasPressedThisFrame)
                    MiscModule.DisableFlyMode();
            }

            if (_jetpackFactorField == null)
                _jetpackFactorField = typeof(PlayerMovable).GetField("jetpackFactor", BindingFlags.NonPublic | BindingFlags.Instance);

            float baseJetpack = ComputeBaseJetpackFactor(__instance);
            bool jetOverride = MiscModule.JetpackSpeedMult != 1f || MiscModule.JetpackHeightMult != 1f;

            if (jetOverride && baseJetpack > 0f)
                _jetpackFactorField?.SetValue(__instance, baseJetpack);
            else if (!jetOverride)
                _jetpackFactorField?.SetValue(__instance, baseJetpack);

            if (baseJetpack > 0f)
            {
                var fall = __instance.GetComponent<PlayerFallDamage>();
                if (fall != null)
                    typeof(PlayerFallDamage).GetField("distanceMinForDamage", BindingFlags.NonPublic | BindingFlags.Instance)
                        ?.SetValue(fall, float.MaxValue);
            }

            if (_moveSpeedField == null)
                _moveSpeedField = typeof(PlayerMovable).GetField("moveSpeedChangePercentage", BindingFlags.NonPublic | BindingFlags.Instance);

            float bs = MiscModule.BootsSpeedOverride;
            if (bs >= 0f)
                _moveSpeedField?.SetValue(__instance, bs);
            else
                _moveSpeedField?.SetValue(__instance, ComputeBaseBootsSpeed(__instance));
        }

        private static float ComputeBaseJetpackFactor(PlayerMovable movable)
        {
            var equip = movable.GetComponent<PlayerEquipment>()?.GetInventory();
            if (equip == null) return 0f;
            foreach (var wo in equip.GetInsideWorldObjects())
            {
                var gi = wo.GetGroup() as GroupItem;
                if (gi != null && gi.GetId().StartsWith("Jetpack"))
                    return (float)gi.GetGroupValue() / 100f;
            }
            return 0f;
        }

        private static float ComputeBaseBootsSpeed(PlayerMovable movable)
        {
            var equip = movable.GetComponent<PlayerEquipment>()?.GetInventory();
            if (equip == null) return 0f;
            foreach (var wo in equip.GetInsideWorldObjects())
            {
                var gi = wo.GetGroup() as GroupItem;
                if (gi != null && gi.GetId().StartsWith("BootsSpeed"))
                    return gi.GetGroupValue();
            }
            return 0f;
        }
    }
}

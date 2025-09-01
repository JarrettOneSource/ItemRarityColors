using System;
using System.Linq;
using HarmonyLib;
using MelonLoader;
using UnityEngine;

namespace ItemRarityColors.Integration
{
    internal static class ADVRIntegration
    {
        private const string OurModId = "ItemRarityColors";

        public static void EvaluateAndApply()
        {
            try
            {
                bool enabled = GetManagerEnabledFlag(OurModId);
                MelonLogger.Msg($"ItemRarityColors: EvaluateAndApply -> enabled={enabled}");
                if (enabled && !Patches.RarityTintPatches.IsApplied)
                    Patches.RarityTintPatches.Apply();
                else if (!enabled && Patches.RarityTintPatches.IsApplied)
                    Patches.RarityTintPatches.Remove();
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"ItemRarityColors: Enablement evaluation failed: {ex.Message}");
            }
        }

        private static bool GetManagerEnabledFlag(string modId)
        {
            try
            {
                if (GameHandler.INSTANCE == null) return false;
                return ES3.Load("mod_enabled_" + modId, false, GameHandler.INSTANCE.e3Settings);
            }
            catch { return false; }
        }

        private static string GetGameVersionOrFallback()
        {
            try { return GameHandler.GetGameVersionString(); }
            catch { return "unknown"; }
        }

        private static void AppendPseudoMod(ModLoader __instance)
        {
            try
            {
                if (__instance == null) return;
                var arr = __instance.loadedMods ?? Array.Empty<ModLoader.Mod>();
                if (arr.Any(m => string.Equals(m.modId, OurModId, StringComparison.OrdinalIgnoreCase)))
                    return; // already listed

                var newMod = new ModLoader.Mod
                {
                    modId = OurModId,
                    modName = "Item Rarity Colors",
                    modDesc = "Tint item edges by rarity (MelonLoader mod).",
                    modVersion = GetGameVersionOrFallback()
                };

                var newArr = new ModLoader.Mod[arr.Length + 1];
                Array.Copy(arr, newArr, arr.Length);
                newArr[arr.Length] = newMod;
                __instance.loadedMods = newArr;
                MelonLogger.Msg("ItemRarityColors: Added pseudo-mod entry to in-game mod list.");
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"ItemRarityColors: Failed to append ItemRarityColors to mod list: {ex.Message}");
            }
        }

        internal static class IntegrationPatches
        {
            [HarmonyPatch(typeof(ModLoader), nameof(ModLoader.Initialize))]
            internal static class ModLoader_Initialize_PostfixPatch
            {
                [HarmonyPostfix]
                private static void Postfix(ModLoader __instance)
                {
                    AppendPseudoMod(__instance);
                }
            }

            [HarmonyPatch(typeof(SettingsMod), nameof(SettingsMod.OnApplyClick))]
            internal static class SettingsMod_OnApplyClick_PostfixPatch
            {
                [HarmonyPostfix]
                private static void Postfix()
                {
                    ADVRIntegration.EvaluateAndApply();
                }
            }

            [HarmonyPatch(typeof(GameHandler), "Awake")]
            internal static class GameHandler_Awake_PostfixPatch
            {
                [HarmonyPostfix]
                private static void Postfix()
                {
                    ADVRIntegration.EvaluateAndApply();
                }
            }
        }
    }
}

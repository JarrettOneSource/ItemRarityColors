using System;
using HarmonyLib;
using MelonLoader;

namespace ItemRarityColors.Patches
{
    // Lightweight diagnostics to help pinpoint where data goes missing.
    internal static class DiagnosticsPatches
    {
        private static HarmonyLib.Harmony _harmony;
        private const string HarmonyId = "ItemRarityColors.Diagnostics";
        private static bool _applied;

        public static void Apply()
        {
            if (_applied) return;
            try
            {
                if (Helpers.Preferences.EnableDebugLogs?.Value != true)
                    return;

                _harmony ??= new HarmonyLib.Harmony(HarmonyId);
                _harmony.CreateClassProcessor(typeof(ItemUpgrade_GetLocalizedName_PostfixPatch)).Patch();
                _harmony.CreateClassProcessor(typeof(ItemUpgrade_GetLocalizedDesc_PostfixPatch)).Patch();
                _harmony.CreateClassProcessor(typeof(ItemCreator_CreateItemMesh_PostfixPatch)).Patch();
                _applied = true;
                MelonLogger.Msg("ItemRarityColors: Diagnostics patches applied (debug enabled).");
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"ItemRarityColors: Failed to apply diagnostics patches: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(ItemUpgrade), nameof(ItemUpgrade.GetLocalizedName))]
        private static class ItemUpgrade_GetLocalizedName_PostfixPatch
        {
            [HarmonyPostfix]
            private static void Postfix(ItemUpgrade __instance, ref string __result)
            {
                try
                {
                    if (Helpers.Preferences.EnableDebugLogs?.Value != true)
                        return;
                    if (string.IsNullOrEmpty(__result))
                    {
                        string id = __instance?.rolledItem?.id ?? "<null>";
                        MelonLogger.Msg($"ItemRarityColors: GetLocalizedName -> empty (rolledItem.id={id})");
                    }
                }
                catch { }
            }
        }

        [HarmonyPatch(typeof(ItemUpgrade), nameof(ItemUpgrade.GetLocalizedDesc))]
        private static class ItemUpgrade_GetLocalizedDesc_PostfixPatch
        {
            [HarmonyPostfix]
            private static void Postfix(ItemUpgrade __instance, ref string __result)
            {
                try
                {
                    if (Helpers.Preferences.EnableDebugLogs?.Value != true)
                        return;
                    if (string.IsNullOrEmpty(__result))
                    {
                        string id = __instance?.rolledItem?.id ?? "<null>";
                        MelonLogger.Msg($"ItemRarityColors: GetLocalizedDesc -> empty (rolledItem.id={id})");
                    }
                }
                catch { }
            }
        }

        [HarmonyPatch(typeof(ItemCreator), nameof(ItemCreator.CreateItemMesh))]
        private static class ItemCreator_CreateItemMesh_PostfixPatch
        {
            [HarmonyPostfix]
            private static void Postfix(ItemCreator __instance)
            {
                try
                {
                    if (Helpers.Preferences.EnableDebugLogs?.Value != true)
                        return;
                    var sp = __instance?.sprite;
                    string info = sp != null ? $"sprite={sp.name} ({sp.rect.width}x{sp.rect.height})" : "sprite=<null>";
                    MelonLogger.Msg($"ItemRarityColors: CreateItemMesh -> {info}");
                }
                catch { }
            }
        }
    }
}

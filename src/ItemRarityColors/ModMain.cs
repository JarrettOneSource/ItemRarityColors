using MelonLoader;
using HarmonyLib;
using ItemRarityColors.Helpers;

[assembly: MelonInfo(typeof(ItemRarityColors.ModMain), "ItemRarityColors", "1.0.0", "Generic")]
// Optional: restrict to a specific game. Replace with your game CompanyName/ProductName from the executable metadata.
// [assembly: MelonGame("CompanyName", "GameName")]

namespace ItemRarityColors
{
    public sealed class ModMain : MelonMod
    {
        public override void OnInitializeMelon()
        {
            // Preferences first so logging can honor the debug toggle
            Preferences.Init();
            Log.Debug("ItemRarityColors: initializing...");
            try
            {
                // Enable Harmony internal debug if debug logs are on
                HarmonyLib.Harmony.DEBUG = Preferences.EnableDebugLogs?.Value ?? false;
            }
            catch { /* ignore */ }

            // Always-on integration patches (typed attributes)
            var integrationHarmony = new HarmonyLib.Harmony("ItemRarityColors.Integration");
            // Patch only the integration patch classes
            integrationHarmony.CreateClassProcessor(typeof(Integration.ADVRIntegration.IntegrationPatches.ModLoader_Initialize_PostfixPatch)).Patch();
            integrationHarmony.CreateClassProcessor(typeof(Integration.ADVRIntegration.IntegrationPatches.SettingsMod_OnApplyClick_PostfixPatch)).Patch();
            integrationHarmony.CreateClassProcessor(typeof(Integration.ADVRIntegration.IntegrationPatches.GameHandler_Awake_PostfixPatch)).Patch();

            // Evaluate enablement and apply/remove rarity patches accordingly
            Integration.ADVRIntegration.EvaluateAndApply();

            // Apply lightweight diagnostics if debug is enabled
            Patches.DiagnosticsPatches.Apply();
        }
    }
}

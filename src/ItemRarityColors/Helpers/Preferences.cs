using MelonLoader;

namespace ItemRarityColors.Helpers
{
    internal static class Preferences
    {
        internal static MelonPreferences_Category? Category { get; private set; }
        internal static MelonPreferences_Entry<bool>? EnableDebugLogs { get; private set; }

        internal static void Init()
        {
            // Category identifier should be stable for existing users
            Category ??= MelonPreferences.CreateCategory("ItemRarityColors", "Item Rarity Colors");
            // Rename/ensure the debug preference exists as EnableDebugLogs, default enabled
            EnableDebugLogs ??= Category.CreateEntry("EnableDebugLogs", true, "Enable Debug Logs");
        }
    }
}


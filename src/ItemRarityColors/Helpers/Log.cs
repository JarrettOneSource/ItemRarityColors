using MelonLoader;

namespace ItemRarityColors.Helpers
{
    internal static class Log
    {
        internal static void Debug(string message)
        {
            // If preferences aren't initialized yet, treat as enabled by default
            bool enabled = Preferences.EnableDebugLogs?.Value ?? true;
            if (enabled)
                MelonLogger.Msg(message);
        }
    }
}


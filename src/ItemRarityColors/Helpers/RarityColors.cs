using UnityEngine;

namespace ItemRarityColors.Helpers
{
    internal static class RarityColors
    {
        // Default tier colors
        // 1 = Common (White), 2 = Uncommon (Green), 3 = Legendary (Red)
        public static Color GetColorForTier(int tier)
        {
            switch (tier)
            {
                case 3: return new Color(1.0f, 0.25f, 0.25f, 1.0f); // Red
                case 2: return new Color(0.30f, 0.90f, 0.30f, 1.0f); // Green
                default: return new Color(1.0f, 1.0f, 1.0f, 1.0f);   // White
            }
        }
    }
}

using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Shared Bronze Age / Ancient Egyptian UX Design System tokens and interaction helpers.
    /// Single source of truth for palette, badge colors, status tiers, and tactile mobile feedback.
    /// </summary>
    public static class BronzeAgeTheme
    {
        // Primary Surfaces
        public static readonly Color PapyrusLight = new(0.95f, 0.90f, 0.80f, 1f);
        public static readonly Color PapyrusSelected = new(0.99f, 0.95f, 0.84f, 1f);
        public static readonly Color PapyrusLocked = new(0.82f, 0.78f, 0.71f, 0.88f);
        public static readonly Color LimestoneInset = new(0.90f, 0.83f, 0.70f, 1f);
        public static readonly Color SandstoneBronze = new(0.24f, 0.17f, 0.11f, 0.96f);
        public static readonly Color ObsidianDetail = new(0.18f, 0.13f, 0.08f, 0.97f);
        public static readonly Color ScrimDark = new(0.05f, 0.04f, 0.03f, 0.82f);

        // Ink & Accents
        public static readonly Color InkDark = new(0.16f, 0.11f, 0.06f, 1f);
        public static readonly Color InkMuted = new(0.36f, 0.27f, 0.17f, 1f);
        public static readonly Color InkCream = new(0.97f, 0.94f, 0.86f, 1f);
        public static readonly Color RoyalGold = new(0.96f, 0.80f, 0.34f, 1f);
        public static readonly Color BorderBronze = new(0.55f, 0.42f, 0.25f, 0.88f);
        public static readonly Color BorderSelected = new(0.88f, 0.66f, 0.16f, 1f);

        // Semantic Status & Feedback
        public static readonly Color StatusPositive = new(0.18f, 0.50f, 0.22f, 1f);
        public static readonly Color StatusInfo = new(0.20f, 0.46f, 0.66f, 1f);
        public static readonly Color StatusWarning = new(0.70f, 0.46f, 0.12f, 1f);
        public static readonly Color StatusCritical = new(0.78f, 0.25f, 0.20f, 1f);

        // Aliases for card badges & status ink
        public static readonly Color SuccessInk = StatusPositive;
        public static readonly Color InfoInk = StatusInfo;
        public static readonly Color WarningInk = StatusWarning;
        public static readonly Color DangerInk = StatusCritical;
        public static readonly Color GoldInk = new(0.68f, 0.48f, 0.14f, 1f);

        // Brighter variants on dark panels
        public static readonly Color BrightPositive = new(0.56f, 0.92f, 0.52f, 1f);
        public static readonly Color BrightWarning = new(0.98f, 0.78f, 0.38f, 1f);
        public static readonly Color BrightCritical = new(1.0f, 0.55f, 0.48f, 1f);

        public static bool HapticsEnabled { get; set; } = true;

        public static void TriggerHaptic(bool strong = false)
        {
            if (!HapticsEnabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (strong) Handheld.Vibrate();
            }
            catch
            {
                // Ignore on devices without vibration permission or hardware motor
            }
#endif
        }
    }
}

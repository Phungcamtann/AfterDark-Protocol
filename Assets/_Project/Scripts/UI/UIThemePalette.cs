using UnityEngine;

namespace AfterDarkProtocol.UI
{
    /// <summary>
    /// Centralized Tactical Dark Military color tokens shared across HUD and overlay menus.
    /// </summary>
    public static class UIThemePalette
    {
        public static readonly Color PanelBackground = new Color(0.055f, 0.070f, 0.095f, 0.84f);
        public static readonly Color PanelSurface = new Color(0.100f, 0.125f, 0.165f, 0.92f);
        public static readonly Color PanelBorder = new Color(0.240f, 0.285f, 0.355f, 0.90f);
        public static readonly Color ModalBackdrop = new Color(0.025f, 0.032f, 0.048f, 0.80f);

        public static readonly Color AccentAmber = new Color(0.960f, 0.620f, 0.070f, 1f);
        public static readonly Color AccentCyan = new Color(0.220f, 0.740f, 0.970f, 1f);

        public static readonly Color HealthHigh = new Color(0.180f, 0.800f, 0.440f, 1f);
        public static readonly Color HealthMid = new Color(0.960f, 0.620f, 0.070f, 1f);
        public static readonly Color HealthLow = new Color(0.920f, 0.230f, 0.230f, 1f);
        public static readonly Color BarTrack = new Color(0.090f, 0.105f, 0.135f, 0.95f);

        public static readonly Color BossPhase1 = new Color(0.780f, 0.160f, 0.220f, 1f);
        public static readonly Color BossPhase2 = new Color(1.000f, 0.200f, 0.140f, 1f);

        public static readonly Color TextPrimary = new Color(0.950f, 0.965f, 0.985f, 1f);
        public static readonly Color TextSecondary = new Color(0.620f, 0.675f, 0.750f, 1f);
        public static readonly Color TextDanger = new Color(0.980f, 0.320f, 0.320f, 1f);
        public static readonly Color TextVictory = new Color(0.240f, 0.860f, 0.520f, 1f);

        public static readonly Color SlotInactive = new Color(0.110f, 0.135f, 0.180f, 0.78f);
        public static readonly Color SlotActive = new Color(0.960f, 0.620f, 0.070f, 0.22f);
        public static readonly Color SlotActiveBorder = new Color(0.960f, 0.620f, 0.070f, 1f);

        public static readonly Color ButtonNormal = new Color(0.145f, 0.180f, 0.235f, 1f);
        public static readonly Color ButtonHover = new Color(0.220f, 0.275f, 0.360f, 1f);
        public static readonly Color ButtonPressed = new Color(0.960f, 0.620f, 0.070f, 1f);
    }
}

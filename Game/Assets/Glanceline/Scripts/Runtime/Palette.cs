using UnityEngine;

namespace Glanceline
{
    /// <summary>One place for colours. Threat and ally also differ in shape, never colour alone.</summary>
    public static class Palette
    {
        public static readonly Color SkyTop = Hex(0x0B1736);
        public static readonly Color SkyBottom = Hex(0x03060F);
        public static readonly Color Grid = new Color(0.45f, 0.65f, 1f, 0.07f);
        public static readonly Color Cloud = new Color(0.55f, 0.75f, 1f, 0.035f);

        public static readonly Color Core = Hex(0xBFE6FF);
        public static readonly Color CoreLocked = Hex(0xFFFFFF);
        public static readonly Color CoreGlow = new Color(0.25f, 0.8f, 1f, 0.55f);
        public static readonly Color Lock = Hex(0x3FE0FF);
        public static readonly Color Reticle = new Color(1f, 1f, 1f, 0.85f);

        public static readonly Color Threat = Hex(0xFF5A36);
        public static readonly Color ThreatGlow = new Color(1f, 0.35f, 0.12f, 0.6f);
        public static readonly Color Ally = Hex(0x36D6C3);
        public static readonly Color AllyGlow = new Color(0.2f, 0.85f, 0.8f, 0.35f);

        public static readonly Color Gold = Hex(0xFFD166);
        public static readonly Color Bad = Hex(0xFF3B6B);
        public static readonly Color Good = Hex(0x7CFFB2);
        public static readonly Color Text = Hex(0xEAF2FF);
        public static readonly Color TextDim = new Color(0.75f, 0.82f, 0.95f, 0.65f);
        public static readonly Color Panel = new Color(0.03f, 0.06f, 0.14f, 0.88f);
        public static readonly Color PanelEdge = new Color(0.25f, 0.8f, 1f, 0.35f);

        public static Color WithAlpha(this Color c, float a) => new Color(c.r, c.g, c.b, a);

        public static Color Hex(int rgb) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }
}

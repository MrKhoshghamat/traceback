using UnityEngine;

namespace Traceback.Presentation
{
    // Neon cyber palette. Warnings always pair a color with text or a symbol.
    public static class Theme
    {
        public static readonly Color Background = Hex(0x0A, 0x0E, 0x1A);
        public static readonly Color Panel = Hex(0x11, 0x18, 0x27);
        public static readonly Color PanelAlt = Hex(0x17, 0x20, 0x33);
        public static readonly Color Cyan = Hex(0x22, 0xE5, 0xF0);
        public static readonly Color CyanDim = Hex(0x12, 0x7A, 0x85);
        public static readonly Color Amber = Hex(0xFF, 0xB5, 0x47);
        public static readonly Color Danger = Hex(0xFF, 0x3D, 0x7F);
        public static readonly Color Text = Hex(0xE8, 0xF1, 0xFF);
        public static readonly Color TextDim = Hex(0x8A, 0x97, 0xB0);
        public static readonly Color Disabled = Hex(0x2A, 0x33, 0x47);

        public static readonly Color Magenta = Hex(0xFF, 0x2B, 0xD6);
        public static readonly Color Navy = Hex(0x06, 0x09, 0x13);
        public static readonly Color Edge = new Color(0x22 / 255f, 0xE5 / 255f, 0xF0 / 255f, 0.55f);
        public static readonly Color Grid = new Color(0x22 / 255f, 0xE5 / 255f, 0xF0 / 255f, 0.05f);

        private static Color Hex(byte r, byte g, byte b)
        {
            return new Color32(r, g, b, 255);
        }
    }
}

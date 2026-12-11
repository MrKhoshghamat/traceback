using UnityEngine;

namespace Traceback.Presentation
{
    // Terminal palette. Warnings always pair a color with text or a symbol.
    public static class Theme
    {
        public static readonly Color Background = Hex(0x15, 0x17, 0x1B);
        public static readonly Color Panel = Hex(0x1E, 0x22, 0x28);
        public static readonly Color PanelAlt = Hex(0x25, 0x2A, 0x31);
        public static readonly Color Cyan = Hex(0x4F, 0xD8, 0xE8);
        public static readonly Color CyanDim = Hex(0x2B, 0x7F, 0x8A);
        public static readonly Color Amber = Hex(0xFF, 0xB5, 0x47);
        public static readonly Color Danger = Hex(0xFF, 0x5C, 0x5C);
        public static readonly Color Text = Hex(0xE6, 0xED, 0xF3);
        public static readonly Color TextDim = Hex(0x8B, 0x94, 0x9E);
        public static readonly Color Disabled = Hex(0x3A, 0x3F, 0x47);

        private static Color Hex(byte r, byte g, byte b)
        {
            return new Color32(r, g, b, 255);
        }
    }
}

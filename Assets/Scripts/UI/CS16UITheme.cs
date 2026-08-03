using UnityEngine;
using System.Collections.Generic;

namespace BhopGame.UI
{
    public static class CS16UITheme
    {
        // Authentic CS 1.6 Color Palette
        public static readonly Color ColorDarkGreenBG = new Color(0.035f, 0.052f, 0.045f, 0.97f);
        public static readonly Color ColorHeaderGreen = new Color(0.075f, 0.12f, 0.095f, 1f);
        public static readonly Color ColorBorderGreen = new Color(0.18f, 0.38f, 0.25f, 1f);
        public static readonly Color ColorBrightNeonGreen = new Color(0.22f, 1f, 0.42f, 1f);
        public static readonly Color ColorHudYellow = new Color(1f, 0.76f, 0.12f, 1f);
        public static readonly Color ColorTextLightGreen = new Color(0.72f, 0.84f, 0.76f, 1f);
        private static readonly Dictionary<uint, Texture2D> textureCache = new Dictionary<uint, Texture2D>();

        public static Texture2D CreateSolidTexture(Color color)
        {
            Color32 color32 = color;
            uint key = ((uint)color32.r << 24) | ((uint)color32.g << 16) |
                ((uint)color32.b << 8) | color32.a;
            if (textureCache.TryGetValue(key, out Texture2D cached)) return cached;

            Texture2D tex = new Texture2D(1, 1);
            tex.name = "UI_Color_" + key;
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.SetPixel(0, 0, color);
            tex.Apply(false, true);
            textureCache[key] = tex;
            return tex;
        }

        public static GUIStyle GetPanelStyle()
        {
            GUIStyle style = new GUIStyle(GUI.skin.box);
            style.normal.background = CreateSolidTexture(ColorDarkGreenBG);
            style.border = new RectOffset(2, 2, 2, 2);
            return style;
        }

        public static GUIStyle GetButtonStyle()
        {
            GUIStyle style = new GUIStyle(GUI.skin.button);
            style.normal.background = CreateSolidTexture(ColorHeaderGreen);
            style.normal.textColor = ColorTextLightGreen;
            style.hover.background = CreateSolidTexture(ColorBorderGreen);
            style.hover.textColor = ColorBrightNeonGreen;
            style.active.background = CreateSolidTexture(new Color(0.12f, 0.28f, 0.18f, 1f));
            style.active.textColor = Color.white;
            style.fontStyle = FontStyle.Bold;
            style.fontSize = 14;
            style.alignment = TextAnchor.MiddleCenter;
            return style;
        }

        public static GUIStyle GetHudDigitStyle()
        {
            GUIStyle style = new GUIStyle(GUI.skin.label);
            style.normal.textColor = ColorHudYellow;
            style.fontSize = 24;
            style.fontStyle = FontStyle.Bold;
            return style;
        }
    }
}

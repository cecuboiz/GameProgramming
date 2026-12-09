using UnityEngine;

// The game's text font: Lilita One (free, SIL Open Font License, Assets/Resources/Fonts).
// A thick, round font that is easy to read on dark backgrounds. It is already heavy,
// so texts use the normal style (Unity's fake bold would only blur it).
// Characters it does not have (♥ ▲ ← →) come from Unity's built-in font (set in the importer).
public static class GameFont
{
    public const string ResourcePath = "Fonts/LilitaOne-Regular";
    static Font font;

    public static Font Get()
    {
        if (font == null) font = Resources.Load<Font>(ResourcePath);
        if (font == null) font = Builtin;   // font file missing: fall back to Unity's font
        return font;
    }

    public static Font Builtin => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

    // Bold only for Unity's thin built-in font.
    public static FontStyle Style => Get() == Builtin ? FontStyle.Bold : FontStyle.Normal;
}

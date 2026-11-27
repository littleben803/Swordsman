using System;
using UnityEngine;

// The approved outdoor art occupies the original camp background Sprite slot.
// Its extra pixels extend the picture horizontally without changing the camp script coordinates.
public static class SwordsmanCampWideArt
{
    static readonly string[] Backgrounds = {
        null, "camp01_t4", "camp02_t0", null, null, "camp05_t0", null, null,
        "camp08_t0", null, null, null, "camp08_t0", null, "camp08_t0",
        null, null, "camp08_t0", "camp08_t0", null, "camp08_t0", "camp08_t0",
        null, "camp23_t0", "camp23_t0", "Camp25_t0", "camp26_t0", "Camp27_t0",
        "Camp28_t16", "Camp29_t0", "camp30_t0", "camp31_t0", "camp32_t0", "camp33_t0"
    };

    public static bool TryGet( int camp, out string artName, out int pixelWidth,
        out int pixelHeight, out float leftExtension )
    {
        artName = camp >= 0 && camp < Backgrounds.Length ? Backgrounds[ camp ] : null;
        pixelWidth = artName == null ? 0 : artName == "camp02_t0" ? 2048 : 1744;
        pixelHeight = artName == null ? 0 : artName == "camp02_t0" ? 1440 : 804;
        leftExtension = artName == null ? 0.0f : artName == "camp02_t0" ? 62.0f :
            artName == "camp23_t0" ? 58.0f : 57.5f;
        return artName != null;
    }

    public static bool TryGetBySpriteName( string spriteName, out int pixelWidth,
        out int pixelHeight, out float leftExtension )
    {
        pixelWidth = pixelHeight = 0;
        leftExtension = 0.0f;
        if ( string.IsNullOrEmpty( spriteName ) ||
             !spriteName.StartsWith( "camp", StringComparison.OrdinalIgnoreCase ) ) return false;
        int separator = spriteName.IndexOf( "_t", StringComparison.OrdinalIgnoreCase );
        int camp;
        if ( separator <= 4 || !int.TryParse( spriteName.Substring( 4, separator - 4 ), out camp ) ) return false;
        string artName;
        if ( !TryGet( camp, out artName, out pixelWidth, out pixelHeight, out leftExtension ) ||
             !string.Equals( spriteName.Substring( separator ),
                artName.Substring( artName.IndexOf( "_t", StringComparison.OrdinalIgnoreCase ) ),
                StringComparison.OrdinalIgnoreCase ) )
        {
            pixelWidth = pixelHeight = 0;
            leftExtension = 0.0f;
            return false;
        }
        return true;
    }

    public static bool MatchesReplacement( Sprite legacy, Sprite replacement )
    {
        int width, height;
        float left;
        if ( legacy == null || replacement == null ||
             !TryGetBySpriteName( legacy.name, out width, out height, out left ) ) return false;
        return Mathf.Approximately( replacement.rect.width, width ) &&
            Mathf.Approximately( replacement.rect.height, height ) &&
            Mathf.Approximately( replacement.pixelsPerUnit, legacy.pixelsPerUnit * 2.0f ) &&
            Vector2.Distance( new Vector2( legacy.pivot.x / legacy.rect.width,
                    legacy.pivot.y / legacy.rect.height ),
                new Vector2( replacement.pivot.x / replacement.rect.width,
                    replacement.pivot.y / replacement.rect.height ) ) < 0.001f &&
            Vector4.Distance( legacy.border / legacy.pixelsPerUnit,
                replacement.border / replacement.pixelsPerUnit ) < 0.001f;
    }
}

using UnityEngine;

namespace LongYinPreferences;

internal static class PanelMetrics
{
    // Layout coordinates are in original panel units. Leave more room per glyph after resizing.
    internal const float LayoutScale = .84f;
    const float FontScale = .70f;
    // Unity Text requires integer font sizes. Round halves up consistently.
    static int Font(int original) => (int)(original * FontScale + .5f);
    internal static readonly int Detail = Font(15), Status = Font(16), Control = Font(17),
        Section = Font(19), Title = Font(26), EditorControl = Font(16),
        EditorSelection = Font(18), EditorValue = Font(22), EditorTitle = Font(23);
    internal static Vector2 Layout(float x, float y) => new(x * LayoutScale, y * LayoutScale);
}

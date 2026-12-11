using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LongYinPreferences;

internal static class PanelShortcut
{
    internal const string Label = "`";

    internal static bool Pressed()
    {
        if (!Input.GetKeyDown(KeyCode.BackQuote)) return false;
        var events = EventSystem.current;
        var selected = events ? events.currentSelectedGameObject : null;
        var field = selected ? selected.GetComponentInParent<InputField>() : null;
        return !field || !field.isFocused;
    }
}

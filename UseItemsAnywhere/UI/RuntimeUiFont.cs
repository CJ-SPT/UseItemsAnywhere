using System;
using BepInEx.Logging;
using TMPro;
using UnityEngine;

namespace UseItemsAnywhere.UI;

internal sealed class RuntimeUiFont(ManualLogSource logger)
{
    private TMP_FontAsset? _font;
    private bool _warningLogged;

    // Unity 6's built-in LegacyRuntime font lacks the data TMP needs to create
    // an atlas. Use the game's loaded assets once the UI is first shown.
    internal void Assign(GameObject root)
    {
        if (!_font) _font = FindGameFont();
        if (!_font)
        {
            if (!_warningLogged)
            {
                logger.LogWarning("No game font is loaded yet. Keeping the prefab font until the next opening.");
                _warningLogged = true;
            }
            return;
        }

        foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            text.font = _font;
        }
    }

    private static TMP_FontAsset? FindGameFont()
    {
        TMP_FontAsset? fallback = null;
        foreach (var candidate in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
        {
            if (!candidate || !candidate.material) continue;
            if (candidate.name.Contains("Bender", StringComparison.OrdinalIgnoreCase)) return candidate;
            fallback ??= candidate;
        }
        return TMP_Settings.defaultFontAsset ?? fallback;
    }
}

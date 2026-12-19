using System;
using UnityEngine;

namespace RedMenu.Utils;

internal static class HotkeyParser
{
    public static KeyCode ParseOrDefault(string rawKey, KeyCode fallback = KeyCode.F10)
    {
        if (string.IsNullOrWhiteSpace(rawKey))
            return fallback;

        if (Enum.TryParse<KeyCode>(rawKey.Trim(), ignoreCase: true, out var parsed) && parsed != KeyCode.None)
            return parsed;

        return fallback;
    }
}

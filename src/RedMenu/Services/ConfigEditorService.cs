using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx.Configuration;
using RedMenu.Api;
using RedMenu.Models;

namespace RedMenu.Services;

internal sealed class ConfigEditorService
{
    private readonly Dictionary<string, List<ConfigOptionModel>> _optionsByMod = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<ConfigOptionModel> GetOptionsForMod(ModEntry mod)
    {
        if (mod == null)
            return Array.Empty<ConfigOptionModel>();

        if (!_optionsByMod.TryGetValue(mod.Guid, out var list))
        {
            list = LoadOptions(mod);
            _optionsByMod[mod.Guid] = list;
        }

        return list;
    }

    public void ReloadAll(IEnumerable<ModEntry> mods)
    {
        _optionsByMod.Clear();
        if (mods == null)
            return;

        foreach (var mod in mods)
        {
            _optionsByMod[mod.Guid] = LoadOptions(mod);
        }
    }

    public int GetPendingChangeCount(IEnumerable<ModEntry> allMods = null)
    {
        int count = 0;
        foreach (var list in _optionsByMod.Values)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].IsDirty)
                    count++;
            }
        }

        if (allMods != null)
        {
            foreach (var mod in allMods)
            {
                if (mod != null && mod.IsEnableStateDirty)
                    count++;
            }
        }

        return count;
    }

    public int GetPendingChangeCount(ModEntry mod)
    {
        if (mod == null)
            return 0;

        return GetPendingChangeCount(mod.Guid) + (mod.IsEnableStateDirty ? 1 : 0);
    }

    public int GetPendingChangeCount(string modGuid)
    {
        if (string.IsNullOrWhiteSpace(modGuid) || !_optionsByMod.TryGetValue(modGuid, out var list))
            return 0;

        int count = 0;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].IsDirty)
                count++;
        }
        return count;
    }

    public bool HasAnyValidationErrors()
    {
        foreach (var list in _optionsByMod.Values)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].IsDirty && list[i].HasValidationError)
                    return true;
            }
        }
        return false;
    }

    public List<ModEntry> GetModifiedMods(IEnumerable<ModEntry> allMods)
    {
        var result = new List<ModEntry>();
        if (allMods == null)
            return result;

        foreach (var mod in allMods)
        {
            if (GetPendingChangeCount(mod) > 0)
                result.Add(mod);
        }

        return result;
    }

    public bool AnyPendingChangeRequiresRestart(IEnumerable<ModEntry> allMods)
    {
        if (allMods != null)
        {
            foreach (var mod in allMods)
            {
                if (mod != null && mod.IsEnableStateDirty)
                    return true;
            }
        }

        foreach (var list in _optionsByMod.Values)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].IsDirty && list[i].RequiresRestart)
                    return true;
            }
        }

        return false;
    }

    public void DiscardAll(IEnumerable<ModEntry> allMods = null)
    {
        foreach (var list in _optionsByMod.Values)
        {
            for (int i = 0; i < list.Count; i++)
                list[i].DiscardChanges();
        }

        if (allMods != null)
        {
            foreach (var mod in allMods)
            {
                if (mod != null)
                    mod.PendingEnabled = mod.IsEnabled;
            }
        }
    }

    public void ResetModToDefaults(string modGuid)
    {
        if (string.IsNullOrWhiteSpace(modGuid) || !_optionsByMod.TryGetValue(modGuid, out var list))
            return;

        for (int i = 0; i < list.Count; i++)
            list[i].ResetToDefault();
    }

    public int ApplyAllChanges(IEnumerable<ModEntry> allMods)
    {
        int savedMods = 0;
        if (allMods == null)
            return 0;

        foreach (var mod in allMods)
        {
            if (!_optionsByMod.TryGetValue(mod.Guid, out var options))
                continue;

            var dirty = options.Where(o => o.IsDirty && !o.HasValidationError).ToList();
            if (dirty.Count == 0)
                continue;

            try
            {
                if (ApplyModChanges(mod, dirty))
                {
                    savedMods++;
                }
            }
            catch (Exception ex)
            {
                Plugin.Logger?.LogError($"Failed to save config for '{mod.DisplayName}' ({mod.Guid}): {ex}");
            }
        }

        return savedMods;
    }

    private static bool ApplyModChanges(ModEntry mod, List<ConfigOptionModel> dirtyOptions)
    {
        bool anyLiveUpdated = false;
        bool anyCustomUpdated = false;
        var diskUpdates = new List<ConfigOptionModel>();

        foreach (var opt in dirtyOptions)
        {
            if (opt.CustomSetter != null)
            {
                opt.CustomSetter(opt.PendingValue);
                opt.OriginalValue = opt.CustomGetter != null ? (opt.CustomGetter() ?? opt.PendingValue) : opt.PendingValue;
                opt.PendingValue = opt.OriginalValue;
                opt.HasValidationError = false;
                anyCustomUpdated = true;
            }
            else if (opt.LiveEntry != null)
            {
                if (TryParseForType(opt.PendingValue, opt.SettingType, out var parsedValue))
                {
                    opt.LiveEntry.BoxedValue = parsedValue;
                    opt.OriginalValue = SerializeValue(opt.LiveEntry.BoxedValue, opt.SettingType);
                    opt.PendingValue = opt.OriginalValue;
                    opt.HasValidationError = false;
                    anyLiveUpdated = true;
                }
            }
            else
            {
                diskUpdates.Add(opt);
            }
        }

        if (anyLiveUpdated && mod.LiveConfig != null)
        {
            mod.LiveConfig.Save();
        }

        if (diskUpdates.Count > 0 && !string.IsNullOrWhiteSpace(mod.ConfigFilePath) && File.Exists(mod.ConfigFilePath))
        {
            SaveDiskCfgFile(mod.ConfigFilePath, diskUpdates);
            foreach (var opt in diskUpdates)
            {
                opt.OriginalValue = opt.PendingValue;
                opt.HasValidationError = false;
            }
        }

        if (anyLiveUpdated || anyCustomUpdated || diskUpdates.Count > 0)
        {
            try
            {
                mod.OnSaved?.Invoke();
            }
            catch (Exception ex)
            {
                Plugin.Logger?.LogWarning($"OnSaved callback threw for '{mod.DisplayName}': {ex.Message}");
            }

            return true;
        }

        return false;
    }

    private static List<ConfigOptionModel> LoadOptions(ModEntry mod)
    {
        List<ConfigOptionModel> list;
        if (mod.ConfigSource == ConfigSourceKind.LiveConfigFile && mod.LiveConfig != null && mod.LiveConfig.Count > 0)
            list = LoadFromLiveConfig(mod);
        else if (!string.IsNullOrWhiteSpace(mod.ConfigFilePath) && File.Exists(mod.ConfigFilePath))
            list = LoadFromDiskCfg(mod);
        else
            list = new List<ConfigOptionModel>();

        if (mod.CustomOptions != null && mod.CustomOptions.Count > 0)
        {
            foreach (var reg in mod.CustomOptions)
            {
                string currentVal;
                try
                {
                    currentVal = reg.Getter?.Invoke() ?? reg.DefaultValue ?? string.Empty;
                }
                catch
                {
                    currentVal = reg.DefaultValue ?? string.Empty;
                }

                var model = new ConfigOptionModel(mod.Guid, reg.Section, reg.Key, currentVal)
                {
                    Description = reg.Description,
                    DefaultValue = reg.DefaultValue,
                    RequiresRestart = reg.RequiresRestart,
                    CustomGetter = reg.Getter,
                    CustomSetter = reg.Setter,
                    AcceptableValues = reg.AcceptableValues,
                    HasRange = reg.HasRange,
                    MinValue = reg.MinValue,
                    MaxValue = reg.MaxValue,
                    Kind = reg.Kind switch
                    {
                        RegisteredOptionKind.Bool => ConfigOptionKind.Bool,
                        RegisteredOptionKind.Int => ConfigOptionKind.Int,
                        RegisteredOptionKind.Float => ConfigOptionKind.Float,
                        RegisteredOptionKind.Choice => ConfigOptionKind.Choice,
                        RegisteredOptionKind.Keybind => ConfigOptionKind.Keybind,
                        _ => ConfigOptionKind.Text
                    }
                };

                list.Add(model);
            }
        }

        return list;
    }

    private static List<ConfigOptionModel> LoadFromLiveConfig(ModEntry mod)
    {
        var list = new List<ConfigOptionModel>();

        foreach (var kvp in mod.LiveConfig)
        {
            var def = kvp.Key;
            var entry = kvp.Value;
            if (def == null || entry == null)
                continue;

            var valueStr = SerializeValue(entry.BoxedValue, entry.SettingType);
            var opt = new ConfigOptionModel(mod.Guid, def.Section, def.Key, valueStr)
            {
                LiveEntry = entry,
                SettingType = entry.SettingType,
                Description = entry.Description?.Description ?? string.Empty,
                DefaultValue = entry.DefaultValue != null ? SerializeValue(entry.DefaultValue, entry.SettingType) : null
            };

            ClassifyLiveOption(opt, entry);
            list.Add(opt);
        }

        return list;
    }

    private static void ClassifyLiveOption(ConfigOptionModel opt, ConfigEntryBase entry)
    {
        var type = entry.SettingType;
        var acceptable = entry.Description?.AcceptableValues;

        if (acceptable != null)
        {
            var acceptableType = acceptable.GetType();
            if (acceptableType.IsGenericType)
            {
                var genericDef = acceptableType.GetGenericTypeDefinition();
                if (genericDef == typeof(AcceptableValueList<>))
                {
                    var valuesProp = acceptableType.GetProperty("AcceptableValues");
                    if (valuesProp?.GetValue(acceptable) is Array arr && arr.Length > 0)
                    {
                        var choices = new string[arr.Length];
                        for (int i = 0; i < arr.Length; i++)
                            choices[i] = SerializeValue(arr.GetValue(i), type);

                        opt.Kind = ConfigOptionKind.Choice;
                        opt.AcceptableValues = choices;
                        return;
                    }
                }
                else if (genericDef == typeof(AcceptableValueRange<>))
                {
                    var minObj = acceptableType.GetProperty("MinValue")?.GetValue(acceptable);
                    var maxObj = acceptableType.GetProperty("MaxValue")?.GetValue(acceptable);
                    if (minObj != null && maxObj != null &&
                        TryToDouble(minObj, out var minVal) &&
                        TryToDouble(maxObj, out var maxVal))
                    {
                        opt.HasRange = true;
                        opt.MinValue = minVal;
                        opt.MaxValue = maxVal;
                    }
                }
            }
        }

        if (type == typeof(bool))
        {
            opt.Kind = ConfigOptionKind.Bool;
        }
        else if (type != null && type.IsEnum)
        {
            opt.Kind = ConfigOptionKind.Choice;
            opt.AcceptableValues = Enum.GetNames(type);
        }
        else if (IsIntegerType(type))
        {
            opt.Kind = ConfigOptionKind.Int;
        }
        else if (IsFloatType(type))
        {
            opt.Kind = ConfigOptionKind.Float;
        }
        else
        {
            if (LooksLikeKeybind(opt.Key, type))
            {
                opt.Kind = ConfigOptionKind.Keybind;
            }
            else if (TryInferLanguageChoices(opt, out var langChoices))
            {
                opt.Kind = ConfigOptionKind.Choice;
                opt.AcceptableValues = langChoices;
            }
            else
            {
                opt.Kind = ConfigOptionKind.Text;
            }
        }
    }

    private static bool TryInferLanguageChoices(ConfigOptionModel opt, out string[] choices)
    {
        choices = null;
        if (opt == null)
            return false;

        bool isLangKey = string.Equals(opt.Key, "Language", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(opt.Key, "Lang", StringComparison.OrdinalIgnoreCase);
        if (!isLangKey)
            return false;

        var known = new List<string>();
        bool hasAuto = string.Equals(opt.DefaultValue, "auto", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(opt.OriginalValue, "auto", StringComparison.OrdinalIgnoreCase);
        if (hasAuto)
            known.Add("auto");

        // Keep standard lowercase codes when the mod uses lowercase defaults like "auto"/"en"/"ru".
        bool useUpper = !string.IsNullOrEmpty(opt.OriginalValue) &&
                        opt.OriginalValue.Length == 2 &&
                        char.IsUpper(opt.OriginalValue[0]);

        string[] defaults = useUpper
            ? new[] { "EN", "ES", "RU" }
            : new[] { "en", "es", "ru" };

        foreach (var code in defaults)
        {
            if (!known.Contains(code, StringComparer.OrdinalIgnoreCase))
                known.Add(code);
        }

        if (!string.IsNullOrWhiteSpace(opt.OriginalValue) &&
            !known.Contains(opt.OriginalValue, StringComparer.OrdinalIgnoreCase))
        {
            known.Add(opt.OriginalValue);
        }

        choices = known.ToArray();
        return true;
    }

    private static List<ConfigOptionModel> LoadFromDiskCfg(ModEntry mod)
    {
        var list = new List<ConfigOptionModel>();

        try
        {
            var lines = File.ReadAllLines(mod.ConfigFilePath, Encoding.UTF8);
            string currentSection = "General";
            var descLines = new List<string>();
            string defaultVal = null;
            string[] acceptableVals = null;

            foreach (var rawLine in lines)
            {
                var line = rawLine.Trim();
                if (string.IsNullOrEmpty(line))
                {
                    descLines.Clear();
                    defaultVal = null;
                    acceptableVals = null;
                    continue;
                }

                if (line.StartsWith("[") && line.EndsWith("]") && line.Length > 2)
                {
                    currentSection = line.Substring(1, line.Length - 2).Trim();
                    descLines.Clear();
                    defaultVal = null;
                    acceptableVals = null;
                    continue;
                }

                if (line.StartsWith("##"))
                {
                    descLines.Add(line.Substring(2).Trim());
                    continue;
                }

                if (line.StartsWith("#"))
                {
                    const string defaultPrefix = "# Default value:";
                    const string acceptablePrefix = "# Acceptable values:";

                    if (line.StartsWith(defaultPrefix, StringComparison.OrdinalIgnoreCase))
                    {
                        defaultVal = line.Substring(defaultPrefix.Length).Trim();
                    }
                    else if (line.StartsWith(acceptablePrefix, StringComparison.OrdinalIgnoreCase))
                    {
                        var rawChoices = line.Substring(acceptablePrefix.Length).Trim();
                        if (!rawChoices.StartsWith("From ", StringComparison.OrdinalIgnoreCase))
                        {
                            var parts = rawChoices.Split(',')
                                .Select(p => p.Trim())
                                .Where(p => !string.IsNullOrEmpty(p))
                                .ToArray();
                            if (parts.Length > 0)
                                acceptableVals = parts;
                        }
                    }

                    continue;
                }

                int eqIdx = rawLine.IndexOf('=');
                if (eqIdx <= 0)
                    continue;

                var key = rawLine.Substring(0, eqIdx).Trim();
                var val = rawLine.Substring(eqIdx + 1).Trim();
                if (string.IsNullOrEmpty(key))
                    continue;

                var opt = new ConfigOptionModel(mod.Guid, currentSection, key, val)
                {
                    Description = string.Join(" ", descLines),
                    DefaultValue = defaultVal,
                    AcceptableValues = acceptableVals
                };

                if (acceptableVals != null && acceptableVals.Length > 0)
                {
                    opt.Kind = ConfigOptionKind.Choice;
                }
                else if (LooksLikeKeybind(key, null))
                {
                    opt.Kind = ConfigOptionKind.Keybind;
                }
                else if (string.Equals(val, "true", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(val, "false", StringComparison.OrdinalIgnoreCase))
                {
                    opt.Kind = ConfigOptionKind.Bool;
                }
                else
                {
                    opt.Kind = ConfigOptionKind.Text;
                }

                list.Add(opt);
                descLines.Clear();
                defaultVal = null;
                acceptableVals = null;
            }
        }
        catch (Exception ex)
        {
            Plugin.Logger?.LogWarning($"Failed to parse disk .cfg '{mod.ConfigFilePath}': {ex.Message}");
        }

        return list;
    }

    private static bool LooksLikeKeybind(string keyName, Type settingType)
    {
        if (settingType != null && string.Equals(settingType.Name, "KeyCode", StringComparison.OrdinalIgnoreCase))
            return true;

        if (string.IsNullOrWhiteSpace(keyName))
            return false;

        return keyName.IndexOf("hotkey", StringComparison.OrdinalIgnoreCase) >= 0 ||
               keyName.IndexOf("keybind", StringComparison.OrdinalIgnoreCase) >= 0 ||
               keyName.IndexOf("shortcut", StringComparison.OrdinalIgnoreCase) >= 0 ||
               keyName.IndexOf("togglekey", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static void SaveDiskCfgFile(string filePath, List<ConfigOptionModel> updates)
    {
        var lookup = new Dictionary<string, ConfigOptionModel>(StringComparer.OrdinalIgnoreCase);
        foreach (var opt in updates)
            lookup[$"{opt.Section}\0{opt.Key}"] = opt;

        var lines = File.ReadAllLines(filePath, Encoding.UTF8);
        string currentSection = "General";

        for (int i = 0; i < lines.Length; i++)
        {
            var trimmed = lines[i].Trim();
            if (trimmed.StartsWith("[") && trimmed.EndsWith("]") && trimmed.Length > 2)
            {
                currentSection = trimmed.Substring(1, trimmed.Length - 2).Trim();
                continue;
            }

            if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("#"))
                continue;

            int eqIdx = lines[i].IndexOf('=');
            if (eqIdx <= 0)
                continue;

            var key = lines[i].Substring(0, eqIdx).Trim();
            if (lookup.TryGetValue($"{currentSection}\0{key}", out var updated))
            {
                lines[i] = $"{key} = {updated.PendingValue}";
            }
        }

        File.WriteAllLines(filePath, lines, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    public static bool ValidateValue(ConfigOptionModel opt, string candidate)
    {
        if (opt == null)
            return true;

        switch (opt.Kind)
        {
            case ConfigOptionKind.Bool:
                return bool.TryParse(candidate, out _);
            case ConfigOptionKind.Int:
                if (!long.TryParse(candidate, NumberStyles.Integer, CultureInfo.InvariantCulture, out var intVal))
                    return false;
                if (opt.HasRange && (intVal < opt.MinValue || intVal > opt.MaxValue))
                    return false;
                return true;
            case ConfigOptionKind.Float:
                if (!double.TryParse(candidate, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var floatVal))
                    return false;
                if (double.IsNaN(floatVal) || double.IsInfinity(floatVal))
                    return false;
                if (opt.HasRange && (floatVal < opt.MinValue || floatVal > opt.MaxValue))
                    return false;
                return true;
            default:
                return true;
        }
    }

    private static string SerializeValue(object value, Type settingType)
    {
        if (value == null)
            return string.Empty;

        if (value is bool b)
            return b ? "true" : "false";

        if (value is IFormattable formattable && (IsIntegerType(settingType) || IsFloatType(settingType)))
            return formattable.ToString(null, CultureInfo.InvariantCulture);

        try
        {
            if (settingType != null && TomlTypeConverter.CanConvert(settingType))
                return TomlTypeConverter.ConvertToString(value, settingType);
        }
        catch
        {
            // Fall through to ToString()
        }

        return value.ToString() ?? string.Empty;
    }

    private static bool TryParseForType(string raw, Type targetType, out object result)
    {
        result = null;
        if (targetType == null)
            return false;

        if (targetType == typeof(string))
        {
            result = raw ?? string.Empty;
            return true;
        }

        if (targetType == typeof(bool))
        {
            if (bool.TryParse(raw, out var b))
            {
                result = b;
                return true;
            }
            return false;
        }

        if (targetType.IsEnum)
        {
            try
            {
                result = Enum.Parse(targetType, raw, ignoreCase: true);
                return true;
            }
            catch
            {
                return false;
            }
        }

        if (targetType == typeof(int) && int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i))
        {
            result = i;
            return true;
        }
        if (targetType == typeof(long) && long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var l))
        {
            result = l;
            return true;
        }
        if (targetType == typeof(short) && short.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var s))
        {
            result = s;
            return true;
        }
        if (targetType == typeof(byte) && byte.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var by))
        {
            result = by;
            return true;
        }
        if (targetType == typeof(float) && float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var f))
        {
            result = f;
            return true;
        }
        if (targetType == typeof(double) && double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var d))
        {
            result = d;
            return true;
        }
        if (targetType == typeof(decimal) && decimal.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var dec))
        {
            result = dec;
            return true;
        }

        try
        {
            if (TomlTypeConverter.CanConvert(targetType))
            {
                result = TomlTypeConverter.ConvertToValue(raw, targetType);
                return result != null;
            }
        }
        catch
        {
            // Ignore and return false
        }

        return false;
    }

    private static bool IsIntegerType(Type t) =>
        t == typeof(int) || t == typeof(long) || t == typeof(short) || t == typeof(byte) ||
        t == typeof(uint) || t == typeof(ulong) || t == typeof(ushort) || t == typeof(sbyte);

    private static bool IsFloatType(Type t) =>
        t == typeof(float) || t == typeof(double) || t == typeof(decimal);

    private static bool TryToDouble(object value, out double result)
    {
        try
        {
            result = Convert.ToDouble(value, CultureInfo.InvariantCulture);
            return true;
        }
        catch
        {
            result = 0;
            return false;
        }
    }
}

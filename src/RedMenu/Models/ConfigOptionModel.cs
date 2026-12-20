using System;
using BepInEx.Configuration;

namespace RedMenu.Models;

internal enum ConfigOptionKind
{
    Text,
    Bool,
    Int,
    Float,
    Choice,
    Keybind
}

internal sealed class ConfigOptionModel
{
    public string ModGuid { get; }
    public string Section { get; }
    public string Key { get; }
    public string Description { get; set; }
    public ConfigOptionKind Kind { get; set; }
    public Type SettingType { get; set; }
    public ConfigEntryBase LiveEntry { get; set; }
    public Func<string> CustomGetter { get; set; }
    public Action<string> CustomSetter { get; set; }
    public bool RequiresRestart { get; set; }

    public string OriginalValue { get; set; }
    public string PendingValue { get; set; }
    public string DefaultValue { get; set; }

    public string[] AcceptableValues { get; set; }
    public bool HasRange { get; set; }
    public double MinValue { get; set; }
    public double MaxValue { get; set; }

    public bool HasValidationError { get; set; }

    public bool IsDirty => !string.Equals(OriginalValue ?? string.Empty, PendingValue ?? string.Empty, StringComparison.Ordinal);
    public bool CanResetToDefault => DefaultValue != null && !string.Equals(PendingValue ?? string.Empty, DefaultValue, StringComparison.Ordinal);

    public ConfigOptionModel(string modGuid, string section, string key, string originalValue)
    {
        ModGuid = modGuid;
        Section = string.IsNullOrWhiteSpace(section) ? "General" : section;
        Key = key;
        OriginalValue = originalValue ?? string.Empty;
        PendingValue = OriginalValue;
        Description = string.Empty;
        Kind = ConfigOptionKind.Text;
    }

    public void DiscardChanges()
    {
        PendingValue = OriginalValue;
        HasValidationError = false;
    }

    public void ResetToDefault()
    {
        if (DefaultValue != null)
        {
            PendingValue = DefaultValue;
            HasValidationError = false;
        }
    }
}

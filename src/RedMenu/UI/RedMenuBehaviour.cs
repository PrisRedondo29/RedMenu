using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RedMenu.Localization;
using RedMenu.Models;
using RedMenu.Services;
using RedMenu.Utils;
using UnityEngine;

namespace RedMenu.UI;

internal sealed class RedMenuBehaviour : MonoBehaviour
{
    private readonly RedMenuStyles _styles = new();
    private readonly ConfigEditorService _configEditor = new();

    private List<ModEntry> _mods = new();
    private ModEntry _selectedMod;
    private string _searchQuery = string.Empty;

    private Vector2 _modListScroll;
    private Vector2 _configScroll;
    private Vector2 _modalScroll;

    private bool _isOpen;
    private bool _showConfirmModal;
    private bool _prevCursorVisible;
    private CursorLockMode _prevCursorLockState;

    private string _toastMessage = string.Empty;
    private float _toastUntilTime;

    public RedMenuBehaviour(IntPtr ptr) : base(ptr) { }

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        var toggleKey = HotkeyParser.ParseOrDefault(Plugin.ToggleHotkey?.Value, KeyCode.F10);

        if (Input.GetKeyDown(toggleKey))
        {
            if (_isOpen)
                CloseMenu();
            else
                OpenMenu();
            return;
        }

        if (_isOpen)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_showConfirmModal)
                    _showConfirmModal = false;
                else
                    CloseMenu();
                return;
            }

            // Keep cursor free while the menu overlay is open.
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
    }

    private void OpenMenu()
    {
        _prevCursorVisible = Cursor.visible;
        _prevCursorLockState = Cursor.lockState;

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        RefreshModList(preserveSelection: true);
        _showConfirmModal = false;
        _isOpen = true;
    }

    private void CloseMenu()
    {
        _showConfirmModal = false;
        _isOpen = false;

        Cursor.visible = _prevCursorVisible;
        Cursor.lockState = _prevCursorLockState;
    }

    private void RefreshModList(bool preserveSelection)
    {
        var previousGuid = preserveSelection ? _selectedMod?.Guid : null;
        _mods = ModDiscoveryService.DiscoverMods();
        _configEditor.ReloadAll(_mods);

        if (!string.IsNullOrEmpty(previousGuid))
            _selectedMod = _mods.FirstOrDefault(m => string.Equals(m.Guid, previousGuid, StringComparison.OrdinalIgnoreCase));

        if (_selectedMod == null && _mods.Count > 0)
            _selectedMod = _mods[0];
    }

    private void ShowToast(string message, float durationSeconds = 4f)
    {
        _toastMessage = message;
        _toastUntilTime = Time.realtimeSinceStartup + durationSeconds;
    }

    private void OnGUI()
    {
        if (!_isOpen)
            return;

        _styles.EnsureInitialized();

        // Full-screen dimmer to focus attention and swallow clicks.
        GUI.Box(new Rect(0, 0, Screen.width, Screen.height), GUIContent.none, _styles.Backdrop);

        float panelWidth = Mathf.Clamp(Screen.width * 0.84f, 760f, 1140f);
        float panelHeight = Mathf.Clamp(Screen.height * 0.84f, 520f, 760f);
        if (panelWidth > Screen.width - 24f) panelWidth = Screen.width - 24f;
        if (panelHeight > Screen.height - 24f) panelHeight = Screen.height - 24f;

        var panelRect = new Rect(
            (Screen.width - panelWidth) * 0.5f,
            (Screen.height - panelHeight) * 0.5f,
            panelWidth,
            panelHeight);

        GUI.enabled = !_showConfirmModal;
        GUILayout.BeginArea(panelRect, _styles.WindowPanel);
        GUILayout.BeginVertical();
        {
            DrawHeaderBar();
            DrawMainBody(panelWidth);
            DrawFooterBar();
        }
        GUILayout.EndVertical();
        GUILayout.EndArea();
        GUI.enabled = true;

        if (_showConfirmModal)
        {
            DrawConfirmModal();
        }
    }

    private void DrawHeaderBar()
    {
        GUILayout.BeginHorizontal(_styles.HeaderBar, GUILayout.Height(48));
        {
            GUILayout.Label($"{Strings.Get("title")}  v{Plugin.PluginVersion}", _styles.TitleLabel, GUILayout.ExpandWidth(false));
            GUILayout.Space(16);

            // Search input
            _searchQuery = GUILayout.TextField(_searchQuery ?? string.Empty, _styles.TextField, GUILayout.Width(220), GUILayout.Height(28));
            if (string.IsNullOrEmpty(_searchQuery))
            {
                var lastRect = GUILayoutUtility.GetLastRect();
                var hintRect = new Rect(lastRect.x + 8, lastRect.y, lastRect.width - 12, lastRect.height);
                GUI.Label(hintRect, Strings.Get("search_placeholder"), _styles.SubtitleLabel);
            }

            GUILayout.Space(8);
            if (GUILayout.Button(Strings.Get("refresh"), _styles.SmallButton, GUILayout.Height(28)))
            {
                RefreshModList(preserveSelection: true);
            }

            GUILayout.FlexibleSpace();

            DrawLanguageButton("EN");
            GUILayout.Space(4);
            DrawLanguageButton("ES");
            GUILayout.Space(4);
            DrawLanguageButton("RU");

            GUILayout.Space(12);
            if (GUILayout.Button(Strings.Get("close"), _styles.Button, GUILayout.Height(28)))
            {
                CloseMenu();
            }
        }
        GUILayout.EndHorizontal();
    }

    private void DrawLanguageButton(string langCode)
    {
        bool isCurrent = string.Equals(Strings.CurrentLanguage, langCode, StringComparison.OrdinalIgnoreCase);
        var style = isCurrent ? _styles.LangButtonActive : _styles.LangButton;
        if (GUILayout.Button(langCode, style, GUILayout.Width(36), GUILayout.Height(28)))
        {
            Strings.CurrentLanguage = langCode;
        }
    }

    private void DrawMainBody(float totalPanelWidth)
    {
        float sidebarWidth = Mathf.Clamp(totalPanelWidth * 0.29f, 240f, 320f);

        GUILayout.BeginHorizontal(GUILayout.ExpandHeight(true));
        {
            DrawModListSidebar(sidebarWidth);
            DrawModConfigPanel();
        }
        GUILayout.EndHorizontal();
    }

    private void DrawModListSidebar(float width)
    {
        GUILayout.BeginVertical(_styles.SidebarPanel, GUILayout.Width(width), GUILayout.ExpandHeight(true));
        {
            GUILayout.Label($"{Strings.Get("mods_header")} ({_mods.Count})", _styles.SubtitleLabel);
            GUILayout.Space(6);

            _modListScroll = GUILayout.BeginScrollView(_modListScroll, GUILayout.ExpandHeight(true));
            {
                var filtered = GetFilteredMods();
                if (filtered.Count == 0)
                {
                    GUILayout.Label(Strings.Get("no_mods_found"), _styles.MutedLabel);
                }
                else
                {
                    for (int i = 0; i < filtered.Count; i++)
                    {
                        var mod = filtered[i];
                        bool isSelected = _selectedMod != null &&
                                          string.Equals(_selectedMod.Guid, mod.Guid, StringComparison.OrdinalIgnoreCase);
                        int dirtyCount = _configEditor.GetPendingChangeCount(mod.Guid);

                        string label = mod.DisplayName;
                        if (dirtyCount > 0)
                            label = $"* {label} ({dirtyCount})";

                        string metaLine = $"v{mod.Version}";
                        if (mod.HasEditableConfig)
                            metaLine += $"  •  {Strings.Get("badge_cfg")}";

                        var style = isSelected ? _styles.ModItemButtonSelected : _styles.ModItemButton;
                        if (GUILayout.Button($"{label}\n<size=10><color=#A5ACB8>{metaLine}</color></size>", style, GUILayout.ExpandWidth(true)))
                        {
                            _selectedMod = mod;
                            _configScroll = Vector2.zero;
                        }
                    }
                }
            }
            GUILayout.EndScrollView();
        }
        GUILayout.EndVertical();
    }

    private void DrawModConfigPanel()
    {
        GUILayout.BeginVertical(_styles.ContentPanel, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        {
            if (_selectedMod == null)
            {
                GUILayout.FlexibleSpace();
                GUILayout.Label(Strings.Get("select_mod_hint"), _styles.MutedLabel);
                GUILayout.FlexibleSpace();
                GUILayout.EndVertical();
                return;
            }

            // Mod Header
            GUILayout.BeginHorizontal();
            {
                GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
                {
                    GUILayout.Label($"{_selectedMod.DisplayName}  v{_selectedMod.Version}", _styles.ModHeaderTitle);
                    GUILayout.Label($"{Strings.Get("mod_guid")}: {_selectedMod.Guid}   •   {GetSourceLabel(_selectedMod.ConfigSource)}", _styles.SubtitleLabel);

                    if (!string.IsNullOrWhiteSpace(_selectedMod.Description))
                    {
                        GUILayout.Space(4);
                        GUILayout.Label(_selectedMod.Description, _styles.OptionDescLabel);
                    }
                }
                GUILayout.EndVertical();

                var options = _configEditor.GetOptionsForMod(_selectedMod);
                if (options.Count > 0)
                {
                    if (GUILayout.Button(Strings.Get("reset_all"), _styles.SmallButton, GUILayout.Height(26)))
                    {
                        _configEditor.ResetModToDefaults(_selectedMod.Guid);
                    }
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);

            var modOptions = _configEditor.GetOptionsForMod(_selectedMod);
            if (modOptions.Count == 0)
            {
                GUILayout.Space(20);
                GUILayout.Label(Strings.Get("no_config"), _styles.MutedLabel);
                GUILayout.FlexibleSpace();
            }
            else
            {
                _configScroll = GUILayout.BeginScrollView(_configScroll, GUILayout.ExpandHeight(true));
                {
                    string lastSection = null;
                    for (int i = 0; i < modOptions.Count; i++)
                    {
                        var opt = modOptions[i];
                        if (!string.Equals(lastSection, opt.Section, StringComparison.Ordinal))
                        {
                            lastSection = opt.Section;
                            GUILayout.Label(lastSection, _styles.SectionHeader, GUILayout.ExpandWidth(true));
                        }

                        DrawOptionRow(opt);
                    }
                }
                GUILayout.EndScrollView();
            }
        }
        GUILayout.EndVertical();
    }

    private void DrawOptionRow(ConfigOptionModel opt)
    {
        GUILayout.BeginVertical(_styles.OptionCard);
        {
            GUILayout.BeginHorizontal();
            {
                // Left side: Key + Description
                GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
                {
                    var keyText = opt.IsDirty ? $"* {opt.Key}" : opt.Key;
                    GUILayout.Label(keyText, _styles.OptionKeyLabel);

                    if (!string.IsNullOrWhiteSpace(opt.Description))
                    {
                        GUILayout.Label(opt.Description, _styles.OptionDescLabel);
                    }
                }
                GUILayout.EndVertical();

                GUILayout.Space(12);

                // Right side: Interactive control + optional reset button
                GUILayout.BeginHorizontal(GUILayout.Width(280));
                {
                    DrawOptionControl(opt);

                    GUILayout.Space(6);
                    GUI.enabled = !_showConfirmModal && opt.CanResetToDefault;
                    if (GUILayout.Button(Strings.Get("reset"), _styles.SmallButton, GUILayout.Width(68), GUILayout.Height(26)))
                    {
                        opt.ResetToDefault();
                    }
                    GUI.enabled = !_showConfirmModal;
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndHorizontal();

            if (opt.HasValidationError)
            {
                GUILayout.Label(Strings.Get("invalid_number"), _styles.ErrorLabel);
            }
        }
        GUILayout.EndVertical();
    }

    private void DrawOptionControl(ConfigOptionModel opt)
    {
        switch (opt.Kind)
        {
            case ConfigOptionKind.Bool:
            {
                bool current = string.Equals(opt.PendingValue, "true", StringComparison.OrdinalIgnoreCase);
                var style = current ? _styles.ToggleOnButton : _styles.ToggleOffButton;
                if (GUILayout.Button(current ? "ON" : "OFF", style, GUILayout.Width(200), GUILayout.Height(26)))
                {
                    opt.PendingValue = current ? "false" : "true";
                    opt.HasValidationError = false;
                }
                break;
            }

            case ConfigOptionKind.Choice when opt.AcceptableValues != null && opt.AcceptableValues.Length > 0:
            {
                int idx = Array.FindIndex(opt.AcceptableValues, v => string.Equals(v, opt.PendingValue, StringComparison.OrdinalIgnoreCase));
                if (idx < 0) idx = 0;

                if (GUILayout.Button("<", _styles.SmallButton, GUILayout.Width(28), GUILayout.Height(26)))
                {
                    idx = (idx - 1 + opt.AcceptableValues.Length) % opt.AcceptableValues.Length;
                    opt.PendingValue = opt.AcceptableValues[idx];
                    opt.HasValidationError = false;
                }

                GUILayout.Label(opt.AcceptableValues[idx], _styles.TextField, GUILayout.Width(138), GUILayout.Height(26));

                if (GUILayout.Button(">", _styles.SmallButton, GUILayout.Width(28), GUILayout.Height(26)))
                {
                    idx = (idx + 1) % opt.AcceptableValues.Length;
                    opt.PendingValue = opt.AcceptableValues[idx];
                    opt.HasValidationError = false;
                }
                break;
            }

            case ConfigOptionKind.Int when opt.HasRange:
            {
                if (!double.TryParse(opt.PendingValue, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
                    parsed = opt.MinValue;

                float sliderVal = GUILayout.HorizontalSlider((float)parsed, (float)opt.MinValue, (float)opt.MaxValue, GUILayout.Width(128));
                int rounded = Mathf.RoundToInt(sliderVal);
                if (Math.Abs(rounded - parsed) > 0.001)
                {
                    opt.PendingValue = rounded.ToString(CultureInfo.InvariantCulture);
                    opt.HasValidationError = false;
                }

                var style = opt.HasValidationError ? _styles.TextFieldError : _styles.TextField;
                var edited = GUILayout.TextField(opt.PendingValue ?? string.Empty, style, GUILayout.Width(68), GUILayout.Height(26));
                if (!string.Equals(edited, opt.PendingValue, StringComparison.Ordinal))
                {
                    opt.PendingValue = edited;
                    opt.HasValidationError = !ConfigEditorService.ValidateValue(opt, edited);
                }
                break;
            }

            case ConfigOptionKind.Float when opt.HasRange:
            {
                if (!double.TryParse(opt.PendingValue, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
                    parsed = opt.MinValue;

                float sliderVal = GUILayout.HorizontalSlider((float)parsed, (float)opt.MinValue, (float)opt.MaxValue, GUILayout.Width(128));
                if (Mathf.Abs(sliderVal - (float)parsed) > 0.0005f)
                {
                    opt.PendingValue = sliderVal.ToString("0.###", CultureInfo.InvariantCulture);
                    opt.HasValidationError = false;
                }

                var style = opt.HasValidationError ? _styles.TextFieldError : _styles.TextField;
                var edited = GUILayout.TextField(opt.PendingValue ?? string.Empty, style, GUILayout.Width(68), GUILayout.Height(26));
                if (!string.Equals(edited, opt.PendingValue, StringComparison.Ordinal))
                {
                    opt.PendingValue = edited;
                    opt.HasValidationError = !ConfigEditorService.ValidateValue(opt, edited);
                }
                break;
            }

            default:
            {
                var style = opt.HasValidationError ? _styles.TextFieldError : _styles.TextField;
                var edited = GUILayout.TextField(opt.PendingValue ?? string.Empty, style, GUILayout.Width(200), GUILayout.Height(26));
                if (!string.Equals(edited, opt.PendingValue, StringComparison.Ordinal))
                {
                    opt.PendingValue = edited;
                    opt.HasValidationError = !ConfigEditorService.ValidateValue(opt, edited);
                }
                break;
            }
        }
    }

    private void DrawFooterBar()
    {
        int pendingCount = _configEditor.GetPendingChangeCount();
        bool hasErrors = _configEditor.HasAnyValidationErrors();

        GUILayout.BeginHorizontal(_styles.FooterBar, GUILayout.Height(48));
        {
            if (Time.realtimeSinceStartup < _toastUntilTime && !string.IsNullOrEmpty(_toastMessage))
            {
                GUILayout.Label(_toastMessage, _styles.ToastLabel);
            }
            else if (pendingCount > 0)
            {
                string badge = pendingCount == 1
                    ? Strings.Get("pending_changes_one")
                    : Strings.Format("pending_changes_many", pendingCount);
                GUILayout.Label(badge, _styles.DirtyBadgeLabel);
            }
            else
            {
                var hotkeyText = Plugin.ToggleHotkey?.Value ?? "F10";
                GUILayout.Label($"{Strings.Get("no_pending_changes")}   •   {Strings.Format("hotkey_hint", hotkeyText)}", _styles.SubtitleLabel);
            }

            GUILayout.FlexibleSpace();

            GUI.enabled = !_showConfirmModal && pendingCount > 0;
            if (GUILayout.Button(Strings.Get("discard"), _styles.Button, GUILayout.Height(30), GUILayout.MinWidth(100)))
            {
                _configEditor.DiscardAll();
            }

            GUILayout.Space(8);
            GUI.enabled = !_showConfirmModal && pendingCount > 0 && !hasErrors;
            if (GUILayout.Button(Strings.Get("apply"), _styles.PrimaryButton, GUILayout.Height(30), GUILayout.MinWidth(120)))
            {
                _showConfirmModal = true;
            }
            GUI.enabled = !_showConfirmModal;
        }
        GUILayout.EndHorizontal();
    }

    private void DrawConfirmModal()
    {
        GUI.Box(new Rect(0, 0, Screen.width, Screen.height), GUIContent.none, _styles.ModalBackdrop);

        float modalWidth = Mathf.Min(540f, Screen.width - 40f);
        float modalHeight = Mathf.Min(380f, Screen.height - 40f);
        var modalRect = new Rect(
            (Screen.width - modalWidth) * 0.5f,
            (Screen.height - modalHeight) * 0.5f,
            modalWidth,
            modalHeight);

        var modifiedMods = _configEditor.GetModifiedMods(_mods);

        GUILayout.BeginArea(modalRect, _styles.ModalCard);
        GUILayout.BeginVertical();
        {
            GUILayout.Label(Strings.Get("confirm_title"), _styles.TitleLabel);
            GUILayout.Space(6);

            // Prominent restart / unsaved progress warning
            GUILayout.BeginVertical(_styles.WarningBox);
            {
                GUILayout.Label(Strings.Get("confirm_warning"), _styles.WarningText);
            }
            GUILayout.EndVertical();

            GUILayout.Label(Strings.Format("confirm_summary_header", modifiedMods.Count), _styles.SubtitleLabel);
            GUILayout.Space(4);

            _modalScroll = GUILayout.BeginScrollView(_modalScroll, GUILayout.ExpandHeight(true));
            {
                for (int i = 0; i < modifiedMods.Count; i++)
                {
                    var mod = modifiedMods[i];
                    int count = _configEditor.GetPendingChangeCount(mod.Guid);
                    GUILayout.Label($"•  {mod.DisplayName} (v{mod.Version}) — {count}", _styles.OptionKeyLabel);
                }
            }
            GUILayout.EndScrollView();

            GUILayout.Space(12);

            GUILayout.BeginHorizontal();
            {
                if (GUILayout.Button(Strings.Get("confirm_cancel"), _styles.Button, GUILayout.Height(34)))
                {
                    _showConfirmModal = false;
                }

                GUILayout.FlexibleSpace();

                if (GUILayout.Button(Strings.Get("confirm_save_only"), _styles.Button, GUILayout.Height(34)))
                {
                    _configEditor.ApplyAllChanges(_mods);
                    _showConfirmModal = false;
                    ShowToast(Strings.Get("saved_toast"));
                }

                GUILayout.Space(8);

                if (GUILayout.Button(Strings.Get("confirm_apply_restart"), _styles.DangerButton, GUILayout.Height(34)))
                {
                    _configEditor.ApplyAllChanges(_mods);
                    _showConfirmModal = false;
                    ShowToast(Strings.Get("restarting_toast"));
                    RestartService.RestartGame();
                }
            }
            GUILayout.EndHorizontal();
        }
        GUILayout.EndVertical();
        GUILayout.EndArea();
    }

    private List<ModEntry> GetFilteredMods()
    {
        if (string.IsNullOrWhiteSpace(_searchQuery))
            return _mods;

        var q = _searchQuery.Trim();
        return _mods.Where(m =>
            m.DisplayName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
            m.Guid.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
    }

    private static string GetSourceLabel(ConfigSourceKind source)
    {
        return source switch
        {
            ConfigSourceKind.LiveConfigFile => Strings.Get("mod_source_live"),
            ConfigSourceKind.DiskCfgFile => Strings.Get("mod_source_file"),
            _ => Strings.Get("mod_source_none")
        };
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Il2CppInterop.Runtime.Attributes;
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
    private readonly ClickBlockerOverlay _clickBlocker = new();
    private ModsLauncherOverlay _launcherOverlay;

    private List<ModEntry> _mods = new();
    private ModEntry _selectedMod;
    private string _searchQuery = string.Empty;

    private float _modListScrollY;
    private float _modListMaxScroll;
    private Rect _lastSidebarRect;

    private float _configScrollY;
    private float _configMaxScroll;
    private Rect _lastConfigRect;

    private float _modalScrollY;
    private float _modalMaxScroll;
    private Rect _lastModalListRect;

    private bool _isOpen;
    private bool _showConfirmModal;
    private ConfigOptionModel _capturingKeybindOption;
    private bool _prevCursorVisible;
    private CursorLockMode _prevCursorLockState;

    private string _toastMessage = string.Empty;
    private float _toastUntilTime;

    public RedMenuBehaviour(IntPtr ptr) : base(ptr) { }

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        _launcherOverlay = new ModsLauncherOverlay(OpenMenu);
    }

    [HideFromIl2Cpp]
    internal void ToggleMenu()
    {
        if (_isOpen)
            CloseMenu();
        else
            OpenMenu();
    }

    private void Update()
    {
        if (_isOpen && _capturingKeybindOption != null)
        {
            HandleKeybindCapture();
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            _clickBlocker.MaintainWhileOpen();
            _launcherOverlay?.Tick(_isOpen);
            return;
        }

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

            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            _clickBlocker.MaintainWhileOpen();

            HandleMouseWheelScroll();
        }

        _launcherOverlay?.Tick(_isOpen);
    }

    [HideFromIl2Cpp]
    private void HandleKeybindCapture()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            _capturingKeybindOption = null;
            return;
        }

        if (!Input.anyKeyDown)
            return;

        foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
        {
            if (key == KeyCode.None || key == KeyCode.Escape ||
                (key >= KeyCode.Mouse0 && key <= KeyCode.Mouse6))
            {
                continue;
            }

            if (Input.GetKeyDown(key))
            {
                _capturingKeybindOption.PendingValue = key.ToString();
                _capturingKeybindOption.HasValidationError = false;
                _capturingKeybindOption = null;
                return;
            }
        }
    }

    [HideFromIl2Cpp]
    private void HandleMouseWheelScroll()
    {
        float wheel = Input.mouseScrollDelta.y;
        if (Mathf.Abs(wheel) < 0.01f)
            return;

        var guiMouse = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
        float delta = -wheel * 44f;

        if (_showConfirmModal)
        {
            if (_lastModalListRect.Contains(guiMouse))
                _modalScrollY = Mathf.Clamp(_modalScrollY + delta, 0f, _modalMaxScroll);
            return;
        }

        if (_lastSidebarRect.Contains(guiMouse))
            _modListScrollY = Mathf.Clamp(_modListScrollY + delta, 0f, _modListMaxScroll);
        else if (_lastConfigRect.Contains(guiMouse))
            _configScrollY = Mathf.Clamp(_configScrollY + delta, 0f, _configMaxScroll);
    }

    [HideFromIl2Cpp]
    internal void OpenMenu()
    {
        if (_isOpen)
            return;

        _prevCursorVisible = Cursor.visible;
        _prevCursorLockState = Cursor.lockState;

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        _clickBlocker.SetActive(true);

        RefreshModList(preserveSelection: true);
        _showConfirmModal = false;
        _isOpen = true;
    }

    [HideFromIl2Cpp]
    internal void CloseMenu()
    {
        _capturingKeybindOption = null;
        _showConfirmModal = false;
        _isOpen = false;
        _clickBlocker.SetActive(false);

        Cursor.visible = _prevCursorVisible;
        Cursor.lockState = _prevCursorLockState;
    }

    [HideFromIl2Cpp]
    private void RefreshModList(bool preserveSelection)
    {
        var previousGuid = preserveSelection ? _selectedMod?.Guid : null;
        _mods = ModDiscoveryService.DiscoverMods();
        _configEditor.ReloadAll(_mods);

        if (!string.IsNullOrEmpty(previousGuid))
            _selectedMod = _mods.FirstOrDefault(m => string.Equals(m.Guid, previousGuid, StringComparison.OrdinalIgnoreCase));

        if (_selectedMod == null && _mods.Count > 0)
            _selectedMod = _mods[0];

        _modListScrollY = 0f;
        _configScrollY = 0f;
    }

    [HideFromIl2Cpp]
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

        // Full-screen dimmer
        GUI.Box(new Rect(0, 0, Screen.width, Screen.height), string.Empty, _styles.Backdrop);

        float panelW = Mathf.Clamp(Screen.width * 0.84f, 760f, 1140f);
        float panelH = Mathf.Clamp(Screen.height * 0.84f, 520f, 760f);
        if (panelW > Screen.width - 24f) panelW = Screen.width - 24f;
        if (panelH > Screen.height - 24f) panelH = Screen.height - 24f;

        float panelX = (Screen.width - panelW) * 0.5f;
        float panelY = (Screen.height - panelH) * 0.5f;
        var panelRect = new Rect(panelX, panelY, panelW, panelH);

        const float headerH = 52f;
        const float footerH = 52f;
        float bodyY = panelY + headerH;
        float bodyH = panelH - headerH - footerH;
        float sidebarW = Mathf.Clamp(panelW * 0.29f, 240f, 320f);

        GUI.enabled = !_showConfirmModal;

        GUI.Box(panelRect, string.Empty, _styles.WindowPanel);

        DrawHeaderBar(new Rect(panelX, panelY, panelW, headerH));
        DrawModListSidebar(new Rect(panelX, bodyY, sidebarW, bodyH));
        DrawModConfigPanel(new Rect(panelX + sidebarW, bodyY, panelW - sidebarW, bodyH));
        DrawFooterBar(new Rect(panelX, panelY + panelH - footerH, panelW, footerH));

        GUI.enabled = true;

        if (_showConfirmModal)
        {
            DrawConfirmModal();
        }
    }

    [HideFromIl2Cpp]
    private void DrawHeaderBar(Rect rect)
    {
        GUI.Box(rect, string.Empty, _styles.HeaderBar);

        float y = rect.y + 11f;
        float h = 30f;

        GUI.Label(new Rect(rect.x + 14f, y, 180f, h), $"{Strings.Get("title")}  v{Plugin.PluginVersion}", _styles.TitleLabel);

        var searchRect = new Rect(rect.x + 200f, y, 220f, h);
        var updatedQuery = GUI.TextField(searchRect, _searchQuery ?? string.Empty, _styles.TextField);
        if (!string.Equals(updatedQuery, _searchQuery, StringComparison.Ordinal))
        {
            _searchQuery = updatedQuery;
            _modListScrollY = 0f;
        }

        if (string.IsNullOrEmpty(_searchQuery))
        {
            GUI.Label(new Rect(searchRect.x + 8f, searchRect.y, searchRect.width - 12f, searchRect.height),
                Strings.Get("search_placeholder"), _styles.SubtitleLabel);
        }

        if (GUI.Button(new Rect(searchRect.xMax + 8f, y, 88f, h), Strings.Get("refresh"), _styles.SmallButton))
        {
            RefreshModList(preserveSelection: true);
        }

        float closeW = 84f;
        float closeX = rect.xMax - 14f - closeW;
        if (GUI.Button(new Rect(closeX, y, closeW, h), Strings.Get("close"), _styles.Button))
        {
            CloseMenu();
        }

        float langW = 36f;
        float ruX = closeX - 12f - langW;
        float esX = ruX - 4f - langW;
        float enX = esX - 4f - langW;

        DrawLanguageButton(new Rect(enX, y, langW, h), "EN");
        DrawLanguageButton(new Rect(esX, y, langW, h), "ES");
        DrawLanguageButton(new Rect(ruX, y, langW, h), "RU");
    }

    [HideFromIl2Cpp]
    private void DrawLanguageButton(Rect rect, string langCode)
    {
        bool isCurrent = string.Equals(Strings.CurrentLanguage, langCode, StringComparison.OrdinalIgnoreCase);
        var style = isCurrent ? _styles.LangButtonActive : _styles.LangButton;
        if (GUI.Button(rect, langCode, style))
        {
            Strings.CurrentLanguage = langCode;
        }
    }

    [HideFromIl2Cpp]
    private void DrawModListSidebar(Rect rect)
    {
        GUI.Box(rect, string.Empty, _styles.SidebarPanel);

        float pad = 10f;
        GUI.Label(new Rect(rect.x + pad, rect.y + 8f, rect.width - pad * 2f, 22f),
            $"{Strings.Get("mods_header")} ({_mods.Count})", _styles.SubtitleLabel);

        var filtered = GetFilteredMods();
        var viewRect = new Rect(rect.x + pad, rect.y + 34f, rect.width - pad * 2f, rect.height - 44f);
        _lastSidebarRect = viewRect;

        if (filtered.Count == 0)
        {
            _modListMaxScroll = 0f;
            _modListScrollY = 0f;
            GUI.Label(new Rect(viewRect.x, viewRect.y + 8f, viewRect.width, 40f),
                Strings.Get("no_mods_found"), _styles.MutedLabel);
            return;
        }

        const float itemH = 48f;
        const float itemGap = 5f;
        float totalH = filtered.Count * (itemH + itemGap);
        _modListMaxScroll = Mathf.Max(0f, totalH - viewRect.height);
        _modListScrollY = Mathf.Clamp(_modListScrollY, 0f, _modListMaxScroll);

        bool needsScroll = _modListMaxScroll > 0.5f;
        float contentW = needsScroll ? viewRect.width - 24f : viewRect.width;

        float curY = 0f;
        for (int i = 0; i < filtered.Count; i++)
        {
            float drawY = viewRect.y + curY - _modListScrollY;
            curY += itemH + itemGap;

            if (drawY < viewRect.y - 2f || drawY + itemH > viewRect.yMax + 2f)
                continue;

            var mod = filtered[i];
            bool isSelected = _selectedMod != null &&
                              string.Equals(_selectedMod.Guid, mod.Guid, StringComparison.OrdinalIgnoreCase);
            int dirtyCount = _configEditor.GetPendingChangeCount(mod);

            string label = mod.DisplayName;
            if (dirtyCount > 0)
                label = $"* {label} ({dirtyCount})";

            string metaLine = mod.IsEnabled ? $"v{mod.Version}" : Strings.Get("badge_disabled");
            if (!mod.PendingEnabled && mod.IsEnabled)
                metaLine += $"  •  {Strings.Get("badge_disabled")}";
            else if (mod.HasEditableConfig)
                metaLine += $"  •  {Strings.Get("badge_cfg")}";

            var style = isSelected ? _styles.ModItemButtonSelected : _styles.ModItemButton;
            if (GUI.Button(new Rect(viewRect.x, drawY, contentW, itemH),
                $"{label}\n<size=10><color=#A5ACB8>{metaLine}</color></size>", style))
            {
                _capturingKeybindOption = null;
                _selectedMod = mod;
                _configScrollY = 0f;
            }
        }

        if (needsScroll)
        {
            _modListScrollY = DrawVerticalScrollbar(
                new Rect(viewRect.xMax - 20f, viewRect.y, 20f, viewRect.height),
                _modListScrollY, _modListMaxScroll, viewRect.height, totalH, itemH + itemGap);
        }
    }

    [HideFromIl2Cpp]
    private void DrawModConfigPanel(Rect rect)
    {
        GUI.Box(rect, string.Empty, _styles.ContentPanel);

        float pad = 16f;
        float innerX = rect.x + pad;
        float innerW = rect.width - pad * 2f;

        if (_selectedMod == null)
        {
            _configMaxScroll = 0f;
            _configScrollY = 0f;
            GUI.Label(new Rect(innerX, rect.y + rect.height * 0.45f, innerW, 30f),
                Strings.Get("select_mod_hint"), _styles.MutedLabel);
            return;
        }

        var modOptions = _configEditor.GetOptionsForMod(_selectedMod);

        float headerY = rect.y + 12f;
        float resetModW = modOptions.Count > 0 ? 116f : 0f;
        float toggleModW = _selectedMod.CanToggleEnabled ? 112f : 0f;
        float buttonsTotalW = resetModW + toggleModW + (resetModW > 0f && toggleModW > 0f ? 8f : 0f);
        float titleW = buttonsTotalW > 0f ? innerW - buttonsTotalW - 10f : innerW;

        GUI.Label(new Rect(innerX, headerY, titleW, 24f),
            $"{_selectedMod.DisplayName}  v{_selectedMod.Version}", _styles.ModHeaderTitle);

        string subtitle = $"{Strings.Get("mod_guid")}: {_selectedMod.Guid}   •   {GetSourceLabel(_selectedMod.ConfigSource)}";
        if (!string.IsNullOrWhiteSpace(_selectedMod.Author))
            subtitle = $"{Strings.Get("mod_author")}: {_selectedMod.Author}   •   {subtitle}";
        if (_selectedMod.IsEnableStateDirty)
            subtitle += $"   •   {Strings.Get(_selectedMod.PendingEnabled ? "mod_toggle_will_enable" : "mod_toggle_will_disable")}";

        GUI.Label(new Rect(innerX, headerY + 24f, titleW, 20f), subtitle, _styles.SubtitleLabel);

        float rightBtnX = rect.xMax - pad;
        if (modOptions.Count > 0)
        {
            rightBtnX -= resetModW;
            if (GUI.Button(new Rect(rightBtnX, headerY + 4f, resetModW, 28f),
                Strings.Get("reset_all"), _styles.SmallButton))
            {
                _configEditor.ResetModToDefaults(_selectedMod.Guid);
            }
            rightBtnX -= 8f;
        }

        if (_selectedMod.CanToggleEnabled)
        {
            rightBtnX -= toggleModW;
            var toggleLabel = _selectedMod.PendingEnabled ? Strings.Get("mod_enabled") : Strings.Get("mod_disabled");
            var toggleStyle = _selectedMod.PendingEnabled ? _styles.ToggleOnButton : _styles.ToggleOffButton;
            if (GUI.Button(new Rect(rightBtnX, headerY + 4f, toggleModW, 28f), toggleLabel, toggleStyle))
            {
                _selectedMod.PendingEnabled = !_selectedMod.PendingEnabled;
            }
        }

        float nextY = headerY + 48f;
        if (!string.IsNullOrWhiteSpace(_selectedMod.Description))
        {
            float descH = EstimateWrappedHeight(_selectedMod.Description, innerW, 15f, 18f);
            GUI.Label(new Rect(innerX, nextY, innerW, descH), _selectedMod.Description, _styles.OptionDescLabel);
            nextY += descH + 8f;
        }
        else
        {
            nextY += 6f;
        }

        var viewRect = new Rect(innerX, nextY, innerW, rect.yMax - nextY - 10f);
        _lastConfigRect = viewRect;

        bool hasControls = _selectedMod.Controls.Count > 0;
        bool hasActions = _selectedMod.Actions.Count > 0;
        if (modOptions.Count == 0 && !hasControls && !hasActions)
        {
            _configMaxScroll = 0f;
            _configScrollY = 0f;
            GUI.Label(new Rect(viewRect.x, viewRect.y + 14f, viewRect.width, 26f), Strings.Get("no_config"), _styles.MutedLabel);
            GUI.Label(new Rect(viewRect.x, viewRect.y + 42f, viewRect.width, 46f), Strings.Get("no_config_hint"), _styles.OptionDescLabel);
            return;
        }

        float prelimW = viewRect.width - 24f;
        float controlsH = hasControls ? 34f + _selectedMod.Controls.Count * 36f + 10f : 0f;
        float actionsH = hasActions ? 34f + _selectedMod.Actions.Count * 54f + 10f : 0f;
        float optionsH = modOptions.Count > 0 ? MeasureOptionsTotalHeight(modOptions, prelimW) : 44f;
        float totalH = controlsH + actionsH + optionsH;

        _configMaxScroll = Mathf.Max(0f, totalH - viewRect.height);
        _configScrollY = Mathf.Clamp(_configScrollY, 0f, _configMaxScroll);

        bool needsScroll = _configMaxScroll > 0.5f;
        float contentW = needsScroll ? prelimW : viewRect.width;

        float curY = 0f;

        if (hasControls)
        {
            float secDrawY = viewRect.y + curY - _configScrollY;
            if (secDrawY >= viewRect.y - 2f && secDrawY + 28f <= viewRect.yMax + 2f)
                GUI.Label(new Rect(viewRect.x, secDrawY, contentW, 28f), Strings.Get("controls_header"), _styles.SectionHeader);
            curY += 34f;

            for (int i = 0; i < _selectedMod.Controls.Count; i++)
            {
                var ctrl = _selectedMod.Controls[i];
                float rowY = viewRect.y + curY - _configScrollY;
                if (rowY >= viewRect.y - 2f && rowY + 32f <= viewRect.yMax + 2f)
                {
                    var cardRect = new Rect(viewRect.x, rowY, contentW, 32f);
                    GUI.Box(cardRect, string.Empty, _styles.OptionCard);
                    GUI.Label(new Rect(cardRect.x + 10f, cardRect.y + 4f, 120f, 24f), ctrl.Key, _styles.LangButtonActive);
                    GUI.Label(new Rect(cardRect.x + 142f, cardRect.y + 5f, cardRect.width - 154f, 22f), ctrl.Action, _styles.OptionKeyLabel);
                }
                curY += 36f;
            }

            curY += 10f;
        }

        if (hasActions)
        {
            float secDrawY = viewRect.y + curY - _configScrollY;
            if (secDrawY >= viewRect.y - 2f && secDrawY + 28f <= viewRect.yMax + 2f)
                GUI.Label(new Rect(viewRect.x, secDrawY, contentW, 28f), Strings.Get("actions_header"), _styles.SectionHeader);
            curY += 34f;

            for (int i = 0; i < _selectedMod.Actions.Count; i++)
            {
                var act = _selectedMod.Actions[i];
                float rowY = viewRect.y + curY - _configScrollY;
                if (rowY >= viewRect.y - 2f && rowY + 48f <= viewRect.yMax + 2f)
                {
                    var cardRect = new Rect(viewRect.x, rowY, contentW, 48f);
                    GUI.Box(cardRect, string.Empty, _styles.OptionCard);

                    float btnW = 160f;
                    float textW = Mathf.Max(120f, cardRect.width - btnW - 32f);
                    GUI.Label(new Rect(cardRect.x + 12f, cardRect.y + 6f, textW, 20f), act.Label, _styles.OptionKeyLabel);
                    if (!string.IsNullOrWhiteSpace(act.Description))
                        GUI.Label(new Rect(cardRect.x + 12f, cardRect.y + 24f, textW, 18f), act.Description, _styles.OptionDescLabel);

                    if (GUI.Button(new Rect(cardRect.xMax - 12f - btnW, cardRect.y + 10f, btnW, 28f), act.Label, _styles.PrimaryButton))
                    {
                        try
                        {
                            act.OnClick?.Invoke();
                            ShowToast(Strings.Format("action_run_toast", act.Label));
                        }
                        catch (Exception ex)
                        {
                            Plugin.Logger?.LogError($"Action '{act.Label}' for '{_selectedMod.DisplayName}' failed: {ex}");
                        }
                    }
                }
                curY += 54f;
            }

            curY += 10f;
        }

        if (modOptions.Count == 0)
        {
            float noCfgY = viewRect.y + curY - _configScrollY;
            if (noCfgY >= viewRect.y - 2f && noCfgY + 26f <= viewRect.yMax + 2f)
                GUI.Label(new Rect(viewRect.x, noCfgY, contentW, 26f), Strings.Get("no_config"), _styles.MutedLabel);
        }
        else
        {
            string lastSection = null;
            for (int i = 0; i < modOptions.Count; i++)
            {
                var opt = modOptions[i];
                if (!string.Equals(lastSection, opt.Section, StringComparison.Ordinal))
                {
                    if (lastSection != null)
                        curY += 8f;

                    lastSection = opt.Section;
                    float secDrawY = viewRect.y + curY - _configScrollY;
                    if (secDrawY >= viewRect.y - 2f && secDrawY + 28f <= viewRect.yMax + 2f)
                    {
                        GUI.Label(new Rect(viewRect.x, secDrawY, contentW, 28f), lastSection, _styles.SectionHeader);
                    }
                    curY += 34f;
                }

                float rowH = MeasureOptionRowHeight(opt, contentW);
                float rowDrawY = viewRect.y + curY - _configScrollY;
                if (rowDrawY >= viewRect.y - 2f && rowDrawY + rowH <= viewRect.yMax + 2f)
                {
                    DrawOptionRow(new Rect(viewRect.x, rowDrawY, contentW, rowH), opt);
                }
                curY += rowH + 6f;
            }
        }

        if (needsScroll)
        {
            _configScrollY = DrawVerticalScrollbar(
                new Rect(viewRect.xMax - 20f, viewRect.y, 20f, viewRect.height),
                _configScrollY, _configMaxScroll, viewRect.height, totalH, 68f);
        }
    }

    [HideFromIl2Cpp]
    private float DrawVerticalScrollbar(Rect rect, float scrollY, float maxScroll, float viewHeight, float totalHeight, float step)
    {
        const float btnH = 22f;
        if (GUI.Button(new Rect(rect.x, rect.y, rect.width, btnH), "▲", _styles.SmallButton))
            scrollY = Mathf.Clamp(scrollY - step, 0f, maxScroll);

        if (GUI.Button(new Rect(rect.x, rect.yMax - btnH, rect.width, btnH), "▼", _styles.SmallButton))
            scrollY = Mathf.Clamp(scrollY + step, 0f, maxScroll);

        float trackY = rect.y + btnH + 4f;
        float trackH = Mathf.Max(20f, rect.height - (btnH + 4f) * 2f);
        GUI.Box(new Rect(rect.x + 4f, trackY, rect.width - 8f, trackH), string.Empty, _styles.HeaderBar);

        float thumbRatio = Mathf.Clamp(viewHeight / Mathf.Max(1f, totalHeight), 0.12f, 1f);
        float thumbH = Mathf.Max(20f, trackH * thumbRatio);
        float posRatio = maxScroll > 0f ? scrollY / maxScroll : 0f;
        float thumbY = trackY + (trackH - thumbH) * posRatio;
        GUI.Box(new Rect(rect.x + 3f, thumbY, rect.width - 6f, thumbH), string.Empty, _styles.PrimaryButton);

        return scrollY;
    }

    [HideFromIl2Cpp]
    private float MeasureOptionsTotalHeight(IReadOnlyList<ConfigOptionModel> options, float width)
    {
        float total = 0f;
        string lastSection = null;

        for (int i = 0; i < options.Count; i++)
        {
            var opt = options[i];
            if (!string.Equals(lastSection, opt.Section, StringComparison.Ordinal))
            {
                if (lastSection != null)
                    total += 8f;
                lastSection = opt.Section;
                total += 34f;
            }

            total += MeasureOptionRowHeight(opt, width) + 6f;
        }

        return total + 8f;
    }

    [HideFromIl2Cpp]
    private float MeasureOptionRowHeight(ConfigOptionModel opt, float rowWidth)
    {
        float textW = Mathf.Max(140f, rowWidth - 310f);
        float h = 24f;
        if (!string.IsNullOrWhiteSpace(opt.Description))
            h += EstimateWrappedHeight(opt.Description, textW, 15f, 16f) + 2f;
        if (opt.HasValidationError)
            h += 18f;

        return Mathf.Max(48f, h + 16f);
    }

    [HideFromIl2Cpp]
    private void DrawOptionRow(Rect rect, ConfigOptionModel opt)
    {
        GUI.Box(rect, string.Empty, _styles.OptionCard);

        float padX = 12f;
        float padY = 8f;
        float rightAreaW = 286f;
        float leftW = Mathf.Max(120f, rect.width - rightAreaW - padX * 2f - 10f);

        var keyText = opt.IsDirty ? $"* {opt.Key}" : opt.Key;
        if (opt.RequiresRestart)
            keyText += $"  <size=10><color=#E5A93C>[{Strings.Get("badge_restart")}]</color></size>";
        GUI.Label(new Rect(rect.x + padX, rect.y + padY, leftW, 22f), keyText, _styles.OptionKeyLabel);

        float descY = rect.y + padY + 21f;
        if (!string.IsNullOrWhiteSpace(opt.Description))
        {
            float descH = EstimateWrappedHeight(opt.Description, leftW, 15f, 16f);
            GUI.Label(new Rect(rect.x + padX, descY, leftW, descH), opt.Description, _styles.OptionDescLabel);
            descY += descH + 2f;
        }

        if (opt.HasValidationError)
        {
            GUI.Label(new Rect(rect.x + padX, descY, leftW, 18f), Strings.Get("invalid_number"), _styles.ErrorLabel);
        }

        float ctrlY = rect.y + (rect.height - 26f) * 0.5f;
        float resetW = 74f;
        float resetX = rect.xMax - padX - resetW;
        float ctrlX = resetX - 8f - 204f;

        DrawOptionControl(new Rect(ctrlX, ctrlY, 204f, 26f), opt);

        bool prevEnabled = GUI.enabled;
        GUI.enabled = !_showConfirmModal && opt.CanResetToDefault;
        if (GUI.Button(new Rect(resetX, ctrlY, resetW, 26f), Strings.Get("reset"), _styles.SmallButton))
        {
            opt.ResetToDefault();
        }
        GUI.enabled = prevEnabled;
    }

    [HideFromIl2Cpp]
    private void DrawOptionControl(Rect rect, ConfigOptionModel opt)
    {
        switch (opt.Kind)
        {
            case ConfigOptionKind.Bool:
            {
                bool current = string.Equals(opt.PendingValue, "true", StringComparison.OrdinalIgnoreCase);
                var style = current ? _styles.ToggleOnButton : _styles.ToggleOffButton;
                if (GUI.Button(rect, current ? "ON" : "OFF", style))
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

                const float arrowW = 28f;
                if (GUI.Button(new Rect(rect.x, rect.y, arrowW, rect.height), "<", _styles.SmallButton))
                {
                    idx = (idx - 1 + opt.AcceptableValues.Length) % opt.AcceptableValues.Length;
                    opt.PendingValue = opt.AcceptableValues[idx];
                    opt.HasValidationError = false;
                }

                GUI.Label(new Rect(rect.x + arrowW + 4f, rect.y, rect.width - arrowW * 2f - 8f, rect.height),
                    opt.AcceptableValues[idx], _styles.TextField);

                if (GUI.Button(new Rect(rect.xMax - arrowW, rect.y, arrowW, rect.height), ">", _styles.SmallButton))
                {
                    idx = (idx + 1) % opt.AcceptableValues.Length;
                    opt.PendingValue = opt.AcceptableValues[idx];
                    opt.HasValidationError = false;
                }
                break;
            }

            case ConfigOptionKind.Int when opt.HasRange:
            {
                DrawNumericStepperControl(rect, opt, isFloat: false);
                break;
            }

            case ConfigOptionKind.Float when opt.HasRange:
            {
                DrawNumericStepperControl(rect, opt, isFloat: true);
                break;
            }

            case ConfigOptionKind.Keybind:
            {
                bool isCapturing = ReferenceEquals(_capturingKeybindOption, opt);
                string btnLabel = isCapturing
                    ? Strings.Get("keybind_press")
                    : (string.IsNullOrWhiteSpace(opt.PendingValue) ? "None" : opt.PendingValue);
                var btnStyle = isCapturing ? _styles.PrimaryButton : _styles.SmallButton;
                if (GUI.Button(rect, btnLabel, btnStyle))
                {
                    _capturingKeybindOption = isCapturing ? null : opt;
                }
                break;
            }

            default:
            {
                var style = opt.HasValidationError ? _styles.TextFieldError : _styles.TextField;
                var edited = GUI.TextField(rect, opt.PendingValue ?? string.Empty, style);
                if (!string.Equals(edited, opt.PendingValue, StringComparison.Ordinal))
                {
                    opt.PendingValue = edited;
                    opt.HasValidationError = !ConfigEditorService.ValidateValue(opt, edited);
                }
                break;
            }
        }
    }

    [HideFromIl2Cpp]
    private void DrawNumericStepperControl(Rect rect, ConfigOptionModel opt, bool isFloat)
    {
        if (!double.TryParse(opt.PendingValue, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
            parsed = opt.MinValue;

        double span = Math.Max(0.0001, opt.MaxValue - opt.MinValue);
        double step = ComputeNiceStep(span, isFloat);

        const float btnW = 28f;
        if (GUI.Button(new Rect(rect.x, rect.y, btnW, rect.height), "-", _styles.SmallButton))
        {
            double next = Math.Max(opt.MinValue, Math.Round((parsed - step) / step) * step);
            if (Math.Abs(next - parsed) < 1e-6)
                next = Math.Max(opt.MinValue, parsed - step);

            opt.PendingValue = isFloat
                ? Math.Round(next, 3).ToString("0.###", CultureInfo.InvariantCulture)
                : Math.Round(next).ToString(CultureInfo.InvariantCulture);
            opt.HasValidationError = false;
        }

        var style = opt.HasValidationError ? _styles.TextFieldError : _styles.TextField;
        var fieldRect = new Rect(rect.x + btnW + 4f, rect.y, rect.width - btnW * 2f - 8f, rect.height);
        var edited = GUI.TextField(fieldRect, opt.PendingValue ?? string.Empty, style);
        if (!string.Equals(edited, opt.PendingValue, StringComparison.Ordinal))
        {
            opt.PendingValue = edited;
            opt.HasValidationError = !ConfigEditorService.ValidateValue(opt, edited);
        }

        if (GUI.Button(new Rect(rect.xMax - btnW, rect.y, btnW, rect.height), "+", _styles.SmallButton))
        {
            double next = Math.Min(opt.MaxValue, Math.Round((parsed + step) / step) * step);
            if (Math.Abs(next - parsed) < 1e-6)
                next = Math.Min(opt.MaxValue, parsed + step);

            opt.PendingValue = isFloat
                ? Math.Round(next, 3).ToString("0.###", CultureInfo.InvariantCulture)
                : Math.Round(next).ToString(CultureInfo.InvariantCulture);
            opt.HasValidationError = false;
        }
    }

    [HideFromIl2Cpp]
    private static double ComputeNiceStep(double span, bool isFloat)
    {
        if (!isFloat)
        {
            if (span <= 50.0) return 1.0;
            if (span <= 200.0) return 5.0;
            if (span <= 1000.0) return 10.0;
            return 50.0;
        }

        if (span <= 1.0) return 0.05;
        if (span <= 2.5) return 0.1;
        if (span <= 5.0) return 0.25;
        if (span <= 12.0) return 0.5;
        if (span <= 50.0) return 1.0;
        if (span <= 200.0) return 5.0;
        return 10.0;
    }

    [HideFromIl2Cpp]
    private void DrawFooterBar(Rect rect)
    {
        GUI.Box(rect, string.Empty, _styles.FooterBar);

        int pendingCount = _configEditor.GetPendingChangeCount(_mods);
        bool hasErrors = _configEditor.HasAnyValidationErrors();

        float y = rect.y + 11f;
        float h = 30f;

        float applyW = 130f;
        float discardW = 110f;
        float applyX = rect.xMax - 14f - applyW;
        float discardX = applyX - 8f - discardW;
        float statusW = discardX - rect.x - 24f;

        if (Time.realtimeSinceStartup < _toastUntilTime && !string.IsNullOrEmpty(_toastMessage))
        {
            GUI.Label(new Rect(rect.x + 14f, y, statusW, h), _toastMessage, _styles.ToastLabel);
        }
        else if (pendingCount > 0)
        {
            string badge = pendingCount == 1
                ? Strings.Get("pending_changes_one")
                : Strings.Format("pending_changes_many", pendingCount);
            GUI.Label(new Rect(rect.x + 14f, y, statusW, h), badge, _styles.DirtyBadgeLabel);
        }
        else
        {
            var hotkeyText = Plugin.ToggleHotkey?.Value ?? "F10";
            GUI.Label(new Rect(rect.x + 14f, y, statusW, h),
                $"{Strings.Get("no_pending_changes")}   •   {Strings.Format("hotkey_hint", hotkeyText)}",
                _styles.SubtitleLabel);
        }

        bool prevEnabled = GUI.enabled;

        GUI.enabled = !_showConfirmModal && pendingCount > 0;
        if (GUI.Button(new Rect(discardX, y, discardW, h), Strings.Get("discard"), _styles.Button))
        {
            _capturingKeybindOption = null;
            _configEditor.DiscardAll(_mods);
        }

        GUI.enabled = !_showConfirmModal && pendingCount > 0 && !hasErrors;
        if (GUI.Button(new Rect(applyX, y, applyW, h), Strings.Get("apply"), _styles.PrimaryButton))
        {
            _modalScrollY = 0f;
            _showConfirmModal = true;
        }

        GUI.enabled = prevEnabled;
    }

    [HideFromIl2Cpp]
    private void DrawConfirmModal()
    {
        GUI.Box(new Rect(0, 0, Screen.width, Screen.height), string.Empty, _styles.ModalBackdrop);

        float modalW = Mathf.Min(560f, Screen.width - 40f);
        float modalH = Mathf.Min(390f, Screen.height - 40f);
        float modalX = (Screen.width - modalW) * 0.5f;
        float modalY = (Screen.height - modalH) * 0.5f;
        var modalRect = new Rect(modalX, modalY, modalW, modalH);

        GUI.Box(modalRect, string.Empty, _styles.ModalCard);

        float pad = 20f;
        float innerX = modalX + pad;
        float innerW = modalW - pad * 2f;
        float curY = modalY + 18f;

        GUI.Label(new Rect(innerX, curY, innerW, 28f), Strings.Get("confirm_title"), _styles.TitleLabel);
        curY += 36f;

        var warnRect = new Rect(innerX, curY, innerW, 64f);
        GUI.Box(warnRect, string.Empty, _styles.WarningBox);
        GUI.Label(new Rect(warnRect.x + 12f, warnRect.y + 10f, warnRect.width - 24f, warnRect.height - 16f),
            Strings.Get("confirm_warning"), _styles.WarningText);
        curY += 74f;

        var modifiedMods = _configEditor.GetModifiedMods(_mods);
        GUI.Label(new Rect(innerX, curY, innerW, 22f),
            Strings.Format("confirm_summary_header", modifiedMods.Count), _styles.SubtitleLabel);
        curY += 26f;

        float btnBarH = 36f;
        float listH = Mathf.Max(60f, modalRect.yMax - pad - btnBarH - 14f - curY);
        var listRect = new Rect(innerX, curY, innerW, listH);
        _lastModalListRect = listRect;

        const float lineH = 24f;
        float totalH = modifiedMods.Count * lineH + 4f;
        _modalMaxScroll = Mathf.Max(0f, totalH - listH);
        _modalScrollY = Mathf.Clamp(_modalScrollY, 0f, _modalMaxScroll);

        bool needsScroll = _modalMaxScroll > 0.5f;
        float contentW = needsScroll ? innerW - 24f : innerW;

        for (int i = 0; i < modifiedMods.Count; i++)
        {
            float drawY = listRect.y + i * lineH - _modalScrollY;
            if (drawY < listRect.y - 2f || drawY + lineH > listRect.yMax + 2f)
                continue;

            var mod = modifiedMods[i];
            int count = _configEditor.GetPendingChangeCount(mod);
            string stateNote = mod.IsEnableStateDirty
                ? $" [{Strings.Get(mod.PendingEnabled ? "mod_toggle_will_enable" : "mod_toggle_will_disable")}]"
                : string.Empty;
            GUI.Label(new Rect(listRect.x + 4f, drawY, contentW - 8f, 22f),
                $"•  {mod.DisplayName} (v{mod.Version}) — {count}{stateNote}", _styles.OptionKeyLabel);
        }

        if (needsScroll)
        {
            _modalScrollY = DrawVerticalScrollbar(
                new Rect(listRect.xMax - 20f, listRect.y, 20f, listRect.height),
                _modalScrollY, _modalMaxScroll, listH, totalH, lineH * 2f);
        }

        float btnY = modalRect.yMax - pad - btnBarH;
        float cancelW = 100f;
        float restartW = 175f;
        float saveOnlyW = 145f;

        if (GUI.Button(new Rect(innerX, btnY, cancelW, btnBarH), Strings.Get("confirm_cancel"), _styles.Button))
        {
            _showConfirmModal = false;
        }

        float restartX = modalRect.xMax - pad - restartW;
        float saveOnlyX = restartX - 8f - saveOnlyW;

        if (GUI.Button(new Rect(saveOnlyX, btnY, saveOnlyW, btnBarH), Strings.Get("confirm_save_only"), _styles.Button))
        {
            _configEditor.ApplyAllChanges(_mods);
            ModDiscoveryService.ApplyEnableDisableChanges(_mods);
            _showConfirmModal = false;
            ShowToast(Strings.Get("saved_toast"));
        }

        if (GUI.Button(new Rect(restartX, btnY, restartW, btnBarH), Strings.Get("confirm_apply_restart"), _styles.DangerButton))
        {
            _configEditor.ApplyAllChanges(_mods);
            ModDiscoveryService.ApplyEnableDisableChanges(_mods);
            _showConfirmModal = false;
            ShowToast(Strings.Get("restarting_toast"));
            RestartService.RestartGame();
        }
    }

    [HideFromIl2Cpp]
    private List<ModEntry> GetFilteredMods()
    {
        if (string.IsNullOrWhiteSpace(_searchQuery))
            return _mods;

        var q = _searchQuery.Trim();
        return _mods.Where(m =>
            m.DisplayName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
            m.Guid.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
    }

    [HideFromIl2Cpp]
    private static string GetSourceLabel(ConfigSourceKind source)
    {
        return source switch
        {
            ConfigSourceKind.LiveConfigFile => Strings.Get("mod_source_live"),
            ConfigSourceKind.DiskCfgFile => Strings.Get("mod_source_file"),
            ConfigSourceKind.CustomApi => Strings.Get("mod_source_api"),
            _ => Strings.Get("mod_source_none")
        };
    }

    [HideFromIl2Cpp]
    private static float EstimateWrappedHeight(string text, float width, float lineHeight, float minHeight)
    {
        if (string.IsNullOrEmpty(text))
            return minHeight;

        int charsPerLine = Mathf.Max(18, Mathf.FloorToInt(width / 6.8f));
        int lines = 0;
        var paragraphs = text.Split('\n');
        for (int i = 0; i < paragraphs.Length; i++)
        {
            lines += Mathf.Max(1, Mathf.CeilToInt(paragraphs[i].Length / (float)charsPerLine));
        }

        return Mathf.Max(minHeight, lines * lineHeight + 4f);
    }
}

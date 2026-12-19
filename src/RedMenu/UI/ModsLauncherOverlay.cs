using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RedMenu.UI;

/// <summary>
/// Standalone hybrid uGUI launcher button owned entirely by RedMenu.
/// Lives in its own ScreenSpaceOverlay Canvas (zero modification to game UI hierarchies
/// or scripts), borrows the game's metallic plate Sprite and TMP_FontAsset at runtime
/// for a native look, and shows only when a real game menu is visible on screen.
/// </summary>
internal sealed class ModsLauncherOverlay
{
    private const string RootName = "RedMenu_LauncherCanvas";

    private static readonly Color ActiveRedColor = new(0.84f, 0.20f, 0.18f, 1f);
    private static readonly Color PressedRedColor = new(0.66f, 0.14f, 0.14f, 1f);
    private static readonly Color FallbackPlateColor = new(0.92f, 0.90f, 0.84f, 0.97f);
    private static readonly Color DarkTextColor = new(0.11f, 0.11f, 0.11f, 1f);

    private static readonly HashSet<string> GameMenuButtonLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        // Main Menu
        "CONTINUAR", "CONTINUE", "ПРОДОЛЖИТЬ",
        "NUEVA PARTIDA", "NEW GAME", "НОВАЯ ИГРА",
        // Pause Menu
        "REANUDAR", "RESUME",
        "SALIR AL MENÚ", "SALIR AL MENU", "MAIN MENU", "В ГЛАВНОЕ МЕНЮ",
        // Options / Settings
        "OPCIONES", "OPTIONS", "НАСТРОЙКИ",
        "CONTROLES", "CONTROLS", "УПРАВЛЕНИЕ"
    };

    private readonly Action _onToggleMenu;

    private GameObject _root;
    private Button _button;
    private Image _buttonImage;
    private TextMeshProUGUI _buttonLabel;

    private bool _hasNativeFont;
    private bool _hasNativeSprite;
    private bool _lastRedMenuOpen;
    private float _nextScanTime;

    public ModsLauncherOverlay(Action onToggleMenu)
    {
        _onToggleMenu = onToggleMenu;
    }

    public void Tick(bool redMenuIsOpen)
    {
        if (redMenuIsOpen)
        {
            if (_root != null)
            {
                SetVisible(true);
                if (!_lastRedMenuOpen)
                    ApplyVisualState(isSelected: true);
            }
            _lastRedMenuOpen = true;
            return;
        }

        if (_lastRedMenuOpen)
        {
            _lastRedMenuOpen = false;
            ApplyVisualState(isSelected: false);
            _nextScanTime = 0f;
        }

        // While playing in first-person or on locked-cursor loading screens, never show the button.
        if (!Cursor.visible || Cursor.lockState != CursorLockMode.None)
        {
            SetVisible(false);
            return;
        }

        float now = Time.realtimeSinceStartup;
        if (now < _nextScanTime)
            return;

        _nextScanTime = now + 0.30f;

        try
        {
            var referenceButton = FindVisibleGameMenuButton();
            if (referenceButton == null)
            {
                SetVisible(false);
                return;
            }

            EnsureCreated();

            if (!_hasNativeFont || !_hasNativeSprite)
                TryBorrowNativeVisuals(referenceButton);

            ApplyVisualState(isSelected: false);
            SetVisible(true);
        }
        catch (Exception ex)
        {
            Plugin.Logger?.LogWarning($"ModsLauncherOverlay tick error: {ex.Message}");
        }
    }

    private void SetVisible(bool visible)
    {
        if (_root != null && _root.activeSelf != visible)
            _root.SetActive(visible);
    }

    private void EnsureCreated()
    {
        if (_root != null)
            return;

        _root = new GameObject(RootName);
        UnityEngine.Object.DontDestroyOnLoad(_root);

        var canvas = _root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        // Sit slightly above ClickBlockerOverlay (32700) so the active red MODS button remains clickable to close.
        canvas.sortingOrder = 32750;

        var scaler = _root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        _root.AddComponent<GraphicRaycaster>();

        var btnObj = new GameObject("ModsLauncherButton");
        btnObj.transform.SetParent(_root.transform, false);

        var btnRt = btnObj.AddComponent<RectTransform>();
        btnRt.anchorMin = Vector2.zero;
        btnRt.anchorMax = Vector2.zero;
        btnRt.pivot = Vector2.zero;
        btnRt.anchoredPosition = new Vector2(92f, 108f);
        btnRt.sizeDelta = new Vector2(280f, 56f);

        _buttonImage = btnObj.AddComponent<Image>();
        _buttonImage.color = FallbackPlateColor;
        _buttonImage.raycastTarget = true;

        _button = btnObj.AddComponent<Button>();
        _button.targetGraphic = _buttonImage;
        _button.transition = Selectable.Transition.ColorTint;
        _button.onClick.AddListener((UnityAction)(() => _onToggleMenu?.Invoke()));

        var labelObj = new GameObject("Label");
        labelObj.transform.SetParent(btnObj.transform, false);

        var labelRt = labelObj.AddComponent<RectTransform>();
        labelRt.anchorMin = Vector2.zero;
        labelRt.anchorMax = Vector2.one;
        labelRt.offsetMin = Vector2.zero;
        labelRt.offsetMax = Vector2.zero;

        _buttonLabel = labelObj.AddComponent<TextMeshProUGUI>();
        _buttonLabel.text = "MODS";
        _buttonLabel.alignment = TextAlignmentOptions.Center;
        _buttonLabel.fontSize = 30f;
        _buttonLabel.fontStyle = FontStyles.Bold;
        _buttonLabel.color = DarkTextColor;
        _buttonLabel.raycastTarget = false;

        ApplyVisualState(isSelected: false);
        _root.SetActive(false);
    }

    private void ApplyVisualState(bool isSelected)
    {
        if (_button == null || _buttonImage == null || _buttonLabel == null)
            return;

        var baseNormal = _hasNativeSprite ? Color.white : FallbackPlateColor;
        var colors = _button.colors;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;

        if (isSelected)
        {
            colors.normalColor = ActiveRedColor;
            colors.highlightedColor = ActiveRedColor;
            colors.selectedColor = ActiveRedColor;
            colors.pressedColor = PressedRedColor;
            _buttonLabel.color = Color.white;
        }
        else
        {
            colors.normalColor = baseNormal;
            colors.highlightedColor = ActiveRedColor;
            colors.selectedColor = baseNormal;
            colors.pressedColor = PressedRedColor;
            _buttonLabel.color = DarkTextColor;
        }

        _button.colors = colors;
        _buttonImage.color = isSelected ? ActiveRedColor : baseNormal;
    }

    private void TryBorrowNativeVisuals(Button referenceButton)
    {
        if (referenceButton == null || _buttonImage == null || _buttonLabel == null)
            return;

        if (!_hasNativeFont)
        {
            TMP_Text refTmp = referenceButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (refTmp == null)
                refTmp = referenceButton.GetComponentInChildren<TMP_Text>(true);

            if (refTmp != null && refTmp.font != null)
            {
                _buttonLabel.font = refTmp.font;
                if (refTmp.fontSharedMaterial != null)
                    _buttonLabel.fontSharedMaterial = refTmp.fontSharedMaterial;
                _buttonLabel.fontSize = Mathf.Clamp(refTmp.fontSize, 24f, 36f);
                _hasNativeFont = true;
                Plugin.Logger?.LogInfo($"ModsLauncherOverlay borrowed native font: '{refTmp.font.name}'.");
            }
        }

        if (!_hasNativeSprite)
        {
            Image bestImage = FindBestPlateImage(referenceButton);
            if (bestImage != null && bestImage.sprite != null)
            {
                _buttonImage.sprite = bestImage.sprite;
                _buttonImage.type = bestImage.type;
                _buttonImage.preserveAspect = false;
                _buttonImage.color = Color.white;
                _hasNativeSprite = true;
                Plugin.Logger?.LogInfo($"ModsLauncherOverlay borrowed native plate sprite: '{bestImage.sprite.name}'.");
            }
        }
    }

    private static Image FindBestPlateImage(Button referenceButton)
    {
        if (referenceButton.targetGraphic != null)
        {
            var targetImg = referenceButton.targetGraphic.TryCast<Image>();
            if (targetImg != null && targetImg.sprite != null)
                return targetImg;
        }

        var selfImg = referenceButton.GetComponent<Image>();
        if (selfImg != null && selfImg.sprite != null)
            return selfImg;

        var childImages = referenceButton.GetComponentsInChildren<Image>(true);
        if (childImages != null)
        {
            Image best = null;
            float bestArea = 0f;
            for (int i = 0; i < childImages.Length; i++)
            {
                var img = childImages[i];
                if (img == null || img.sprite == null)
                    continue;

                var rt = img.rectTransform;
                float area = rt != null ? Mathf.Abs(rt.rect.width * rt.rect.height) : 1f;
                if (area >= bestArea)
                {
                    bestArea = area;
                    best = img;
                }
            }

            if (best != null)
                return best;
        }

        return null;
    }

    private Button FindVisibleGameMenuButton()
    {
        var buttons = UnityEngine.Object.FindObjectsOfType<Button>(false);
        if (buttons == null || buttons.Length == 0)
            return null;

        for (int i = 0; i < buttons.Length; i++)
        {
            var btn = buttons[i];
            if (btn == null || !btn.gameObject.activeInHierarchy || !btn.interactable)
                continue;

            if (_root != null && btn.transform.IsChildOf(_root.transform))
                continue;

            if (!IsButtonActuallyVisible(btn))
                continue;

            var label = ReadButtonText(btn);
            if (!string.IsNullOrEmpty(label) && GameMenuButtonLabels.Contains(label))
                return btn;
        }

        return null;
    }

    private static bool IsButtonActuallyVisible(Button btn)
    {
        var cur = btn.transform;
        while (cur != null)
        {
            if (!cur.gameObject.activeSelf)
                return false;

            var canvas = cur.GetComponent<Canvas>();
            if (canvas != null && !canvas.enabled)
                return false;

            var cg = cur.GetComponent<CanvasGroup>();
            if (cg != null && (cg.alpha < 0.5f || !cg.interactable || !cg.blocksRaycasts))
                return false;

            cur = cur.parent;
        }

        var graphic = btn.targetGraphic;
        if (graphic != null && (!graphic.enabled || graphic.color.a < 0.1f))
            return false;

        return true;
    }

    private static string ReadButtonText(Button btn)
    {
        var tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null && !string.IsNullOrWhiteSpace(tmp.text))
            return tmp.text.Trim();

        var tmpBase = btn.GetComponentInChildren<TMP_Text>(true);
        if (tmpBase != null && !string.IsNullOrWhiteSpace(tmpBase.text))
            return tmpBase.text.Trim();

        var uiText = btn.GetComponentInChildren<Text>(true);
        if (uiText != null && !string.IsNullOrWhiteSpace(uiText.text))
            return uiText.text.Trim();

        return null;
    }
}

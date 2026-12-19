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
/// for a native look, and shows automatically only when a game menu is visible.
/// </summary>
internal sealed class ModsLauncherOverlay
{
    private const string RootName = "RedMenu_LauncherCanvas";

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

    private readonly Action _onOpenMenu;

    private GameObject _root;
    private Image _buttonImage;
    private TextMeshProUGUI _buttonLabel;
    private bool _borrowedVisuals;
    private float _nextScanTime;

    public ModsLauncherOverlay(Action onOpenMenu)
    {
        _onOpenMenu = onOpenMenu;
    }

    public void Tick(bool redMenuIsOpen)
    {
        if (redMenuIsOpen)
        {
            SetVisible(false);
            return;
        }

        float now = Time.realtimeSinceStartup;
        if (now < _nextScanTime)
            return;

        _nextScanTime = now + 0.35f;

        try
        {
            var referenceButton = FindActiveGameMenuButton();
            if (referenceButton == null)
            {
                SetVisible(false);
                return;
            }

            EnsureCreated();

            if (!_borrowedVisuals)
                TryBorrowNativeVisuals(referenceButton);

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
        canvas.sortingOrder = 32600;

        var scaler = _root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        _root.AddComponent<GraphicRaycaster>();

        // Launcher button anchored cleanly at bottom-left, clearly separated from SALIR and version text.
        var btnObj = new GameObject("ModsLauncherButton");
        btnObj.transform.SetParent(_root.transform, false);

        var btnRt = btnObj.AddComponent<RectTransform>();
        btnRt.anchorMin = Vector2.zero;
        btnRt.anchorMax = Vector2.zero;
        btnRt.pivot = Vector2.zero;
        btnRt.anchoredPosition = new Vector2(92f, 108f);
        btnRt.sizeDelta = new Vector2(280f, 56f);

        _buttonImage = btnObj.AddComponent<Image>();
        _buttonImage.color = new Color(0.92f, 0.90f, 0.84f, 0.97f);
        _buttonImage.raycastTarget = true;

        var button = btnObj.AddComponent<Button>();
        button.targetGraphic = _buttonImage;
        button.transition = Selectable.Transition.ColorTint;

        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.86f, 0.22f, 0.20f, 1f);
        colors.pressedColor = new Color(0.66f, 0.14f, 0.14f, 1f);
        colors.selectedColor = Color.white;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        button.onClick.AddListener((UnityAction)(() => _onOpenMenu?.Invoke()));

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
        _buttonLabel.color = new Color(0.11f, 0.11f, 0.11f, 1f);
        _buttonLabel.raycastTarget = false;

        _root.SetActive(false);
    }

    private void TryBorrowNativeVisuals(Button referenceButton)
    {
        if (referenceButton == null || _buttonImage == null || _buttonLabel == null)
            return;

        // Borrow TMP font asset for identical stencil typography.
        var refTmp = referenceButton.GetComponentInChildren<TMP_Text>(true);
        if (refTmp != null && refTmp.font != null)
        {
            _buttonLabel.font = refTmp.font;
            if (refTmp.fontSharedMaterial != null)
                _buttonLabel.fontSharedMaterial = refTmp.fontSharedMaterial;
            _buttonLabel.fontSize = Mathf.Clamp(refTmp.fontSize, 24f, 36f);
        }

        // Borrow metallic plate Sprite from the reference button's main Image.
        Image bestImage = referenceButton.GetComponent<Image>();
        if (bestImage == null || bestImage.sprite == null)
        {
            var images = referenceButton.GetComponentsInChildren<Image>(true);
            if (images != null)
            {
                float bestArea = 0f;
                for (int i = 0; i < images.Length; i++)
                {
                    var img = images[i];
                    if (img == null || img.sprite == null)
                        continue;

                    var rt = img.rectTransform;
                    float area = rt != null ? Mathf.Abs(rt.rect.width * rt.rect.height) : 1f;
                    if (area >= bestArea)
                    {
                        bestArea = area;
                        bestImage = img;
                    }
                }
            }
        }

        if (bestImage != null && bestImage.sprite != null)
        {
            _buttonImage.sprite = bestImage.sprite;
            _buttonImage.type = bestImage.type;
            _buttonImage.color = Color.white;
        }

        _borrowedVisuals = true;
        Plugin.Logger?.LogInfo("ModsLauncherOverlay initialized with native Red Life font/sprite styling.");
    }

    private Button FindActiveGameMenuButton()
    {
        var buttons = UnityEngine.Object.FindObjectsOfType<Button>(false);
        if (buttons == null || buttons.Length == 0)
            return null;

        for (int i = 0; i < buttons.Length; i++)
        {
            var btn = buttons[i];
            if (btn == null || !btn.gameObject.activeInHierarchy)
                continue;

            if (_root != null && btn.transform.IsChildOf(_root.transform))
                continue;

            var tmp = btn.GetComponentInChildren<TMP_Text>(true);
            var text = tmp != null ? tmp.text?.Trim() : null;
            if (string.IsNullOrEmpty(text))
            {
                var uiText = btn.GetComponentInChildren<Text>(true);
                text = uiText != null ? uiText.text?.Trim() : null;
            }

            if (!string.IsNullOrEmpty(text) && GameMenuButtonLabels.Contains(text))
                return btn;
        }

        return null;
    }
}

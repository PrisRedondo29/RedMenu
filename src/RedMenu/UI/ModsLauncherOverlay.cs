using System;
using System.Collections.Generic;
using RedMenu.Localization;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RedMenu.UI;

/// <summary>
/// Attaches a clean, script-free uGUI "MODS" button directly into Red Life's native
/// Main Menu container (MenuCanvas/.../Panel) and Pause Menu container (PauseCanvas/SidePanel).
/// Because it is a direct child of the game's own menu container, visibility is 100%
/// synchronized at 0ms delay (never shown on loading screens or during gameplay) while
/// borrowing the exact native Legacy UI font ('TekturCond-Black') and button dimensions.
/// </summary>
internal sealed class ModsLauncherOverlay
{
    private const string ButtonName = "RedMenu_ModsButton";
    private const float HoverSlideOffsetX = 12f;
    private const float HoverAnimSpeed = 16f;

    private static readonly Color PlateNormalColor = new(0.92f, 0.90f, 0.84f, 0.98f);
    private static readonly Color PlateHoverFallbackColor = new(0.84f, 0.16f, 0.14f, 1.0f);
    private static readonly Color TextFallbackColor = new(0.165f, 0.125f, 0.098f, 1.0f);
    private static readonly Color TextHoverWhiteColor = new(0.98f, 0.97f, 0.94f, 1.0f);

    private static readonly HashSet<string> AnchorLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        "OPCIONES", "OPTIONS", "НАСТРОЙКИ"
    };

    private readonly Action _onOpenMenu;
    private string _lastSceneName = string.Empty;
    private bool _attachedInCurrentScene;
    private float _nextAttachAttemptTime;

    private RectTransform _modsButtonRt;
    private Image _modsPlateImg;
    private Sprite _modsNormalPlateSprite;
    private Sprite _modsHoverPlateSprite;
    private Color _modsNormalPlateColor = Color.white;
    private Text _modsLabelText;
    private Color _modsNormalTextColor = TextFallbackColor;
    private float _modsBaseX;
    private float _modsCurrentOffsetX;
    private bool _wasHovered;

    public ModsLauncherOverlay(Action onOpenMenu)
    {
        _onOpenMenu = onOpenMenu;
    }

    public void Tick(bool redMenuIsOpen)
    {
        var sceneName = SceneManager.GetActiveScene().name ?? string.Empty;
        if (!string.Equals(sceneName, _lastSceneName, StringComparison.Ordinal))
        {
            _lastSceneName = sceneName;
            _attachedInCurrentScene = false;
            _nextAttachAttemptTime = 0f;
            _modsButtonRt = null;
            _modsPlateImg = null;
            _modsNormalPlateSprite = null;
            _modsHoverPlateSprite = null;
            _modsLabelText = null;
            _modsCurrentOffsetX = 0f;
            _wasHovered = false;
        }

        if (_attachedInCurrentScene)
        {
            UpdateHoverVisuals(redMenuIsOpen);
            return;
        }

        if (redMenuIsOpen)
            return;

        float now = Time.realtimeSinceStartup;
        if (now < _nextAttachAttemptTime)
            return;

        _nextAttachAttemptTime = now + 0.4f;

        try
        {
            TryAttachToMenuContainer(sceneName);
        }
        catch (Exception ex)
        {
            Plugin.Logger?.LogWarning($"ModsLauncherOverlay attach error: {ex.Message}");
        }
    }

    private void TryAttachToMenuContainer(string sceneName)
    {
        // Include inactive objects so PauseCanvas/SidePanel is attached immediately upon entering
        // GameLevel, ready with 0ms delay the very first time the user presses Esc.
        var buttons = UnityEngine.Object.FindObjectsOfType<Button>(true);
        if (buttons == null || buttons.Length == 0)
            return;

        for (int i = 0; i < buttons.Length; i++)
        {
            var btn = buttons[i];
            if (btn == null || btn.transform.parent == null)
                continue;

            var parent = btn.transform.parent;

            // Only attach to the Main Menu ('Panel' under MenuCanvas) or Pause Menu ('SidePanel' under PauseCanvas).
            if (!IsTargetMenuContainer(parent))
                continue;

            var legacyText = btn.GetComponentInChildren<Text>(true);
            var label = legacyText != null ? legacyText.text?.Trim() : null;
            if (string.IsNullOrEmpty(label) || !AnchorLabels.Contains(label))
                continue;

            DetectGameLanguageFromLabel(label);

            if (parent.Find(ButtonName) != null)
            {
                _attachedInCurrentScene = true;
                return;
            }

            CreateCleanModsButton(btn, parent, legacyText, sceneName);
            _attachedInCurrentScene = true;
            return;
        }
    }

    private static bool IsTargetMenuContainer(Transform container)
    {
        if (container == null)
            return false;

        bool isPanel = string.Equals(container.name, "Panel", StringComparison.OrdinalIgnoreCase);
        bool isSidePanel = string.Equals(container.name, "SidePanel", StringComparison.OrdinalIgnoreCase);
        if (!isPanel && !isSidePanel)
            return false;

        var cur = container.parent;
        while (cur != null)
        {
            if (string.Equals(cur.name, "MenuCanvas", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(cur.name, "PauseCanvas", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            cur = cur.parent;
        }

        return false;
    }

    private void CreateCleanModsButton(Button anchorBtn, Transform container, Text anchorText, string sceneName)
    {
        var anchorRt = anchorBtn.GetComponent<RectTransform>();
        if (anchorRt == null)
            return;

        // Compute clean placement matching the native vertical rhythm in this container.
        float width = anchorRt.rect.width > 10f ? anchorRt.rect.width : 430f;
        float height = anchorRt.rect.height > 10f ? anchorRt.rect.height : 68f;
        float alignX = anchorRt.localPosition.x;
        float lowestY = anchorRt.localPosition.y;
        bool isSidePanel = string.Equals(container.name, "SidePanel", StringComparison.OrdinalIgnoreCase);

        var buttonYs = new List<float>();

        for (int i = 0; i < container.childCount; i++)
        {
            var child = container.GetChild(i);
            if (child == null)
                continue;

            var rt = child.GetComponent<RectTransform>();
            if (rt == null)
                continue;

            bool hasButton = child.GetComponent<Button>() != null || child.GetComponentInChildren<Button>(true) != null;
            if (!hasButton && !isSidePanel)
                continue;

            if (!isSidePanel && Mathf.Abs(rt.localPosition.x - alignX) > 80f)
                continue;

            if (hasButton && child.gameObject.activeSelf)
                buttonYs.Add(rt.localPosition.y);

            if (rt.localPosition.y < lowestY)
                lowestY = rt.localPosition.y;
        }

        // Detect native vertical step (e.g. 80px in MainMenu/Panel) so MODS aligns seamlessly below Quit.
        float stepY = height + (isSidePanel ? 56f : 12f);
        if (!isSidePanel && buttonYs.Count >= 2)
        {
            buttonYs.Sort((a, b) => b.CompareTo(a)); // descending
            float detectedStep = buttonYs[0] - buttonYs[1];
            if (detectedStep >= height && detectedStep <= height + 60f)
                stepY = detectedStep;
        }

        float targetY = lowestY - stepY;
        if (isSidePanel)
        {
            // Ensure safe clearance below SALIR AL MENÚ and confirm Yes/No row in SidePanel.
            float minSafeY = anchorRt.localPosition.y - 310f;
            if (targetY > minSafeY)
                targetY = minSafeY;
        }

        var btnObj = new GameObject(ButtonName);
        btnObj.transform.SetParent(container, false);

        var btnRt = btnObj.AddComponent<RectTransform>();
        btnRt.anchorMin = anchorRt.anchorMin;
        btnRt.anchorMax = anchorRt.anchorMax;
        btnRt.pivot = anchorRt.pivot;
        btnRt.sizeDelta = new Vector2(width, height);
        btnRt.localScale = Vector3.one;
        btnRt.localPosition = new Vector3(alignX, targetY, anchorRt.localPosition.z);

        // Native plate lookup: finds the distressed cream metal plate ('Plate*_Cream')
        // and its matching native red hover plate ('Plate*_Red').
        var nativePlate = FindNativePlateImage(container, anchorBtn, width);
        var redHoverSprite = FindRedPlateSprite(nativePlate?.sprite?.name);

        // Background plate graphic (matches native plate sprite/color/material/dimensions when found).
        var plateObj = new GameObject("Plate");
        plateObj.transform.SetParent(btnObj.transform, false);
        var plateRt = plateObj.AddComponent<RectTransform>();
        plateRt.anchorMin = new Vector2(0.5f, 0.5f);
        plateRt.anchorMax = new Vector2(0.5f, 0.5f);
        plateRt.pivot = new Vector2(0.5f, 0.5f);
        plateRt.anchoredPosition = Vector2.zero;

        var plateImg = plateObj.AddComponent<Image>();
        plateImg.raycastTarget = true;

        Color normalColor;
        if (nativePlate != null)
        {
            plateImg.sprite = nativePlate.sprite;
            plateImg.type = nativePlate.type;
            plateImg.preserveAspect = nativePlate.preserveAspect;
            plateImg.material = nativePlate.material;
            normalColor = nativePlate.color;
            plateImg.color = normalColor;

            var srcRt = nativePlate.rectTransform;
            float pw = srcRt != null && srcRt.rect.width > 10f ? srcRt.rect.width : width;
            float ph = srcRt != null && srcRt.rect.height > 10f ? srcRt.rect.height : height;
            plateRt.sizeDelta = new Vector2(pw, ph);
        }
        else
        {
            plateRt.sizeDelta = new Vector2(width, height);
            normalColor = PlateNormalColor;
            plateImg.color = normalColor;
        }

        // Clean Unity Button with zero game scripts attached.
        // Visual hover state (red metal plate + white text + smooth slide-right) is driven by UpdateHoverVisuals.
        var button = btnObj.AddComponent<Button>();
        button.targetGraphic = plateImg;
        button.transition = Selectable.Transition.None;

        button.onClick.AddListener((UnityAction)(() => _onOpenMenu?.Invoke()));

        // Label copying the exact native Legacy UI Text styling from 'Settings' (font, size, color, alignment).
        var textObj = new GameObject("Label");
        textObj.transform.SetParent(btnObj.transform, false);
        var textRt = textObj.AddComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;

        var text = textObj.AddComponent<Text>();
        text.text = "MODS";
        text.raycastTarget = false;

        if (anchorText != null)
        {
            text.font = anchorText.font;
            text.fontSize = anchorText.fontSize > 0 ? anchorText.fontSize : 40;
            text.fontStyle = anchorText.fontStyle;
            text.alignment = anchorText.alignment;
            text.color = anchorText.color;
            text.lineSpacing = anchorText.lineSpacing;
            text.horizontalOverflow = anchorText.horizontalOverflow;
            text.verticalOverflow = anchorText.verticalOverflow;
        }
        else
        {
            text.alignment = TextAnchor.MiddleCenter;
            text.color = TextFallbackColor;
            text.fontSize = 40;
            text.fontStyle = FontStyle.Bold;
        }

        _modsButtonRt = btnRt;
        _modsPlateImg = plateImg;
        _modsNormalPlateSprite = plateImg.sprite;
        _modsHoverPlateSprite = redHoverSprite;
        _modsNormalPlateColor = normalColor;
        _modsLabelText = text;
        _modsNormalTextColor = text.color;
        _modsBaseX = alignX;
        _modsCurrentOffsetX = 0f;
        _wasHovered = false;

        Plugin.Logger?.LogInfo(
            $"Attached native-synced MODS button to '{sceneName}/{container.name}' " +
            $"(font: '{text.font?.name ?? "default"}', plate: '{_modsNormalPlateSprite?.name ?? "fallback"}', hoverPlate: '{_modsHoverPlateSprite?.name ?? "red-tint"}').");
    }

    private void UpdateHoverVisuals(bool redMenuIsOpen)
    {
        if (_modsButtonRt == null)
            return;

        bool hovered = false;
        if (!redMenuIsOpen && _modsButtonRt.gameObject.activeInHierarchy)
        {
            var canvas = _modsButtonRt.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera
                : null;
            hovered = RectTransformUtility.RectangleContainsScreenPoint(_modsButtonRt, Input.mousePosition, cam);
        }

        // Smooth slide-right animation using unscaledDeltaTime so it works identically in Pause Menu (timeScale = 0).
        float targetOffsetX = hovered ? HoverSlideOffsetX : 0f;
        if (Mathf.Abs(_modsCurrentOffsetX - targetOffsetX) > 0.05f)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _modsCurrentOffsetX = Mathf.Lerp(_modsCurrentOffsetX, targetOffsetX, 1f - Mathf.Exp(-HoverAnimSpeed * dt));
            var pos = _modsButtonRt.localPosition;
            pos.x = _modsBaseX + _modsCurrentOffsetX;
            _modsButtonRt.localPosition = pos;
        }
        else if (_modsCurrentOffsetX != targetOffsetX)
        {
            _modsCurrentOffsetX = targetOffsetX;
            var pos = _modsButtonRt.localPosition;
            pos.x = _modsBaseX + _modsCurrentOffsetX;
            _modsButtonRt.localPosition = pos;
        }

        if (hovered == _wasHovered)
            return;

        _wasHovered = hovered;

        // Swap to native red metal plate (keeping metallic screws intact) or tint fallback.
        if (_modsPlateImg != null)
        {
            if (hovered)
            {
                if (_modsHoverPlateSprite != null)
                {
                    _modsPlateImg.sprite = _modsHoverPlateSprite;
                    _modsPlateImg.color = Color.white;
                }
                else
                {
                    _modsPlateImg.color = PlateHoverFallbackColor;
                }
            }
            else
            {
                _modsPlateImg.sprite = _modsNormalPlateSprite;
                _modsPlateImg.color = _modsNormalPlateColor;
            }
        }

        if (_modsLabelText != null)
            _modsLabelText.color = hovered ? TextHoverWhiteColor : _modsNormalTextColor;
    }

    private static Sprite FindRedPlateSprite(string creamSpriteName)
    {
        var sprites = Resources.FindObjectsOfTypeAll<Sprite>();
        if (sprites == null || sprites.Length == 0)
            return null;

        string preferredName = null;
        if (!string.IsNullOrEmpty(creamSpriteName) &&
            creamSpriteName.IndexOf("_Cream", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            preferredName = creamSpriteName.Replace("_Cream", "_Red");
        }

        Sprite anyRedPlate = null;
        for (int i = 0; i < sprites.Length; i++)
        {
            var sp = sprites[i];
            if (sp == null || string.IsNullOrEmpty(sp.name))
                continue;

            if (preferredName != null && string.Equals(sp.name, preferredName, StringComparison.OrdinalIgnoreCase))
                return sp;

            if (anyRedPlate == null &&
                sp.name.IndexOf("Plate", StringComparison.OrdinalIgnoreCase) >= 0 &&
                sp.name.IndexOf("Red", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                anyRedPlate = sp;
            }
        }

        return anyRedPlate;
    }

    private static Image FindNativePlateImage(Transform container, Button anchorBtn, float targetWidth)
    {
        // 1. Check sibling 'Plates' container (MainMenu/Panel stores button plates here).
        var platesContainer = container.Find("Plates");
        if (platesContainer != null)
        {
            Image lastValid = null;
            for (int i = 0; i < platesContainer.childCount; i++)
            {
                var child = platesContainer.GetChild(i);
                if (child == null)
                    continue;

                var img = child.GetComponent<Image>() ?? child.GetComponentInChildren<Image>(true);
                if (img != null && img.sprite != null)
                    lastValid = img;
            }

            if (lastValid != null)
                return lastValid;
        }

        // 2. Search within container and its parent (e.g. PauseCanvas/SidePanel) for any full-width 'Plate*' sprite.
        Transform searchRoot = container.parent != null ? container.parent : container;
        var allImages = searchRoot.GetComponentsInChildren<Image>(true);
        if (allImages != null)
        {
            Image bestMatch = null;
            float bestWidthDiff = float.MaxValue;
            for (int i = 0; i < allImages.Length; i++)
            {
                var img = allImages[i];
                if (img == null || img.sprite == null)
                    continue;

                var spName = img.sprite.name ?? string.Empty;
                if (spName.IndexOf("Plate", StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                // Skip narrow sub-plates (like the half-width 'Sí' / 'No' confirm buttons).
                float w = img.rectTransform != null ? img.rectTransform.rect.width : 0f;
                if (w > 0f && w < targetWidth * 0.75f)
                    continue;

                float diff = Mathf.Abs(w - targetWidth);
                if (bestMatch == null || diff < bestWidthDiff)
                {
                    bestMatch = img;
                    bestWidthDiff = diff;
                }
            }

            if (bestMatch != null)
                return bestMatch;
        }

        // 3. Fallback: check images inside the anchor button itself (skipping Marker/Hit).
        var images = anchorBtn.GetComponentsInChildren<Image>(true);
        if (images != null)
        {
            for (int i = 0; i < images.Length; i++)
            {
                var img = images[i];
                if (img == null || img.sprite == null)
                    continue;

                if (string.Equals(img.gameObject.name, "Marker", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(img.gameObject.name, "Hit", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                return img;
            }
        }

        return null;
    }

    private static void DetectGameLanguageFromLabel(string label)
    {
        if (string.Equals(label, "OPCIONES", StringComparison.OrdinalIgnoreCase))
            Strings.DetectedGameLanguage = "ES";
        else if (string.Equals(label, "НАСТРОЙКИ", StringComparison.OrdinalIgnoreCase))
            Strings.DetectedGameLanguage = "RU";
        else if (string.Equals(label, "OPTIONS", StringComparison.OrdinalIgnoreCase))
            Strings.DetectedGameLanguage = "EN";
    }
}

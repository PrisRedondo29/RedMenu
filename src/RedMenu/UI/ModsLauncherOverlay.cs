using System;
using System.Collections.Generic;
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

    private static readonly Color PlateNormalColor = new(0.92f, 0.90f, 0.84f, 0.98f);
    private static readonly Color PlateHoverColor = new(0.85f, 0.16f, 0.15f, 1.0f);
    private static readonly Color PlatePressedColor = new(0.65f, 0.10f, 0.10f, 1.0f);
    private static readonly Color TextDarkColor = new(0.11f, 0.11f, 0.11f, 1.0f);

    private static readonly HashSet<string> AnchorLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        "OPCIONES", "OPTIONS", "НАСТРОЙКИ"
    };

    private readonly Action _onOpenMenu;
    private string _lastSceneName = string.Empty;
    private bool _attachedInCurrentScene;
    private float _nextAttachAttemptTime;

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
        }

        if (_attachedInCurrentScene || redMenuIsOpen)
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

        // Compute clean placement below the lowest button in this container (e.g. SALIR / SALIR AL MENÚ).
        float width = anchorRt.rect.width > 10f ? anchorRt.rect.width : 430f;
        float height = anchorRt.rect.height > 10f ? anchorRt.rect.height : 68f;
        float alignX = anchorRt.localPosition.x;
        float lowestY = anchorRt.localPosition.y;

        for (int i = 0; i < container.childCount; i++)
        {
            var child = container.GetChild(i);
            if (child == null || child.GetComponent<Button>() == null)
                continue;

            var rt = child.GetComponent<RectTransform>();
            if (rt == null)
                continue;

            if (Mathf.Abs(rt.localPosition.x - alignX) > 80f)
                continue;

            if (rt.localPosition.y < lowestY)
                lowestY = rt.localPosition.y;
        }

        // Leave a clear visual gap (~36px) below SALIR so MODS stands out cleanly.
        const float gapBelowSalir = 36f;
        float targetY = lowestY - height - gapBelowSalir;

        var btnObj = new GameObject(ButtonName);
        btnObj.transform.SetParent(container, false);

        var btnRt = btnObj.AddComponent<RectTransform>();
        btnRt.anchorMin = anchorRt.anchorMin;
        btnRt.anchorMax = anchorRt.anchorMax;
        btnRt.pivot = anchorRt.pivot;
        btnRt.sizeDelta = new Vector2(width, height);
        btnRt.localScale = Vector3.one;
        btnRt.localPosition = new Vector3(alignX, targetY, anchorRt.localPosition.z);

        // Background plate (borrows native sprite/material if present, otherwise uses matching cream/red plate).
        var plateImg = btnObj.AddComponent<Image>();
        plateImg.raycastTarget = true;

        bool hasNativePlate = TryBorrowPlateGraphics(anchorBtn, plateImg);
        var normalColor = hasNativePlate ? Color.white : PlateNormalColor;
        plateImg.color = normalColor;

        // Subtle left red accent bar matching Red Life's visual identity.
        var accentObj = new GameObject("AccentBar");
        accentObj.transform.SetParent(btnObj.transform, false);
        var accentRt = accentObj.AddComponent<RectTransform>();
        accentRt.anchorMin = new Vector2(0f, 0f);
        accentRt.anchorMax = new Vector2(0f, 1f);
        accentRt.pivot = new Vector2(0f, 0.5f);
        accentRt.anchoredPosition = Vector2.zero;
        accentRt.sizeDelta = new Vector2(8f, 0f);
        var accentImg = accentObj.AddComponent<Image>();
        accentImg.color = PlateHoverColor;
        accentImg.raycastTarget = false;

        // Clean Unity Button with zero game scripts attached.
        var button = btnObj.AddComponent<Button>();
        button.targetGraphic = plateImg;
        button.transition = Selectable.Transition.ColorTint;

        var colors = button.colors;
        colors.normalColor = normalColor;
        colors.highlightedColor = PlateHoverColor;
        colors.pressedColor = PlatePressedColor;
        colors.selectedColor = normalColor;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        button.onClick.AddListener((UnityAction)(() => _onOpenMenu?.Invoke()));

        // Label using the exact native Legacy UI font ('TekturCond-Black', size 40).
        var textObj = new GameObject("Label");
        textObj.transform.SetParent(btnObj.transform, false);
        var textRt = textObj.AddComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;

        var text = textObj.AddComponent<Text>();
        text.text = "MODS";
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        text.color = TextDarkColor;

        if (anchorText != null && anchorText.font != null)
        {
            text.font = anchorText.font;
            text.fontSize = anchorText.fontSize > 0 ? anchorText.fontSize : 40;
            text.fontStyle = anchorText.fontStyle;
        }
        else
        {
            text.fontSize = 36;
            text.fontStyle = FontStyle.Bold;
        }

        Plugin.Logger?.LogInfo(
            $"Attached native-synced MODS button to '{sceneName}/{container.name}' (font: '{text.font?.name ?? "default"}').");
    }

    private static bool TryBorrowPlateGraphics(Button anchorBtn, Image targetImg)
    {
        var images = anchorBtn.GetComponentsInChildren<Image>(true);
        if (images != null)
        {
            for (int i = 0; i < images.Length; i++)
            {
                var img = images[i];
                if (img == null || img.sprite == null)
                    continue;

                targetImg.sprite = img.sprite;
                targetImg.type = img.type;
                return true;
            }
        }

        return false;
    }
}

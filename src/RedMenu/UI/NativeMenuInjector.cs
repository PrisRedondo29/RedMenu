using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RedMenu.UI;

/// <summary>
/// Clones native Red Life menu buttons at runtime (so they inherit the game's exact
/// visual style, font, hover states, and sound without bundling any game assets)
/// and injects a "MODS" button into the Main Menu, Pause Menu, and Settings sidebar.
/// </summary>
internal sealed class NativeMenuInjector
{
    private const string InjectedButtonName = "RedMenu_ModsButton";

    private static readonly HashSet<string> AnchorLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        // Settings sidebar ("Controls")
        "CONTROLES", "CONTROLS", "УПРАВЛЕНИЕ",
        // Main menu & Pause menu ("Options")
        "OPCIONES", "OPTIONS", "НАСТРОЙКИ"
    };

    private readonly Action _onOpenMenu;
    private float _nextScanTime;

    public NativeMenuInjector(Action onOpenMenu)
    {
        _onOpenMenu = onOpenMenu;
    }

    public void Tick()
    {
        float now = Time.realtimeSinceStartup;
        if (now < _nextScanTime)
            return;

        _nextScanTime = now + 0.6f;
        ScanAndInject();
    }

    private void ScanAndInject()
    {
        try
        {
            var buttons = UnityEngine.Object.FindObjectsOfType<Button>(false);
            if (buttons == null || buttons.Length == 0)
                return;

            for (int i = 0; i < buttons.Length; i++)
            {
                var btn = buttons[i];
                if (btn == null || !btn.gameObject.activeInHierarchy)
                    continue;

                if (string.Equals(btn.gameObject.name, InjectedButtonName, StringComparison.Ordinal))
                    continue;

                var parent = btn.transform.parent;
                if (parent == null)
                    continue;

                if (parent.Find(InjectedButtonName) != null)
                    continue;

                var label = ReadButtonLabel(btn.gameObject);
                if (string.IsNullOrWhiteSpace(label) || !AnchorLabels.Contains(label))
                    continue;

                InjectClonedButton(btn, parent, label);
            }
        }
        catch (Exception ex)
        {
            Plugin.Logger?.LogWarning($"NativeMenuInjector scan error: {ex.Message}");
        }
    }

    private void InjectClonedButton(Button anchorBtn, Transform parent, string anchorLabel)
    {
        var cloneGo = UnityEngine.Object.Instantiate(anchorBtn.gameObject, parent);
        cloneGo.name = InjectedButtonName;

        // Disable localization helper scripts on the clone so "MODS" is not overwritten.
        DisableLocalizationComponents(cloneGo);

        // Set visible button text to "MODS".
        SetButtonLabel(cloneGo, "MODS");

        // Place right below the anchor (or below the lowest sibling if not using a LayoutGroup).
        bool hasLayout = parent.GetComponent<LayoutGroup>() != null;
        if (hasLayout)
        {
            cloneGo.transform.SetSiblingIndex(anchorBtn.transform.GetSiblingIndex() + 1);
        }
        else
        {
            PositionBelowSiblings(anchorBtn, cloneGo, parent);
        }

        // Replace serialized Inspector click events with our RedMenu opener.
        var cloneBtn = cloneGo.GetComponent<Button>();
        if (cloneBtn != null)
        {
            cloneBtn.onClick = new Button.ButtonClickedEvent();
            cloneBtn.onClick.AddListener((UnityAction)(() => _onOpenMenu?.Invoke()));
            cloneBtn.interactable = true;
        }

        cloneGo.SetActive(true);
        Plugin.Logger?.LogInfo($"Injected native MODS button in '{parent.name}' (anchor: '{anchorLabel}').");
    }

    private static void PositionBelowSiblings(Button anchorBtn, GameObject cloneGo, Transform parent)
    {
        var anchorRt = anchorBtn.GetComponent<RectTransform>();
        var cloneRt = cloneGo.GetComponent<RectTransform>();
        if (anchorRt == null || cloneRt == null)
            return;

        float lowestY = anchorRt.anchoredPosition.y;
        float stepY = -(anchorRt.rect.height + 10f);

        var siblingYs = new List<float>();
        for (int i = 0; i < parent.childCount; i++)
        {
            var child = parent.GetChild(i);
            if (child == null || child.gameObject == cloneGo || !child.gameObject.activeSelf)
                continue;

            if (child.GetComponent<Button>() == null)
                continue;

            var rt = child.GetComponent<RectTransform>();
            if (rt != null)
            {
                siblingYs.Add(rt.anchoredPosition.y);
                if (rt.anchoredPosition.y < lowestY)
                    lowestY = rt.anchoredPosition.y;
            }
        }

        if (siblingYs.Count >= 2)
        {
            siblingYs.Sort();
            float diff = siblingYs[1] - siblingYs[0];
            if (diff > 10f && diff < 250f)
                stepY = -diff;
        }

        cloneRt.anchoredPosition = new Vector2(anchorRt.anchoredPosition.x, lowestY + stepY);
    }

    private static string ReadButtonLabel(GameObject go)
    {
        var tmp = go.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null && !string.IsNullOrWhiteSpace(tmp.text))
            return tmp.text.Trim();

        var uiText = go.GetComponentInChildren<Text>(true);
        if (uiText != null && !string.IsNullOrWhiteSpace(uiText.text))
            return uiText.text.Trim();

        return null;
    }

    private static void SetButtonLabel(GameObject go, string text)
    {
        var tmps = go.GetComponentsInChildren<TMP_Text>(true);
        if (tmps != null)
        {
            for (int i = 0; i < tmps.Length; i++)
            {
                if (tmps[i] != null)
                    tmps[i].text = text;
            }
        }

        var uiTexts = go.GetComponentsInChildren<Text>(true);
        if (uiTexts != null)
        {
            for (int i = 0; i < uiTexts.Length; i++)
            {
                if (uiTexts[i] != null)
                    uiTexts[i].text = text;
            }
        }
    }

    private static void DisableLocalizationComponents(GameObject go)
    {
        var behaviours = go.GetComponentsInChildren<MonoBehaviour>(true);
        if (behaviours == null)
            return;

        for (int i = 0; i < behaviours.Length; i++)
        {
            var b = behaviours[i];
            if (b == null)
                continue;

            var typeName = b.GetIl2CppType()?.Name ?? b.GetType().Name;
            if (typeName.IndexOf("Localiz", StringComparison.OrdinalIgnoreCase) >= 0 ||
                typeName.IndexOf("Translat", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                b.enabled = false;
            }
        }
    }
}

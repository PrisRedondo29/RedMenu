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

                if (IsInsideInjectedButton(btn.transform))
                    continue;

                var parent = btn.transform.parent;
                if (parent == null)
                    continue;

                var label = ReadButtonLabel(btn.gameObject);
                if (string.IsNullOrWhiteSpace(label) || !AnchorLabels.Contains(label))
                    continue;

                // Determine whether we should clone the button itself or a single-button wrapper row.
                Transform templateTransform = btn.transform;
                Transform container = parent;

                if (CountDirectButtonChildren(parent) <= 1 &&
                    parent.parent != null &&
                    parent.parent.childCount > 1)
                {
                    templateTransform = parent;
                    container = parent.parent;
                }

                if (container.Find(InjectedButtonName) != null)
                    continue;

                InjectClonedItem(templateTransform, container, label);
            }
        }
        catch (Exception ex)
        {
            Plugin.Logger?.LogWarning($"NativeMenuInjector scan error: {ex.Message}");
        }
    }

    private void InjectClonedItem(Transform templateTransform, Transform container, string anchorLabel)
    {
        var cloneGo = UnityEngine.Object.Instantiate(templateTransform.gameObject, container);
        cloneGo.name = InjectedButtonName;

        // Disable localization helper scripts on the clone so "MODS" is not overwritten.
        DisableLocalizationComponents(cloneGo);

        // Set visible button text to "MODS".
        SetButtonLabel(cloneGo, "MODS");

        // Ensure layout element (if any) participates in layout.
        var layoutElem = cloneGo.GetComponent<LayoutElement>();
        if (layoutElem != null)
            layoutElem.ignoreLayout = false;

        var layoutGroup = container.GetComponent<LayoutGroup>();
        bool hasActiveLayout = layoutGroup != null && layoutGroup.enabled;

        if (hasActiveLayout)
        {
            cloneGo.transform.SetSiblingIndex(templateTransform.GetSiblingIndex() + 1);
            var containerRt = container.GetComponent<RectTransform>();
            if (containerRt != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(containerRt);
        }
        else
        {
            PositionBelowSiblings(templateTransform, cloneGo, container);
        }

        // Replace serialized Inspector click events with our RedMenu opener.
        var cloneBtn = cloneGo.GetComponent<Button>() ?? cloneGo.GetComponentInChildren<Button>(true);
        if (cloneBtn != null)
        {
            cloneBtn.onClick = new Button.ButtonClickedEvent();
            cloneBtn.onClick.AddListener((UnityAction)(() => _onOpenMenu?.Invoke()));
            cloneBtn.interactable = true;
        }

        cloneGo.SetActive(true);
        Plugin.Logger?.LogInfo(
            $"Injected native MODS button in '{container.name}' (anchor: '{anchorLabel}', activeLayout: {hasActiveLayout}).");
    }

    private static void PositionBelowSiblings(Transform templateTransform, GameObject cloneGo, Transform container)
    {
        var anchorRt = templateTransform.GetComponent<RectTransform>();
        var cloneRt = cloneGo.GetComponent<RectTransform>();
        if (anchorRt == null || cloneRt == null)
            return;

        float itemHeight = anchorRt.rect.height;
        if (itemHeight < 5f)
            itemHeight = Mathf.Abs(anchorRt.sizeDelta.y);
        if (itemHeight < 5f)
            itemHeight = 56f;

        float lowestY = anchorRt.anchoredPosition.y;
        float stepY = -(itemHeight + 12f);

        var siblingYs = new List<float>();
        for (int i = 0; i < container.childCount; i++)
        {
            var child = container.GetChild(i);
            if (child == null || child.gameObject == cloneGo || !child.gameObject.activeSelf)
                continue;

            if (child.GetComponent<Button>() == null && child.GetComponentInChildren<Button>(false) == null)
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
            float bestDiff = 0f;
            for (int i = 1; i < siblingYs.Count; i++)
            {
                float diff = siblingYs[i] - siblingYs[i - 1];
                if (diff > 15f && diff < 250f)
                {
                    bestDiff = diff;
                    break;
                }
            }

            if (bestDiff > 0f)
                stepY = -bestDiff;
        }

        cloneRt.anchoredPosition = new Vector2(anchorRt.anchoredPosition.x, lowestY + stepY);
    }

    private static int CountDirectButtonChildren(Transform parent)
    {
        int count = 0;
        for (int i = 0; i < parent.childCount; i++)
        {
            var child = parent.GetChild(i);
            if (child != null && child.gameObject.activeSelf && child.GetComponent<Button>() != null)
                count++;
        }
        return count;
    }

    private static bool IsInsideInjectedButton(Transform t)
    {
        var cur = t;
        while (cur != null)
        {
            if (string.Equals(cur.gameObject.name, InjectedButtonName, StringComparison.Ordinal))
                return true;
            cur = cur.parent;
        }
        return false;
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

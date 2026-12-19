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
/// and places a separate "MODS" button cleanly below the bottom-most button of the menu.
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
        var layoutGroup = container.GetComponent<LayoutGroup>();
        bool hasActiveLayout = layoutGroup != null && layoutGroup.enabled;

        GameObject injectedRoot;
        GameObject cloneGo;

        if (hasActiveLayout)
        {
            cloneGo = UnityEngine.Object.Instantiate(templateTransform.gameObject, container);
            cloneGo.name = InjectedButtonName;
            injectedRoot = cloneGo;

            var layoutElem = cloneGo.GetComponent<LayoutElement>();
            if (layoutElem != null)
                layoutElem.ignoreLayout = false;

            cloneGo.transform.SetAsLastSibling();

            var containerRt = container.GetComponent<RectTransform>();
            if (containerRt != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(containerRt);
        }
        else
        {
            // Wrap the clone in a clean holder RectTransform positioned below the lowest
            // button in local space. This prevents percentage anchors or the game's hover
            // animation scripts from snapping the cloned button back onto "Options".
            injectedRoot = new GameObject(InjectedButtonName);
            injectedRoot.transform.SetParent(container, false);

            var holderRt = injectedRoot.AddComponent<RectTransform>();
            PositionHolderBelowLowestSibling(templateTransform, holderRt, container);

            cloneGo = UnityEngine.Object.Instantiate(templateTransform.gameObject, injectedRoot.transform);
            cloneGo.name = "ModsButtonInner";

            var cloneRt = cloneGo.GetComponent<RectTransform>();
            if (cloneRt != null)
            {
                cloneRt.anchorMin = Vector2.zero;
                cloneRt.anchorMax = Vector2.one;
                cloneRt.pivot = new Vector2(0.5f, 0.5f);
                cloneRt.offsetMin = Vector2.zero;
                cloneRt.offsetMax = Vector2.zero;
                cloneRt.localScale = Vector3.one;
                cloneRt.localPosition = Vector3.zero;
            }
        }

        DisableLocalizationComponents(cloneGo);
        SetButtonLabel(cloneGo, "MODS");

        var cloneBtn = cloneGo.GetComponent<Button>() ?? cloneGo.GetComponentInChildren<Button>(true);
        if (cloneBtn != null)
        {
            cloneBtn.onClick = new Button.ButtonClickedEvent();
            cloneBtn.onClick.AddListener((UnityAction)(() => _onOpenMenu?.Invoke()));
            cloneBtn.interactable = true;
        }

        injectedRoot.SetActive(true);
        cloneGo.SetActive(true);

        Plugin.Logger?.LogInfo(
            $"Injected native MODS button in '{container.name}' (anchor: '{anchorLabel}', activeLayout: {hasActiveLayout}).");
    }

    private static void PositionHolderBelowLowestSibling(Transform templateTransform, RectTransform holderRt, Transform container)
    {
        var anchorRt = templateTransform.GetComponent<RectTransform>();
        if (anchorRt == null)
            return;

        float itemW = anchorRt.rect.width > 10f ? anchorRt.rect.width : Mathf.Max(220f, Mathf.Abs(anchorRt.sizeDelta.x));
        float itemH = anchorRt.rect.height > 10f ? anchorRt.rect.height : Mathf.Max(52f, Mathf.Abs(anchorRt.sizeDelta.y));

        float alignX = anchorRt.localPosition.x;
        float lowestLocalY = anchorRt.localPosition.y;
        float lowestHeight = itemH;

        for (int i = 0; i < container.childCount; i++)
        {
            var child = container.GetChild(i);
            if (child == null || child == holderRt.transform || !child.gameObject.activeSelf)
                continue;

            if (child.GetComponent<Button>() == null && child.GetComponentInChildren<Button>(false) == null)
                continue;

            var rt = child.GetComponent<RectTransform>();
            if (rt == null)
                continue;

            // Only consider buttons in the same vertical column (within 80px horizontally).
            if (Mathf.Abs(rt.localPosition.x - alignX) > 80f)
                continue;

            if (rt.localPosition.y < lowestLocalY)
            {
                lowestLocalY = rt.localPosition.y;
                if (rt.rect.height > 10f)
                    lowestHeight = rt.rect.height;
            }
        }

        // Separate clearly below the bottom-most button (e.g. "SALIR") with a 28px gap.
        const float extraGap = 28f;
        float targetLocalY = lowestLocalY - lowestHeight - extraGap;

        holderRt.anchorMin = new Vector2(0.5f, 0.5f);
        holderRt.anchorMax = new Vector2(0.5f, 0.5f);
        holderRt.pivot = anchorRt.pivot;
        holderRt.sizeDelta = new Vector2(itemW, itemH);
        holderRt.localScale = Vector3.one;
        holderRt.localPosition = new Vector3(alignX, targetLocalY, anchorRt.localPosition.z);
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

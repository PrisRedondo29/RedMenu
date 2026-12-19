using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RedMenu.UI;

/// <summary>
/// Full-screen uGUI overlay with GraphicRaycaster that sits above all game canvases
/// while RedMenu is open, preventing mouse clicks and keyboard selection from reaching
/// underlying game menus (e.g. "Continue" / "Options" / pause buttons).
/// </summary>
internal sealed class ClickBlockerOverlay
{
    private GameObject _root;

    public void SetActive(bool active)
    {
        try
        {
            if (active)
            {
                EnsureCreated();
                if (_root != null && !_root.activeSelf)
                    _root.SetActive(true);

                ClearBackgroundSelection();
            }
            else if (_root != null && _root.activeSelf)
            {
                _root.SetActive(false);
            }
        }
        catch (Exception ex)
        {
            Plugin.Logger?.LogWarning($"ClickBlockerOverlay.SetActive({active}) failed: {ex.Message}");
        }
    }

    public void MaintainWhileOpen()
    {
        try
        {
            if (_root == null)
            {
                EnsureCreated();
                if (_root != null)
                    _root.SetActive(true);
            }

            ClearBackgroundSelection();
        }
        catch
        {
            // Ignore transient scene-load states
        }
    }

    private void EnsureCreated()
    {
        if (_root != null)
            return;

        _root = new GameObject("RedMenu_ClickBlockerCanvas");
        UnityEngine.Object.DontDestroyOnLoad(_root);

        var canvas = _root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32700;

        _root.AddComponent<GraphicRaycaster>();

        var panelObj = new GameObject("BlockerImage");
        panelObj.transform.SetParent(_root.transform, false);

        var rt = panelObj.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var img = panelObj.AddComponent<Image>();
        // Nearly transparent (our IMGUI draws the styled dim backdrop), but raycastTarget=true blocks all uGUI clicks.
        img.color = new Color(0f, 0f, 0f, 0.01f);
        img.raycastTarget = true;

        _root.SetActive(false);
    }

    private static void ClearBackgroundSelection()
    {
        var es = EventSystem.current;
        if (es != null && es.currentSelectedGameObject != null)
        {
            es.SetSelectedGameObject(null);
        }
    }
}

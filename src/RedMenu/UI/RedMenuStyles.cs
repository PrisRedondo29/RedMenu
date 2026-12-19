using System.Collections.Generic;
using UnityEngine;

namespace RedMenu.UI;

internal sealed class RedMenuStyles
{
    private readonly List<Texture2D> _textures = new();
    private bool _initialized;

    public GUIStyle Backdrop { get; private set; }
    public GUIStyle ModalBackdrop { get; private set; }
    public GUIStyle WindowPanel { get; private set; }
    public GUIStyle HeaderBar { get; private set; }
    public GUIStyle FooterBar { get; private set; }
    public GUIStyle SidebarPanel { get; private set; }
    public GUIStyle ContentPanel { get; private set; }
    public GUIStyle SectionHeader { get; private set; }
    public GUIStyle OptionCard { get; private set; }
    public GUIStyle ModalCard { get; private set; }
    public GUIStyle WarningBox { get; private set; }

    public GUIStyle TitleLabel { get; private set; }
    public GUIStyle SubtitleLabel { get; private set; }
    public GUIStyle ModHeaderTitle { get; private set; }
    public GUIStyle OptionKeyLabel { get; private set; }
    public GUIStyle OptionDescLabel { get; private set; }
    public GUIStyle MutedLabel { get; private set; }
    public GUIStyle DirtyBadgeLabel { get; private set; }
    public GUIStyle ErrorLabel { get; private set; }
    public GUIStyle ToastLabel { get; private set; }
    public GUIStyle WarningText { get; private set; }

    public GUIStyle Button { get; private set; }
    public GUIStyle PrimaryButton { get; private set; }
    public GUIStyle DangerButton { get; private set; }
    public GUIStyle SmallButton { get; private set; }
    public GUIStyle LangButton { get; private set; }
    public GUIStyle LangButtonActive { get; private set; }
    public GUIStyle ModItemButton { get; private set; }
    public GUIStyle ModItemButtonSelected { get; private set; }
    public GUIStyle ToggleOnButton { get; private set; }
    public GUIStyle ToggleOffButton { get; private set; }
    public GUIStyle TextField { get; private set; }
    public GUIStyle TextFieldError { get; private set; }

    public void EnsureInitialized()
    {
        if (_initialized && WindowPanel != null && WindowPanel.normal.background != null)
            return;

        _initialized = true;

        var texBackdrop = MakeTex(new Color(0.03f, 0.04f, 0.06f, 0.62f));
        var texModalBackdrop = MakeTex(new Color(0.02f, 0.02f, 0.04f, 0.78f));
        var texWindow = MakeTex(new Color(0.10f, 0.11f, 0.14f, 0.98f));
        var texHeader = MakeTex(new Color(0.07f, 0.08f, 0.10f, 1.0f));
        var texSidebar = MakeTex(new Color(0.08f, 0.09f, 0.12f, 1.0f));
        var texContent = MakeTex(new Color(0.11f, 0.12f, 0.15f, 1.0f));
        var texCard = MakeTex(new Color(0.14f, 0.15f, 0.19f, 1.0f));
        var texSection = MakeTex(new Color(0.16f, 0.17f, 0.22f, 1.0f));
        var texWarning = MakeTex(new Color(0.32f, 0.11f, 0.11f, 0.95f));

        var texBtn = MakeTex(new Color(0.20f, 0.22f, 0.27f, 1.0f));
        var texBtnHover = MakeTex(new Color(0.26f, 0.29f, 0.35f, 1.0f));
        var texBtnActive = MakeTex(new Color(0.16f, 0.18f, 0.22f, 1.0f));

        var texPrimary = MakeTex(new Color(0.75f, 0.18f, 0.22f, 1.0f));
        var texPrimaryHover = MakeTex(new Color(0.86f, 0.23f, 0.27f, 1.0f));
        var texPrimaryActive = MakeTex(new Color(0.60f, 0.14f, 0.18f, 1.0f));

        var texModSelected = MakeTex(new Color(0.65f, 0.17f, 0.21f, 0.92f));
        var texModHover = MakeTex(new Color(0.17f, 0.19f, 0.24f, 1.0f));
        var texModNormal = MakeTex(new Color(0.11f, 0.12f, 0.16f, 1.0f));

        var texToggleOn = MakeTex(new Color(0.18f, 0.56f, 0.32f, 1.0f));
        var texToggleOnHover = MakeTex(new Color(0.22f, 0.65f, 0.38f, 1.0f));
        var texToggleOff = MakeTex(new Color(0.25f, 0.26f, 0.30f, 1.0f));

        var texInput = MakeTex(new Color(0.06f, 0.07f, 0.09f, 1.0f));
        var texInputError = MakeTex(new Color(0.28f, 0.08f, 0.09f, 1.0f));

        Backdrop = new GUIStyle { normal = { background = texBackdrop } };
        ModalBackdrop = new GUIStyle { normal = { background = texModalBackdrop } };

        WindowPanel = new GUIStyle
        {
            normal = { background = texWindow },
            padding = new RectOffset(0, 0, 0, 0)
        };

        HeaderBar = new GUIStyle
        {
            normal = { background = texHeader },
            padding = new RectOffset(14, 14, 10, 10)
        };

        FooterBar = new GUIStyle
        {
            normal = { background = texHeader },
            padding = new RectOffset(14, 14, 10, 10)
        };

        SidebarPanel = new GUIStyle
        {
            normal = { background = texSidebar },
            padding = new RectOffset(10, 10, 10, 10)
        };

        ContentPanel = new GUIStyle
        {
            normal = { background = texContent },
            padding = new RectOffset(14, 14, 12, 12)
        };

        SectionHeader = new GUIStyle(GUI.skin.label)
        {
            normal = { background = texSection, textColor = new Color(0.95f, 0.95f, 0.97f) },
            fontStyle = FontStyle.Bold,
            fontSize = 13,
            padding = new RectOffset(10, 10, 6, 6),
            margin = new RectOffset(0, 0, 10, 6)
        };

        OptionCard = new GUIStyle
        {
            normal = { background = texCard },
            padding = new RectOffset(12, 12, 8, 8),
            margin = new RectOffset(0, 0, 0, 6)
        };

        ModalCard = new GUIStyle
        {
            normal = { background = texWindow },
            padding = new RectOffset(20, 20, 18, 18)
        };

        WarningBox = new GUIStyle
        {
            normal = { background = texWarning },
            padding = new RectOffset(12, 12, 10, 10),
            margin = new RectOffset(0, 0, 8, 10)
        };

        TitleLabel = new GUIStyle(GUI.skin.label)
        {
            fontSize = 18,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.97f, 0.97f, 0.98f) },
            alignment = TextAnchor.MiddleLeft
        };

        SubtitleLabel = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            normal = { textColor = new Color(0.65f, 0.68f, 0.74f) },
            alignment = TextAnchor.MiddleLeft
        };

        ModHeaderTitle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 17,
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white }
        };

        OptionKeyLabel = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.93f, 0.94f, 0.96f) },
            wordWrap = true
        };

        OptionDescLabel = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            normal = { textColor = new Color(0.66f, 0.69f, 0.75f) },
            wordWrap = true
        };

        MutedLabel = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            normal = { textColor = new Color(0.62f, 0.65f, 0.71f) },
            wordWrap = true
        };

        DirtyBadgeLabel = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(1.0f, 0.76f, 0.28f) },
            alignment = TextAnchor.MiddleLeft
        };

        ErrorLabel = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(1.0f, 0.42f, 0.42f) }
        };

        ToastLabel = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.45f, 0.92f, 0.58f) },
            alignment = TextAnchor.MiddleLeft
        };

        WarningText = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(1.0f, 0.88f, 0.84f) },
            wordWrap = true
        };

        Button = CreateButtonStyle(texBtn, texBtnHover, texBtnActive, Color.white, 13, FontStyle.Normal, new RectOffset(12, 12, 6, 6));
        PrimaryButton = CreateButtonStyle(texPrimary, texPrimaryHover, texPrimaryActive, Color.white, 13, FontStyle.Bold, new RectOffset(14, 14, 6, 6));
        DangerButton = CreateButtonStyle(texPrimary, texPrimaryHover, texPrimaryActive, Color.white, 13, FontStyle.Bold, new RectOffset(14, 14, 8, 8));
        SmallButton = CreateButtonStyle(texBtn, texBtnHover, texBtnActive, Color.white, 11, FontStyle.Normal, new RectOffset(8, 8, 4, 4));
        LangButton = CreateButtonStyle(texBtn, texBtnHover, texBtnActive, new Color(0.82f, 0.84f, 0.88f), 11, FontStyle.Bold, new RectOffset(7, 7, 4, 4));
        LangButtonActive = CreateButtonStyle(texPrimary, texPrimaryHover, texPrimaryActive, Color.white, 11, FontStyle.Bold, new RectOffset(7, 7, 4, 4));

        ModItemButton = CreateButtonStyle(texModNormal, texModHover, texModHover, new Color(0.90f, 0.92f, 0.95f), 13, FontStyle.Normal, new RectOffset(10, 10, 8, 8));
        ModItemButton.alignment = TextAnchor.MiddleLeft;
        ModItemButton.richText = true;
        ModItemButton.margin = new RectOffset(0, 0, 0, 4);

        ModItemButtonSelected = CreateButtonStyle(texModSelected, texModSelected, texModSelected, Color.white, 13, FontStyle.Bold, new RectOffset(10, 10, 8, 8));
        ModItemButtonSelected.alignment = TextAnchor.MiddleLeft;
        ModItemButtonSelected.richText = true;
        ModItemButtonSelected.margin = new RectOffset(0, 0, 0, 4);

        ToggleOnButton = CreateButtonStyle(texToggleOn, texToggleOnHover, texToggleOn, Color.white, 12, FontStyle.Bold, new RectOffset(10, 10, 5, 5));
        ToggleOffButton = CreateButtonStyle(texToggleOff, texBtnHover, texBtnActive, new Color(0.84f, 0.86f, 0.90f), 12, FontStyle.Bold, new RectOffset(10, 10, 5, 5));

        TextField = new GUIStyle(GUI.skin.textField)
        {
            normal = { background = texInput, textColor = Color.white },
            focused = { background = texInput, textColor = Color.white },
            hover = { background = texInput, textColor = Color.white },
            fontSize = 13,
            padding = new RectOffset(8, 8, 5, 5),
            alignment = TextAnchor.MiddleLeft
        };

        TextFieldError = new GUIStyle(TextField)
        {
            normal = { background = texInputError, textColor = new Color(1.0f, 0.85f, 0.85f) },
            focused = { background = texInputError, textColor = Color.white },
            hover = { background = texInputError, textColor = Color.white }
        };
    }

    private static GUIStyle CreateButtonStyle(
        Texture2D normal,
        Texture2D hover,
        Texture2D active,
        Color textColor,
        int fontSize,
        FontStyle fontStyle,
        RectOffset padding)
    {
        return new GUIStyle(GUI.skin.button)
        {
            normal = { background = normal, textColor = textColor },
            hover = { background = hover, textColor = textColor },
            active = { background = active, textColor = textColor },
            focused = { background = normal, textColor = textColor },
            fontSize = fontSize,
            fontStyle = fontStyle,
            padding = padding,
            alignment = TextAnchor.MiddleCenter
        };
    }

    private Texture2D MakeTex(Color color)
    {
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave
        };
        tex.SetPixel(0, 0, color);
        tex.Apply();
        _textures.Add(tex);
        return tex;
    }
}

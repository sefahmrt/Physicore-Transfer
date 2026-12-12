using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class RuntimeUIBuilder
{
    public static EventSystem EnsureEventSystem()
    {
        EventSystem existing = Object.FindAnyObjectByType<EventSystem>();
        if (existing != null)
        {
            return existing;
        }

        GameObject go = new GameObject("EventSystem");
        EventSystem es = go.AddComponent<EventSystem>();
        go.AddComponent<InputSystemUIInputModule>();
        return es;
    }

    public static Canvas CreateOverlayCanvas(string name, int sortingOrder = 20)
    {
        GameObject go = new GameObject(name);
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.localScale = Vector3.one;
        return rect;
    }

    public static Image CreatePanel(string name, Transform parent, Color color)
    {
        RectTransform rect = CreateRect(name, parent);
        Image img = rect.gameObject.AddComponent<Image>();
        img.color = color;
        return img;
    }

    public static void StretchFull(RectTransform rect, float padding = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(padding, padding);
        rect.offsetMax = new Vector2(-padding, -padding);
    }

    public static TextMeshProUGUI CreateText(
        string name,
        Transform parent,
        string content,
        float fontSize,
        FontStyles style,
        Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.Left)
    {
        RectTransform rect = CreateRect(name, parent);
        TextMeshProUGUI tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;
        return tmp;
    }

    public static Button CreateButton(
        string name,
        Transform parent,
        string label,
        Color normalColor,
        Color textColor,
        float fontSize,
        float preferredHeight,
        UnityEngine.Events.UnityAction onClick)
    {
        Image bg = CreatePanel(name, parent, normalColor);
        LayoutElement layout = bg.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = preferredHeight;
        layout.minHeight = preferredHeight;

        Button btn = bg.gameObject.AddComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.fadeDuration = 0.08f;
        btn.colors = colors;
        btn.targetGraphic = bg;

        if (onClick != null)
        {
            btn.onClick.AddListener(onClick);
        }

        UiButtonHoverSfx.Attach(btn);

        TextMeshProUGUI tmp = CreateText("Label", bg.transform, label, fontSize, FontStyles.Bold, textColor, TextAlignmentOptions.Center);
        StretchFull(tmp.rectTransform, 12f);
        return btn;
    }

    public static VerticalLayoutGroup AddVerticalLayout(GameObject target, float spacing, RectOffset padding, bool childControlWidth = true, bool childControlHeight = true)
    {
        VerticalLayoutGroup group = target.AddComponent<VerticalLayoutGroup>();
        group.spacing = spacing;
        group.padding = padding;
        group.childAlignment = TextAnchor.UpperLeft;
        group.childControlWidth = childControlWidth;
        group.childControlHeight = childControlHeight;
        group.childForceExpandWidth = true;
        group.childForceExpandHeight = false;
        return group;
    }
}

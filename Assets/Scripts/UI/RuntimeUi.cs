using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Small helpers for UI built at runtime (HUD, Battle Menu).
// Positions use the 1920 x 1080 reference resolution of the UI wireframe.
public static class RuntimeUi
{
    public static readonly Vector2 ReferenceResolution = new(1920f, 1080f);

    public static GameObject CreateCanvas(string name, Transform parent, int sortingOrder, bool receivesClicks)
    {
        GameObject root = new GameObject(name, typeof(RectTransform));
        root.transform.SetParent(parent, false);

        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = ReferenceResolution;
        scaler.matchWidthOrHeight = 0.5f;

        if (receivesClicks)
            root.AddComponent<GraphicRaycaster>();

        return root;
    }

    public static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    // Places a rect like the wireframe: anchored to a point of the parent
    // (e.g. top-center = (0.5, 1)), with the same pivot, offset in reference pixels.
    public static void Place(RectTransform rect, Vector2 anchor, Vector2 offset, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = offset;
        rect.sizeDelta = size;
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    public static Image CreateImage(string name, Transform parent, Color color, bool raycastTarget = false)
    {
        Image image = CreateRect(name, parent).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = raycastTarget;
        return image;
    }

    public static TextMeshProUGUI CreateText(string name, Transform parent, string text, float fontSize,
        Color color, FontStyles style = FontStyles.Normal, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        TextMeshProUGUI label = CreateRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.color = color;
        label.fontStyle = style;
        label.alignment = alignment;
        label.raycastTarget = false;
        return label;
    }

    public static Button CreateButton(string name, Transform parent, string text, float fontSize,
        Color background, Color textColor, UnityAction onClick)
    {
        Image image = CreateImage(name, parent, background, raycastTarget: true);
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);

        TextMeshProUGUI label = CreateText("Label", image.transform, text, fontSize, textColor, FontStyles.Bold);
        Stretch(label.rectTransform);
        return button;
    }
}

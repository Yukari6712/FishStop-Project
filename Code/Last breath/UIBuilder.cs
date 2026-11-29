using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class UIBuilder
{
    public static readonly Color Accent = new Color(0.75f, 0.12f, 0.12f, 1f);

    public static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    public static GameObject MakeCanvas(string name, int sortingOrder)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return go;
    }

    public static RectTransform Panel(Transform parent, string name, Color color)
    {
        var img = Image(parent, name, color);
        img.rectTransform.anchorMin = Vector2.zero;
        img.rectTransform.anchorMax = Vector2.one;
        img.rectTransform.offsetMin = img.rectTransform.offsetMax = Vector2.zero;
        return img.rectTransform;
    }

    public static RawImage Image(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<RawImage>();
        img.color = color;
        return img;
    }

    public static TMP_Text Text(Transform parent, string name, string text, float size, Color color, TMP_FontAsset font,
                                TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.raycastTarget = false;
        return t;
    }

    public static void Place(RectTransform rt, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    public static Button Button(Transform parent, string label, Vector2 position, Vector2 size, Action onClick,
                                TMP_FontAsset font, float fontSize = 38f)
    {
        var img = Image(parent, label + "Button", Color.white);
        Place(img.rectTransform, position, size);
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors;
        colors.normalColor = new Color(0.16f, 0.16f, 0.16f, 1f);
        colors.highlightedColor = new Color(0.40f, 0.08f, 0.08f, 1f);
        colors.pressedColor = new Color(0.55f, 0.05f, 0.05f, 1f);
        colors.selectedColor = colors.normalColor;
        colors.disabledColor = new Color(0.1f, 0.1f, 0.1f, 1f);
        btn.colors = colors;
        btn.onClick.AddListener(() => SfxBank.Play(SfxId.UiClick));
        if (onClick != null) btn.onClick.AddListener(() => onClick());

        var t = Text(img.rectTransform, "Label", label, fontSize, Color.white, font);
        t.rectTransform.anchorMin = Vector2.zero;
        t.rectTransform.anchorMax = Vector2.one;
        t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
        return btn;
    }

    public static Slider Slider(Transform parent, string name, Vector2 position, Vector2 size,
                                float min, float max, float value, Action<float> onChanged)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Place((RectTransform)go.transform, position, size);

        var bg = Image(go.transform, "Background", new Color(0.18f, 0.18f, 0.18f, 1f));
        bg.rectTransform.anchorMin = new Vector2(0f, 0.3f);
        bg.rectTransform.anchorMax = new Vector2(1f, 0.7f);
        bg.rectTransform.offsetMin = bg.rectTransform.offsetMax = Vector2.zero;

        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(go.transform, false);
        var faRect = (RectTransform)fillArea.transform;
        faRect.anchorMin = new Vector2(0f, 0.3f);
        faRect.anchorMax = new Vector2(1f, 0.7f);
        faRect.offsetMin = new Vector2(5f, 0f);
        faRect.offsetMax = new Vector2(-15f, 0f);

        var fill = Image(faRect, "Fill", Accent);
        fill.rectTransform.sizeDelta = new Vector2(10f, 0f);

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(go.transform, false);
        var haRect = (RectTransform)handleArea.transform;
        haRect.anchorMin = Vector2.zero;
        haRect.anchorMax = Vector2.one;
        haRect.offsetMin = new Vector2(10f, 0f);
        haRect.offsetMax = new Vector2(-10f, 0f);

        var handle = Image(haRect, "Handle", new Color(0.9f, 0.9f, 0.9f, 1f));
        handle.rectTransform.sizeDelta = new Vector2(24f, 0f);

        var slider = go.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
        slider.minValue = min;
        slider.maxValue = max;
        slider.wholeNumbers = false;
        slider.SetValueWithoutNotify(value);
        if (onChanged != null) slider.onValueChanged.AddListener(v => onChanged(v));
        return slider;
    }
}

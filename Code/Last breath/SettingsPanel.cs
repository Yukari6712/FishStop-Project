using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class SettingsPanel
{
    public static GameObject Create(Transform parent, TMP_FontAsset font, Action onBack)
    {
        var root = UIBuilder.Panel(parent, "SettingsPanel", new Color(0.03f, 0.03f, 0.03f, 0.95f));

        var title = UIBuilder.Text(root, "Title", "SETTINGS", 80f, new Color(0.85f, 0.85f, 0.85f, 1f), font);
        UIBuilder.Place(title.rectTransform, new Vector2(0f, 300f), new Vector2(1200f, 110f));

        AddRow(root, font, "Music (BG)", 130f, 0f, 1f, GameSettings.MusicVolume,
               v => GameSettings.MusicVolume = v, v => Mathf.RoundToInt(v * 100f) + "%");
        AddRow(root, font, "Effects (SFX)", 10f, 0f, 1f, GameSettings.SfxVolume,
               v => GameSettings.SfxVolume = v, v => Mathf.RoundToInt(v * 100f) + "%");
        AddRow(root, font, "Mouse Speed", -110f, GameSettings.MouseMin, GameSettings.MouseMax, GameSettings.MouseSensitivity,
               v => GameSettings.MouseSensitivity = v, v => "x" + v.ToString("0.0"));

        UIBuilder.Button(root, "BACK", new Vector2(0f, -280f), new Vector2(340f, 84f), onBack, font);

        root.gameObject.SetActive(false);
        return root.gameObject;
    }

    static void AddRow(RectTransform root, TMP_FontAsset font, string label, float y, float min, float max,
                       float value, Action<float> setter, Func<float, string> format)
    {
        var name = UIBuilder.Text(root, label + "Label", label, 38f, Color.white, font, TextAlignmentOptions.MidlineLeft);
        UIBuilder.Place(name.rectTransform, new Vector2(-420f, y), new Vector2(520f, 60f));

        var valueText = UIBuilder.Text(root, label + "Value", format(value), 38f, Color.white, font, TextAlignmentOptions.MidlineRight);
        UIBuilder.Place(valueText.rectTransform, new Vector2(560f, y), new Vector2(180f, 60f));

        UIBuilder.Slider(root, label + "Slider", new Vector2(90f, y), new Vector2(560f, 50f), min, max, value, v =>
        {
            setter(v);
            valueText.text = format(v);
        });
    }
}

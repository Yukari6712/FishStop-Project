using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class GameMessages
{
    public static event Action<string> OnMessage;
    public static void Show(string text) => OnMessage?.Invoke(text);
}

public class SurvivalHUD : MonoBehaviour
{
    [Header("References")]
    public SurvivalStats stats;
    public Interactor interactor;
    public CameraRig cameraRig;
    public Gun gun;

    [Header("Bars (Slider)")]
    public Slider staminaBar;

    [Header("Texts (TextMeshPro)")]
    public TMP_Text promptText;
    public TMP_Text messageText;
    public TMP_Text modeText;
    [Tooltip("แสดงวันที่และเวลาที่เหลือของช่วงนี้ เช่น DAY 3 / 7  NIGHT  02:15 (เว้นว่างได้)")]
    public TMP_Text clockText;
    [Tooltip("แสดงจำนวนกระสุนเป็นตัวเลข เช่น AMMO 4 (เว้นว่างได้)")]
    public TMP_Text ammoText;

    public float messageDuration = 2.5f;

    float messageTimer;
    bool hasPromptUi;

    void Start()
    {
        hasPromptUi = FindFirstObjectByType<InteractPrompt>() != null;
        if (hasPromptUi && promptText != null) promptText.text = "";
        foreach (var s in new[] { staminaBar })
        {
            if (s == null) continue;
            s.minValue = 0f;
            s.maxValue = 1f;
        }
        if (messageText != null) messageText.text = "";
    }

    void OnEnable()
    {
        GameMessages.OnMessage += ShowMessage;
    }

    void OnDisable()
    {
        GameMessages.OnMessage -= ShowMessage;
    }

    void Update()
    {
        if (stats != null)
        {
            if (staminaBar != null) staminaBar.value = stats.Stamina01;
        }

        if (promptText != null && interactor != null && !hasPromptUi)
            promptText.text = interactor.CurrentPrompt;

        if (modeText != null && cameraRig != null)
            modeText.text = cameraRig.Mode == ViewMode.BirdEye
                ? "Bird Eye  [V] First Person  [B] Backpack"
                : "First Person  [V] Bird Eye  [B] Backpack";

        if (ammoText != null)
        {
            if (gun == null) gun = FindFirstObjectByType<Gun>();
            if (gun != null) ammoText.text = $"AMMO {gun.Ammo}";
        }

        if (clockText != null)
        {
            var clock = GameClock.Instance;
            if (clock != null)
            {
                int sec = Mathf.CeilToInt(clock.PhaseRemaining);
                string phase = clock.IsNight ? "NIGHT" : "DAY";
                clockText.text = $"DAY {clock.Day} / {clock.TotalDays}   {phase}   {sec / 60:00}:{sec % 60:00}";
            }
        }

        if (messageTimer > 0f)
        {
            messageTimer -= Time.unscaledDeltaTime;
            if (messageTimer <= 0f && messageText != null) messageText.text = "";
        }
    }

    void ShowMessage(string text)
    {
        if (messageText == null) return;
        messageText.text = text;
        messageTimer = messageDuration;
    }
}

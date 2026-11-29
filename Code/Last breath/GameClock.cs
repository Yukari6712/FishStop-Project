using System;
using System.Globalization;
using UnityEngine;

[DefaultExecutionOrder(-50)]
public class GameClock : MonoBehaviour, ISaveable
{
    public static GameClock Instance { get; private set; }

    public static bool IsTimeUp { get; private set; }

    public static void BeginEnding()
    {
        IsTimeUp = true;
        Time.timeScale = 0f;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
        IsTimeUp = false;
    }

    [Header("Length (นาที ตามเวลาในเกม)")]
    [Min(0.1f)] public float dayMinutes = 5f;
    [Min(0.1f)] public float nightMinutes = 5f;
    [Min(1)] public int totalDays = 7;

    [Tooltip("ช่วงท้ายของแต่ละช่วงที่แสงค่อยๆ เปลี่ยน (วินาที)")]
    [Min(0f)] public float transitionSeconds = 20f;

    [Header("Time's up")]
    public string timeUpTitle = "THE END";

    public int Day { get; private set; } = 1;
    public int TotalDays => totalDays;
    public bool IsNight { get; private set; }

    public float PhaseElapsed { get; private set; }
    public float PhaseDuration => (IsNight ? nightMinutes : dayMinutes) * 60f;
    public float PhaseRemaining => Mathf.Max(0f, PhaseDuration - PhaseElapsed);

    public float Nightness { get; private set; }

    public event Action<bool> OnPhaseChanged;
    public event Action OnTimeUp;

    string saveKey;
    public string SaveKey => saveKey;

    void Awake()
    {
        Instance = this;
        IsTimeUp = false;
        Day = 1;
        IsNight = false;
        PhaseElapsed = 0f;
        UpdateNightness();

        saveKey = SaveManager.MakeKey(this);
        SaveManager.Register(this);
    }

    void OnDestroy()
    {
        SaveManager.Unregister(this);
        if (Instance == this) Instance = null;
        IsTimeUp = false;
    }

    void Update()
    {
        if (IsTimeUp) return;
        if (DeathScreen.IsShowing) return;

        PhaseElapsed += Time.deltaTime;

        if (PhaseElapsed >= PhaseDuration)
        {
            PhaseElapsed -= PhaseDuration;

            if (IsNight)
            {
                if (Day >= totalDays)
                {
                    TimeUp();
                    return;
                }
                Day++;
                IsNight = false;
            }
            else
            {
                IsNight = true;
            }
            OnPhaseChanged?.Invoke(IsNight);
        }

        UpdateNightness();
    }

    void UpdateNightness()
    {
        float duration = PhaseDuration;
        float t = Mathf.Min(transitionSeconds, duration * 0.5f);
        float remaining = duration - PhaseElapsed;

        float n = IsNight ? 1f : 0f;
        if (t > 0f && remaining < t)
        {
            float k = 1f - remaining / t;
            n = IsNight ? 1f - k : k;
        }
        Nightness = Mathf.SmoothStep(0f, 1f, n);
    }

    void TimeUp()
    {
        SaveManager.DeleteSave();
        IsTimeUp = true;
        Time.timeScale = 0f;
        OnTimeUp?.Invoke();

        var ending = EndingVideo.Instance;
        if (ending == null || !ending.Play(() => ShowGameOver(true)))
            ShowGameOver(false);
    }

    void ShowGameOver(bool instant)
    {
        var screen = DeathScreen.Instance;
        if (screen == null)
        {
            Debug.LogWarning("GameClock: ไม่พบ DeathScreen (ใส่สคริปต์ DeathScreen ที่ Player) จึงกลับเมนูหลักทันที", this);
            GameFlow.LoadMainMenu();
            return;
        }
        screen.ShowEnding(timeUpTitle, instant);
    }

    public string CaptureState()
    {
        return string.Format(CultureInfo.InvariantCulture, "{0},{1},{2}", Day, IsNight ? 1 : 0, PhaseElapsed);
    }

    public void RestoreState(string state)
    {
        var parts = state.Split(',');
        if (parts.Length < 3) return;

        if (int.TryParse(parts[0], out int day))
            Day = Mathf.Clamp(day, 1, totalDays);
        IsNight = parts[1] == "1";
        if (float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float elapsed))
            PhaseElapsed = Mathf.Clamp(elapsed, 0f, Mathf.Max(0f, PhaseDuration - 0.01f));

        UpdateNightness();
    }
}

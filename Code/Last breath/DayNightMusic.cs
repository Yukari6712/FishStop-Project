using UnityEngine;

public class DayNightMusic : MonoBehaviour
{
    public GameClock clock;

    [Header("Music (mp3)")]
    public AudioClip dayMusic;
    public AudioClip nightMusic;
    [Range(0f, 1f)] public float dayVolume = 1f;
    [Range(0f, 1f)] public float nightVolume = 1f;

    [Header("Fade")]
    [Tooltip("เวลาเฟดข้ามเพลงตอนเปลี่ยนช่วง (วินาที) 0 = ตัดทันที")]
    [Min(0f)] public float crossfadeSeconds = 3f;
    [Tooltip("เวลาเฟดเข้าตอนเริ่มฉาก/โหลดเซฟ (วินาที)")]
    [Min(0f)] public float startFadeSeconds = 1.5f;

    int applied = -1;

    void Start()
    {
        if (clock == null) clock = GameClock.Instance;
        if (clock == null) clock = FindFirstObjectByType<GameClock>();
        if (clock == null)
        {
            Debug.LogWarning("DayNightMusic: ไม่พบ GameClock", this);
            enabled = false;
        }
    }

    void Update()
    {
        if (GameClock.IsTimeUp) return;

        int phase = clock.IsNight ? 1 : 0;
        if (phase == applied) return;
        float fade = applied < 0 ? startFadeSeconds : crossfadeSeconds;
        applied = phase;

        if (phase == 1) AudioManager.PlayMusic(nightMusic, nightVolume, fade);
        else AudioManager.PlayMusic(dayMusic, dayVolume, fade);
    }
}

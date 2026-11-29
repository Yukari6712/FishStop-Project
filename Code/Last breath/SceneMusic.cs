using UnityEngine;

public class SceneMusic : MonoBehaviour
{
    public AudioClip music;
    [Range(0f, 1f)] public float clipVolume = 1f;
    [Tooltip("เฟดเข้า/เฟดข้ามเพลง (วินาที) 0 = ทันที")]
    [Min(0f)] public float fadeSeconds = 1f;

    void Start()
    {
        AudioManager.PlayMusic(music, clipVolume, fadeSeconds);
    }
}

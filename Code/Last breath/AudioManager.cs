using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    class Channel
    {
        public AudioSource src;
        public float clipVolume = 1f;
        public float level;
        public float target;
        public float rate = 1000f;
    }

    Channel[] channels;
    int active;
    AudioSource sfx;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        if (Instance != null) return;
        var go = new GameObject("AudioManager");
        DontDestroyOnLoad(go);
        go.AddComponent<AudioManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        channels = new Channel[2];
        for (int i = 0; i < 2; i++)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.ignoreListenerPause = true;
            channels[i] = new Channel { src = src };
        }

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.loop = false;
        sfx.playOnAwake = false;
        sfx.spatialBlend = 0f;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float master = GameSettings.MusicVolume;
        foreach (var ch in channels)
        {
            if (ch.src.clip == null) continue;
            ch.level = Mathf.MoveTowards(ch.level, ch.target, ch.rate * dt);
            ch.src.volume = master * ch.clipVolume * ch.level;
            if (ch.target <= 0f && ch.level <= 0f)
            {
                ch.src.Stop();
                ch.src.clip = null;
            }
        }
    }

    public static void PlayMusic(AudioClip clip, float clipVolume = 1f, float fadeSeconds = 0f)
    {
        if (Instance == null) return;
        Instance.SetMusic(clip, clipVolume, fadeSeconds);
    }

    public static void StopMusic(float fadeSeconds = 0f)
    {
        if (Instance == null) return;
        Instance.SetMusic(null, 1f, fadeSeconds);
    }

    public static void PlaySfx(AudioClip clip, float clipVolume = 1f)
    {
        if (clip == null || Instance == null) return;
        Instance.sfx.PlayOneShot(clip, GameSettings.SfxVolume * clipVolume);
    }

    void SetMusic(AudioClip clip, float clipVolume, float fadeSeconds)
    {
        float rate = fadeSeconds > 0f ? 1f / fadeSeconds : 1000f;

        var current = channels[active];
        if (clip != null && current.src.clip == clip && current.target > 0f)
        {
            current.clipVolume = clipVolume;
            return;
        }

        if (current.src.clip != null)
        {
            current.target = 0f;
            current.rate = rate;
        }

        if (clip == null) return;

        active = 1 - active;
        var next = channels[active];
        next.src.clip = clip;
        next.clipVolume = clipVolume;
        next.target = 1f;
        next.rate = rate;
        next.level = fadeSeconds > 0f ? 0f : 1f;
        next.src.volume = GameSettings.MusicVolume * clipVolume * next.level;
        next.src.Play();
    }
}

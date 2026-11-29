using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public class EndingVideo : MonoBehaviour
{
    public static EndingVideo Instance { get; private set; }

    [Header("Video")]
    public VideoClip clip;
    [Tooltip("ถ้าไม่ใช้ Clip: ใส่พาธหรือลิงก์ของไฟล์วิดีโอ เช่นไฟล์ใน StreamingAssets")]
    public string url = "";
    [Header("Good ending (กด E ที่ EndingTrigger)")]
    public VideoClip goodEndingClip;
    public string goodEndingUrl = "";

    [Header("Audio")]
    [Range(0f, 1f)] public float volume = 1f;
    [Tooltip("หยุดเพลง BG ระหว่างเล่นวิดีโอ")]
    public bool stopMusicDuringVideo = true;

    [Header("Skip")]
    public bool allowSkip = false;
    public KeyCode skipKey = KeyCode.Space;

    public bool IsPlaying { get; private set; }

    GameObject canvasGO;
    RawImage rawImage;
    VideoPlayer video;
    RenderTexture renderTexture;
    Action onFinished;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
    }

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        Cleanup();
        if (Instance == this) Instance = null;
    }

    public bool Play(Action finished) => Begin(clip, url, finished);

    public bool PlayGoodEnding(Action finished) => Begin(goodEndingClip, goodEndingUrl, finished);

    bool Begin(VideoClip videoClip, string videoUrl, Action finished)
    {
        if (IsPlaying) return true;
        if (videoClip == null && string.IsNullOrEmpty(videoUrl))
        {
            Debug.LogWarning("EndingVideo: ยังไม่ได้ใส่วิดีโอของฉากจบนี้ (ช่อง Clip หรือ Url) จึงข้ามวิดีโอ", this);
            return false;
        }
        if (stopMusicDuringVideo) AudioManager.StopMusic();

        IsPlaying = true;
        onFinished = finished;
        BuildCanvas();

        renderTexture = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32);
        renderTexture.Create();
        rawImage.texture = renderTexture;

        video = gameObject.AddComponent<VideoPlayer>();
        video.playOnAwake = false;
        video.isLooping = false;
        video.renderMode = VideoRenderMode.RenderTexture;
        video.targetTexture = renderTexture;
        video.aspectRatio = VideoAspectRatio.FitInside;
        video.audioOutputMode = VideoAudioOutputMode.Direct;

        if (videoClip != null)
        {
            video.source = VideoSource.VideoClip;
            video.clip = videoClip;
        }
        else
        {
            video.source = VideoSource.Url;
            video.url = videoUrl;
        }

        video.prepareCompleted += OnPrepared;
        video.loopPointReached += OnEnded;
        video.errorReceived += OnError;
        video.Prepare();
        return true;
    }

    void Update()
    {
        if (IsPlaying && allowSkip && Input.GetKeyDown(skipKey))
            Finish();
    }

    void OnPrepared(VideoPlayer source)
    {
        rawImage.gameObject.SetActive(true);
        for (ushort track = 0; track < source.audioTrackCount; track++)
            source.SetDirectAudioVolume(track, volume * GameSettings.SfxVolume);
        source.Play();
    }

    void OnEnded(VideoPlayer source)
    {
        Finish();
    }

    void OnError(VideoPlayer source, string message)
    {
        Debug.LogError("EndingVideo: เล่นวิดีโอไม่ได้: " + message, this);
        Finish();
    }

    void Finish()
    {
        if (!IsPlaying) return;
        IsPlaying = false;
        Cleanup();

        var callback = onFinished;
        onFinished = null;
        callback?.Invoke();
    }

    void Cleanup()
    {
        if (video != null)
        {
            video.prepareCompleted -= OnPrepared;
            video.loopPointReached -= OnEnded;
            video.errorReceived -= OnError;
            video.Stop();
            Destroy(video);
            video = null;
        }
        if (renderTexture != null)
        {
            renderTexture.Release();
            Destroy(renderTexture);
            renderTexture = null;
        }
        if (canvasGO != null)
        {
            Destroy(canvasGO);
            canvasGO = null;
        }
    }

    void BuildCanvas()
    {
        canvasGO = new GameObject("EndingCanvas", typeof(RectTransform), typeof(Canvas));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300;

        var bg = new GameObject("Black", typeof(RectTransform), typeof(RawImage));
        bg.transform.SetParent(canvasGO.transform, false);
        var bgRect = (RectTransform)bg.transform;
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = bgRect.offsetMax = Vector2.zero;
        bg.GetComponent<RawImage>().color = Color.black;

        var rawGO = new GameObject("Video", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        rawGO.transform.SetParent(canvasGO.transform, false);
        rawImage = rawGO.GetComponent<RawImage>();
        rawImage.raycastTarget = false;

        var fitter = rawGO.GetComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = 16f / 9f;

        rawGO.SetActive(false);
    }
}

using System;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public class HealthFace : MonoBehaviour
{
    [Serializable]
    public class FaceState
    {
        public string label;
        [Tooltip("1 รูป = รูปนิ่ง / หลายรูป = เล่นเป็นแอนิเมชันวนซ้ำ (แทน GIF)")]
        public Texture2D[] frames;
        [Tooltip("ความเร็วแอนิเมชัน (เฟรมต่อวินาที) ใช้เมื่อมีหลายรูป")]
        public float framesPerSecond = 8f;
    }

    public SurvivalStats stats;

    [Tooltip("รักษาสัดส่วนของรูป (ปรับความกว้างตามความสูงที่ตั้งไว้ใน Rect Transform) ต้องไม่ยืด Anchor แนวนอน")]
    public bool keepAspect = true;

    [Tooltip("เรียงจากสีหน้าตอนเลือดน้อยสุด (เหลือ 1 หน่วย) ไปถึงตอนเลือดเต็ม")]
    public FaceState[] states = new FaceState[0];

    RawImage image;
    AspectRatioFitter fitter;
    int current = -1;
    float frameTimer;

    void Reset()
    {
        states = new FaceState[5];
        for (int i = 0; i < states.Length; i++)
        {
            string note = i == 0 ? " (lowest)" : i == states.Length - 1 ? " (full)" : "";
            states[i] = new FaceState { label = "Health " + (i + 1) + note };
        }
    }

    void Awake()
    {
        image = GetComponent<RawImage>();
        image.raycastTarget = false;
        if (keepAspect)
        {
            fitter = gameObject.GetComponent<AspectRatioFitter>();
            if (fitter == null) fitter = gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
        }
    }

    void Start()
    {
        if (stats == null) stats = FindFirstObjectByType<SurvivalStats>();
        if (stats == null)
        {
            Debug.LogWarning("HealthFace: ไม่พบ SurvivalStats", this);
            enabled = false;
        }
    }

    void Update()
    {
        if (states == null || states.Length == 0)
        {
            image.enabled = false;
            return;
        }

        int index = ChooseState();
        if (index != current)
        {
            current = index;
            frameTimer = 0f;
        }

        var state = states[index];
        if (state == null || state.frames == null || state.frames.Length == 0)
        {
            image.enabled = false;
            return;
        }

        int frame = 0;
        if (state.frames.Length > 1 && state.framesPerSecond > 0f)
        {
            float loop = state.frames.Length / state.framesPerSecond;
            frameTimer = (frameTimer + Time.unscaledDeltaTime) % loop;
            frame = Mathf.Min(state.frames.Length - 1, Mathf.FloorToInt(frameTimer * state.framesPerSecond));
        }

        var tex = state.frames[frame];
        image.texture = tex;
        image.enabled = tex != null;
        if (fitter != null && tex != null && tex.height > 0)
            fitter.aspectRatio = (float)tex.width / tex.height;
    }

    int ChooseState()
    {
        int n = states.Length;
        int index = Mathf.CeilToInt(stats.Health01 * n) - 1;
        return Mathf.Clamp(index, 0, n - 1);
    }
}

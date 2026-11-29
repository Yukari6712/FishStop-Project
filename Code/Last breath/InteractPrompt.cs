using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InteractPrompt : MonoBehaviour
{
    public Interactor interactor;
    public CameraRig cameraRig;

    [Header("Look")]
    [Tooltip("ถ้าใช้ข้อความภาษาไทย ให้ใส่ TMP Font Asset ที่รองรับภาษาไทย")]
    public TMP_FontAsset font;
    public float fontSize = 30f;
    public Color textColor = Color.white;
    public Color backgroundColor = new Color(0f, 0f, 0f, 0.65f);

    [Header("Position (หน่วยตามจอ 1920x1080)")]
    [Tooltip("Bird Eye: เลื่อนจากตำแหน่งเมาส์")]
    public Vector2 mouseOffset = new Vector2(28f, -28f);
    [Tooltip("First Person: เลื่อนลงจากกลางจอ (ใต้เป้าเล็ง)")]
    public float crosshairOffsetY = -70f;

    GameObject canvasGO;
    RectTransform canvasRect;
    RectTransform box;
    TMP_Text label;

    void Start()
    {
        if (interactor == null) interactor = FindFirstObjectByType<Interactor>();
        if (cameraRig == null) cameraRig = FindFirstObjectByType<CameraRig>();
        if (interactor == null || cameraRig == null)
        {
            Debug.LogWarning("InteractPrompt: ไม่พบ Interactor หรือ CameraRig", this);
            enabled = false;
            return;
        }

        canvasGO = UIBuilder.MakeCanvas("InteractPromptCanvas", 45);
        var gr = canvasGO.GetComponent<GraphicRaycaster>();
        if (gr != null) gr.enabled = false;
        canvasRect = (RectTransform)canvasGO.transform;

        var bg = UIBuilder.Image(canvasRect, "PromptBox", backgroundColor);
        bg.raycastTarget = false;
        box = bg.rectTransform;
        box.anchorMin = box.anchorMax = new Vector2(0.5f, 0.5f);

        var layout = bg.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(18, 18, 8, 8);
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        var fitter = bg.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        label = UIBuilder.Text(box, "Text", "", fontSize, textColor, font);
#pragma warning disable CS0618
        label.enableWordWrapping = false;
#pragma warning restore CS0618

        canvasGO.SetActive(false);
    }

    void OnDestroy()
    {
        if (canvasGO != null) Destroy(canvasGO);
    }

    void LateUpdate()
    {
        string text = interactor.CurrentPrompt;
        bool show = !string.IsNullOrEmpty(text);
        if (canvasGO.activeSelf != show) canvasGO.SetActive(show);
        if (!show) return;

        if (label.text != text) label.text = text;

        if (cameraRig.Mode == ViewMode.FirstPerson)
        {
            box.pivot = new Vector2(0.5f, 1f);
            box.anchoredPosition = new Vector2(0f, crosshairOffsetY);
        }
        else
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, Input.mousePosition, null, out Vector2 local);
            box.pivot = new Vector2(0f, 1f);
            Vector2 pos = local + mouseOffset;

            Vector2 half = canvasRect.rect.size * 0.5f;
            Vector2 size = box.rect.size;
            pos.x = Mathf.Clamp(pos.x, -half.x, half.x - size.x);
            pos.y = Mathf.Clamp(pos.y, -half.y + size.y, half.y);
            box.anchoredPosition = pos;
        }
    }
}

using TMPro;
using UnityEngine;

public class PauseMenu : MonoBehaviour
{
    public static bool IsOpen { get; private set; }
    public static int ClosedFrame { get; private set; } = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        IsOpen = false;
        ClosedFrame = -1;
    }

    public KeyCode pauseKey = KeyCode.Escape;
    [Tooltip("ถ้าใช้ข้อความภาษาไทย ให้ใส่ TMP Font Asset ที่รองรับภาษาไทย")]
    public TMP_FontAsset font;

    [Header("Layout (หน่วยตามจอ 1920x1080)")]
    [Tooltip("ระยะห่างจากขอบจอของปุ่มฝั่งซ้ายและกล่องปุ่มควบคุมฝั่งขวา")]
    public float edgeMargin = 140f;
    public Vector2 buttonSize = new Vector2(400f, 84f);
    public float buttonSpacing = 110f;
    public Vector2 controlsPanelSize = new Vector2(720f, 640f);

    SurvivalStats stats;
    GameObject canvasGO;
    GameObject pausePanel;
    GameObject settingsPanel;
    TMP_Text keysText;
    TMP_Text actionsText;
    float timeScaleBefore = 1f;

    void Start()
    {
        stats = FindFirstObjectByType<SurvivalStats>();
        UIBuilder.EnsureEventSystem();

        canvasGO = UIBuilder.MakeCanvas("PauseCanvas", 250);
        var root = (RectTransform)canvasGO.transform;

        var rect = UIBuilder.Panel(root, "PausePanel", new Color(0f, 0f, 0f, 0.8f));
        pausePanel = rect.gameObject;

        BuildLeft(rect);
        BuildControls(rect);

        settingsPanel = SettingsPanel.Create(root, font, ShowPause);
        canvasGO.SetActive(false);
    }

    void BuildLeft(RectTransform parent)
    {
        var title = UIBuilder.Text(parent, "Title", "PAUSED", 100f, new Color(0.85f, 0.85f, 0.85f, 1f), font,
                                   TextAlignmentOptions.MidlineLeft);
        PlaceLeft(title.rectTransform, 250f, new Vector2(900f, 140f));

        float y = 70f;
        AddButton(parent, "RESUME", y, Close);
        y -= buttonSpacing;
        AddButton(parent, "SETTINGS", y, ShowSettings);
        y -= buttonSpacing;
        AddButton(parent, "MAIN MENU", y, GameFlow.LoadMainMenu);

        var hint = UIBuilder.Text(parent, "Hint", "Progress since your last save will be lost", 24f,
                                  new Color(1f, 1f, 1f, 0.5f), font, TextAlignmentOptions.MidlineLeft);
        PlaceLeft(hint.rectTransform, y - 90f, new Vector2(900f, 40f));
    }

    void AddButton(RectTransform parent, string label, float y, System.Action onClick)
    {
        var btn = UIBuilder.Button(parent, label, Vector2.zero, buttonSize, onClick, font);
        PlaceLeft((RectTransform)btn.transform, y, buttonSize);
    }

    void PlaceLeft(RectTransform rt, float y, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(edgeMargin, y);
        rt.sizeDelta = size;
    }

    void BuildControls(RectTransform parent)
    {
        var panel = UIBuilder.Image(parent, "ControlsPanel", new Color(1f, 1f, 1f, 0.06f));
        panel.raycastTarget = false;
        var pr = panel.rectTransform;
        pr.anchorMin = pr.anchorMax = new Vector2(1f, 0.5f);
        pr.pivot = new Vector2(1f, 0.5f);
        pr.anchoredPosition = new Vector2(-edgeMargin, 0f);
        pr.sizeDelta = controlsPanelSize;

        var head = UIBuilder.Text(pr, "Heading", "CONTROLS", 54f, new Color(0.85f, 0.85f, 0.85f, 1f), font);
        head.rectTransform.anchorMin = head.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        head.rectTransform.pivot = new Vector2(0.5f, 1f);
        head.rectTransform.anchoredPosition = new Vector2(0f, -28f);
        head.rectTransform.sizeDelta = new Vector2(controlsPanelSize.x - 40f, 80f);

        float colWidth = (controlsPanelSize.x - 100f) * 0.5f;
        keysText = MakeColumn(pr, "Keys", new Vector2(40f, -130f), colWidth, new Color(0.95f, 0.45f, 0.4f, 1f));
        actionsText = MakeColumn(pr, "Actions", new Vector2(60f + colWidth, -130f), colWidth, Color.white);
    }

    TMP_Text MakeColumn(RectTransform parent, string name, Vector2 pos, float width, Color color)
    {
        var t = UIBuilder.Text(parent, name, "", 32f, color, font, TextAlignmentOptions.TopLeft);
        t.lineSpacing = 18f;
#pragma warning disable CS0618
        t.enableWordWrapping = false;
#pragma warning restore CS0618
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(width, controlsPanelSize.y - 150f);
        return t;
    }

    void RefreshControls()
    {
        var interactor = FindFirstObjectByType<Interactor>();
        var camRig = FindFirstObjectByType<CameraRig>();
        var inv = FindFirstObjectByType<InventoryUI>();
        var gun = FindFirstObjectByType<Gun>();

        string interact = KeyNames.Pretty(interactor != null ? interactor.interactKey : KeyCode.E);
        string view = KeyNames.Pretty(camRig != null ? camRig.toggleKey : KeyCode.V);
        string bag = KeyNames.Pretty(inv != null ? inv.toggleKey : KeyCode.B);
        string fire = KeyNames.Pretty(gun != null ? gun.fireKey : KeyCode.Mouse0);

        string[,] rows =
        {
            { "W A S D", "Move" },
            { "Shift (hold)", "Sprint" },
            { "Mouse", "Look / Turn" },
            { fire, "Shoot" },
            { interact, "Interact (pick up / save)" },
            { bag, "Backpack" },
            { view, "Switch view" },
            { "Mouse Wheel", "Zoom (Bird Eye)" },
            { KeyNames.Pretty(pauseKey), "Pause / Close menu" },
        };

        var keys = new System.Text.StringBuilder();
        var acts = new System.Text.StringBuilder();
        for (int i = 0; i < rows.GetLength(0); i++)
        {
            if (i > 0) { keys.Append('\n'); acts.Append('\n'); }
            keys.Append(rows[i, 0]);
            acts.Append(rows[i, 1]);
        }
        keysText.text = keys.ToString();
        actionsText.text = acts.ToString();
    }

    void OnDestroy()
    {
        if (canvasGO != null) Destroy(canvasGO);
        IsOpen = false;
    }

    void Update()
    {
        if (!IsOpen)
        {
            if (!Input.GetKeyDown(pauseKey)) return;
            if (InventoryUI.IsOpen || Time.frameCount == InventoryUI.ClosedFrame) return;
            if (DeathScreen.IsShowing || GameClock.IsTimeUp) return;
            if (stats != null && stats.IsDead) return;
            Open();
        }
        else if (Input.GetKeyDown(pauseKey))
        {
            if (settingsPanel.activeSelf) ShowPause();
            else Close();
        }
    }

    void Open()
    {
        IsOpen = true;
        timeScaleBefore = Time.timeScale;
        Time.timeScale = 0f;
        RefreshControls();
        canvasGO.SetActive(true);
        ShowPause();
    }

    void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        ClosedFrame = Time.frameCount;
        Time.timeScale = timeScaleBefore;
        canvasGO.SetActive(false);
    }

    void ShowPause()
    {
        settingsPanel.SetActive(false);
        pausePanel.SetActive(true);
    }

    void ShowSettings()
    {
        pausePanel.SetActive(false);
        settingsPanel.SetActive(true);
    }
}

using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [Tooltip("ชื่อฉากเกม (ต้องอยู่ใน Build Settings)")]
    public string gameSceneName = "Game";
    public string gameTitle = "GAME TITLE";
    [Tooltip("ถ้าใช้ข้อความภาษาไทย ให้ใส่ TMP Font Asset ที่รองรับภาษาไทย")]
    public TMP_FontAsset font;

    [Header("Background / Music")]
    [Tooltip("รูปพื้นหลังเต็มจอ (Texture) เว้นว่าง = พื้นหลังโปร่งใส เห็นฉาก 3D ข้างหลัง")]
    public Texture2D backgroundImage;
    [Tooltip("เพลง BG ของเมนูหลัก (ไฟล์ mp3) ใส่ที่นี่หรือใช้ SceneMusic ก็ได้")]
    public AudioClip music;
    [Range(0f, 1f)] public float musicClipVolume = 1f;

    public enum MenuSide { Left, Center, Right }

    [Header("Layout (ตำแหน่งเมนู)")]
    [Tooltip("ฝั่งที่จัดวางชื่อเกมและปุ่ม: Left = ชิดซ้าย, Right = ชิดขวา, Center = กลางจอ")]
    public MenuSide side = MenuSide.Left;
    [Tooltip("ระยะห่างจากขอบจอ (ใช้เมื่อ Left/Right) หน่วยตามจอ 1920x1080")]
    public float edgeMargin = 140f;
    [Tooltip("ตำแหน่งชื่อเกมในแนวตั้ง (0 = กลางจอ, บวก = ขึ้นบน)")]
    public float titleY = 270f;
    [Tooltip("ตำแหน่งปุ่มแรกในแนวตั้ง (0 = กลางจอ, บวก = ขึ้นบน)")]
    public float firstButtonY = 90f;
    public float buttonSpacing = 110f;
    public Vector2 buttonSize = new Vector2(380f, 84f);
    public float titleFontSize = 110f;
    [Tooltip("เลื่อนทั้งชุด (ชื่อเกม+ปุ่ม) เพิ่มเติม เช่น x = 50 ขยับไปทางขวา")]
    public Vector2 offset = Vector2.zero;

    GameObject mainPanel;
    GameObject settingsPanel;

    void Awake()
    {
        GameFlow.GameScene = gameSceneName;
        GameFlow.MainMenuScene = gameObject.scene.name;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Start()
    {
        if (music != null) AudioManager.PlayMusic(music, musicClipVolume);

        UIBuilder.EnsureEventSystem();
        var canvasGO = UIBuilder.MakeCanvas("MainMenuCanvas", 10);
        var root = (RectTransform)canvasGO.transform;

        if (backgroundImage != null)
        {
            var bg = UIBuilder.Panel(root, "Background", Color.white);
            var raw = bg.GetComponent<RawImage>();
            raw.texture = backgroundImage;
            raw.raycastTarget = false;
        }

        var mainRect = UIBuilder.Panel(root, "MainPanel", new Color(0f, 0f, 0f, 0f));
        mainRect.GetComponent<RawImage>().raycastTarget = false;
        mainPanel = mainRect.gameObject;

        var align = side == MenuSide.Left ? TextAlignmentOptions.MidlineLeft
                  : side == MenuSide.Right ? TextAlignmentOptions.MidlineRight
                  : TextAlignmentOptions.Center;

        var title = UIBuilder.Text(mainRect, "Title", gameTitle, titleFontSize, new Color(0.75f, 0.05f, 0.05f, 1f), font, align);
        PlaceAt(title.rectTransform, titleY, new Vector2(1200f, titleFontSize * 1.4f));

        float y = firstButtonY;
        if (File.Exists(SaveManager.SavePath))
        {
            AddButton(mainRect, "CONTINUE", y, () => GameFlow.StartGame(true));
            y -= buttonSpacing;
        }
        AddButton(mainRect, "NEW GAME", y, () => GameFlow.StartGame(false));
        y -= buttonSpacing;
        AddButton(mainRect, "SETTINGS", y, ShowSettings);
        y -= buttonSpacing;
#if !UNITY_WEBGL
        AddButton(mainRect, "QUIT", y, Quit);
#endif

        settingsPanel = SettingsPanel.Create(root, font, ShowMain);
    }

    void AddButton(RectTransform parent, string label, float y, System.Action onClick)
    {
        var btn = UIBuilder.Button(parent, label, Vector2.zero, buttonSize, onClick, font);
        PlaceAt((RectTransform)btn.transform, y, buttonSize);
    }

    void PlaceAt(RectTransform rt, float y, Vector2 size)
    {
        float ax = side == MenuSide.Left ? 0f : side == MenuSide.Right ? 1f : 0.5f;
        rt.anchorMin = rt.anchorMax = new Vector2(ax, 0.5f);
        rt.pivot = new Vector2(ax, 0.5f);
        float x = side == MenuSide.Left ? edgeMargin : side == MenuSide.Right ? -edgeMargin : 0f;
        rt.anchoredPosition = new Vector2(x, y) + offset;
        rt.sizeDelta = size;
    }

    void ShowSettings()
    {
        mainPanel.SetActive(false);
        settingsPanel.SetActive(true);
    }

    void ShowMain()
    {
        settingsPanel.SetActive(false);
        mainPanel.SetActive(true);
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

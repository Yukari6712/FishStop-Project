using UnityEngine;
using UnityEngine.UI;

public class Crosshair : MonoBehaviour
{
    public CameraRig cameraRig;

    [Header("Look")]
    [Tooltip("รูปเป้าเล็งของตัวเอง (png พื้นหลังโปร่งใส) เว้นว่าง = ใช้กากบาทที่วาดให้")]
    public Texture2D customTexture;
    public Color color = new Color(1f, 1f, 1f, 0.85f);
    [Tooltip("ขนาดบนจอ 1920x1080 (พิกเซล)")]
    public float size = 32f;
    [Tooltip("เลื่อนจากกลางจอ (ปกติ 0,0)")]
    public Vector2 offset = Vector2.zero;

    GameObject canvasGO;
    RawImage image;
    Texture2D generated;

    void Start()
    {
        if (cameraRig == null) cameraRig = FindFirstObjectByType<CameraRig>();
        if (cameraRig == null)
        {
            Debug.LogWarning("Crosshair: ไม่พบ CameraRig", this);
            enabled = false;
            return;
        }

        canvasGO = UIBuilder.MakeCanvas("CrosshairCanvas", 40);
        var raycaster = canvasGO.GetComponent<GraphicRaycaster>();
        if (raycaster != null) raycaster.enabled = false;

        var img = UIBuilder.Image(canvasGO.transform, "Crosshair", Color.white);
        image = img;
        image.raycastTarget = false;
        image.color = color;
        image.texture = customTexture != null ? customTexture : (generated = BuildTexture());
        UIBuilder.Place(image.rectTransform, offset, new Vector2(size, size));

        canvasGO.SetActive(false);
    }

    void OnDestroy()
    {
        if (canvasGO != null) Destroy(canvasGO);
        if (generated != null) Destroy(generated);
    }

    void Update()
    {
        bool show = cameraRig.Mode == ViewMode.FirstPerson
                    && !InventoryUI.IsOpen && !PauseMenu.IsOpen
                    && !DeathScreen.IsShowing && !GameClock.IsTimeUp;
        if (canvasGO.activeSelf != show) canvasGO.SetActive(show);
    }

    static Texture2D BuildTexture()
    {
        const int n = 64;
        const int thickness = 4;
        const int gap = 10;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        int c = n / 2;
        var pixels = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                int dx = Mathf.Abs(x - c), dy = Mathf.Abs(y - c);
                bool arm = (dy < thickness / 2 && dx >= gap && dx < c - 4)
                        || (dx < thickness / 2 && dy >= gap && dy < c - 4);
                bool dot = dx < 2 && dy < 2;
                pixels[y * n + x] = (arm || dot) ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        return tex;
    }
}

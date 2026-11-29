using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InventoryUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }
    public static int ClosedFrame { get; private set; } = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        IsOpen = false;
        ClosedFrame = -1;
    }

    [Header("References (เว้นว่างได้ ถ้าสคริปต์อยู่บน Player)")]
    public Inventory inventory;
    public SurvivalStats stats;

    [Header("Input")]
    public KeyCode toggleKey = KeyCode.B;

    [Header("Look")]
    [Tooltip("ถ้าตั้งชื่อไอเท็มเป็นภาษาไทย ให้ใส่ TMP Font Asset ที่รองรับภาษาไทยที่นี่")]
    public TMP_FontAsset font;

    const int Columns = 4;
    const float SlotSize = 96f;
    const float SlotGap = 12f;
    const float Padding = 32f;
    const float PanelWidth = Padding * 2f + Columns * SlotSize + (Columns - 1) * SlotGap;
    const float TooltipWidth = 300f;

    GameObject canvasGO;
    RectTransform canvasRect;
    GameObject root;
    RectTransform panel;

    TMP_Text titleText, countLabel, hintText;
    RectTransform useButtonRect;
    RectTransform tooltipRect;
    TMP_Text tooltipText;

    readonly List<InventorySlotUI> slots = new List<InventorySlotUI>();

    int selected = -1;
    InventorySlotUI hovered;
    float timeScaleBeforeOpen = 1f;

    void Start()
    {
        if (inventory == null) inventory = GetComponent<Inventory>();
        if (stats == null) stats = GetComponent<SurvivalStats>();

        if (inventory == null)
        {
            Debug.LogError("InventoryUI: ไม่พบ Inventory (ติดสคริปต์ Inventory ที่ Player ด้วย)", this);
            enabled = false;
            return;
        }
        if (stats == null)
            Debug.LogWarning("InventoryUI: ไม่พบ SurvivalStats จึงใช้ไอเท็มไม่ได้", this);

        EnsureEventSystem();
        BuildUI();
        inventory.OnChanged += Refresh;
        Refresh();
        root.SetActive(false);
    }

    void OnDestroy()
    {
        if (inventory != null) inventory.OnChanged -= Refresh;
        if (canvasGO != null) Destroy(canvasGO);
        if (IsOpen) Time.timeScale = timeScaleBeforeOpen;
        IsOpen = false;
    }

    void Update()
    {
        if ((stats != null && stats.IsDead) || GameClock.IsTimeUp)
        {
            if (IsOpen) Close();
            return;
        }

        if (!IsOpen)
        {
            if (Input.GetKeyDown(toggleKey) && !PauseMenu.IsOpen) Open();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(toggleKey))
        {
            Close();
            return;
        }

        PositionTooltip();
    }

    void Open()
    {
        IsOpen = true;
        timeScaleBeforeOpen = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        hovered = null;
        selected = -1;
        Refresh();
        root.SetActive(true);
        SfxBank.Play(SfxId.InventoryOpen);
    }

    void Close()
    {
        IsOpen = false;
        Time.timeScale = timeScaleBeforeOpen;
        ClosedFrame = Time.frameCount;
        hovered = null;
        selected = -1;
        ApplySelectionVisuals();
        HideTooltip();
        root.SetActive(false);
        SfxBank.Play(SfxId.InventoryClose);
    }

    static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    void BuildUI()
    {
        canvasGO = new GameObject("InventoryCanvas", typeof(RectTransform), typeof(Canvas),
                                  typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasRect = (RectTransform)canvasGO.transform;

        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var dim = MakeImage("Root", canvasRect, new Color(0f, 0f, 0f, 0.5f));
        root = dim.gameObject;
        Stretch(dim.rectTransform);

        var panelImg = MakeImage("Panel", dim.rectTransform, new Color(0.08f, 0.09f, 0.11f, 0.96f));
        panel = panelImg.rectTransform;
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
        panel.anchoredPosition = Vector2.zero;

        var dimText = new Color(1f, 1f, 1f, 0.75f);
        var faintText = new Color(1f, 1f, 1f, 0.5f);
        titleText = MakeText("Title", panel, "BACKPACK", 30f, TextAlignmentOptions.Left, Color.white);
        countLabel = MakeText("CountLabel", panel, "ITEMS", 20f, TextAlignmentOptions.Left, dimText);
        hintText = MakeText("Hint", panel, "[B] / [Esc] Close   |   Click food to use",
                            16f, TextAlignmentOptions.Left, faintText);

        for (int i = 0; i < inventory.SlotCount; i++)
            slots.Add(MakeSlot("Slot" + i, i));

        var useImg = MakeImage("UseButton", panel, new Color(0.20f, 0.70f, 0.35f, 1f));
        useButtonRect = useImg.rectTransform;
        var btn = useImg.gameObject.AddComponent<Button>();
        btn.targetGraphic = useImg;
        btn.onClick.AddListener(UseSelected);
        var useLabel = MakeText("Label", useButtonRect, "USE", 18f, TextAlignmentOptions.Center, Color.white);
        Stretch(useLabel.rectTransform);
        useImg.gameObject.SetActive(false);

        var tipImg = MakeImage("Tooltip", dim.rectTransform, new Color(0.03f, 0.03f, 0.04f, 0.98f));
        tipImg.raycastTarget = false;
        tooltipRect = tipImg.rectTransform;
        tooltipRect.anchorMin = tooltipRect.anchorMax = new Vector2(0.5f, 0.5f);
        tooltipRect.pivot = new Vector2(0f, 1f);
        tooltipRect.sizeDelta = new Vector2(TooltipWidth, 10f);

        var vlg = tipImg.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(12, 12, 10, 10);
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var fitter = tipImg.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        tooltipText = MakeText("Text", tooltipRect, "", 18f, TextAlignmentOptions.TopLeft, Color.white);
#pragma warning disable CS0618
        tooltipText.enableWordWrapping = true;
#pragma warning restore CS0618
        tooltipRect.gameObject.SetActive(false);

        LayoutPanel();
    }

    InventorySlotUI MakeSlot(string slotName, int index)
    {
        var bg = MakeImage(slotName, panel, new Color(1f, 1f, 1f, 0.10f));

        var iconImg = MakeImage("Icon", bg.rectTransform, Color.white);
        iconImg.raycastTarget = false;
        var iconFit = iconImg.gameObject.AddComponent<AspectRatioFitter>();
        iconFit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        iconFit.aspectRatio = 1f;

        var label = MakeText("Label", bg.rectTransform, "", 14f, TextAlignmentOptions.Center, Color.white);
        Stretch(label.rectTransform, 4f);
        label.gameObject.SetActive(false);

        var slot = bg.gameObject.AddComponent<InventorySlotUI>();
        slot.Init(bg, iconImg, label, index, OnSlotClicked, OnSlotEnter, OnSlotExit);
        return slot;
    }

    void Refresh()
    {
        if (panel == null) return;

        for (int i = 0; i < slots.Count; i++)
            slots[i].SetItem(inventory.GetSlot(i));

        if (selected >= 0 && inventory.GetSlot(selected) == null)
            selected = -1;
        ApplySelectionVisuals();

        countLabel.text = $"ITEMS   {inventory.ItemCount} / {inventory.SlotCount}";
        UpdateTooltip();
    }

    void LayoutPanel()
    {
        float inner = PanelWidth - 2f * Padding;
        float step = SlotSize + SlotGap;
        float y = Padding;

        Place(titleText.rectTransform, Padding, y, inner, 40f);
        y += 52f;

        Place(countLabel.rectTransform, Padding, y, inner, 28f);
        y += 36f;
        for (int i = 0; i < slots.Count; i++)
            Place(slots[i].Rect, Padding + (i % Columns) * step, y + (i / Columns) * step, SlotSize, SlotSize);
        int rows = Mathf.CeilToInt(slots.Count / (float)Columns);
        y += rows * step - SlotGap + 24f;

        Place(hintText.rectTransform, Padding, y, inner, 24f);
        y += 24f;

        panel.sizeDelta = new Vector2(PanelWidth, y + Padding);
    }

    void OnSlotClicked(InventorySlotUI slot)
    {
        if (slot.Item == null)
            selected = -1;
        else if (slot.Item.IsFood)
            selected = (selected == slot.Index) ? -1 : slot.Index;
        else
            return;

        ApplySelectionVisuals();
    }

    void ApplySelectionVisuals()
    {
        for (int i = 0; i < slots.Count; i++)
            slots[i].SetSelected(i == selected);

        if (useButtonRect == null) return;

        if (selected >= 0 && selected < slots.Count)
        {
            useButtonRect.SetParent(slots[selected].transform, false);
            useButtonRect.anchorMin = new Vector2(0f, 0f);
            useButtonRect.anchorMax = new Vector2(1f, 0f);
            useButtonRect.pivot = new Vector2(0.5f, 0.5f);
            useButtonRect.offsetMin = new Vector2(6f, 6f);
            useButtonRect.offsetMax = new Vector2(-6f, 36f);
            useButtonRect.SetAsLastSibling();
            useButtonRect.gameObject.SetActive(true);
        }
        else
        {
            useButtonRect.SetParent(panel, false);
            useButtonRect.gameObject.SetActive(false);
        }
    }

    void UseSelected()
    {
        if (selected < 0) return;
        inventory.UseItem(selected, stats);
    }

    void OnSlotEnter(InventorySlotUI slot)
    {
        hovered = slot;
        UpdateTooltip();
    }

    void OnSlotExit(InventorySlotUI slot)
    {
        if (hovered == slot) hovered = null;
        UpdateTooltip();
    }

    void UpdateTooltip()
    {
        if (hovered != null && hovered.Item != null && hovered.Item.IsFood)
        {
            tooltipText.text = hovered.Item.BuildTooltip();
            tooltipRect.gameObject.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(tooltipRect);
            PositionTooltip();
        }
        else
        {
            HideTooltip();
        }
    }

    void HideTooltip()
    {
        if (tooltipRect != null) tooltipRect.gameObject.SetActive(false);
    }

    void PositionTooltip()
    {
        if (tooltipRect == null || !tooltipRect.gameObject.activeSelf) return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, Input.mousePosition, null, out Vector2 local);
        Vector2 size = tooltipRect.rect.size;
        Vector2 half = canvasRect.rect.size * 0.5f;

        float x = local.x + 20f;
        float y = local.y - 20f;
        if (x + size.x > half.x) x = local.x - 20f - size.x;
        if (y - size.y < -half.y) y = -half.y + size.y;

        tooltipRect.anchoredPosition = new Vector2(x, y);
    }

    static RectTransform MakeRect(string objName, Transform parent)
    {
        var go = new GameObject(objName, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    static RawImage MakeImage(string objName, Transform parent, Color color)
    {
        var rt = MakeRect(objName, parent);
        var img = rt.gameObject.AddComponent<RawImage>();
        img.color = color;
        return img;
    }

    TMP_Text MakeText(string objName, Transform parent, string text, float size,
                      TextAlignmentOptions align, Color color)
    {
        var rt = MakeRect(objName, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.raycastTarget = false;
        return t;
    }

    static void Stretch(RectTransform rt, float inset = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }

    static void Place(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
    }
}

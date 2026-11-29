using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InventorySlotUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    static readonly Color NormalColor = new Color(1f, 1f, 1f, 0.10f);
    static readonly Color HoverColor = new Color(1f, 1f, 1f, 0.22f);
    static readonly Color SelectedColor = new Color(0.35f, 0.80f, 0.45f, 0.55f);

    public int Index { get; private set; }
    public ItemData Item { get; private set; }
    public RectTransform Rect => (RectTransform)transform;

    RawImage background;
    RawImage icon;
    TMP_Text fallbackLabel;
    Action<InventorySlotUI> onClick, onEnter, onExit;
    bool hovered, selected;

    public void Init(RawImage bg, RawImage iconImage, TMP_Text label, int index,
                     Action<InventorySlotUI> click, Action<InventorySlotUI> enter, Action<InventorySlotUI> exit)
    {
        background = bg;
        icon = iconImage;
        fallbackLabel = label;
        Index = index;
        onClick = click;
        onEnter = enter;
        onExit = exit;
        SetItem(null);
    }

    public void SetItem(ItemData item)
    {
        Item = item;
        bool has = item != null;
        bool hasIcon = has && item.icon != null;

        icon.texture = hasIcon ? item.icon : null;
        if (hasIcon && icon.TryGetComponent(out AspectRatioFitter fit) && item.icon.height > 0)
            fit.aspectRatio = (float)item.icon.width / item.icon.height;
        icon.enabled = hasIcon;

        fallbackLabel.gameObject.SetActive(has && !hasIcon);
        if (has && !hasIcon) fallbackLabel.text = item.itemName;

        UpdateColor();
    }

    public void SetSelected(bool value)
    {
        selected = value;
        UpdateColor();
    }

    void UpdateColor()
    {
        if (background == null) return;
        background.color = selected ? SelectedColor
                         : (hovered && Item != null) ? HoverColor
                         : NormalColor;
    }

    void OnDisable()
    {
        hovered = false;
        UpdateColor();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
        UpdateColor();
        onEnter?.Invoke(this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        UpdateColor();
        onExit?.Invoke(this);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            SfxBank.Play(SfxId.UiClick);
            onClick?.Invoke(this);
        }
    }
}

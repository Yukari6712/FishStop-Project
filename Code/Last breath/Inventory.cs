using System;
using System.Collections.Generic;
using UnityEngine;

public class Inventory : MonoBehaviour
{
    [Min(1)] public int capacity = 8;

    public event Action OnChanged;

    ItemData[] slots;

    public int SlotCount => slots != null ? slots.Length : capacity;
    public bool IsFull => ItemCount >= SlotCount;

    public int ItemCount
    {
        get
        {
            int n = 0;
            if (slots != null)
                foreach (var s in slots)
                    if (s != null) n++;
            return n;
        }
    }

    void Awake()
    {
        slots = new ItemData[Mathf.Max(1, capacity)];
    }

    public ItemData GetSlot(int index)
    {
        if (slots == null || index < 0 || index >= slots.Length) return null;
        return slots[index];
    }

    public bool TryAdd(ItemData item)
    {
        if (item == null) return false;

        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] != null) continue;
            slots[i] = item;
            OnChanged?.Invoke();
            return true;
        }
        return false;
    }

    public bool UseItem(int index, SurvivalStats stats)
    {
        var item = GetSlot(index);
        if (item == null || stats == null || !item.IsFood) return false;

        int healthBefore = stats.Health;
        stats.Restore(item.healthRestore, item.staminaRestore);
        SfxBank.Play(SfxId.ItemUse);
        if (stats.Health > healthBefore) SfxBank.Play(SfxId.Heal);
        slots[index] = null;
        GameMessages.Show($"Used {item.itemName}");
        OnChanged?.Invoke();
        return true;
    }

    public void RestoreState(IList<ItemData> items)
    {
        Array.Clear(slots, 0, slots.Length);
        for (int i = 0; i < slots.Length && i < items.Count; i++)
            slots[i] = items[i];

        OnChanged?.Invoke();
    }
}

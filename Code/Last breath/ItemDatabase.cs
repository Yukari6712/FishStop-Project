using System.Collections.Generic;
using UnityEngine;

public static class ItemDatabase
{
    static Dictionary<string, ItemData> map;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        map = null;
    }

    static void Build()
    {
        map = new Dictionary<string, ItemData>();
        foreach (var item in Resources.LoadAll<ItemData>(""))
        {
            if (map.ContainsKey(item.name))
                Debug.LogWarning($"ItemDatabase: มีไอเท็มชื่อไฟล์ซ้ำ '{item.name}' ใน Resources (ใช้ตัวแรก)", item);
            else
                map[item.name] = item;
        }
    }

    public static ItemData Find(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (map == null) Build();

        if (map.TryGetValue(id, out var item)) return item;

        Debug.LogWarning($"ItemDatabase: ไม่พบไอเท็ม '{id}' ใน Resources จึงไม่ถูกกู้คืนจากเซฟ");
        return null;
    }

    public static bool IsRegistered(ItemData item)
    {
        if (item == null) return false;
        if (map == null) Build();
        return map.TryGetValue(item.name, out var found) && found == item;
    }
}

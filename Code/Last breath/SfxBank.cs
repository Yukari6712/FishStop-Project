using System;
using UnityEngine;

[CreateAssetMenu(fileName = "SfxBank", menuName = "Game/Sfx Bank")]
public class SfxBank : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
    }

    [Header("UI")]
    public Entry uiClick = new Entry();
    public Entry inventoryOpen = new Entry();
    public Entry inventoryClose = new Entry();
    [Tooltip("กดปุ่ม Use ใช้ไอเท็ม")]
    public Entry itemUse = new Entry();

    [Header("Player")]
    [Tooltip("โดนโจมตี")]
    public Entry hurt = new Entry();
    [Tooltip("เลือดเพิ่มจากการใช้ไอเท็ม")]
    public Entry heal = new Entry();

    [Header("Gun")]
    public Entry gunFire = new Entry();
    public Entry gunEmpty = new Entry();

    static SfxBank instance;
    static bool searched;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
        searched = false;
    }

    static SfxBank Get()
    {
        if (!searched)
        {
            searched = true;
            instance = Resources.Load<SfxBank>("SfxBank");
            if (instance == null)
                Debug.LogWarning("SfxBank: ไม่พบไฟล์ 'SfxBank' ในโฟลเดอร์ Resources จึงไม่มีเสียงเอฟเฟกต์ (Create > Game > Sfx Bank)");
        }
        return instance;
    }

    public static void Play(SfxId id)
    {
        var bank = Get();
        if (bank == null) return;

        Entry e;
        switch (id)
        {
            case SfxId.UiClick: e = bank.uiClick; break;
            case SfxId.InventoryOpen: e = bank.inventoryOpen; break;
            case SfxId.InventoryClose: e = bank.inventoryClose; break;
            case SfxId.ItemUse: e = bank.itemUse; break;
            case SfxId.Hurt: e = bank.hurt; break;
            case SfxId.Heal: e = bank.heal; break;
            case SfxId.GunFire: e = bank.gunFire; break;
            case SfxId.GunEmpty: e = bank.gunEmpty; break;
            default: return;
        }
        if (e != null && e.clip != null) AudioManager.PlaySfx(e.clip, e.volume);
    }
}

public enum SfxId
{
    UiClick, InventoryOpen, InventoryClose, ItemUse, Hurt, Heal, GunFire, GunEmpty
}

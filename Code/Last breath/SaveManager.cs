using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    const string FileName = "savegame.json";
    public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

    [Header("References (เว้นว่างได้ จะหาให้เอง)")]
    public Transform player;
    public SurvivalStats stats;
    public Inventory inventory;
    public Gun gun;

    [Header("Options")]
    [Tooltip("เริ่มเกมแล้วโหลดเซฟล่าสุดทันที (เหมือนกด Continue) ปิดไว้ถ้าอยากเริ่มเกมใหม่ตอนเทสต์")]
    public bool loadOnStart = true;

    static readonly List<ISaveable> saveables = new List<ISaveable>();
    static readonly HashSet<string> collected = new HashSet<string>();
    static bool pendingLoad;
    static bool checkpointThisRun;

    SaveData loaded;

    public static bool HasCheckpoint => checkpointThisRun && File.Exists(SavePath);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
        saveables.Clear();
        collected.Clear();
        pendingLoad = false;
        checkpointThisRun = false;
    }

    public static void Register(ISaveable s)
    {
        if (!saveables.Contains(s)) saveables.Add(s);
    }

    public static void Unregister(ISaveable s) => saveables.Remove(s);

    public static string MakeKey(Component c)
    {
        Vector3 p = c.transform.position;
        return string.Format(CultureInfo.InvariantCulture, "{0}/{1}/{2}@{3:0.##},{4:0.##},{5:0.##}",
                             c.gameObject.scene.name, c.GetType().Name, c.name, p.x, p.y, p.z);
    }

    public static bool IsCollected(string key) => collected.Contains(key);
    public static void MarkCollected(string key) => collected.Add(key);

    public static void ReloadScene()
    {
        int index = SceneManager.GetActiveScene().buildIndex;
        if (index < 0)
        {
            Debug.LogError("SaveManager: ฉากนี้ยังไม่อยู่ใน Build Settings (File > Build Settings > Add Open Scenes)");
            return;
        }

        pendingLoad = HasCheckpoint;
        Time.timeScale = 1f;
        SceneManager.LoadScene(index);
    }

    public static void RequestLoad()
    {
        pendingLoad = File.Exists(SavePath);
    }

    public static void DeleteSave()
    {
        try
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
        }
        catch (Exception e)
        {
            Debug.LogError("SaveManager: ลบไฟล์เซฟไม่สำเร็จ: " + e.Message);
        }
        checkpointThisRun = false;
        pendingLoad = false;
    }

    [ContextMenu("Delete Save File")]
    void DeleteSaveFromMenu()
    {
        DeleteSave();
        Debug.Log("ลบไฟล์เซฟแล้ว: " + SavePath);
    }

    void Awake()
    {
        Instance = this;
        collected.Clear();

        bool wantLoad = pendingLoad || loadOnStart;
        pendingLoad = false;
        if (!wantLoad) return;

        loaded = ReadFile();
        if (loaded == null) return;

        if (loaded.scene != SceneManager.GetActiveScene().name)
        {
            Debug.LogWarning($"SaveManager: เซฟนี้เป็นของฉาก '{loaded.scene}' ไม่ตรงกับฉากปัจจุบัน จึงไม่โหลด");
            loaded = null;
            return;
        }

        foreach (var id in loaded.collected) collected.Add(id);
    }

    void Start()
    {
        ResolveReferences();
        if (loaded == null) return;

        Apply(loaded);
        loaded = null;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void ResolveReferences()
    {
        if (player == null)
        {
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) player = pc.transform;
        }
        if (player == null)
        {
            Debug.LogError("SaveManager: ไม่พบ Player (ลากใส่ช่อง Player)", this);
            return;
        }
        if (stats == null) stats = player.GetComponent<SurvivalStats>();
        if (inventory == null) inventory = player.GetComponent<Inventory>();
        if (gun == null) gun = player.GetComponent<Gun>();
    }

    public bool Save()
    {
        if (player == null) ResolveReferences();
        if (player == null) return false;
        if (stats != null && stats.IsDead) return false;

        var data = new SaveData
        {
            scene = SceneManager.GetActiveScene().name,
            playerPosition = player.position,
            playerYaw = player.eulerAngles.y,
            health = stats != null ? stats.Health : 0,
            ammo = gun != null ? gun.Ammo : 0,
        };

        if (inventory != null)
        {
            data.items = new string[inventory.SlotCount];
            for (int i = 0; i < data.items.Length; i++)
                data.items[i] = ItemId(inventory.GetSlot(i));
        }

        data.collected.AddRange(collected);
        foreach (var s in saveables)
            data.objects.Add(new ObjectState { id = s.SaveKey, state = s.CaptureState() });

        try
        {
            WriteFile(data);
        }
        catch (Exception e)
        {
            Debug.LogError("SaveManager: เซฟไม่สำเร็จ: " + e);
            return false;
        }

        checkpointThisRun = true;
        return true;
    }

    static string ItemId(ItemData item)
    {
        if (item == null) return "";
        if (!ItemDatabase.IsRegistered(item))
            Debug.LogWarning($"SaveManager: ไอเท็ม '{item.name}' ไม่ได้อยู่ในโฟลเดอร์ Resources จึงจะหายไปตอนโหลดเซฟ " +
                             "(ย้าย asset ไปไว้ที่ Assets/Resources/Items)", item);
        return item.name;
    }

    static void WriteFile(SaveData data)
    {
        string json = JsonUtility.ToJson(data, true);
        string tmp = SavePath + ".tmp";
        File.WriteAllText(tmp, json);
        if (File.Exists(SavePath)) File.Delete(SavePath);
        File.Move(tmp, SavePath);
    }

    static SaveData ReadFile()
    {
        try
        {
            if (!File.Exists(SavePath)) return null;
            var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
            if (data == null || data.version != SaveData.CurrentVersion)
            {
                Debug.LogWarning("SaveManager: ไฟล์เซฟเวอร์ชันไม่ตรง จึงไม่โหลด");
                return null;
            }
            return data;
        }
        catch (Exception e)
        {
            Debug.LogError("SaveManager: อ่านไฟล์เซฟไม่ได้: " + e.Message);
            return null;
        }
    }

    void Apply(SaveData d)
    {
        if (player != null)
        {
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.SetPositionAndRotation(d.playerPosition, Quaternion.Euler(0f, d.playerYaw, 0f));
            if (cc != null) cc.enabled = true;
        }

        if (stats != null) stats.LoadState(d.health);
        if (gun != null) gun.SetAmmo(d.ammo);

        if (inventory != null)
        {
            var items = new List<ItemData>();
            if (d.items != null)
                foreach (var id in d.items) items.Add(ItemDatabase.Find(id));
            inventory.RestoreState(items);
        }

        var states = new Dictionary<string, string>();
        foreach (var o in d.objects) states[o.id] = o.state;

        foreach (var s in new List<ISaveable>(saveables))
            if (states.TryGetValue(s.SaveKey, out var state))
                s.RestoreState(state);

        checkpointThisRun = true;
    }
}

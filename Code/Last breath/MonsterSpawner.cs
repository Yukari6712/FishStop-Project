using System.Collections.Generic;
using UnityEngine;

public class MonsterSpawner : MonoBehaviour
{
    [Header("References (เว้นว่างได้ จะหาให้เอง)")]
    public Transform player;
    public GameClock clock;

    [Header("Monster")]
    public Monster monsterPrefab;

    [Header("Limits")]
    [Min(0)] public int maxAlive = 4;
    [Tooltip("ห่างกันกี่วินาทีต่อการพยายามเกิด 1 ครั้ง")]
    public float spawnInterval = 4f;
    [Tooltip("หาจุดเกิดที่ว่างไม่เจอ จะสุ่มใหม่ได้กี่ครั้งต่อรอบ")]
    [Min(1)] public int attemptsPerSpawn = 12;

    [Header("Distance from player (เมตร)")]
    public float minSpawnDistance = 10f;
    public float maxSpawnDistance = 18f;
    [Tooltip("ผู้เล่นอยู่ห่างเกินระยะนี้ ม่อนจะหายไป")]
    public float despawnDistance = 30f;

    [Header("Spawn space check (ไม่เกิดทับ hit box อื่น)")]
    [Tooltip("เลเยอร์ที่นับว่ากีดขวางจุดเกิด (ค่าเริ่มต้น = ทุกเลเยอร์ รวม Trigger ด้วย)")]
    public LayerMask blockingLayers = ~0;
    [Tooltip("เลเยอร์ที่นับเป็นพื้น")]
    public LayerMask groundLayers = ~0;
    [Tooltip("ขนาดตัวม่อนที่ใช้เช็คที่ว่าง ควรใหญ่เท่าหรือมากกว่า Collider ของม่อน")]
    public float clearRadius = 0.6f;
    public float clearHeight = 2f;
    [Tooltip("ยกตำแหน่งเกิดขึ้นจากพื้น (ถ้าจุดหมุนของโมเดลอยู่กลางตัว)")]
    public float spawnYOffset = 0f;

    const float RayStartUp = 1.5f;
    const float RayDepth = 8f;

    readonly List<Monster> alive = new List<Monster>();
    readonly Collider[] overlapBuffer = new Collider[32];
    float timer;
    bool wasNight;

    void Start()
    {
        if (player == null)
        {
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) player = pc.transform;
        }
        if (clock == null) clock = GameClock.Instance;
        if (clock == null) clock = FindFirstObjectByType<GameClock>();

        if (player == null || clock == null || monsterPrefab == null)
        {
            Debug.LogWarning("MonsterSpawner: ต้องมี Player, GameClock และ Monster Prefab (ลากใส่ช่อง Monster Prefab)", this);
            enabled = false;
        }
    }

    void Update()
    {
        alive.RemoveAll(m => m == null);

        for (int i = alive.Count - 1; i >= 0; i--)
        {
            Vector3 d = alive[i].transform.position - player.position;
            d.y = 0f;
            if (d.magnitude > despawnDistance)
            {
                Destroy(alive[i].gameObject);
                alive.RemoveAt(i);
            }
        }

        bool isNight = clock.IsNight;
        if (wasNight && !isNight) VanishAll();
        wasNight = isNight;

        if (!isNight || GameClock.IsTimeUp || DeathScreen.IsShowing) return;
        if (alive.Count >= maxAlive) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = spawnInterval;
        TrySpawn();
    }

    bool TrySpawn()
    {
        for (int i = 0; i < attemptsPerSpawn; i++)
        {
            float angle = Random.value * Mathf.PI * 2f;
            float dist = Random.Range(minSpawnDistance, maxSpawnDistance);
            Vector3 flat = player.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * dist;

            Vector3 origin = new Vector3(flat.x, player.position.y + RayStartUp, flat.z);
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, RayStartUp + RayDepth,
                                 groundLayers, QueryTriggerInteraction.Ignore))
                continue;

            if (!HasRoom(hit.point)) continue;

            Quaternion rot = Quaternion.Euler(0f, Random.value * 360f, 0f);
            Monster m = Instantiate(monsterPrefab, hit.point + Vector3.up * spawnYOffset, rot);
            m.groundOffset = spawnYOffset;
            m.Init(player);
            alive.Add(m);
            return true;
        }
        return false;
    }

    bool HasRoom(Vector3 groundPoint)
    {
        float r = clearRadius;
        float h = Mathf.Max(clearHeight, r * 2f);
        Vector3 bottom = groundPoint + Vector3.up * (r + 0.05f);
        Vector3 top = groundPoint + Vector3.up * (h - r);

        int count = Physics.OverlapCapsuleNonAlloc(bottom, top, r, overlapBuffer, blockingLayers,
                                                   QueryTriggerInteraction.Collide);
        return count == 0;
    }

    void VanishAll()
    {
        foreach (var m in alive)
            if (m != null) m.Vanish();
    }
}

using System;
using UnityEngine;

public class Monster : MonoBehaviour
{
    [Header("Health")]
    [Min(1)] public int health = 1;

    [Header("Movement")]
    [Tooltip("ควรช้ากว่าผู้เล่นตอนวิ่ง เพื่อให้หนีได้")]
    public float moveSpeed = 3.5f;
    public float turnSpeed = 360f;
    [Tooltip("หยุดเดินเมื่อเข้าใกล้ผู้เล่นถึงระยะนี้")]
    public float stopDistance = 1.2f;

    [Header("Ground (เดินบนพื้น ไม่ลอย)")]
    [Tooltip("เลเยอร์ที่นับเป็นพื้น (ไม่นับ Trigger, ตัวผู้เล่น และม่อนตัวอื่น)")]
    public LayerMask groundLayers = ~0;
    [Tooltip("ก้าวขึ้นพื้นที่สูงกว่าเท้าได้ไม่เกินเท่านี้ (เมตร) กันปีนขึ้นหลังคา/กำแพงสูงเวลาเดินทะลุ")]
    public float stepUpHeight = 0.6f;
    [Tooltip("ถ้าพื้นต่ำลงไปไม่เกินเท่านี้จะเกาะพื้นทันที ลึกกว่านี้จะตกลงตามแรงโน้มถ่วง")]
    public float snapDownDistance = 0.4f;
    public float gravity = 25f;
    [Tooltip("ความเร็วปรับความสูงตามพื้น ยิ่งมากยิ่งเกาะพื้นแน่น")]
    public float groundFollowSpeed = 15f;
    [Tooltip("ยกตัวจากพื้น ใช้เมื่อจุดหมุนของโมเดลไม่ได้อยู่ที่เท้า (MonsterSpawner ตั้งให้อัตโนมัติจาก Spawn Y Offset)")]
    public float groundOffset = 0f;

    [Header("Attack")]
    [Tooltip("เลือดผู้เล่นที่เสียต่อการโจมตี 1 ครั้ง (หน่วย)")]
    public int attackDamage = 1;
    public float attackRange = 1.6f;
    public float attackCooldown = 1.5f;

    [Header("Ammo drop (เข้าปืนผู้เล่นทันทีที่ฆ่า ไม่ต้องกดเก็บ)")]
    [Tooltip("โอกาสได้กระสุนต่อการฆ่า 1 ตัว: 0.2 = 1 ใน 5")]
    [Range(0f, 1f)] public float dropChance = 0.2f;
    [Min(1)] public int ammoAmount = 1;

    [Header("Vanish (หายไปตอนเช้า)")]
    public float vanishTime = 1f;

    public event Action<Monster> OnKilled;

    Transform target;
    SurvivalStats targetStats;
    Gun targetGun;
    float attackTimer;
    bool dead;
    bool vanishing;
    float vanishElapsed;
    float fallSpeed;
    readonly RaycastHit[] groundHits = new RaycastHit[8];
    Vector3 startScale;

    public void Init(Transform player)
    {
        target = player;
        targetStats = player != null ? player.GetComponent<SurvivalStats>() : null;
        targetGun = player != null ? player.GetComponent<Gun>() : null;
        attackTimer = 0.5f;
    }

    void Update()
    {
        if (dead) return;

        if (vanishing)
        {
            vanishElapsed += Time.deltaTime;
            float k = 1f - Mathf.Clamp01(vanishElapsed / vanishTime);
            transform.localScale = startScale * k;
            if (k <= 0f) Destroy(gameObject);
            return;
        }

        if (target == null || GameClock.IsTimeUp) return;
        if (targetStats != null && targetStats.IsDead) return;

        Vector3 to = target.position - transform.position;
        to.y = 0f;
        float dist = to.magnitude;
        Vector3 dir = dist > 0.01f ? to / dist : Vector3.zero;

        if (dir != Vector3.zero)
        {
            Quaternion goal = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, goal, turnSpeed * Time.deltaTime);
        }

        if (dist > stopDistance)
            transform.position += dir * (moveSpeed * Time.deltaTime);

        ApplyGround();

        attackTimer -= Time.deltaTime;
        if (dist <= attackRange && attackTimer <= 0f && targetStats != null)
        {
            attackTimer = attackCooldown;
            targetStats.Damage(attackDamage);
        }
    }

    void ApplyGround()
    {
        Vector3 p = transform.position;
        float fallStep = fallSpeed * Time.deltaTime;
        float reach = stepUpHeight + snapDownDistance + fallStep;
        Vector3 origin = p + Vector3.up * stepUpHeight;

        int count = Physics.RaycastNonAlloc(origin, Vector3.down, groundHits, reach, groundLayers, QueryTriggerInteraction.Ignore);
        float bestDist = float.MaxValue;
        float groundY = 0f;
        bool found = false;
        for (int i = 0; i < count; i++)
        {
            var h = groundHits[i];
            if (h.collider.transform.IsChildOf(transform)) continue;
            if (h.collider.GetComponentInParent<Monster>() != null) continue;
            if (target != null && h.collider.transform.IsChildOf(target)) continue;
            if (h.distance < bestDist)
            {
                bestDist = h.distance;
                groundY = h.point.y;
                found = true;
            }
        }

        if (found)
        {
            fallSpeed = 0f;
            float targetY = groundY + groundOffset;
            p.y = Mathf.Lerp(p.y, targetY, 1f - Mathf.Exp(-groundFollowSpeed * Time.deltaTime));
            if (Mathf.Abs(p.y - targetY) < 0.005f) p.y = targetY;
        }
        else
        {
            fallSpeed += gravity * Time.deltaTime;
            p.y -= fallSpeed * Time.deltaTime;
        }
        transform.position = p;
    }

    public void TakeHit(int damage = 1)
    {
        if (dead || vanishing || damage <= 0) return;
        health -= damage;
        if (health <= 0) Die();
    }

    public void Vanish()
    {
        if (dead || vanishing) return;
        if (vanishTime <= 0f)
        {
            Destroy(gameObject);
            return;
        }
        vanishing = true;
        startScale = transform.localScale;
    }

    void Die()
    {
        dead = true;
        TryDropAmmo();
        OnKilled?.Invoke(this);
        Destroy(gameObject);
    }

    void TryDropAmmo()
    {
        if (targetGun == null || UnityEngine.Random.value >= dropChance) return;
        if (targetGun.Ammo >= targetGun.maxAmmo) return;
        targetGun.AddAmmo(ammoAmount);
        GameMessages.Show($"+{ammoAmount} Ammo");
    }
}

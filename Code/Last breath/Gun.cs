using System;
using System.Collections;
using UnityEngine;

public class Gun : MonoBehaviour
{
    [Header("References (เว้นว่างได้ จะหาให้เอง)")]
    [Tooltip("จุดที่กระสุนออก: สร้าง Empty GameObject เป็นลูกของ Player วางที่ปากกระบอกปืน แล้วหมุนให้แกนสีน้ำเงิน (Z) ชี้ไปข้างหน้า")]
    public Transform muzzle;
    public CameraRig cameraRig;
    public SurvivalStats stats;

    [Header("Ammo")]
    [Min(0)] public int startingAmmo = 2;
    [Min(1)] public int maxAmmo = 99;

    [Header("Shooting")]
    public float range = 40f;
    [Min(1)] public int damage = 1;
    [Tooltip("เวลารอระหว่างนัด (วินาที)")]
    public float fireCooldown = 0.4f;
    public KeyCode fireKey = KeyCode.Mouse0;
    [Tooltip("เลเยอร์ที่กระสุนชนได้ (ค่าเริ่มต้นทุกเลเยอร์ ไม่นับ Trigger)")]
    public LayerMask hitLayers = ~0;

    [Header("Feedback (ไม่ใส่ก็ได้ ไฟล์ mp3 ใช้ได้ ความดังตามที่ตั้งใน Settings)")]
    [Tooltip("เว้นว่าง = ใช้เสียงจาก SfxBank")]
    public AudioClip fireSound;
    public AudioClip emptySound;
    public bool showTracer = true;
    public Color tracerColor = new Color(1f, 0.9f, 0.5f, 1f);
    public float tracerTime = 0.06f;

    public int Ammo { get; private set; }
    public event Action<int> OnAmmoChanged;

    float nextFireTime;
    float nextEmptyMsgTime;
    LineRenderer tracer;

    void Awake()
    {
        Ammo = startingAmmo;
    }

    void Start()
    {
        if (stats == null) stats = GetComponent<SurvivalStats>();
        if (cameraRig == null) cameraRig = FindFirstObjectByType<CameraRig>();
        if (muzzle == null)
        {
            Debug.LogWarning("Gun: ยังไม่ได้ใส่ Muzzle จะยิงจากระดับอกของ Player ไปข้างหน้า", this);
        }
        OnAmmoChanged?.Invoke(Ammo);
    }

    void Update()
    {
        if (stats != null && stats.IsDead) return;
        if (InventoryUI.IsOpen || PauseMenu.IsOpen || DeathScreen.IsShowing || GameClock.IsTimeUp) return;
        if (cameraRig != null && cameraRig.Mode == ViewMode.FirstPerson && !cameraRig.LookEnabled) return;

        if (Input.GetKeyDown(fireKey)) TryFire();
    }

    public void AddAmmo(int amount)
    {
        if (amount <= 0) return;
        SetAmmo(Ammo + amount);
    }

    public void SetAmmo(int value)
    {
        Ammo = Mathf.Clamp(value, 0, maxAmmo);
        OnAmmoChanged?.Invoke(Ammo);
    }

    void TryFire()
    {
        if (Time.time < nextFireTime) return;

        if (Ammo <= 0)
        {
            nextFireTime = Time.time + fireCooldown;
            if (emptySound != null) AudioManager.PlaySfx(emptySound);
            else SfxBank.Play(SfxId.GunEmpty);
            if (Time.time >= nextEmptyMsgTime)
            {
                nextEmptyMsgTime = Time.time + 1.5f;
                GameMessages.Show("No ammo");
            }
            return;
        }

        nextFireTime = Time.time + fireCooldown;
        Ammo--;
        OnAmmoChanged?.Invoke(Ammo);
        if (fireSound != null) AudioManager.PlaySfx(fireSound);
        else SfxBank.Play(SfxId.GunFire);
        Shoot();
    }

    void Shoot()
    {
        Vector3 origin = muzzle != null ? muzzle.position : transform.position + Vector3.up * 1.3f;
        Vector3 dir = muzzle != null ? muzzle.forward : transform.forward;

        if (cameraRig != null && cameraRig.Mode == ViewMode.FirstPerson && cameraRig.cam != null)
        {
            Transform c = cameraRig.cam.transform;
            Vector3 aimPoint = c.position + c.forward * range;
            if (TryRaycast(c.position, c.forward, range, out RaycastHit aimHit)) aimPoint = aimHit.point;
            Vector3 toAim = aimPoint - origin;
            if (toAim.sqrMagnitude > 0.01f) dir = toAim.normalized;
        }

        Vector3 end = origin + dir * range;
        if (TryRaycast(origin, dir, range, out RaycastHit hit))
        {
            end = hit.point;
            var monster = hit.collider.GetComponentInParent<Monster>();
            if (monster != null) monster.TakeHit(damage);
        }

        if (showTracer) StartCoroutine(ShowTracer(origin, end));
    }

    bool TryRaycast(Vector3 origin, Vector3 dir, float dist, out RaycastHit best)
    {
        var hits = Physics.RaycastAll(origin, dir, dist, hitLayers, QueryTriggerInteraction.Ignore);
        best = default;
        float bestDist = float.MaxValue;
        bool found = false;
        foreach (var h in hits)
        {
            if (h.collider.transform.IsChildOf(transform)) continue;
            if (h.distance < bestDist)
            {
                bestDist = h.distance;
                best = h;
                found = true;
            }
        }
        return found;
    }

    IEnumerator ShowTracer(Vector3 from, Vector3 to)
    {
        if (tracer == null)
        {
            var go = new GameObject("Tracer");
            tracer = go.AddComponent<LineRenderer>();
            tracer.positionCount = 2;
            tracer.startWidth = tracer.endWidth = 0.04f;
            tracer.material = new Material(Shader.Find("Sprites/Default"));
            tracer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        tracer.startColor = tracer.endColor = tracerColor;
        tracer.SetPosition(0, from);
        tracer.SetPosition(1, to);
        tracer.enabled = true;
        yield return new WaitForSeconds(tracerTime);
        if (tracer != null) tracer.enabled = false;
    }

    void OnDestroy()
    {
        if (tracer != null) Destroy(tracer.gameObject);
    }
}

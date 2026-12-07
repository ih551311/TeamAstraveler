using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// 전투 씬의 플레이어. 좌클릭으로 무기를 휘두르고, Q로 무기를 바꾼다. 체력이 0이 되면 쓰러진다.
/// 이동과 카메라는 기존 GravityPlayerController, ThirdPersonCamera가 맡는다.
/// </summary>
[DefaultExecutionOrder(50)]   // 이동 스크립트(GravityPlayerController)보다 나중에 돌아서, 총 쏠 때 몸 방향을 우리가 정한다
public class BattlePlayer : MonoBehaviour
{
    [Serializable]
    public class Weapon
    {
        public string displayName = "무기";
        [Tooltip("핫바에서 이 아이템 id를 고르면 이 무기를 든다 (ItemDatabase에 있는 id)")]
        public string itemId;
        [Tooltip("손에 쥐여 보일 모델 (WeaponMount 아래에 둔다)")]
        public Transform model;
        [Tooltip("휘두를 때 빛 궤적이 남는 끝 위치 (모델 자식)")]
        public TrailRenderer trail;
        public float range = 7f;
        [Tooltip("앞쪽 이 각도 안의 적만 맞는다 (전체 각도)")]
        public float angle = 150f;
        public int damage = 1;
        public float cooldown = 0.4f;
        public float swingTime = 0.22f;
        public Color sparkColor = new Color(0.3f, 0.9f, 1f);

        [Header("총 (원거리)")]
        [Tooltip("켜면 휘두르지 않고 탄을 쏜다. 누르고 있으면 계속 쏜다")]
        public bool ranged;
        [Tooltip("탄이 나가는 위치 (모델 끝)")]
        public Transform muzzle;
        public float projectileSpeed = 90f;

        [Header("1인칭")]
        [Tooltip("1인칭에서 무기를 돌려 쥘 각도 (도)")]
        public Vector3 firstPersonEuler = Vector3.zero;
        [Tooltip("1인칭에서 이 무기만 위치를 더 옮길 양 (오른쪽, 위, 앞)")]
        public Vector3 firstPersonShift = Vector3.zero;
    }

    public static BattlePlayer Instance { get; private set; }

    [Header("체력")]
    [SerializeField] private float maxHp = 100f;
    [SerializeField] private float invincibleTime = 0.4f;

    [Header("무기")]
    [SerializeField] private Weapon[] weapons;
    [Tooltip("무기가 따라다닐 오른손 뼈 (Right_Hand-Global)")]
    [SerializeField] private Transform handBone;
    [Tooltip("무기를 담아 둔 빈 오브젝트. 손을 따라다닌다")]
    [SerializeField] private Transform weaponMount;
    [Tooltip("손 기준으로 무기를 얼마나 돌려 쥘지 (도)")]
    [SerializeField] private Vector3 holdEuler = new Vector3(0f, 0f, 0f);
    [SerializeField] private Vector3 holdOffset = new Vector3(0.3f, 0f, 0.8f);
    [Tooltip("1인칭일 때 눈 기준 무기 위치 (오른쪽, 위, 앞)")]
    [SerializeField] private Vector3 firstPersonHoldOffset = new Vector3(0.7f, -0.5f, 2.0f);
    [SerializeField] private float swingArc = 130f;

    // 체력은 기존 상태창(PlayerStatus)이 있으면 그 값을 쓴다. 그래야 상태창의 체력 막대가 같이 움직인다.
    private float localHp;
    public float Hp => PlayerStatus.Instance != null ? PlayerStatus.Instance.CurrentHealth : localHp;
    public float MaxHp => PlayerStatus.Instance != null ? PlayerStatus.Instance.MaxHealth : maxHp;
    public bool IsDead { get; private set; }
    public Weapon CurrentWeapon => (weapons != null && currentIndex >= 0 && currentIndex < weapons.Length) ? weapons[currentIndex] : null;

    /// <summary>손에 든 무기를 담은 오브젝트 (1인칭에서 크기를 줄이는 데 쓴다)</summary>
    public Transform WeaponMount => weaponMount;

    public event Action Changed;
    public event Action Died;
    public event Action WeaponChanged;

    [Tooltip("총을 쏜 뒤 이 시간 동안은 계속 앞(조준 방향)을 본다")]
    [SerializeField] private float aimHoldTime = 0.5f;

    private Rigidbody rb;
    private Animator animator;
    private bool hasSlash1, hasSlash2, hasAim;
    private float aimUntil = -1f;

    private int currentIndex;
    private float lastAttackTime = -999f;

    /// <summary>방금 공격했는가 (이 동안은 달리지 못하고 천천히 걸으며, 몸이 카메라 정면을 본다)</summary>
    public bool IsAttacking => Time.time < lastAttackTime + 0.45f;
    private float lastHitTime = -999f;
    private float swingProgress = -1f;   // -1이면 휘두르지 않는 중, 0~1이면 휘두르는 중
    private float swingDirection = 1f;

    private void Awake()
    {
        Instance = this;
        localHp = maxHp;
        rb = GetComponent<Rigidbody>();
        animator = GetComponentInChildren<Animator>();
        if (animator != null)
        {
            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.name == "Slash1") hasSlash1 = true;
                else if (p.name == "Slash2") hasSlash2 = true;
                else if (p.name == "Aim") hasAim = true;
            }
        }
    }

    // 총을 쏘는 동안은 뒤로 걸어도 몸이 돌아서지 않고 카메라가 보는 앞쪽을 계속 본다
    private void FixedUpdate()
    {
        if (IsDead || rb == null || Time.time > aimUntil) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.001f) return;

        rb.MoveRotation(Quaternion.LookRotation(forward.normalized, Vector3.up));
    }

    private Hotbar hotbar;
    private string lastHotbarItem = "\u0001";

    private void Start()
    {
        hotbar = GetComponent<Hotbar>();
        SyncWeaponWithHotbar();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (heldKey != null) Destroy(heldKey.gameObject);
    }

    // 핫바에서 고른 칸의 아이템이 무기면 그 무기를 든다. 무기가 아니거나 빈 칸이면 맨손(공격 못 함).
    private void SyncWeaponWithHotbar()
    {
        if (hotbar == null) return;

        string id = hotbar.GetSlotItemId(hotbar.SelectedIndex) ?? "";
        if (id == lastHotbarItem) return;
        lastHotbarItem = id;

        int index = -1;
        if (weapons != null)
            for (int i = 0; i < weapons.Length; i++)
                if (!string.IsNullOrEmpty(weapons[i].itemId) && weapons[i].itemId == id) { index = i; break; }

        SelectWeapon(index);
    }

    // 기지 안에서는 무기를 들지 않고(보이지 않고) 공격도 못 한다
    private OxygenSystem oxygenSystem;
    private bool InBase => oxygenSystem != null && oxygenSystem.IsInCompound;

    private void Update()
    {
        if (IsDead) return;

        if (oxygenSystem == null) oxygenSystem = GetComponent<OxygenSystem>();
        SyncWeaponWithHotbar();

        // 손에 든 무기가 없거나(맨손) 기지 안이면 무기가 보이지 않고 공격도 못 한다
        bool armed = CurrentWeapon != null && !InBase;
        if (weaponMount != null && weaponMount.gameObject.activeSelf != armed) weaponMount.gameObject.SetActive(armed);
        if (!armed)
        {
            aimUntil = -1f;
            if (animator != null && hasAim) animator.SetBool("Aim", false);
            return;
        }

        // 총을 쏘는 동안은 팔을 앞으로 뻗은 조준 자세를 유지한다
        if (animator != null && hasAim)
            animator.SetBool("Aim", CurrentWeapon != null && CurrentWeapon.ranged && Time.time <= aimUntil);

        if (InventoryScreen.IsOpen || CraftingScreen.IsOpen || CrateScreen.IsOpen) return;   // 인벤토리, 제작, 상자 화면을 열어 둔 동안은 공격하지 않는다

        Mouse mouse = Mouse.current;
        Weapon weapon = CurrentWeapon;
        if (mouse == null || weapon == null) return;

        // 칼은 클릭할 때마다, 총은 누르고 있는 동안 계속
        bool pressed = weapon.ranged ? mouse.leftButton.isPressed : mouse.leftButton.wasPressedThisFrame;
        if (!pressed) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        if (Time.time < lastAttackTime + weapon.cooldown) return;

        lastAttackTime = Time.time;

        if (weapon.ranged) Fire(weapon);
        else
        {
            // 칼은 캐릭터가 걷던 방향이 아니라 카메라가 보는 정면으로 휘두른다
            Camera cam = Camera.main;
            Vector3 flat = cam != null ? Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up) : Vector3.zero;
            if (flat.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
            StartCoroutine(SwingRoutine(weapon));
        }
    }

    // 카메라 가운데(조준점)가 가리키는 곳으로 탄을 쏜다
    private void Fire(Weapon weapon)
    {
        aimUntil = Time.time + aimHoldTime;
        Camera cam = Camera.main;
        Vector3 origin = weapon.muzzle != null ? weapon.muzzle.position : transform.position + Vector3.up * 3f;
        Vector3 target = origin + transform.forward * 100f;

        if (cam != null)
        {
            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            target = ray.origin + ray.direction * 300f;

            // 조준선이 닿는 가장 가까운 곳 (자기 자신은 건너뛴다)
            float best = float.MaxValue;
            foreach (RaycastHit hit in Physics.RaycastAll(ray, 300f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(transform)) continue;
                if (hit.distance < best) { best = hit.distance; target = hit.point; }
            }

            // 캐릭터가 조준 방향을 보게 한다
            Vector3 flat = Vector3.ProjectOnPlane(target - transform.position, Vector3.up);
            if (flat.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
        }

        Vector3 dir = (target - origin).normalized;
        Sfx.Play("shoot");
        BattleProjectile.Spawn(origin, dir, weapon.projectileSpeed, weapon.damage, weapon.sparkColor, transform);
    }

    // 무기를 손에 붙여 둔다. 손은 애니메이션이 움직이므로 매 프레임 끝에 따라간다.
    private void LateUpdate()
    {
        UpdateHeldKey();
        if (weaponMount == null || handBone == null) return;

        float swingAngle = 0f;
        if (swingProgress >= 0f)
        {
            float t = Mathf.SmoothStep(0f, 1f, swingProgress);
            swingAngle = Mathf.Lerp(swingArc * 0.5f, -swingArc * 0.5f, t) * swingDirection;
        }

        Quaternion facing = Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward, Vector3.up), Vector3.up);
        Quaternion swing = Quaternion.AngleAxis(swingAngle, Vector3.up);

        bool fp = FirstPersonView.IsFirstPerson && Camera.main != null;
        Weapon cw = CurrentWeapon;
        Vector3 euler = (fp && cw != null) ? cw.firstPersonEuler : holdEuler;
        weaponMount.rotation = swing * facing * Quaternion.Euler(euler);

        if (fp)
        {
            // 1인칭: 카메라(눈) 기준으로 화면 오른쪽 아래에 보이게 든다 (손잡이가 화면 아래쪽 가장자리에 걸치게)
            weaponMount.position = Camera.main.transform.position + swing * (facing * (firstPersonHoldOffset + (cw != null ? cw.firstPersonShift : Vector3.zero)));
            return;
        }

        weaponMount.position = handBone.position + swing * (facing * holdOffset);
    }

    // ===================== 손에 든 열쇠 =====================

    private Transform heldKey;

    // 핫바에서 열쇠 칸을 고르면 손에(1인칭은 화면 오른쪽 아래에) 금색 열쇠를 보여 준다. 기지 안에서도 보인다.
    private void UpdateHeldKey()
    {
        string id = hotbar != null ? hotbar.GetSlotItemId(hotbar.SelectedIndex) : null;
        bool holding = !IsDead && !string.IsNullOrEmpty(id) && id.StartsWith("KEY_");

        if (!holding)
        {
            if (heldKey != null && heldKey.gameObject.activeSelf) heldKey.gameObject.SetActive(false);
            return;
        }

        if (heldKey == null) heldKey = BuildKeyModel();
        if (!heldKey.gameObject.activeSelf) heldKey.gameObject.SetActive(true);

        Quaternion facing = Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward, Vector3.up), Vector3.up);
        bool fp = FirstPersonView.IsFirstPerson && Camera.main != null;
        if (fp)
        {
            heldKey.position = Camera.main.transform.position + facing * new Vector3(0.9f, -0.75f, 2.1f);
            heldKey.rotation = facing * Quaternion.Euler(-25f, 25f, 0f);
            heldKey.localScale = Vector3.one * 0.9f;
        }
        else if (handBone != null)
        {
            heldKey.position = handBone.position + facing * new Vector3(0.15f, 0.4f, 1.0f);
            heldKey.rotation = facing * Quaternion.Euler(-35f, 0f, 0f);
            heldKey.localScale = Vector3.one * 1.1f;
        }
    }

    // 금색 고리 + 몸통 + 이빨 두 개를 네모 블록으로 만든 열쇠 (끝이 앞쪽)
    private static Transform BuildKeyModel()
    {
        GameObject root = new GameObject("HeldKey");
        Material mat = Resources.Load<Material>("Battle/Spark");
        Color gold = new Color(1f, 0.82f, 0.25f);
        void Block(Vector3 pos, Vector3 size)
        {
            GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(c.GetComponent<Collider>());
            c.transform.SetParent(root.transform, false);
            c.transform.localPosition = pos; c.transform.localScale = size;
            MeshRenderer r = c.GetComponent<MeshRenderer>();
            if (mat != null)
            {
                r.sharedMaterial = mat;
                MaterialPropertyBlock block = new MaterialPropertyBlock();
                block.SetColor("_BaseColor", gold);
                block.SetColor("_EmissionColor", gold * 0.6f);
                r.SetPropertyBlock(block);
            }
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        // 고리(네모 테두리)
        Block(new Vector3(0f, 0f, -0.55f), new Vector3(0.55f, 0.12f, 0.12f));
        Block(new Vector3(0f, 0f, -0.95f), new Vector3(0.55f, 0.12f, 0.12f));
        Block(new Vector3(-0.22f, 0f, -0.75f), new Vector3(0.12f, 0.12f, 0.45f));
        Block(new Vector3(0.22f, 0f, -0.75f), new Vector3(0.12f, 0.12f, 0.45f));
        // 몸통과 이빨
        Block(new Vector3(0f, 0f, 0.15f), new Vector3(0.14f, 0.14f, 1.4f));
        Block(new Vector3(0f, -0.14f, 0.6f), new Vector3(0.14f, 0.2f, 0.14f));
        Block(new Vector3(0f, -0.12f, 0.35f), new Vector3(0.14f, 0.16f, 0.14f));
        return root.transform;
    }

    // ===================== 무기 =====================

    private void SelectWeapon(int index)
    {
        if (weapons == null || weapons.Length == 0) return;

        if (index != currentIndex && Time.timeSinceLevelLoad > 0.5f) Sfx.Play("weapon_switch");
        currentIndex = index;   // -1이면 맨손
        for (int i = 0; i < weapons.Length; i++)
        {
            if (weapons[i].model != null) weapons[i].model.gameObject.SetActive(i == index);
            if (weapons[i].trail != null) weapons[i].trail.emitting = false;
        }
        WeaponChanged?.Invoke();
    }

    private IEnumerator SwingRoutine(Weapon weapon)
    {
        swingDirection = -swingDirection;   // 휘두를 때마다 좌우 번갈아
        Sfx.Play("slash");

        // 몸도 같이 휘두른다 (좌우 번갈아 다른 동작)
        if (animator != null)
        {
            if (swingDirection > 0f && hasSlash1) animator.SetTrigger("Slash1");
            else if (swingDirection <= 0f && hasSlash2) animator.SetTrigger("Slash2");
        }
        if (weapon.trail != null) { weapon.trail.Clear(); weapon.trail.emitting = true; }

        bool hitDone = false;
        float t = 0f;

        while (t < weapon.swingTime)
        {
            t += Time.deltaTime;
            swingProgress = Mathf.Clamp01(t / weapon.swingTime);

            // 휘두르는 중간쯤에 실제로 맞는다
            if (!hitDone && swingProgress >= 0.4f)
            {
                hitDone = true;
                DealDamage(weapon);
            }
            yield return null;
        }

        swingProgress = -1f;
        if (weapon.trail != null) weapon.trail.emitting = false;
    }

    private void DealDamage(Weapon weapon)
    {
        Vector3 center = transform.position + Vector3.up * 2f;
        Collider[] hits = Physics.OverlapSphere(center, weapon.range, ~0, QueryTriggerInteraction.Ignore);
        var already = new System.Collections.Generic.HashSet<BattleEnemy>();

        foreach (Collider hit in hits)
        {
            BattleEnemy enemy = hit.GetComponentInParent<BattleEnemy>();
            if (enemy == null || !already.Add(enemy)) continue;

            Vector3 to = enemy.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f && Vector3.Angle(transform.forward, to) > weapon.angle * 0.5f) continue;

            enemy.TakeDamage(weapon.damage, transform.position);
            HitSpark.Spawn(hit.ClosestPoint(center), weapon.sparkColor);
        }
    }

    // ===================== 체력 =====================

    public void TakeDamage(float amount)
    {
        if (IsDead) return;
        if (Time.time < lastHitTime + invincibleTime) return;

        lastHitTime = Time.time;
        ApplyDamage(amount);
    }

    // 산소 부족처럼 천천히 닳는 체력. 맞았을 때의 무적 시간과 상관없이 깎인다.
    public void DrainHealth(float amount)
    {
        if (IsDead) return;
        ApplyDamage(amount);
    }

    private void ApplyDamage(float amount)
    {
        if (amount >= 1f && Hp - amount > 0f) Sfx.Play("player_hurt");   // 산소 부족처럼 조금씩 닳는 것은 소리 없음, 죽을 때는 죽는 소리만
        if (PlayerStatus.Instance != null) PlayerStatus.Instance.ModifyHealth(-amount);
        else localHp = Mathf.Max(0f, localHp - amount);

        Changed?.Invoke();

        if (Hp <= 0f)
        {
            IsDead = true;
            Sfx.Play("player_die");
            Died?.Invoke();
        }
    }

    private void OnDrawGizmosSelected()
    {
        Weapon w = CurrentWeapon;
        if (w == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 2f, w.range);
    }
}

using System;
using UnityEngine;

/// <summary>
/// 전투 씬의 적. 플레이어를 보면 쫓아와서 때린다. 죽으면 열쇠 조각을 떨어뜨린다.
/// 적 종류는 프리팹마다 숫자(체력, 속도, 공격력, 드롭)만 다르게 둔다.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class BattleEnemy : MonoBehaviour
{
    [Header("능력")]
    public int maxHp = 3;
    public float moveSpeed = 6f;
    public float detectRange = 45f;
    [Tooltip("이 거리 안이면 멈추고 공격한다")]
    public float attackRange = 4.5f;
    public float damage = 8f;
    public float attackCooldown = 1f;

    [Header("원거리 공격 (침을 쏜다)")]
    [Tooltip("이 거리 안에서 침을 쏜다. 0이면 원거리 공격을 하지 않는다")]
    public float rangedRange = 0f;
    public float rangedDamage = 4f;
    [Tooltip("침을 쏘는 간격(초)")]
    public float rangedCooldown = 3f;
    public float projectileSpeed = 24f;
    public Color projectileColor = new Color(0.55f, 1f, 0.3f);

    [System.Serializable]
    public class Drop
    {
        [Tooltip("ItemData의 id (예: MAT_004)")]
        public string itemId;
        public int amount = 1;
        [Range(0f, 1f)] public float chance = 1f;
    }

    [Header("드롭 (죽으면 떨어뜨리는 재료)")]
    public Drop[] drops;

    [Header("모습")]
    [Tooltip("맞았을 때 커졌다 돌아오는 대상 (비우면 자기 자신)")]
    [SerializeField] private Transform visual;
    [Tooltip("걷기, 공격, 맞기, 죽기 애니메이션 (없어도 된다). 파라미터: Speed, Attack, Hit, Dead")]
    [SerializeField] private Animator animator;
    [SerializeField] private float deathLingerTime = 1.6f;

    /// <summary>무리 습격으로 나온 적인가 (이 적을 잡아도 또 무리를 부르지 않는다)</summary>
    [NonSerialized] public bool fromHorde;

    public static event Action<BattleEnemy> Died;
    public static int AliveCount { get; private set; }

    private int hp;
    private Rigidbody rb;
    private Transform player;
    private float lastAttackTime = -999f;
    private float nextRangedTime;
    private bool wasChasing;
    private float nextAlertTime;
    private float knockTimer;
    private Vector3 knockVelocity;
    private float hitFlashTimer;
    private Vector3 visualBaseScale = Vector3.one;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        if (visual == null) visual = transform;
        visualBaseScale = visual.localScale;
        hp = maxHp;

        // 여럿이 동시에 쏘지 않게 첫 발은 조금씩 다르게 늦춘다
        nextRangedTime = Time.time + UnityEngine.Random.Range(0.5f, Mathf.Max(0.6f, rangedCooldown));
    }

    private void OnEnable() { AliveCount++; }
    private void OnDisable() { AliveCount = Mathf.Max(0, AliveCount - 1); }

    public void TakeDamage(int amount, Vector3 hitFrom)
    {
        if (hp <= 0) return;

        hp -= amount;
        hitFlashTimer = 0.16f;
        if (animator != null && hp > 0) animator.SetTrigger("Hit");

        // 세게 뒤로 밀려난다 (죽을 때는 더 멀리)
        Vector3 away = transform.position - hitFrom;
        away.y = 0f;
        if (away.sqrMagnitude < 0.001f) away = -transform.forward;
        knockVelocity = away.normalized * (hp <= 0 ? 26f : 20f);
        knockTimer = hp <= 0 ? 0.22f : 0.18f;

        Sfx.Play3D(hp <= 0 ? "enemy_die" : "hit", transform.position);
        HitFeel.Hit(hp <= 0);

        if (hp <= 0) Die();
    }

    private void Die()
    {
        if (drops != null)
        {
            foreach (Drop drop in drops)
            {
                if (drop == null || string.IsNullOrEmpty(drop.itemId) || drop.amount <= 0) continue;
                if (UnityEngine.Random.value > drop.chance) continue;

                Vector3 offset = new Vector3(UnityEngine.Random.Range(-1.5f, 1.5f), 0f, UnityEngine.Random.Range(-1.5f, 1.5f));
                ResourceDrop.Spawn(transform.position + Vector3.up * 1.5f + offset, drop.itemId, drop.amount);
            }
        }

        Died?.Invoke(this);

        // 죽는 애니메이션을 잠깐 보여 주고 사라진다. 그동안은 움직이지도 맞지도 않는다.
        if (animator != null)
        {
            animator.SetBool("Dead", true);
            foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
            rb.isKinematic = true;
            visual.localScale = visualBaseScale;
            enabled = false;
            Destroy(gameObject, deathLingerTime);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        // 맞은 순간 잠깐 커졌다가 돌아온다
        if (hitFlashTimer > 0f)
        {
            // 찌그러졌다가 돌아온다 (옆으로 넓고 낮게 눌렸다가 튕겨 나오는 느낌)
            hitFlashTimer -= Time.deltaTime;
            float k = Mathf.Clamp01(hitFlashTimer / 0.16f);
            visual.localScale = new Vector3(visualBaseScale.x * (1f + 0.3f * k), visualBaseScale.y * (1f - 0.18f * k), visualBaseScale.z * (1f + 0.3f * k));
        }
        else
        {
            visual.localScale = visualBaseScale;
        }
    }

    private void FixedUpdate()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
            return;
        }

        Vector3 velocity = rb.linearVelocity;

        if (knockTimer > 0f)
        {
            knockTimer -= Time.fixedDeltaTime;
            velocity.x = knockVelocity.x;
            velocity.z = knockVelocity.z;
            rb.linearVelocity = velocity;
            return;
        }

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        float distance = toPlayer.magnitude;

        // 처음 나를 알아챘을 때 쉬익 하고 위협한다 (너무 자주 울리지 않게 쉬는 시간을 둔다)
        bool chasing = distance <= detectRange && distance >= 0.01f;
        if (chasing && !wasChasing && Time.time >= nextAlertTime)
        {
            nextAlertTime = Time.time + 8f;
            Sfx.Play3D("spider_alert", transform.position, 80f);
        }
        wasChasing = chasing;

        if (distance > detectRange || distance < 0.01f)
        {
            velocity.x = 0f;
            velocity.z = 0f;
            rb.linearVelocity = velocity;
            return;
        }

        Vector3 dir = toPlayer / distance;
        rb.MoveRotation(Quaternion.Slerp(rb.rotation, Quaternion.LookRotation(dir), 10f * Time.fixedDeltaTime));

        TryShoot(distance);

        if (distance > attackRange)
        {
            velocity.x = dir.x * moveSpeed;
            velocity.z = dir.z * moveSpeed;
        }
        else
        {
            velocity.x = 0f;
            velocity.z = 0f;

            if (Time.time >= lastAttackTime + attackCooldown && BattlePlayer.Instance != null)
            {
                lastAttackTime = Time.time;
                if (animator != null) animator.SetTrigger("Attack");
                Sfx.Play3D("spider_bite", transform.position, 60f);
                BattlePlayer.Instance.TakeDamage(damage);
            }
        }

        rb.linearVelocity = velocity;
        if (animator != null) animator.SetFloat("Speed", new Vector2(velocity.x, velocity.z).magnitude, 0.1f, Time.fixedDeltaTime);
    }

    // 가까이 오기 전에, 멀리서 침을 쏜다 (걸어오면서 쏜다)
    private void TryShoot(float distance)
    {
        if (rangedRange <= 0f) return;
        if (distance <= attackRange * 1.3f || distance > rangedRange) return;   // 너무 가까우면 깨물기, 너무 멀면 못 쏜다
        if (Time.time < nextRangedTime) return;
        if (BattlePlayer.Instance == null || BattlePlayer.Instance.IsDead) return;

        nextRangedTime = Time.time + rangedCooldown;

        // 입 앞에서 플레이어의 가슴 높이를 향해 쏜다
        Vector3 origin = transform.position + Vector3.up * 2f + transform.forward * 2.4f;
        Vector3 target = player.position + Vector3.up * 3f;

        if (animator != null) animator.SetTrigger("Attack");
        Sfx.Play3D("spit", origin, 60f);
        EnemyProjectile.Spawn(origin, target - origin, projectileSpeed, rangedDamage, projectileColor, transform);
    }
}

using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

/// <summary>
/// 전투 씬의 플레이어. 마우스 왼쪽 클릭으로 앞의 적을 베고, 체력이 0이 되면 쓰러진다.
/// 이동과 카메라는 기존 GravityPlayerController, ThirdPersonCamera가 맡는다.
/// </summary>
public class BattlePlayer : MonoBehaviour
{
    public static BattlePlayer Instance { get; private set; }

    [Header("체력")]
    [SerializeField] private float maxHp = 100f;
    [SerializeField] private float invincibleTime = 0.4f;

    [Header("공격")]
    [SerializeField] private float attackRange = 7f;
    [Tooltip("앞쪽 이 각도 안의 적만 맞는다 (전체 각도)")]
    [SerializeField] private float attackAngle = 150f;
    [SerializeField] private int attackDamage = 1;
    [SerializeField] private float attackCooldown = 0.4f;

    public float Hp { get; private set; }
    public float MaxHp => maxHp;
    public bool IsDead { get; private set; }

    public event Action Changed;
    public event Action Died;
    public event Action Attacked;

    private float lastAttackTime = -999f;
    private float lastHitTime = -999f;

    private void Awake()
    {
        Instance = this;
        Hp = maxHp;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (IsDead) return;

        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        if (Time.time < lastAttackTime + attackCooldown) return;

        lastAttackTime = Time.time;
        Attack();
    }

    private void Attack()
    {
        Attacked?.Invoke();

        Vector3 center = transform.position + Vector3.up * 2f;
        Collider[] hits = Physics.OverlapSphere(center, attackRange, ~0, QueryTriggerInteraction.Ignore);

        foreach (Collider hit in hits)
        {
            BattleEnemy enemy = hit.GetComponentInParent<BattleEnemy>();
            if (enemy == null) continue;

            Vector3 to = enemy.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f && Vector3.Angle(transform.forward, to) > attackAngle * 0.5f) continue;

            enemy.TakeDamage(attackDamage, transform.position);
        }
    }

    public void TakeDamage(float amount)
    {
        if (IsDead) return;
        if (Time.time < lastHitTime + invincibleTime) return;

        lastHitTime = Time.time;
        Hp = Mathf.Max(0f, Hp - amount);
        Changed?.Invoke();

        if (Hp <= 0f)
        {
            IsDead = true;
            Died?.Invoke();
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 2f, attackRange);
    }
}

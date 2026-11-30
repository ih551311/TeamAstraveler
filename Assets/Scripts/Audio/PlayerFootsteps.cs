using UnityEngine;

/// <summary>
/// 플레이어 발소리와 점프·착지 소리. 기지 안(담장 안)은 금속 바닥 소리, 밖은 달 먼지 소리.
/// 걷는 속도가 빠를수록 발소리 간격이 짧아진다. 플레이어 오브젝트에 붙인다.
/// </summary>
public class PlayerFootsteps : MonoBehaviour
{
    [Tooltip("발 한 번 내딛는 거리(칸). 클수록 발소리가 드물다")]
    [SerializeField] private float stride = 9f;
    [SerializeField] private float minInterval = 0.26f;
    [SerializeField] private float maxInterval = 0.6f;
    [Tooltip("이보다 느리면 서 있는 것으로 본다")]
    [SerializeField] private float minSpeed = 2f;
    [Tooltip("발밑 확인 거리 (캐릭터 위치에서 아래로)")]
    [SerializeField] private float groundCheck = 2.2f;
    [Tooltip("이만큼 이상 공중에 있다 내려오면 착지 소리")]
    [SerializeField] private float landAirTime = 0.3f;

    private Rigidbody rb;
    private OxygenSystem oxygen;
    private float stepTimer;
    private bool wasGrounded = true;
    private float airTime;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        oxygen = GetComponent<OxygenSystem>();
    }

    private bool Grounded()
    {
        Vector3 origin = transform.position + Vector3.up * 0.5f;
        foreach (RaycastHit hit in Physics.RaycastAll(origin, Vector3.down, groundCheck + 0.5f, ~0, QueryTriggerInteraction.Ignore))
            if (!hit.collider.transform.IsChildOf(transform)) return true;
        return false;
    }

    private void Update()
    {
        if (rb == null || Time.timeScale <= 0f) return;
        if (BattlePlayer.Instance != null && BattlePlayer.Instance.IsDead) return;

        bool grounded = Grounded();
        Vector3 v = rb.linearVelocity;
        float speed = new Vector2(v.x, v.z).magnitude;

        // 점프와 착지
        if (wasGrounded && !grounded && v.y > 2f) Sfx.Play("jump");
        if (!grounded) airTime += Time.deltaTime;
        if (!wasGrounded && grounded)
        {
            if (airTime >= landAirTime) { Sfx.Play("land"); stepTimer = 0.2f; }
            airTime = 0f;
        }
        wasGrounded = grounded;

        // 발소리
        if (!grounded || speed < minSpeed) { stepTimer = Mathf.Min(stepTimer, 0.08f); return; }

        stepTimer -= Time.deltaTime;
        if (stepTimer > 0f) return;

        stepTimer = Mathf.Clamp(stride / speed, minInterval, maxInterval);
        bool inBase = oxygen != null && oxygen.IsInCompound;
        Sfx.Play(inBase ? "step_metal" : "step_dust");
    }
}

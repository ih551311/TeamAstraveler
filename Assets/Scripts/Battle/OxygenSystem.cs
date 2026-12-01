using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 산소 규칙. 기지 안(BaseInteriorZone)에서는 산소가 빠르게 차고, 기지 밖에서는 조금씩 줄어든다.
/// 다 떨어지면 체력이 닳는다. 기지 구역을 지정하지 않으면(전투장) 항상 밖으로 본다.
/// 산소 수치와 막대는 기존 상태창(PlayerStatus)을 그대로 쓴다.
/// </summary>
public class OxygenSystem : MonoBehaviour
{
    [Header("기지 안")]
    [Tooltip("이 구역 안이면 산소가 찬다. 비워 두면 항상 기지 밖(전투장)")]
    [SerializeField] private BaseInteriorZone safeZone;
    [Tooltip("기지 안에서 1초에 차는 양. 20이면 5초 만에 가득 찬다")]
    [SerializeField] private float refillPerSecond = 20f;

    [Header("기지 밖")]
    [Tooltip("1초에 줄어드는 양. 0.75면 총량 90이 약 2분에 바닥난다")]
    [SerializeField] private float drainPerSecond = 0.75f;
    [Tooltip("산소가 바닥났을 때 1초에 닳는 체력")]
    [SerializeField] private float suffocateDamagePerSecond = 4f;
    [SerializeField] private float lowThreshold = 25f;

    [Header("멀리 나갈수록 더 빨리 닳는다 (정문에서의 거리 기준)")]
    [Tooltip("이 거리 안에서는 기본 속도(1배)")]
    [SerializeField] private float nearDistance = 40f;
    [Tooltip("이 거리 이상이면 가장 빨리 닳는다")]
    [SerializeField] private float farDistance = 250f;
    [Tooltip("가장 먼 곳에서 기본 속도의 몇 배로 닳는가")]
    [SerializeField] private float farMultiplier = 2.5f;

    [Header("기지에서 쓰러졌을 때(전투 씬이 아닐 때)")]
    [Tooltip("체력이 0이 되면 이 시간 뒤에 씬을 다시 불러와 처음부터 시작한다")]
    [SerializeField] private float respawnDelay = 3f;

    public event Action Low;
    public event Action Empty;
    public event Action Died;

    public bool IsInside { get; private set; }

    /// <summary>담장 안쪽(앞마당 포함)에 있는가. 시점, 무기, 음악, 화면을 바꾸는 데 쓴다</summary>
    public bool IsInCompound => safeZone != null && safeZone.ContainsCompound(transform.position);

    /// <summary>지금 이 순간 산소가 차는 기지 안(홀과 방)에 있는가 (Update 순서와 상관없이 바로 계산한다)</summary>
    public bool IsInsideNow => safeZone != null && safeZone.Contains(transform.position);

    private BaseGate gate;
    private bool lowShown;
    private bool emptyShown;
    private bool respawning;
    private float nextAlarmTime;

    private void Update()
    {
        PlayerStatus status = PlayerStatus.Instance;
        BattlePlayer battlePlayer = BattlePlayer.Instance;
        if (status == null) return;
        if (battlePlayer != null && battlePlayer.IsDead) return;
        if (respawning) return;

        // 담장 안(앞마당 포함)에서는 산소가 줄지 않는다. 채워지지도 않는다 — 산소는 제작대에서 만든 산소통으로만 채운다.
        IsInside = IsInCompound;

        if (IsInside)
        {
            if (refillPerSecond > 0f) status.ModifyOxygen(refillPerSecond * Time.deltaTime);
            if (status.CurrentOxygen > lowThreshold) { lowShown = false; emptyShown = false; }
            return;
        }

        status.ModifyOxygen(-drainPerSecond * DistanceMultiplier() * Time.deltaTime);
        float oxygen = status.CurrentOxygen;

        // 산소통을 써서 다시 넉넉해지면, 다음에 또 부족해질 때 경고가 다시 뜨게 한다
        if (oxygen > lowThreshold) { lowShown = false; emptyShown = false; }

        // 부족하면 삐삐 경고음 (바닥나면 더 자주)
        if (oxygen <= lowThreshold && Time.time >= nextAlarmTime)
        {
            nextAlarmTime = Time.time + (oxygen <= 0f ? 1.5f : 4f);
            Sfx.Play("o2_alarm");
        }

        if (!lowShown && oxygen <= lowThreshold)
        {
            lowShown = true;
            Low?.Invoke();
        }

        if (oxygen <= 0f)
        {
            if (!emptyShown)
            {
                emptyShown = true;
                Empty?.Invoke();
            }

            float damage = suffocateDamagePerSecond * Time.deltaTime;
            if (battlePlayer != null) battlePlayer.DrainHealth(damage);
            else status.ModifyHealth(-damage);

            // 전투 씬이 아니면(기지 주변) 체력이 0일 때 직접 다시 시작시킨다
            if (battlePlayer == null && status.CurrentHealth <= 0f)
            {
                respawning = true;
                Died?.Invoke();
                Invoke(nameof(Respawn), respawnDelay);
            }
        }
    }

    /// <summary>정문에서 멀어질수록 산소가 더 빨리 닳는다 (가까우면 1배, 멀면 최대 farMultiplier배)</summary>
    public float DistanceMultiplier()
    {
        if (gate == null) gate = FindAnyObjectByType<BaseGate>();
        if (gate == null) return 1f;

        Vector3 diff = transform.position - gate.transform.position;
        diff.y = 0f;
        float k = Mathf.InverseLerp(nearDistance, farDistance, diff.magnitude);
        return Mathf.Lerp(1f, farMultiplier, k);
    }

    private void Respawn()
    {
        LoadingScreen.Load(SceneManager.GetActiveScene().name);
    }
}

using System;
using UnityEngine;

/// <summary>
/// 전투장의 산소. 기지에서 가득 채우고 출발하고, 전투 중에는 조금씩 줄어든다.
/// 다 떨어지면 체력이 닳는다. 기지(모니터 방)로 돌아가면 다시 가득 찬다.
/// 산소 수치와 막대는 기존 상태창(PlayerStatus)을 그대로 쓴다.
/// </summary>
public class BattleOxygen : MonoBehaviour
{
    [Header("줄어드는 속도")]
    [Tooltip("1초에 줄어드는 양. 0.7이면 약 2분 20초에 바닥난다")]
    [SerializeField] private float drainPerSecond = 0.7f;

    [Header("산소가 바닥났을 때")]
    [Tooltip("1초에 닳는 체력")]
    [SerializeField] private float suffocateDamagePerSecond = 4f;

    [Header("경고")]
    [SerializeField] private float lowThreshold = 25f;

    public event Action Low;
    public event Action Empty;

    private bool lowShown;
    private bool emptyShown;

    private void Update()
    {
        PlayerStatus status = PlayerStatus.Instance;
        BattlePlayer player = BattlePlayer.Instance;
        if (status == null || player == null || player.IsDead) return;

        status.ModifyOxygen(-drainPerSecond * Time.deltaTime);

        float oxygen = status.CurrentOxygen;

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
            player.DrainHealth(suffocateDamagePerSecond * Time.deltaTime);
        }
    }
}

using UnityEngine;

/// <summary>
/// 플레이어가 다니는 곳을 지도에 밝힌다. 플레이어 오브젝트에 붙인다.
/// 기지 둘레는 처음부터 밝혀 둔다.
/// </summary>
public class MapFogTracker : MonoBehaviour
{
    [Tooltip("내 둘레 이 거리 안이 지도에 밝혀진다")]
    [SerializeField] private float revealRadius = 110f;
    [Tooltip("기지 둘레는 처음부터 이만큼 밝혀 둔다")]
    [SerializeField] private float baseRevealRadius = 150f;
    [SerializeField] private float interval = 0.3f;

    private float next;

    private void Start()
    {
        MapFog.Reveal(Vector3.zero, baseRevealRadius);
    }

    private void Update()
    {
        if (Time.time < next) return;
        next = Time.time + interval;
        MapFog.Reveal(transform.position, revealRadius);
    }
}

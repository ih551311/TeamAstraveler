using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 전투장 곳곳에 놓는 적 스포너. 이 자리 주변에 적을 몇 마리 내놓고,
/// 죽어서 모자라면 시간이 지난 뒤 하나씩 다시 내놓는다(플레이어가 가까이 있을 땐 내놓지 않는다).
/// 씬의 Spawners 아래에 여러 개 놓아 두고, 위치를 옮기거나 숫자를 바꿔서 쓴다.
/// </summary>
public class BattleSpawner : MonoBehaviour
{
    [Tooltip("이 스포너가 내놓을 적 (여러 개면 무작위로 고른다)")]
    [SerializeField] private GameObject[] enemyPrefabs;
    [Tooltip("이 스포너가 동시에 둘 수 있는 적 수")]
    [SerializeField] private int maxAlive = 2;
    [Tooltip("적이 퍼져서 나오는 반지름")]
    [SerializeField] private float radius = 18f;
    [Tooltip("적이 모자랄 때 하나를 다시 내놓는 데 걸리는 시간(초)")]
    [SerializeField] private float respawnSeconds = 30f;
    [Tooltip("플레이어가 이 거리 안에 있으면 새 적을 내놓지 않는다(눈앞에서 갑자기 생기지 않게)")]
    [SerializeField] private float minPlayerDistance = 50f;
    [Tooltip("같은 스포너의 적끼리 최소 이만큼은 떨어져서 나온다")]
    [SerializeField] private float minSeparation = 16f;
    [Tooltip("시작할 때 바로 가득 채울지")]
    [SerializeField] private bool fillAtStart = true;

    [Header("멀리 있으면 쉬기 (맵이 넓어서 가까운 곳만 움직이게)")]
    [Tooltip("플레이어가 이 거리 안에 있을 때만 적을 내놓는다")]
    [SerializeField] private float activeRange = 420f;
    [Tooltip("플레이어가 이보다 멀어지면 이 스포너의 적을 치운다. 가까이 오면 다시 내놓는다")]
    [SerializeField] private float despawnRange = 540f;

    private readonly List<BattleEnemy> alive = new List<BattleEnemy>();
    private float timer;

    private bool initialFillPending;

    private void Start()
    {
        initialFillPending = fillAtStart;
    }

    private void Update()
    {
        alive.RemoveAll(e => e == null);

        // 플레이어가 멀리 있으면 쉰다: 아주 멀면 적을 치우고, 조금 멀면 새로 내놓지 않는다
        BattlePlayer pl = BattlePlayer.Instance;
        if (pl != null)
        {
            Vector3 away = pl.transform.position - transform.position;
            away.y = 0f;
            float d = away.magnitude;
            if (d > despawnRange)
            {
                if (alive.Count > 0)
                {
                    foreach (BattleEnemy e in alive) if (e != null) Destroy(e.gameObject);
                    alive.Clear();
                }
                initialFillPending = true;
                timer = 0f;
                return;
            }
            if (d > activeRange) return;
        }

        // 처음에는 플레이어가 멀리 있을 때 가득 채운다 (시작 위치 가까이에서 갑자기 생기지 않게)
        if (initialFillPending)
        {
            if (!PlayerIsFar()) return;
            initialFillPending = false;
            for (int i = alive.Count; i < maxAlive; i++) SpawnOne();
            return;
        }

        if (alive.Count >= maxAlive)
        {
            timer = 0f;
            return;
        }

        timer += Time.deltaTime;
        if (timer < respawnSeconds) return;
        if (!PlayerIsFar()) return;

        timer = 0f;
        SpawnOne();
    }

    private bool PlayerIsFar()
    {
        BattlePlayer player = BattlePlayer.Instance;
        if (player == null || player.IsDead) return false;

        Vector3 diff = player.transform.position - transform.position;
        diff.y = 0f;
        return diff.magnitude >= minPlayerDistance;
    }

    private void SpawnOne()
    {
        if (enemyPrefabs == null || enemyPrefabs.Length == 0) return;

        GameObject prefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Length)];
        if (prefab == null) return;

        // 반지름 안에서 땅 위의 자리를 찾는다 (스포너 한가운데에 겹치지 않게 조금 떨어뜨린다)
        Vector3 position = transform.position;
        for (int tries = 0; tries < 12; tries++)
        {
            Vector2 offset = Random.insideUnitCircle * radius;
            if (offset.magnitude < radius * 0.25f) continue;

            Vector3 top = transform.position + new Vector3(offset.x, 300f, offset.y);
            if (!Physics.Raycast(top, Vector3.down, out RaycastHit hit, 700f, ~0, QueryTriggerInteraction.Ignore)) continue;
            if (hit.normal.y < 0.8f) continue;                       // 너무 가파른 곳은 피한다
            if (hit.collider.GetComponentInParent<BattleEnemy>() != null) continue;
            if (TooCloseToOwnEnemy(hit.point)) continue;

            position = hit.point;
            break;
        }

        GameObject go = Instantiate(prefab, position + Vector3.up * 1f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        BattleEnemy enemy = go.GetComponent<BattleEnemy>();
        if (enemy != null) alive.Add(enemy);
    }

    private bool TooCloseToOwnEnemy(Vector3 point)
    {
        foreach (BattleEnemy e in alive)
        {
            if (e == null) continue;
            Vector3 d = e.transform.position - point;
            d.y = 0f;
            if (d.magnitude < minSeparation) return true;
        }
        return false;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.4f, 0.3f, 0.9f);
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 1f, 2f);
        Gizmos.color = new Color(1f, 0.4f, 0.3f, 0.25f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}

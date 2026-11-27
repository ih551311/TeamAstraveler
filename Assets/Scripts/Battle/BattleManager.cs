using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using GameFramework.Gameplay;

/// <summary>
/// 전투 씬 진행. 적을 여러 무리로 배치하고, 부족하면 조금씩 다시 채운다.
/// 화면(HUD)은 씬의 Canvas에 만들어 둔 오브젝트를 연결해서 쓴다.
/// </summary>
public class BattleManager : MonoBehaviour
{
    private static BattleManager instance;

    [Header("돌아갈 씬")]
    [SerializeField] private string returnSceneName = "TestScene";
    [SerializeField] private float returnDelayAfterDeath = 3f;

    [Header("적 배치")]
    [SerializeField] private GameObject[] enemyPrefabs;
    [SerializeField] private int campCount = 6;
    [SerializeField] private int enemiesPerCamp = 3;
    [SerializeField] private float campRadius = 14f;
    [SerializeField] private float arenaHalfSize = 130f;
    [Tooltip("전투장의 가운데 위치 (지형 맵은 모서리가 기준이라 가운데를 적어 준다)")]
    [SerializeField] private Vector3 arenaCenter = Vector3.zero;
    [Tooltip("플레이어 시작 위치에서 이 거리 안에는 적을 놓지 않는다")]
    [SerializeField] private float safeRadius = 55f;
    [SerializeField] private int maxAlive = 14;
    [SerializeField] private float respawnInterval = 8f;
    [SerializeField] private int randomSeed = 7;

    [Header("우주 재료 (문을 여는 데 쓴다)")]
    [Tooltip("화면에 개수를 보여 줄 재료의 id (운석, 얼음, 고철, 유기물)")]
    [SerializeField] private string[] materialItemIds = { "MAT_001", "MAT_002", "MAT_003", "MAT_004", "MAT_005", "MAT_006", "MAT_007", "MAT_008", "MAT_009", "MAT_010" };
    [Tooltip("바닥에 놓일 수 있는 재료. 같은 id를 여러 번 적으면 그만큼 자주 나온다 (운석은 문에 5개 필요해서 두 번). 나머지는 거미에게서만 나온다")]
    [SerializeField] private string[] nodeItemIds = { "MAT_001", "MAT_002", "MAT_003", "MAT_005", "MAT_006", "MAT_007", "MAT_008" };
    [Tooltip("바닥에 놓아 두는 재료 덩어리 수와 다시 채우는 간격(초)")]
    [SerializeField] private int resourceNodeCount = 24;
    [SerializeField] private float resourceRespawnInterval = 10f;

    [Header("화면 (Canvas에 만들어 둔 것)")]
    [SerializeField] private Image hpFill;
    [SerializeField] private TextMeshProUGUI hpText;
    [SerializeField] private TextMeshProUGUI keyText;
    [SerializeField] private TextMeshProUGUI killText;
    [SerializeField] private TextMeshProUGUI weaponText;
    [Tooltip("총을 들었을 때만 보이는 조준점")]
    [SerializeField] private GameObject crosshair;
    [SerializeField] private TextMeshProUGUI promptText;
    [SerializeField] private TextMeshProUGUI noticeText;
    [SerializeField] private GameObject deathPanel;

    private int kills;
    private float resourceTimer;
    private float noticeTimer;
    private float respawnTimer;
    private Vector3 startPosition;
    private readonly Dictionary<Object, string> prompts = new Dictionary<Object, string>();

    public static void SetPrompt(Object owner, string text)
    {
        if (instance == null) return;
        instance.SetPromptInternal(owner, text);
    }

    private void SetPromptInternal(Object owner, string text)
    {
        if (string.IsNullOrEmpty(text)) prompts.Remove(owner);
        else prompts[owner] = text;

        if (promptText == null) return;

        string show = "";
        foreach (string s in prompts.Values) { show = s; break; }
        promptText.text = show;
        promptText.gameObject.SetActive(show != "");
    }

    private void Awake()
    {
        instance = this;
        Time.timeScale = 1f;

        // 모니터 방에서 넘어온 EventSystem이 없으면 버튼과 클릭이 안 먹으니 하나 만들어 둔다
        if (UnityEngine.EventSystems.EventSystem.current == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
        BattleEnemy.Died -= OnEnemyDied;
        ResourceDrop.Collected -= OnResourceCollected;
    }

    private void Start()
    {
        GameObject player = GameObject.FindWithTag("Player");
        startPosition = player != null ? player.transform.position : Vector3.zero;

        BattleEnemy.Died += OnEnemyDied;
        ResourceDrop.Collected += OnResourceCollected;

        if (BattlePlayer.Instance != null)
        {
            BattlePlayer.Instance.Changed += RefreshHud;
            BattlePlayer.Instance.Died += OnPlayerDied;
            BattlePlayer.Instance.WeaponChanged += RefreshHud;
        }

        OxygenSystem oxygen = FindFirstObjectByType<OxygenSystem>();
        if (oxygen != null)
        {
            oxygen.Low += () => ShowNotice("산소가 부족해요! 출구로 돌아가 충전하세요", 3.5f);
            oxygen.Empty += () => ShowNotice("산소가 바닥났어요! 체력이 닳고 있어요", 4f);
        }

        if (deathPanel != null) deathPanel.SetActive(false);
        if (noticeText != null) noticeText.gameObject.SetActive(false);
        if (promptText != null) promptText.gameObject.SetActive(false);

        SpawnCamps();
        SpawnResourceNodes(resourceNodeCount);
        RefreshHud();
    }

    private void Update()
    {
        if (noticeTimer > 0f)
        {
            noticeTimer -= Time.deltaTime;
            if (noticeTimer <= 0f && noticeText != null) noticeText.gameObject.SetActive(false);
        }

        // 바닥의 재료도 주워 가면 조금씩 다시 놓는다
        resourceTimer += Time.deltaTime;
        if (resourceTimer >= resourceRespawnInterval)
        {
            resourceTimer = 0f;
            if (FindObjectsByType<ResourceDrop>(FindObjectsSortMode.None).Length < resourceNodeCount) SpawnResourceNodes(1);
        }

        // 적이 줄어들면 조금씩 다시 채운다
        respawnTimer += Time.deltaTime;
        if (respawnTimer >= respawnInterval)
        {
            respawnTimer = 0f;
            if (BattleEnemy.AliveCount < maxAlive && BattlePlayer.Instance != null && !BattlePlayer.Instance.IsDead)
                SpawnOne(RandomFarPosition(BattlePlayer.Instance.transform.position, 40f));
        }
    }

    // ===================== 적 배치 =====================

    private void SpawnCamps()
    {
        if (enemyPrefabs == null || enemyPrefabs.Length == 0) return;

        Random.State saved = Random.state;
        Random.InitState(randomSeed);

        for (int c = 0; c < campCount; c++)
        {
            Vector3 center = RandomFarPosition(startPosition, safeRadius);

            for (int i = 0; i < enemiesPerCamp; i++)
            {
                Vector2 offset = Random.insideUnitCircle * campRadius;
                SpawnOne(center + new Vector3(offset.x, 0f, offset.y));
            }
        }

        Random.state = saved;
    }

    private Vector3 RandomFarPosition(Vector3 from, float minDistance)
    {
        float limit = arenaHalfSize - 12f;

        for (int tries = 0; tries < 40; tries++)
        {
            float x = arenaCenter.x + Random.Range(-limit, limit);
            float z = arenaCenter.z + Random.Range(-limit, limit);

            Vector3 flat = new Vector3(x - from.x, 0f, z - from.z);
            if (flat.magnitude < minDistance) continue;

            // 하늘에서 아래로 쏴서 땅 높이를 찾는다 (언덕이 있는 맵도 된다)
            Vector3 top = new Vector3(x, arenaCenter.y + 600f, z);
            if (!Physics.Raycast(top, Vector3.down, out RaycastHit hit, 1200f, ~0, QueryTriggerInteraction.Ignore)) continue;
            if (hit.normal.y < 0.8f) continue;                 // 너무 가파른 곳은 피한다
            if (hit.collider.GetComponentInParent<BattleEnemy>() != null) continue;

            // 바위나 기둥 안쪽은 피한다
            if (Physics.CheckSphere(hit.point + Vector3.up * 9f, 6f, ~0, QueryTriggerInteraction.Ignore)) continue;
            return hit.point;
        }

        return arenaCenter;
    }

    // 바닥에 재료 덩어리를 흩어 놓는다 (돌아다니며 줍는 탐험 요소)
    private void SpawnResourceNodes(int count)
    {
        if (nodeItemIds == null || nodeItemIds.Length == 0) return;

        for (int i = 0; i < count; i++)
        {
            Vector3 pos = RandomFarPosition(startPosition, 25f);
            string id = nodeItemIds[Random.Range(0, nodeItemIds.Length)];
            ResourceDrop.Spawn(pos + Vector3.up * 1.5f, id, 1, 9f);
        }
    }

    private void SpawnOne(Vector3 position)
    {
        GameObject prefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Length)];

        // 땅 위에 놓는다 (무리 주변 위치는 높이가 다를 수 있다)
        if (Physics.Raycast(new Vector3(position.x, position.y + 300f, position.z), Vector3.down, out RaycastHit hit, 700f, ~0, QueryTriggerInteraction.Ignore))
            position = hit.point;

        Instantiate(prefab, position + Vector3.up * 1f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
    }

    // ===================== 이벤트 =====================

    private void OnEnemyDied(BattleEnemy enemy)
    {
        kills++;
        RefreshHud();
    }

    private void OnResourceCollected(string itemId, int amount)
    {
        // 얻은 재료 알림은 PickupToast(화면 오른쪽)가 띄운다
        RefreshHud();
    }

    private static string DisplayName(string itemId)
    {
        InventoryManager inventory = InventoryManager.Instance;
        var data = inventory != null && inventory.Database != null ? inventory.Database.Get(itemId) : null;
        return data != null && !string.IsNullOrEmpty(data.displayName) ? data.displayName : itemId;
    }

    private void OnPlayerDied()
    {
        if (deathPanel != null) deathPanel.SetActive(true);
        Invoke(nameof(ReturnToHub), returnDelayAfterDeath);
    }

    private void ReturnToHub()
    {
        SceneManager.LoadScene(returnSceneName);
    }

    private void ShowNotice(string text, float seconds = 1.6f)
    {
        if (noticeText == null) return;
        noticeText.text = text;
        noticeText.gameObject.SetActive(true);
        noticeTimer = seconds;
    }

    // ===================== 화면 =====================

    private void RefreshHud()
    {
        BattlePlayer player = BattlePlayer.Instance;

        if (player != null)
        {
            if (hpFill != null) hpFill.fillAmount = player.MaxHp > 0f ? player.Hp / player.MaxHp : 0f;
            if (hpText != null) hpText.text = "체력 " + Mathf.CeilToInt(player.Hp) + " / " + Mathf.CeilToInt(player.MaxHp);
        }

        if (keyText != null)
        {
            var sb = new System.Text.StringBuilder();
            foreach (string id in materialItemIds)
            {
                if (sb.Length > 0) sb.Append("   ");
                int n = InventoryManager.Instance != null ? InventoryManager.Instance.GetCount(id) : 0;
                sb.Append(DisplayName(id)).Append(" ").Append(n);
            }
            keyText.text = sb.ToString();
        }

        if (killText != null) killText.text = "처치 " + kills;

        if (weaponText != null && player != null && player.CurrentWeapon != null)
            weaponText.text = "무기  " + player.CurrentWeapon.displayName + "   (Q 바꾸기)";

        if (crosshair != null)
            crosshair.SetActive(player != null && player.CurrentWeapon != null && player.CurrentWeapon.ranged);
    }
}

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
    [SerializeField] private string returnSceneName = "MoonBaseScene";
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

    [Header("적 무리 습격 (적을 잡으면 가끔 무리가 몰려온다)")]
    [Tooltip("적 하나를 잡았을 때 무리가 몰려올 확률. 0.2면 다섯 번에 한 번")]
    [Range(0f, 1f)] [SerializeField] private float hordeChance = 0.2f;
    [SerializeField] private int hordeSize = 4;
    [Tooltip("적을 잡고 이 시간(초) 뒤에 몰려온다")]
    [SerializeField] private float hordeDelay = 1.5f;
    [Tooltip("플레이어에서 이 거리 사이의 둘레에 나타난다 (적이 알아채는 거리 65보다 가까워야 바로 쫓아온다)")]
    [SerializeField] private float hordeMinDistance = 30f;
    [SerializeField] private float hordeMaxDistance = 50f;
    [Tooltip("무리로 나온 적이 플레이어에게서 이보다 멀어지면 치운다")]
    [SerializeField] private float hordeDespawnDistance = 300f;

    [Header("우주 재료 (문을 여는 데 쓴다)")]
    [Tooltip("화면에 개수를 보여 줄 재료의 id. 재료는 적을 잡을 때만 떨어진다(바닥에 그냥 놓인 재료는 없다)")]
    [SerializeField] private string[] materialItemIds = { "MAT_001", "MAT_002", "MAT_003", "MAT_004", "MAT_005", "MAT_006", "MAT_007", "MAT_008", "MAT_009", "MAT_010" };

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

    private OxygenSystem oxygenSystem;
    private bool InBase => oxygenSystem != null && oxygenSystem.IsInCompound;

    private BaseInteriorZone baseZone;
    private bool hordeRunning;
    private readonly List<BattleEnemy> hordeEnemies = new List<BattleEnemy>();

    private int kills;
    private float noticeTimer;
    private float respawnTimer;
    private Vector3 startPosition;
    private readonly Dictionary<Object, string> prompts = new Dictionary<Object, string>();

    /// <summary>화면 아래쪽에 짧은 안내 글자를 띄운다 (산소통을 썼을 때 같은 알림)</summary>
    public static void Notice(string text, float seconds = 1.6f)
    {
        if (instance != null) instance.ShowNotice(text, seconds);
    }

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

        // 산소 경고 글자는 기지의 OxygenNotice가 띄운다
        oxygenSystem = FindFirstObjectByType<OxygenSystem>();
        baseZone = FindFirstObjectByType<BaseInteriorZone>();

        if (deathPanel != null) deathPanel.SetActive(false);
        if (noticeText != null) noticeText.gameObject.SetActive(false);
        if (promptText != null) promptText.gameObject.SetActive(false);

        SpawnCamps();
        RefreshHud();
    }

    private void Update()
    {
        // 기지 안에서는 전투용 화면(무기 이름, 처치 수, 조준점)을 숨긴다
        bool inBase = InBase;
        if (killText != null && killText.gameObject.activeSelf == inBase) killText.gameObject.SetActive(!inBase);
        if (inBase && crosshair != null && crosshair.activeSelf) crosshair.SetActive(false);
        else if (!inBase) RefreshCrosshair();

        if (noticeTimer > 0f)
        {
            noticeTimer -= Time.deltaTime;
            if (noticeTimer <= 0f && noticeText != null) noticeText.gameObject.SetActive(false);
        }

        // 적이 줄어들면 조금씩 다시 채운다
        respawnTimer += Time.deltaTime;
        if (respawnTimer >= respawnInterval)
        {
            respawnTimer = 0f;
            CleanupHorde();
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

    private BattleEnemy SpawnOne(Vector3 position)
    {
        GameObject prefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Length)];

        // 땅 위에 놓는다 (무리 주변 위치는 높이가 다를 수 있다)
        if (Physics.Raycast(new Vector3(position.x, position.y + 300f, position.z), Vector3.down, out RaycastHit hit, 700f, ~0, QueryTriggerInteraction.Ignore))
            position = hit.point;

        GameObject go = Instantiate(prefab, position + Vector3.up * 1f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        return go.GetComponent<BattleEnemy>();
    }

    // ===================== 적 무리 습격 =====================

    private bool CanHorde()
    {
        BattlePlayer player = BattlePlayer.Instance;
        return player != null && !player.IsDead && !InBase && enemyPrefabs != null && enemyPrefabs.Length > 0;
    }

    // 적을 잡은 뒤 잠깐 조용하다가, 플레이어 둘레에서 한 마리씩 나타나 몰려온다
    private System.Collections.IEnumerator Horde()
    {
        hordeRunning = true;
        yield return new WaitForSeconds(hordeDelay);

        if (CanHorde()) ShowNotice("…무언가 몰려온다", 3f);

        for (int i = 0; i < hordeSize && CanHorde(); i++)
        {
            if (TryHordePosition(BattlePlayer.Instance.transform.position, out Vector3 position))
            {
                BattleEnemy enemy = SpawnOne(position);
                if (enemy != null)
                {
                    enemy.fromHorde = true;
                    hordeEnemies.Add(enemy);
                }
            }
            yield return new WaitForSeconds(0.3f);
        }

        hordeRunning = false;
    }

    // 플레이어 둘레의 고리에서 설 수 있는 땅을 찾는다 (기지 담장 안, 가파른 곳, 바위 속은 피한다)
    private bool TryHordePosition(Vector3 center, out Vector3 position)
    {
        for (int tries = 0; tries < 12; tries++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float distance = Random.Range(hordeMinDistance, hordeMaxDistance);
            Vector3 top = center + new Vector3(Mathf.Cos(angle) * distance, 300f, Mathf.Sin(angle) * distance);

            if (!Physics.Raycast(top, Vector3.down, out RaycastHit hit, 700f, ~0, QueryTriggerInteraction.Ignore)) continue;
            if (hit.normal.y < 0.8f) continue;
            if (hit.collider.GetComponentInParent<BattleEnemy>() != null) continue;
            if (baseZone != null && baseZone.ContainsCompound(hit.point)) continue;
            if (Physics.CheckSphere(hit.point + Vector3.up * 9f, 6f, ~0, QueryTriggerInteraction.Ignore)) continue;

            position = hit.point;
            return true;
        }

        position = center;
        return false;
    }

    // 무리로 나온 적은 스포너가 관리하지 않으니, 플레이어가 멀리 달아나면 여기서 치운다
    private void CleanupHorde()
    {
        hordeEnemies.RemoveAll(e => e == null);
        BattlePlayer player = BattlePlayer.Instance;
        if (player == null) return;

        for (int i = hordeEnemies.Count - 1; i >= 0; i--)
        {
            Vector3 diff = hordeEnemies[i].transform.position - player.transform.position;
            diff.y = 0f;
            if (diff.magnitude <= hordeDespawnDistance) continue;

            Destroy(hordeEnemies[i].gameObject);
            hordeEnemies.RemoveAt(i);
        }
    }

    // ===================== 이벤트 =====================

    private void OnEnemyDied(BattleEnemy enemy)
    {
        kills++;
        RefreshHud();

        // 무리로 나온 적을 잡았을 때는 또 부르지 않는다 (끝없이 불어나지 않게)
        if (!enemy.fromHorde && !hordeRunning && CanHorde() && Random.value < hordeChance)
            StartCoroutine(Horde());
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
        LoadingScreen.Load(returnSceneName);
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

        // 들고 있는 무기 이름은 핫바가 칸을 고를 때 보여 준다
        if (weaponText != null) weaponText.gameObject.SetActive(false);

        RefreshCrosshair();
    }

    private void RefreshCrosshair()
    {
        BattlePlayer player = BattlePlayer.Instance;
        if (crosshair == null) return;
        bool show = !InBase && player != null && player.CurrentWeapon != null && player.CurrentWeapon.ranged;
        if (crosshair.activeSelf != show) crosshair.SetActive(show);
    }
}

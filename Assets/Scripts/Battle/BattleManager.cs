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
    [Tooltip("플레이어 시작 위치에서 이 거리 안에는 적을 놓지 않는다")]
    [SerializeField] private float safeRadius = 55f;
    [SerializeField] private int maxAlive = 14;
    [SerializeField] private float respawnInterval = 8f;
    [SerializeField] private int randomSeed = 7;

    [Header("열쇠")]
    [SerializeField] private string keyItemId = "KEY_001";

    [Header("화면 (Canvas에 만들어 둔 것)")]
    [SerializeField] private Image hpFill;
    [SerializeField] private TextMeshProUGUI hpText;
    [SerializeField] private TextMeshProUGUI keyText;
    [SerializeField] private TextMeshProUGUI killText;
    [SerializeField] private TextMeshProUGUI promptText;
    [SerializeField] private TextMeshProUGUI noticeText;
    [SerializeField] private GameObject deathPanel;

    private int kills;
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
        KeyDrop.Collected -= OnKeyCollected;
    }

    private void Start()
    {
        GameObject player = GameObject.FindWithTag("Player");
        startPosition = player != null ? player.transform.position : Vector3.zero;

        BattleEnemy.Died += OnEnemyDied;
        KeyDrop.Collected += OnKeyCollected;

        if (BattlePlayer.Instance != null)
        {
            BattlePlayer.Instance.Changed += RefreshHud;
            BattlePlayer.Instance.Died += OnPlayerDied;
        }

        if (deathPanel != null) deathPanel.SetActive(false);
        if (noticeText != null) noticeText.gameObject.SetActive(false);
        if (promptText != null) promptText.gameObject.SetActive(false);

        SpawnCamps();
        RefreshHud();
    }

    private void Update()
    {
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

        for (int tries = 0; tries < 30; tries++)
        {
            Vector3 pos = new Vector3(Random.Range(-limit, limit), 0f, Random.Range(-limit, limit));
            Vector3 flat = pos - from;
            flat.y = 0f;
            if (flat.magnitude < minDistance) continue;
            // 바닥에 닿지 않게 높이 띄워서, 기둥 같은 것이 있는 자리만 피한다
            if (Physics.CheckSphere(pos + Vector3.up * 9f, 6f, ~0, QueryTriggerInteraction.Ignore)) continue;
            return pos;
        }

        return new Vector3(limit * 0.5f, 0f, limit * 0.5f);
    }

    private void SpawnOne(Vector3 position)
    {
        GameObject prefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Length)];
        Instantiate(prefab, position + Vector3.up * 1f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
    }

    // ===================== 이벤트 =====================

    private void OnEnemyDied(BattleEnemy enemy)
    {
        kills++;
        RefreshHud();
    }

    private void OnKeyCollected(string itemId, int amount)
    {
        RefreshHud();
        ShowNotice("열쇠 조각 +" + amount);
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

    private void ShowNotice(string text)
    {
        if (noticeText == null) return;
        noticeText.text = text;
        noticeText.gameObject.SetActive(true);
        noticeTimer = 1.6f;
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
            int keys = InventoryManager.Instance != null ? InventoryManager.Instance.GetCount(keyItemId) : 0;
            keyText.text = "열쇠 조각 " + keys;
        }

        if (killText != null) killText.text = "처치 " + kills;
    }
}

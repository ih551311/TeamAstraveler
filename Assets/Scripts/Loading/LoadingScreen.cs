using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 씬을 옮길 때 나오는 로딩 화면. "로딩 중..." 글자 옆에서 2D 우주인이 걷는다.
/// 씬을 옮길 때는 SceneManager.LoadScene 대신 LoadingScreen.Load("씬이름")을 쓴다.
/// 화면은 Canvas로 만들어 둔 프리팹(Resources/UI/LoadingScreen)을 쓴다. (Tools > 로딩 화면 만들기)
/// </summary>
public class LoadingScreen : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private Image character;
    [SerializeField] private TextMeshProUGUI label;
    [Tooltip("글자 뒤에 깔리는 그림자 글자 (글자가 배경에서 또렷하게 보이게)")]
    [SerializeField] private TextMeshProUGUI shadowLabel;
    [Tooltip("우주인 발밑 그림자")]
    [SerializeField] private RectTransform footShadow;
    [Tooltip("걷는 동작 그림. 이 순서대로 돌아간다")]
    [SerializeField] private Sprite[] frames;

    [Header("속도")]
    [SerializeField] private float frameSeconds = 0.14f;
    [Tooltip("짧게 끝나는 씬도 이 시간 동안은 보여 준다")]
    [SerializeField] private float minSeconds = 1.2f;
    [SerializeField] private float fadeSeconds = 0.25f;

    private static LoadingScreen instance;
    private static bool loading;

    // 걷는 모습이 자연스럽게 이어지도록 1-2-3-2 순서로 돈다
    private static readonly int[] Cycle = { 0, 1, 2, 1 };

    private bool showing;
    private float animTime;
    private Vector2 characterBasePos;

    public static bool IsLoading => loading;

    public static void Load(string sceneName)
    {
        if (loading) return;

        if (instance == null)
        {
            GameObject prefab = Resources.Load<GameObject>("UI/LoadingScreen");
            if (prefab == null)
            {
                // 로딩 화면 프리팹이 없으면 그냥 옮긴다
                SceneManager.LoadScene(sceneName);
                return;
            }

            GameObject go = Instantiate(prefab);
            go.name = "LoadingScreen";
            DontDestroyOnLoad(go);
            instance = go.GetComponent<LoadingScreen>();
        }

        instance.StartCoroutine(instance.Run(sceneName));
    }

    private void Awake()
    {
        characterBasePos = character.rectTransform.anchoredPosition;
        Hide();
    }

    private void Update()
    {
        if (!showing) return;

        animTime += Time.unscaledDeltaTime;

        // 걷는 그림 바꾸기
        int step = Mathf.FloorToInt(animTime / frameSeconds) % Cycle.Length;
        character.sprite = frames[Mathf.Min(Cycle[step], frames.Length - 1)];

        // 걸을 때마다 몸이 살짝 위아래로
        float bounce = Mathf.Abs(Mathf.Sin(animTime / frameSeconds * Mathf.PI / 2f)) * 10f;
        character.rectTransform.anchoredPosition = characterBasePos + new Vector2(0f, bounce);
        // 로딩중 . .. ...
        int dots = Mathf.FloorToInt(animTime / 0.4f) % 4;
        string text = "로딩 중" + new string('.', dots);
        label.text = text;
        if (shadowLabel != null) shadowLabel.text = text;

        // 발밑 그림자: 몸이 뜰수록 작고 옅어진다
        if (footShadow != null)
        {
            float k = 1f - bounce / 10f * 0.25f;
            footShadow.localScale = new Vector3(k, k, 1f);
        }
    }

    private IEnumerator Run(string sceneName)
    {
        loading = true;
        Time.timeScale = 1f;
        Show();
        yield return null;   // 로딩 화면이 먼저 그려지게 한 프레임 기다린다

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        op.allowSceneActivation = false;

        float elapsed = 0f;
        while (op.progress < 0.9f || elapsed < minSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        op.allowSceneActivation = true;
        while (!op.isDone) yield return null;
        yield return null;
        yield return null;

        // 새 씬이 보이게 로딩 화면을 서서히 지운다
        float t = 0f;
        while (t < fadeSeconds)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = 1f - Mathf.Clamp01(t / fadeSeconds);
            yield return null;
        }

        Hide();
        loading = false;
    }

    private void Show()
    {
        showing = true;
        animTime = 0f;
        group.alpha = 1f;
        group.blocksRaycasts = true;
    }

    private void Hide()
    {
        showing = false;
        group.alpha = 0f;
        group.blocksRaycasts = false;
    }
}

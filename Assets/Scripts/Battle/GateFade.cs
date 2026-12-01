using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 기지 정문을 지나갈 때 잠깐 화면이 어두워졌다 돌아오는 연출. 걷는 건 막지 않는다.
/// 필요할 때 저절로 만들어지니 씬에 따로 놓을 필요가 없다. 글꼴은 로딩 화면 프리팹의 것을 빌려 쓴다.
/// </summary>
public class GateFade : MonoBehaviour
{
    private const float FadeIn = 0.22f;
    private const float Hold = 0.45f;
    private const float FadeOut = 0.4f;

    private static GateFade instance;

    private CanvasGroup group;
    private TextMeshProUGUI label;
    private Coroutine running;

    public static void Play(string message)
    {
        if (LoadingScreen.IsLoading) return;
        if (instance == null) Create();
        instance.Run(message);
    }

    private static void Create()
    {
        GameObject go = new GameObject("GateFade");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GateFade>();

        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 400;   // 로딩 화면보다는 아래
        go.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        ((CanvasScaler)go.GetComponent<CanvasScaler>()).referenceResolution = new Vector2(1920f, 1080f);

        instance.group = go.AddComponent<CanvasGroup>();
        instance.group.alpha = 0f;
        instance.group.blocksRaycasts = false;
        instance.group.interactable = false;

        GameObject bg = new GameObject("Black", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(go.transform, false);
        RectTransform r = (RectTransform)bg.transform;
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
        Image img = bg.GetComponent<Image>();
        img.color = new Color(0.02f, 0.03f, 0.05f, 1f);
        img.raycastTarget = false;

        GameObject text = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        text.transform.SetParent(go.transform, false);
        RectTransform tr = (RectTransform)text.transform;
        tr.anchorMin = new Vector2(0f, 0.5f); tr.anchorMax = new Vector2(1f, 0.5f);
        tr.sizeDelta = new Vector2(0f, 120f);
        instance.label = text.GetComponent<TextMeshProUGUI>();
        instance.label.alignment = TextAlignmentOptions.Center;
        instance.label.fontSize = 44;
        instance.label.color = new Color(0.8f, 0.95f, 1f);
        instance.label.raycastTarget = false;

        // 한글이 나오는 글꼴: 로딩 화면 프리팹이 쓰는 것을 가져온다
        GameObject prefab = Resources.Load<GameObject>("UI/LoadingScreen");
        if (prefab != null)
        {
            TextMeshProUGUI source = prefab.GetComponentInChildren<TextMeshProUGUI>(true);
            if (source != null) instance.label.font = source.font;
        }
    }

    private void Run(string message)
    {
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(Fade(message));
    }

    private IEnumerator Fade(string message)
    {
        label.text = message;

        float t = 0f;
        while (t < FadeIn) { t += Time.unscaledDeltaTime; group.alpha = Mathf.Clamp01(t / FadeIn); yield return null; }
        group.alpha = 1f;

        yield return new WaitForSecondsRealtime(Hold);

        t = 0f;
        while (t < FadeOut) { t += Time.unscaledDeltaTime; group.alpha = 1f - Mathf.Clamp01(t / FadeOut); yield return null; }
        group.alpha = 0f;
        running = null;
    }
}

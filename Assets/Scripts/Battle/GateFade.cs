using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 기지 정문을 지나갈 때 화면이 새까맣게 가려졌다가 천천히 돌아오는 연출. 걷는 건 막지 않는다.
/// 글자나 장식 없이 검은 화면만 쓴다. 필요할 때 저절로 만들어지니 씬에 따로 놓을 필요가 없다.
/// </summary>
public class GateFade : MonoBehaviour
{
    private const float FadeIn = 0.25f;
    private const float Hold = 0.9f;       // 검은 화면으로 있는 시간 (밖이 미리 보이지 않게 충분히)
    private const float FadeOut = 1.1f;    // 밖이 천천히 드러난다

    private static GateFade instance;

    private CanvasGroup group;
    private Coroutine running;
    private bool darkening;

    /// <summary>지금 화면이 어두워지는 중인가 (아직 다 까매지지 않았다). 이 동안에는 시점을 바꾸지 않는다</summary>
    public static bool Darkening => instance != null && instance.darkening;

    public static void Play()
    {
        if (LoadingScreen.IsLoading) return;
        if (instance == null) Create();
        instance.Run();
    }

    private static void Create()
    {
        GameObject go = new GameObject("GateFade");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GateFade>();

        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 400;   // 로딩 화면보다는 아래

        instance.group = go.AddComponent<CanvasGroup>();
        instance.group.alpha = 0f;
        instance.group.blocksRaycasts = false;
        instance.group.interactable = false;

        GameObject bg = new GameObject("Black", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(go.transform, false);
        RectTransform r = (RectTransform)bg.transform;
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
        Image img = bg.GetComponent<Image>();
        img.color = Color.black;
        img.raycastTarget = false;
    }

    private void Run()
    {
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(Fade());
    }

    private IEnumerator Fade()
    {
        darkening = true;
        float t = 0f;
        while (t < FadeIn) { t += Time.unscaledDeltaTime; group.alpha = Mathf.Clamp01(t / FadeIn); yield return null; }
        group.alpha = 1f;
        yield return null;   // 까만 화면이 한 번 그려진 뒤에 시점이 바뀌게
        darkening = false;

        yield return new WaitForSecondsRealtime(Hold);

        t = 0f;
        while (t < FadeOut) { t += Time.unscaledDeltaTime; group.alpha = 1f - Mathf.Clamp01(t / FadeOut); yield return null; }
        group.alpha = 0f;
        running = null;
    }
}

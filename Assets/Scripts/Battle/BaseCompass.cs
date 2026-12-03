using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 화면 위쪽의 기지 방향 표시. 가는 가로줄 위에 작은 마름모가 기지(정문) 쪽을 가리키고, 아래에 거리가 적힌다.
/// 기지가 정면이면 가운데, 왼쪽/오른쪽이면 그쪽으로 치우치고, 등 뒤면 가장자리에 붙는다.
/// 담장 안(기지 안)에서는 숨는다. 씬에 따로 놓을 필요 없이 정문(BaseGate)이 있는 씬에서 저절로 만들어진다.
/// </summary>
public class BaseCompass : MonoBehaviour
{
    private const float HalfWidth = 260f;    // 가로줄 절반 길이 (1920x1080 기준 픽셀)
    private const float TopMargin = 46f;
    private static readonly Color Tint = new Color(1f, 1f, 1f, 0.85f);

    private Transform gate;
    private OxygenSystem oxygen;
    private CanvasGroup group;
    private RectTransform marker;
    private TextMeshProUGUI label;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Spawn();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) { Spawn(); }

    private static void Spawn()
    {
        if (FindAnyObjectByType<BaseGate>() == null || FindAnyObjectByType<BaseCompass>() != null) return;
        new GameObject("BaseCompass").AddComponent<BaseCompass>().Build();
    }

    private void Build()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        // 가로줄
        RectTransform line = NewImage("Line", transform, new Color(1f, 1f, 1f, 0.35f));
        Anchor(line, new Vector2(0f, -TopMargin), new Vector2(HalfWidth * 2f, 2f));

        // 가운데 눈금 (정면)
        RectTransform tick = NewImage("Tick", transform, new Color(1f, 1f, 1f, 0.6f));
        Anchor(tick, new Vector2(0f, -TopMargin), new Vector2(2f, 12f));

        // 기지를 가리키는 마름모
        marker = NewImage("Marker", transform, Tint);
        Anchor(marker, new Vector2(0f, -TopMargin), new Vector2(14f, 14f));
        marker.localRotation = Quaternion.Euler(0f, 0f, 45f);

        // 거리 글자 (마름모를 따라다닌다)
        GameObject textGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(transform, false);
        label = textGo.GetComponent<TextMeshProUGUI>();
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 22;
        label.color = Tint;
        label.raycastTarget = false;
        Anchor((RectTransform)textGo.transform, new Vector2(0f, -TopMargin - 26f), new Vector2(240f, 32f));

        // 한글이 나오는 글꼴: 체력 막대 프리팹이 쓰는 것을 가져온다
        GameObject prefab = Resources.Load<GameObject>("UI/PlayerStatus");
        TextMeshProUGUI source = prefab != null ? prefab.GetComponentInChildren<TextMeshProUGUI>(true) : null;
        if (source != null) label.font = source.font;
    }

    private static RectTransform NewImage(string name, Transform parent, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return (RectTransform)go.transform;
    }

    private static void Anchor(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private void Update()
    {
        if (gate == null)
        {
            BaseGate g = FindAnyObjectByType<BaseGate>();
            if (g == null) { Destroy(gameObject); return; }
            gate = g.transform;
        }
        if (oxygen == null) oxygen = FindAnyObjectByType<OxygenSystem>();

        Camera cam = Camera.main;
        GameObject player = GameObject.FindWithTag("Player");
        bool inside = oxygen != null && oxygen.IsInCompound;
        bool show = cam != null && player != null && !inside && !LoadingScreen.IsLoading;
        group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        if (!show) return;

        Vector3 to = gate.position - player.transform.position;
        to.y = 0f;
        Vector3 fwd = cam.transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.0001f) return;

        // 정면 기준 좌우 각도: 오른쪽이 +, 90도 넘으면 가장자리에 붙인다
        float angle = Vector3.SignedAngle(fwd, to, Vector3.up);
        float x = Mathf.Clamp(angle / 90f, -1f, 1f) * HalfWidth;

        marker.anchoredPosition = new Vector2(x, -TopMargin);
        RectTransform lt = (RectTransform)label.transform;
        lt.anchoredPosition = new Vector2(x, -TopMargin - 26f);
        label.text = "기지 " + Mathf.RoundToInt(to.magnitude) + "m";
    }
}

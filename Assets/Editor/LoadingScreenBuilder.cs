using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 로딩 화면을 Canvas 프리팹(Assets/Resources/UI/LoadingScreen.prefab)으로 만든다.
/// 메뉴: Tools > 로딩 화면 만들기. 걷는 그림 3장은 Assets/Resources/2D Illustration/Loading_Motion 에 있다.
/// 배경은 우주 창가 그림(IMG_0157)이고, 우주인은 그림 아래쪽 돌바닥 위를 걷는다.
/// 모양을 바꾸고 싶으면 프리팹을 직접 열어서 고치면 된다(이 도구를 다시 돌리면 덮어쓴다).
/// </summary>
public static class LoadingScreenBuilder
{
    private const string Path = "Assets/Resources/UI/LoadingScreen.prefab";
    private const string Background = "Assets/Resources/2D Illustration/Title/IMG_0157.png";

    [MenuItem("Tools/로딩 화면 만들기")]
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources/UI")) AssetDatabase.CreateFolder("Assets/Resources", "UI");

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Pretendard/Pretendard-Bold SDF.asset");
        var circle = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Circle.png");

        var frames = new Sprite[3];
        for (int i = 0; i < 3; i++)
        {
            string p = "Assets/Resources/2D Illustration/Loading_Motion/Loading_Motion" + (i + 1) + ".PNG";
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(p)) if (o is Sprite s) frames[i] = s;
        }

        // 맨 위 Canvas (다른 화면 위에 덮고, 1920x1080 기준으로 늘어난다)
        var root = new GameObject("LoadingScreen", typeof(RectTransform));
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5000;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();
        var group = root.AddComponent<CanvasGroup>();

        // 배경: 우주 창가 그림 (화면 전체)
        var bg = Child("Background", root.transform);
        Stretch(bg);
        var bgImg = bg.gameObject.AddComponent<Image>();
        bgImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Background);
        bgImg.color = bgImg.sprite != null ? Color.white : new Color(0.03f, 0.05f, 0.09f, 1f);

        // 바닥 위 위치 (화면 오른쪽 아래 모서리 기준). 돌바닥은 화면 아래 22% 쯤이다.
        const float feetY = 120f;      // 우주인 발이 닿는 높이
        const float charX = -480f;     // 우주인 가운데 (오른쪽 모서리에서 떨어진 거리)
        const float charSize = 210f;

        // 발밑 그림자 (납작한 타원)
        var shadow = Child("FootShadow", root.transform);
        Corner(shadow, new Vector2(charX, feetY - 4f), new Vector2(150f, 26f), new Vector2(0.5f, 0.5f));
        var shadowImg = shadow.gameObject.AddComponent<Image>();
        shadowImg.sprite = circle;
        shadowImg.color = new Color(0.05f, 0.05f, 0.12f, 0.4f);
        shadowImg.raycastTarget = false;

        // 걷는 우주인 (그림이 왼쪽을 보고 있어서 좌우를 뒤집어 오른쪽으로 걷게 한다)
        var ch = Child("Character", root.transform);
        Corner(ch, new Vector2(charX, feetY + charSize * 0.5f - 12f), new Vector2(charSize, charSize), new Vector2(0.5f, 0.5f));
        ch.localScale = new Vector3(-1f, 1f, 1f);
        var chImg = ch.gameObject.AddComponent<Image>();
        chImg.sprite = frames[0];
        chImg.preserveAspect = true;
        chImg.raycastTarget = false;

        // 로딩중... (그림자 글자를 뒤에 하나 더 깔아서 돌바닥 위에서도 또렷하게)
        var textColor = new Color(0.97f, 0.98f, 1f, 1f);
        var shadowText = MakeLabel("LabelShadow", root.transform, font, new Vector2(-60f + 4f, feetY + 46f - 4f), new Color(0.06f, 0.07f, 0.16f, 0.75f));
        var label = MakeLabel("Label", root.transform, font, new Vector2(-60f, feetY + 46f), textColor);

        var screen = root.AddComponent<LoadingScreen>();
        var so = new SerializedObject(screen);
        so.FindProperty("group").objectReferenceValue = group;
        so.FindProperty("character").objectReferenceValue = chImg;
        so.FindProperty("label").objectReferenceValue = label;
        so.FindProperty("shadowLabel").objectReferenceValue = shadowText;
        so.FindProperty("footShadow").objectReferenceValue = shadow;
        var arr = so.FindProperty("frames");
        arr.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, Path);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("[로딩 화면] 프리팹을 만들었다: " + Path);
    }

    // 글자 하나 (오른쪽 아래 모서리 기준, 왼쪽 정렬이라 점이 늘어나도 글자가 안 움직인다)
    private static TextMeshProUGUI MakeLabel(string name, Transform parent, TMP_FontAsset font, Vector2 pos, Color color)
    {
        var rt = Child(name, parent);
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(320f, 110f);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.font = font;
        tmp.text = "로딩 중...";
        tmp.fontSize = 70;
        tmp.alignment = TextAlignmentOptions.Left;
        tmp.color = color;
        tmp.raycastTarget = false;
        tmp.enableWordWrapping = false;
        return tmp;
    }

    private static RectTransform Child(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    // 화면 오른쪽 아래 모서리를 기준으로 놓는다. pos는 모서리에서 떨어진 거리(왼쪽, 위쪽이 음수/양수)
    private static void Corner(RectTransform rt, Vector2 pos, Vector2 size, Vector2 pivot)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }
}

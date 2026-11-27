using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 로딩 화면을 Canvas 프리팹(Assets/Resources/UI/LoadingScreen.prefab)으로 만든다.
/// 메뉴: Tools > 로딩 화면 만들기. 걷는 그림 3장은 Assets/Resources/2D Illustration/Loading_Motion 에 있다.
/// 모양을 바꾸고 싶으면 프리팹을 직접 열어서 고치면 된다(이 도구를 다시 돌리면 덮어쓴다).
/// </summary>
public static class LoadingScreenBuilder
{
    private const string Path = "Assets/Resources/UI/LoadingScreen.prefab";

    [MenuItem("Tools/로딩 화면 만들기")]
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources/UI")) AssetDatabase.CreateFolder("Assets/Resources", "UI");

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Pretendard/Pretendard-Bold SDF.asset");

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

        // 배경: 별이 가득한 우주 그림 (화면 전체)
        var bg = Child("Background", root.transform);
        Stretch(bg);
        var bgImg = bg.gameObject.AddComponent<Image>();
        bgImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/2D Illustration/Title/a.jpg");
        bgImg.color = bgImg.sprite != null ? Color.white : new Color(0.03f, 0.05f, 0.09f, 1f);
        bgImg.raycastTarget = true;

        // 오른쪽 아래 판 (글자가 잘 보이게 어둡게 깔아 준다)
        var plate = Child("Plate", root.transform);
        PlaceCorner(plate, new Vector2(-40, 40), new Vector2(700, 210), new Vector2(1f, 0f));
        var plateImg = plate.gameObject.AddComponent<Image>();
        plateImg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        plateImg.type = Image.Type.Sliced;
        plateImg.color = new Color(0.03f, 0.05f, 0.1f, 0.6f);
        plateImg.raycastTarget = false;

        // 걷는 우주인 (그림이 왼쪽을 보고 있어서 좌우를 뒤집어 오른쪽으로 걷게 한다)
        var ch = Child("Character", root.transform);
        PlaceCorner(ch, new Vector2(-570, 145), new Vector2(180, 180), new Vector2(1f, 0f));
        ch.pivot = new Vector2(0.5f, 0.5f);   // 가운데를 기준으로 뒤집어야 제자리에 남는다
        ch.anchoredPosition = new Vector2(-570, 145);
        ch.localScale = new Vector3(-1f, 1f, 1f);
        var chImg = ch.gameObject.AddComponent<Image>();
        chImg.sprite = frames[0];
        chImg.preserveAspect = true;
        chImg.raycastTarget = false;

        // 로딩중...
        var txt = Child("Label", root.transform);
        PlaceCorner(txt, new Vector2(-70, 80), new Vector2(380, 110), new Vector2(1f, 0f));
        var tmp = txt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.font = font;
        tmp.text = "로딩중...";
        tmp.fontSize = 66;
        tmp.alignment = TextAlignmentOptions.Left;
        tmp.color = new Color(0.92f, 0.96f, 1f, 1f);
        tmp.raycastTarget = false;
        tmp.enableWordWrapping = false;

        var screen = root.AddComponent<LoadingScreen>();
        var so = new SerializedObject(screen);
        so.FindProperty("group").objectReferenceValue = group;
        so.FindProperty("character").objectReferenceValue = chImg;
        so.FindProperty("label").objectReferenceValue = tmp;
        var arr = so.FindProperty("frames");
        arr.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, Path);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("[로딩 화면] 프리팹을 만들었다: " + Path);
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

    // 화면 모서리(anchor)를 기준으로 놓는다. pos는 모서리에서 떨어진 거리, 위치의 기준점은 상자의 오른쪽 아래
    private static void PlaceCorner(RectTransform rt, Vector2 pos, Vector2 size, Vector2 corner)
    {
        rt.anchorMin = rt.anchorMax = corner;
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }
}

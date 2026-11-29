using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 안내창(TutorialGuide)을 Canvas 프리팹(Assets/Prefabs/UI/TutorialGuide.prefab)으로 만든다.
/// 메뉴: Tools > 안내창 만들기. 안내 글은 프리팹을 열어 TutorialGuide의 Titles / Bodies에서 고치면 된다.
/// (이 도구를 다시 돌리면 글까지 처음 상태로 덮어쓴다.)
/// </summary>
public static class TutorialGuideBuilder
{
    private const string Path = "Assets/Prefabs/UI/TutorialGuide.prefab";

    private static readonly Color Dim = new Color(0f, 0f, 0f, 0.7f);
    private static readonly Color PanelColor = new Color(0.08f, 0.11f, 0.17f, 0.98f);
    private static readonly Color ButtonColor = new Color(0.16f, 0.24f, 0.36f, 1f);
    private static readonly Color Accent = new Color(0.35f, 0.75f, 1f, 1f);
    private static readonly Color TextColor = new Color(0.92f, 0.96f, 1f, 1f);

    private static readonly string[] Titles =
    {
        "Astraveler에 오신 것을 환영합니다!",
        "글자를 얻는 방법",
        "조작 방법",
    };

    private static readonly string[] Bodies =
    {
        "기지의 방 7개에는 영어 글자가 하나씩 숨어 있습니다.\n\n글자를 모두 모아 올바른 단어를 완성하면 성공입니다.\n가운데 모니터의 '암호 풀기'에서 순서대로 맞춰 보세요.",
        "①  기지 북쪽 정문으로 나가면 달 전투장입니다.\n      적을 처치하면 재료가 떨어지고,\n      가까이 가면 자동으로 줍습니다.\n\n②  기지 제작대(F)에서 재료로 방 열쇠와\n      산소통, 회복 키트를 만듭니다.\n\n③  방 문 앞에서 F 키를 누르면 열쇠를 사용해\n      문이 열리고, 글자를 얻습니다.",
        "이동 :  W A S D\n달리기 :  Shift\n점프 :  Space\n공격 :  마우스 왼쪽 버튼\n무기 교체 :  숫자 1~0 / 마우스 휠\n인벤토리 :  Tab\n시점 바꾸기 :  V (전투장)\n일시정지 :  ESC\n\n산소는 밖에서 줄어듭니다. 산소통·회복 키트는\n제작대(F)에서 만들고 오른쪽 버튼으로 쓰세요.",
    };

    [MenuItem("Tools/안내창 만들기")]
    public static void Build()
    {
        var body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Pretendard/Pretendard-Regular SDF.asset");
        var bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Pretendard/Pretendard-Bold SDF.asset");
        var uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        var root = new GameObject("TutorialGuide", typeof(RectTransform));
        Stretch((RectTransform)root.transform);

        // 어두운 배경 (화면 전체) - 이 안에 상자가 들어간다
        var panel = Child("Panel", root.transform);
        Stretch(panel);
        panel.gameObject.AddComponent<Image>().color = Dim;

        var box = Child("Box", panel);
        Center(box, new Vector2(1100, 700), Vector2.zero);
        var boxImg = box.gameObject.AddComponent<Image>();
        boxImg.sprite = uiSprite; boxImg.type = Image.Type.Sliced; boxImg.color = PanelColor;

        var title = Text("Title", box, "", 52, bold, TextAlignmentOptions.Center, new Vector2(0, 270), new Vector2(980, 90));
        title.color = Accent;

        var bodyText = Text("Body", box, "", 38, body, TextAlignmentOptions.TopLeft, new Vector2(0, 10), new Vector2(940, 400));
        bodyText.enableAutoSizing = true;
        bodyText.fontSizeMin = 26;
        bodyText.fontSizeMax = 40;
        bodyText.lineSpacing = 12f;

        var page = Text("Page", box, "1 / 3", 32, body, TextAlignmentOptions.Center, new Vector2(0, -285), new Vector2(200, 60));
        page.color = new Color(0.7f, 0.78f, 0.9f, 1f);

        var skip = Button("SkipButton", box, "건너뛰기  (ESC)", body, new Vector2(-370, -285), new Vector2(300, 80), uiSprite, out var skipLabel);
        skipLabel.fontSize = 30;
        var next = Button("NextButton", box, "다음  (Enter)", bold, new Vector2(340, -285), new Vector2(340, 80), uiSprite, out var nextLabel);
        nextLabel.fontSize = 34;
        next.GetComponent<Image>().color = new Color(0.2f, 0.45f, 0.7f, 1f);

        var guide = root.AddComponent<TutorialGuide>();
        var so = new SerializedObject(guide);
        so.FindProperty("panel").objectReferenceValue = panel.gameObject;
        so.FindProperty("titleText").objectReferenceValue = title;
        so.FindProperty("bodyText").objectReferenceValue = bodyText;
        so.FindProperty("pageText").objectReferenceValue = page;
        so.FindProperty("nextButton").objectReferenceValue = next;
        so.FindProperty("nextLabel").objectReferenceValue = nextLabel;
        so.FindProperty("skipButton").objectReferenceValue = skip;
        var t = so.FindProperty("titles"); t.arraySize = Titles.Length;
        for (int i = 0; i < Titles.Length; i++) t.GetArrayElementAtIndex(i).stringValue = Titles[i];
        var b = so.FindProperty("bodies"); b.arraySize = Bodies.Length;
        for (int i = 0; i < Bodies.Length; i++) b.GetArrayElementAtIndex(i).stringValue = Bodies[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, Path);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("[안내창] 프리팹을 만들었다: " + Path);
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

    private static void Center(RectTransform rt, Vector2 size, Vector2 pos)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static TextMeshProUGUI Text(string name, RectTransform parent, string text, float size, TMP_FontAsset font,
        TextAlignmentOptions align, Vector2 pos, Vector2 box)
    {
        var rt = Child(name, parent);
        Center(rt, box, pos);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text; tmp.fontSize = size; tmp.font = font; tmp.alignment = align; tmp.color = TextColor;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static UnityEngine.UI.Button Button(string name, RectTransform parent, string label, TMP_FontAsset font,
        Vector2 pos, Vector2 size, Sprite sprite, out TextMeshProUGUI labelText)
    {
        var rt = Child(name, parent);
        Center(rt, size, pos);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite; img.type = Image.Type.Sliced; img.color = ButtonColor;
        var btn = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
        btn.targetGraphic = img;
        var cb = btn.colors;
        cb.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
        cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        btn.colors = cb;

        var t = Child("Label", rt);
        Stretch(t);
        labelText = t.gameObject.AddComponent<TextMeshProUGUI>();
        labelText.text = label; labelText.font = font; labelText.fontSize = 32;
        labelText.alignment = TextAlignmentOptions.Center; labelText.color = TextColor;
        labelText.raycastTarget = false;
        return btn;
    }
}

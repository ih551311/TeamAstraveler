using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 옵션 창(OptionsPanel)과 일시정지 메뉴(PauseMenu)를 Canvas 프리팹으로 만든다.
/// 메뉴: Tools > 옵션 UI 만들기. 만든 프리팹은 Assets/Prefabs/UI 에 저장된다.
/// 모양을 바꾸고 싶으면 프리팹을 직접 열어서 고치면 된다(이 도구를 다시 돌리면 덮어쓴다).
/// </summary>
public static class OptionsUIBuilder
{
    private const string Folder = "Assets/Prefabs/UI";

    private static readonly Color Dim = new Color(0f, 0f, 0f, 0.65f);
    private static readonly Color PanelColor = new Color(0.08f, 0.11f, 0.17f, 0.97f);
    private static readonly Color RowColor = new Color(1f, 1f, 1f, 0.06f);
    private static readonly Color Accent = new Color(0.35f, 0.75f, 1f, 1f);
    private static readonly Color ButtonColor = new Color(0.16f, 0.24f, 0.36f, 1f);
    private static readonly Color TextColor = new Color(0.92f, 0.96f, 1f, 1f);

    private static TMP_FontAsset body, bold;
    private static Sprite uiSprite, bgSprite, knobSprite, checkSprite, circleSprite;

    [MenuItem("Tools/옵션 UI 만들기")]
    public static void Build()
    {
        Directory.EnsureFolder();
        body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Pretendard/Pretendard-Regular SDF.asset");
        bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Pretendard/Pretendard-Bold SDF.asset");
        uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        bgSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        knobSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        checkSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");

        circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Circle.png");

        BuildOptions();
        BuildPause();
        AssetDatabase.SaveAssets();
        Debug.Log("[옵션 UI] 프리팹 2개를 만들었다: " + Folder);
    }

    private static class Directory
    {
        public static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Prefabs", "UI");
        }
    }

    // ===================== 옵션 창 =====================

    private static void BuildOptions()
    {
        GameObject root = NewUI("OptionsPanel", null);
        Stretch(root);
        Image dim = root.AddComponent<Image>();
        dim.color = Dim;

        GameObject panel = NewUI("Panel", root.transform);
        Center(panel, 1000, 760);
        Image panelImg = panel.AddComponent<Image>();
        panelImg.sprite = uiSprite; panelImg.type = Image.Type.Sliced; panelImg.color = PanelColor;

        MakeText("Title", panel.transform, "옵션", 54, bold, TextAlignmentOptions.Center, new Vector2(0, 300), new Vector2(800, 80));

        Slider bgm, sfx, mouse;
        TextMeshProUGUI bgmVal, sfxVal, mouseVal;
        MakeSliderRow(panel.transform, "BgmRow", "배경음", 170, 0f, 1f, out bgm, out bgmVal);
        MakeSliderRow(panel.transform, "SfxRow", "효과음", 50, 0f, 1f, out sfx, out sfxVal);
        MakeSliderRow(panel.transform, "MouseRow", "마우스 감도", -70, 0.3f, 2f, out mouse, out mouseVal);

        // 전체 화면
        GameObject fsRow = MakeRow(panel.transform, "FullscreenRow", "전체 화면", -190);
        GameObject toggleGo = NewUI("Toggle", fsRow.transform);
        Place(toggleGo, new Vector2(1, 0.5f), new Vector2(-70, 0), new Vector2(56, 56));
        GameObject toggleBg = NewUI("Background", toggleGo.transform);
        Stretch(toggleBg);
        Image bgImg = toggleBg.AddComponent<Image>();
        bgImg.sprite = uiSprite; bgImg.type = Image.Type.Sliced; bgImg.color = ButtonColor;
        GameObject check = NewUI("Checkmark", toggleBg.transform);
        Stretch(check, 8);
        Image checkImg = check.AddComponent<Image>();
        checkImg.sprite = checkSprite; checkImg.color = Accent;
        Toggle toggle = toggleGo.AddComponent<Toggle>();
        toggle.targetGraphic = bgImg;
        toggle.graphic = checkImg;

        Button close = MakeButton("CloseButton", panel.transform, "닫기", new Vector2(0, -300), new Vector2(320, 80));

        OptionsMenu menu = root.AddComponent<OptionsMenu>();
        var so = new SerializedObject(menu);
        so.FindProperty("bgmSlider").objectReferenceValue = bgm;
        so.FindProperty("sfxSlider").objectReferenceValue = sfx;
        so.FindProperty("mouseSlider").objectReferenceValue = mouse;
        so.FindProperty("fullscreenToggle").objectReferenceValue = toggle;
        so.FindProperty("closeButton").objectReferenceValue = close;
        so.FindProperty("bgmValue").objectReferenceValue = bgmVal;
        so.FindProperty("sfxValue").objectReferenceValue = sfxVal;
        so.FindProperty("mouseValue").objectReferenceValue = mouseVal;
        so.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, Folder + "/OptionsPanel.prefab");
        Object.DestroyImmediate(root);
    }

    // ===================== 일시정지 메뉴 =====================

    private static void BuildPause()
    {
        GameObject root = NewUI("PauseMenu", null);
        Stretch(root);

        // 메뉴 상자 (처음에는 꺼 둔다)
        GameObject panel = NewUI("Panel", root.transform);
        Stretch(panel);
        Image dim = panel.AddComponent<Image>();
        dim.color = Dim;

        GameObject box = NewUI("Box", panel.transform);
        Center(box, 640, 660);
        Image boxImg = box.AddComponent<Image>();
        boxImg.sprite = uiSprite; boxImg.type = Image.Type.Sliced; boxImg.color = PanelColor;

        MakeText("Title", box.transform, "일시정지", 54, bold, TextAlignmentOptions.Center, new Vector2(0, 240), new Vector2(560, 80));
        Button resume = MakeButton("ResumeButton", box.transform, "계속하기", new Vector2(0, 110), new Vector2(440, 90));
        Button options = MakeButton("OptionsButton", box.transform, "옵션", new Vector2(0, 0), new Vector2(440, 90));
        Button hub = MakeButton("HubButton", box.transform, "기지로 돌아가기", new Vector2(0, -110), new Vector2(440, 90));
        Button title = MakeButton("TitleButton", box.transform, "타이틀로", new Vector2(0, -220), new Vector2(440, 90));

        // 옵션 창은 같은 프리팹을 안에 넣어 쓴다
        GameObject optionsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/OptionsPanel.prefab");
        GameObject optionsInstance = (GameObject)PrefabUtility.InstantiatePrefab(optionsPrefab, root.transform);
        optionsInstance.name = "OptionsPanel";

        PauseMenu menu = root.AddComponent<PauseMenu>();
        var so = new SerializedObject(menu);
        so.FindProperty("panel").objectReferenceValue = panel;
        so.FindProperty("options").objectReferenceValue = optionsInstance.GetComponent<OptionsMenu>();
        so.FindProperty("resumeButton").objectReferenceValue = resume;
        so.FindProperty("optionsButton").objectReferenceValue = options;
        so.FindProperty("hubButton").objectReferenceValue = hub;
        so.FindProperty("titleButton").objectReferenceValue = title;
        so.ApplyModifiedPropertiesWithoutUndo();

        panel.SetActive(false);
        optionsInstance.SetActive(false);

        PrefabUtility.SaveAsPrefabAsset(root, Folder + "/PauseMenu.prefab");
        Object.DestroyImmediate(root);
    }

    // ===================== 도우미 =====================

    private static GameObject NewUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        if (parent != null) go.transform.SetParent(parent, false);
        return go;
    }

    private static void Stretch(GameObject go, float inset = 0f)
    {
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
    }

    private static void Center(GameObject go, float w, float h)
    {
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(w, h);
    }

    private static void Place(GameObject go, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static TextMeshProUGUI MakeText(string name, Transform parent, string text, float size, TMP_FontAsset font,
        TextAlignmentOptions align, Vector2 pos, Vector2 box)
    {
        GameObject go = NewUI(name, parent);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = box;
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text; tmp.fontSize = size; tmp.font = font; tmp.alignment = align; tmp.color = TextColor;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Button MakeButton(string name, Transform parent, string label, Vector2 pos, Vector2 size)
    {
        GameObject go = NewUI(name, parent);
        Center(go, size.x, size.y);
        ((RectTransform)go.transform).anchoredPosition = pos;
        Image img = go.AddComponent<Image>();
        img.sprite = uiSprite; img.type = Image.Type.Sliced; img.color = ButtonColor;
        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        ColorBlock cb = btn.colors;
        cb.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
        cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        btn.colors = cb;

        GameObject t = NewUI("Label", go.transform);
        Stretch(t);
        var tmp = t.AddComponent<TextMeshProUGUI>();
        tmp.text = label; tmp.fontSize = 36; tmp.font = body; tmp.alignment = TextAlignmentOptions.Center; tmp.color = TextColor;
        tmp.raycastTarget = false;
        return btn;
    }

    // 한 줄: 반투명 띠 + 왼쪽에 이름
    private static GameObject MakeRow(Transform parent, string name, string label, float y)
    {
        GameObject row = NewUI(name, parent);
        Center(row, 900, 100);
        ((RectTransform)row.transform).anchoredPosition = new Vector2(0, y);
        Image img = row.AddComponent<Image>();
        img.sprite = uiSprite; img.type = Image.Type.Sliced; img.color = RowColor;
        img.raycastTarget = false;

        TextMeshProUGUI t = MakeText("Label", row.transform, label, 36, body, TextAlignmentOptions.Left, new Vector2(-235, 0), new Vector2(300, 80));
        t.rectTransform.anchoredPosition = new Vector2(-285, 0);
        return row;
    }

    private static void MakeSliderRow(Transform parent, string name, string label, float y, float min, float max,
        out Slider slider, out TextMeshProUGUI value)
    {
        GameObject row = MakeRow(parent, name, label, y);

        var res = new DefaultControls.Resources { standard = uiSprite, background = bgSprite, knob = knobSprite };
        GameObject sg = DefaultControls.CreateSlider(res);
        sg.name = "Slider";
        sg.transform.SetParent(row.transform, false);
        Place(sg, new Vector2(0.5f, 0.5f), new Vector2(30, 0), new Vector2(380, 36));

        slider = sg.GetComponent<Slider>();
        slider.minValue = min; slider.maxValue = max; slider.value = min;
        slider.transition = Selectable.Transition.None;

        // 색을 이 게임 분위기에 맞춘다
        sg.transform.Find("Background").GetComponent<Image>().color = new Color(0.2f, 0.27f, 0.38f, 1f);
        sg.transform.Find("Fill Area/Fill").GetComponent<Image>().color = Accent;
        // 손잡이는 가로 세로가 같은 동그라미 (높이 방향으로 늘어나면 쌀알 모양이 된다)
        var area = (RectTransform)sg.transform.Find("Handle Slide Area");
        area.offsetMin = new Vector2(18f, 0f);
        area.offsetMax = new Vector2(-18f, 0f);
        var handleRt = (RectTransform)area.Find("Handle");
        handleRt.anchorMin = new Vector2(0f, 0.5f);
        handleRt.anchorMax = new Vector2(0f, 0.5f);
        handleRt.pivot = new Vector2(0.5f, 0.5f);
        handleRt.sizeDelta = new Vector2(36f, 36f);
        var handle = handleRt.GetComponent<Image>();
        handle.sprite = circleSprite;
        handle.type = Image.Type.Simple;
        handle.preserveAspect = true;
        handle.color = Color.white;

        value = MakeText("Value", row.transform, "100%", 34, body, TextAlignmentOptions.Right, new Vector2(350, 0), new Vector2(150, 70));
    }
}

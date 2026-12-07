using System.Collections.Generic;
using System.Text;
using GameFramework.Gameplay;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 보급 상자 준비: 상자 프리팹(Assets/Prefabs/SupplyCrate.prefab), 맵 곳곳의 상자 10개(씬 루트 SupplyCrates),
/// 상자 화면(Canvas/CrateScreen)을 열려 있는 게임 씬(MoonBaseScene)에 만든다.
/// 이미 놓여 있는 상자는 건드리지 않으니(옮긴 위치, 고친 내용물 유지) 다시 실행해도 된다. 상자 화면은 매번 새로 만든다.
/// </summary>
public static class SupplyCrateSetup
{
    private const string PrefabPath = "Assets/Prefabs/SupplyCrate.prefab";

    // 상자를 놓을 자리 (x, z). 첫 번째가 정문 바로 밖의 상자이고 Full Supply가 켜진다.
    private static readonly Vector2[] Spots =
    {
        new Vector2(18f, 138f),
        new Vector2(260f, 220f), new Vector2(-280f, 180f), new Vector2(420f, -120f), new Vector2(-430f, -160f),
        new Vector2(120f, 520f), new Vector2(-640f, 420f), new Vector2(620f, 480f), new Vector2(80f, -560f), new Vector2(-560f, -600f),
    };

    public static string Build()
    {
        StringBuilder sb = new StringBuilder();
        GameObject prefab = BuildPrefab();
        sb.AppendLine("상자 프리팹: " + PrefabPath);

        PlaceCrates(prefab, sb);

        Transform canvas = GameObject.Find("Canvas").transform;
        BuildScreen(canvas, sb);

        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        EditorSceneManager.SaveScene(canvas.gameObject.scene);
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }

    // ---------- 상자 모델 (달 기지의 보급 컨테이너) ----------

    private static GameObject BuildPrefab()
    {
        Material steel = LoadMat("ShellSteel"), dark = LoadMat("ShellDark"), cyan = LoadMat("ShellCyan"), hazard = LoadMat("ShellHazard"), orange = LoadMat("ShellOrange");

        GameObject root = new GameObject("SupplyCrate");
        SupplyCrate crate = root.AddComponent<SupplyCrate>();
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 1.7f, 0f);
        col.size = new Vector3(5.4f, 3.4f, 3.6f);

        // 겉모습은 Model 아래에 둔다 (나중에 모델을 바꿔 끼울 자리)
        Transform model = new GameObject("Model").transform;
        model.SetParent(root.transform, false);

        Box("SkidL", model, new Vector3(0f, 0.2f, -1.2f), new Vector3(5.4f, 0.4f, 0.5f), dark);
        Box("SkidR", model, new Vector3(0f, 0.2f, 1.2f), new Vector3(5.4f, 0.4f, 0.5f), dark);
        Box("Body", model, new Vector3(0f, 1.7f, 0f), new Vector3(5f, 2.6f, 3.2f), steel);
        Box("Lid", model, new Vector3(0f, 3.2f, 0f), new Vector3(5.3f, 0.4f, 3.5f), dark);
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Box("Post", model, new Vector3(sx * 2.45f, 1.7f, sz * 1.55f), new Vector3(0.4f, 2.8f, 0.4f), dark);
        Box("BandFront", model, new Vector3(0f, 0.75f, -1.62f), new Vector3(4.5f, 0.45f, 0.06f), hazard);
        Box("BandBack", model, new Vector3(0f, 0.75f, 1.62f), new Vector3(4.5f, 0.45f, 0.06f), hazard);
        Box("Latch", model, new Vector3(0f, 2.75f, -1.68f), new Vector3(0.9f, 0.6f, 0.2f), orange);
        Box("HandleL", model, new Vector3(-2.56f, 1.9f, 0f), new Vector3(0.14f, 0.3f, 1.4f), dark);
        Box("HandleR", model, new Vector3(2.56f, 1.9f, 0f), new Vector3(0.14f, 0.3f, 1.4f), dark);

        // 내용물이 남아 있을 때만 켜지는 표시등 (어두운 달 표면에서 멀리서도 보인다)
        Transform beacon = new GameObject("Beacon").transform;
        beacon.SetParent(model, false);
        Box("Strip", beacon, new Vector3(0f, 2.05f, -1.63f), new Vector3(3.2f, 0.22f, 0.06f), cyan);
        Box("Lamp", beacon, new Vector3(1.9f, 3.6f, 1.1f), new Vector3(0.35f, 0.5f, 0.35f), cyan);
        GameObject lo = new GameObject("Light");
        lo.transform.SetParent(beacon, false);
        lo.transform.localPosition = new Vector3(0f, 4.6f, 0f);
        Light l = lo.AddComponent<Light>();
        l.type = LightType.Point; l.color = new Color(0.5f, 0.95f, 1f); l.range = 22f; l.intensity = 30f; l.shadows = LightShadows.None;

        SerializedObject so = new SerializedObject(crate);
        so.FindProperty("beacon").objectReferenceValue = beacon.gameObject;
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        return saved;
    }

    private static Material LoadMat(string n)
    {
        return AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/BaseShell/" + n + ".mat");
    }

    private static void Box(string name, Transform parent, Vector3 localPos, Vector3 size, Material mat)
    {
        GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cube);
        c.name = name;
        Object.DestroyImmediate(c.GetComponent<Collider>());   // 충돌은 맨 위의 BoxCollider 하나로 한다
        c.transform.SetParent(parent, false);
        c.transform.localPosition = localPos;
        c.transform.localScale = size;
        c.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    // ---------- 맵에 놓기 ----------

    private static void PlaceCrates(GameObject prefab, StringBuilder sb)
    {
        GameObject rootObj = GameObject.Find("SupplyCrates");
        if (rootObj == null) rootObj = new GameObject("SupplyCrates");
        Transform root = rootObj.transform;

        System.Random rng = new System.Random(11);   // 다시 실행해도 같은 내용물이 나오게 고정
        string[] mats = { "MAT_001", "MAT_002", "MAT_003", "MAT_004", "MAT_005", "MAT_006", "MAT_007", "MAT_008", "MAT_009", "MAT_010" };

        for (int i = 0; i < Spots.Length; i++)
        {
            string id = "crate_" + (i + 1).ToString("00");

            // 내용물은 상자마다 재료 3종(2~4개)과, 두 상자에 하나꼴로 산소통이나 회복 키트
            var items = new List<ItemStack>();
            int first = rng.Next(mats.Length);
            for (int k = 0; k < 3; k++) items.Add(new ItemStack { itemId = mats[(first + k * 3) % mats.Length], count = rng.Next(2, 5) });
            if (rng.Next(2) == 0) items.Add(new ItemStack { itemId = rng.Next(2) == 0 ? "CON_OXYGEN" : "CON_MEDKIT", count = 1 });

            if (root.Find(id) != null) { sb.AppendLine(id + " 이미 있음 (그대로 둠)"); continue; }
            if (!FindGround(Spots[i], out Vector3 pos)) { sb.AppendLine(id + " 놓을 땅을 못 찾음: " + Spots[i]); continue; }

            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            go.name = id;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, (i * 47) % 360, 0f);

            SerializedObject so = new SerializedObject(go.GetComponent<SupplyCrate>());
            so.FindProperty("crateId").stringValue = id;
            so.FindProperty("fullSupply").boolValue = i == 0;
            SerializedProperty list = so.FindProperty("startItems");
            list.arraySize = i == 0 ? 0 : items.Count;
            for (int k = 0; k < list.arraySize; k++)
            {
                list.GetArrayElementAtIndex(k).FindPropertyRelative("itemId").stringValue = items[k].itemId;
                list.GetArrayElementAtIndex(k).FindPropertyRelative("count").intValue = items[k].count;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            sb.AppendLine(id + " 놓음: " + pos + (i == 0 ? "  (전부 10개씩)" : "  내용물 " + items.Count + "종"));
        }
    }

    // 적어 둔 자리에서 시작해 조금씩 옮겨 가며, 평평한 지형 위이고 바위에 묻히지 않는 곳을 찾는다
    private static bool FindGround(Vector2 spot, out Vector3 position)
    {
        for (int t = 0; t < 25; t++)
        {
            float angle = t * 2.4f, r = t * 3f;
            Vector3 top = new Vector3(spot.x + Mathf.Cos(angle) * r, 600f, spot.y + Mathf.Sin(angle) * r);
            if (!Physics.Raycast(top, Vector3.down, out RaycastHit hit, 1200f, ~0, QueryTriggerInteraction.Ignore)) continue;
            if (!(hit.collider is TerrainCollider) || hit.normal.y < 0.95f) continue;
            if (Physics.CheckSphere(hit.point + Vector3.up * 3.6f, 3f, ~0, QueryTriggerInteraction.Ignore)) continue;

            position = hit.point;
            return true;
        }
        position = Vector3.zero;
        return false;
    }

    // ---------- 상자 화면 ----------

    private static void BuildScreen(Transform canvas, StringBuilder sb)
    {
        Transform old = canvas.Find("CrateScreen");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject slotTemplate = canvas.Find("HotbarPanel").Find("Slot1").gameObject;

        // 글꼴은 모니터 메뉴 글자와 같은 것을 쓴다
        TMP_FontAsset font = null;
        Transform menu = canvas.Find("MonitorMenuPanel");
        if (menu != null) { TextMeshProUGUI any = menu.GetComponentInChildren<TextMeshProUGUI>(true); if (any != null) font = any.font; }

        GameObject root = new GameObject("CrateScreen", typeof(RectTransform));
        root.transform.SetParent(canvas, false);
        Stretch(root.GetComponent<RectTransform>());
        CrateScreen screen = root.AddComponent<CrateScreen>();

        GameObject panel = new GameObject("Panel", typeof(RectTransform));
        panel.transform.SetParent(root.transform, false);
        Stretch(panel.GetComponent<RectTransform>());

        MakeImage("Dim", panel.transform, new Color(0f, 0f, 0f, 0.55f), Vector2.zero, Vector2.zero, true);
        RectTransform window = MakeImage("Window", panel.transform, new Color(0.07f, 0.09f, 0.13f, 0.96f), Vector2.zero, new Vector2(900f, 720f), true);
        Outline outline = window.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.3f, 0.85f, 1f, 0.8f);
        outline.effectDistance = new Vector2(2f, -2f);

        const float left = -410f, right = 410f, step = 82f;
        const int cols = 10;

        MakeText("Title", window, font, "보급 상자", 38, new Color(0.85f, 0.97f, 1f), TextAlignmentOptions.Left, left, 320f, 400f, 56f);
        MakeText("Hint", window, font, "Esc, F, Tab으로 닫기", 22, new Color(0.65f, 0.75f, 0.8f), TextAlignmentOptions.Right, right - 400f, 320f, 400f, 40f);

        // 상자 칸 10 x 2
        var crateSlots = new List<CrateSlotUI>();
        for (int r = 0; r < 2; r++)
            for (int c = 0; c < cols; c++)
                crateSlots.Add(MakeCrateSlot(slotTemplate, window, "Crate_" + (r * cols + c + 1).ToString("00"), new Vector2(-4.5f * step + c * step, 240f - r * step)));

        TextMeshProUGUI empty = MakeText("Empty", window, font, "비어 있는 상자예요", 28, new Color(0.65f, 0.75f, 0.8f), TextAlignmentOptions.Center, -300f, 199f, 600f, 44f);

        // 상자와 내 가방을 가르는 주황 띠 (상자 겉면의 걸쇠 색)
        MakeImage("Divider", window, new Color(0.95f, 0.5f, 0.12f, 0.9f), new Vector2(0f, 104f), new Vector2(820f, 3f), false);

        MakeText("BagLabel", window, font, "내 가방", 24, new Color(0.65f, 0.85f, 0.95f), TextAlignmentOptions.Left, left, 66f, 300f, 36f);

        RectTransform takeAll = MakeImage("TakeAllButton", window, new Color(0.12f, 0.45f, 0.6f, 1f), new Vector2(right - 115f, 66f), new Vector2(230f, 48f), true);
        Button button = takeAll.gameObject.AddComponent<Button>();
        button.targetGraphic = takeAll.GetComponent<Image>();
        ColorBlock colors = button.colors; colors.disabledColor = new Color(0.3f, 0.3f, 0.3f, 0.8f); button.colors = colors;
        MakeText("Label", takeAll, font, "전부 꺼내기", 26, Color.white, TextAlignmentOptions.Center, -110f, 0f, 220f, 44f);

        // 가방 영역: 상자 칸을 여기에 끌어다 놓으면 꺼낸다 (보이지 않는 영역)
        GameObject bag = new GameObject("BagArea", typeof(RectTransform));
        bag.transform.SetParent(window, false);
        RectTransform bagRt = bag.GetComponent<RectTransform>();
        bagRt.anchorMin = bagRt.anchorMax = new Vector2(0.5f, 0.5f);
        bagRt.anchoredPosition = new Vector2(0f, -132f); bagRt.sizeDelta = new Vector2(840f, 350f);

        // 내 가방 10 x 3 + 핫바 한 줄 (인벤토리 화면과 같은 배치)
        var storage = new List<HotbarSlotUI>();
        for (int r = 0; r < 3; r++)
            for (int c = 0; c < cols; c++)
                storage.Add(CloneSlot(slotTemplate, window, "Slot_" + (r * cols + c + 1).ToString("00"), new Vector2(-4.5f * step + c * step, 2f - r * step)));

        var hot = new List<HotbarSlotUI>();
        for (int c = 0; c < cols; c++)
            hot.Add(CloneSlot(slotTemplate, window, "Hot_" + (c + 1).ToString("00"), new Vector2(-4.5f * step + c * step, -262f)));

        TextMeshProUGUI tooltip = MakeText("Tooltip", window, font, "", 28, Color.white, TextAlignmentOptions.Center, -350f, -328f, 700f, 44f);

        SerializedObject so = new SerializedObject(screen);
        so.FindProperty("panel").objectReferenceValue = panel;
        so.FindProperty("bagArea").objectReferenceValue = bagRt;
        so.FindProperty("takeAllButton").objectReferenceValue = button;
        so.FindProperty("emptyText").objectReferenceValue = empty;
        so.FindProperty("tooltipText").objectReferenceValue = tooltip;
        SetArray(so.FindProperty("crateSlots"), crateSlots);
        SetArray(so.FindProperty("storageSlots"), storage);
        SetArray(so.FindProperty("hotbarSlots"), hot);
        so.ApplyModifiedPropertiesWithoutUndo();

        panel.SetActive(false);
        canvas.Find("PauseMenu").SetAsLastSibling();
        sb.AppendLine("상자 화면 만듦: 상자 칸 " + crateSlots.Count + ", 가방 " + storage.Count + " + 핫바 " + hot.Count);
    }

    private static void SetArray<T>(SerializedProperty p, List<T> items) where T : Object
    {
        p.arraySize = items.Count;
        for (int i = 0; i < items.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    private static RectTransform MakeImage(string name, Transform parent, Color color, Vector2 pos, Vector2 size, bool raycast)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        if (size == Vector2.zero) Stretch(rt);
        else { rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.sizeDelta = size; rt.anchoredPosition = pos; }
        Image img = go.GetComponent<Image>();
        img.color = color; img.raycastTarget = raycast;
        return rt;
    }

    // x는 글상자의 왼쪽 끝, y는 가운데 높이
    private static TextMeshProUGUI MakeText(string name, Transform parent, TMP_FontAsset font, string text, float size, Color color, TextAlignmentOptions align, float x, float y, float w, float h)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h); rt.anchoredPosition = new Vector2(x + w * 0.5f, y);
        TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text; t.fontSize = size; t.color = color; t.alignment = align; t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    private static HotbarSlotUI CloneSlot(GameObject template, Transform parent, string name, Vector2 pos)
    {
        GameObject go = Object.Instantiate(template, parent);
        go.name = name;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.localScale = Vector3.one;
        return go.GetComponent<HotbarSlotUI>();
    }

    // 핫바 칸을 복제하되, 핫바용 스크립트는 떼고 상자 칸 스크립트를 붙인다 (핫바 칸끼리의 맞바꾸기에 끼어들지 않게)
    private static CrateSlotUI MakeCrateSlot(GameObject template, Transform parent, string name, Vector2 pos)
    {
        HotbarSlotUI hs = CloneSlot(template, parent, name, pos);
        SerializedObject src = new SerializedObject(hs);
        Object icon = src.FindProperty("icon").objectReferenceValue;
        Object count = src.FindProperty("countText").objectReferenceValue;
        TextMeshProUGUI number = src.FindProperty("numberText").objectReferenceValue as TextMeshProUGUI;
        GameObject frame = src.FindProperty("selectedFrame").objectReferenceValue as GameObject;
        Image background = src.FindProperty("background").objectReferenceValue as Image;
        Color normal = src.FindProperty("normalColor").colorValue;

        if (number != null) number.text = "";
        if (frame != null) frame.SetActive(false);
        if (background != null) background.color = normal;

        GameObject go = hs.gameObject;
        Object.DestroyImmediate(hs);
        CrateSlotUI slot = go.AddComponent<CrateSlotUI>();
        SerializedObject so = new SerializedObject(slot);
        so.FindProperty("icon").objectReferenceValue = icon;
        so.FindProperty("countText").objectReferenceValue = count;
        so.ApplyModifiedPropertiesWithoutUndo();
        return slot;
    }
}

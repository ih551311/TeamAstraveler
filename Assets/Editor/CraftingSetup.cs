using System.Collections.Generic;
using System.IO;
using System.Text;
using GameFramework.Data;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 제작 시스템 준비: 아이템(산소통, 회복 키트, 열쇠 7개)과 아이콘, 레시피 목록, 방 열쇠 연결,
/// 제작대와 제작 화면, 산소 규칙 수치를 열려 있는 게임 씬에 만든다. 다시 실행해도 같은 결과가 나온다.
/// </summary>
public static class CraftingSetup
{
    private const string IconDir = "Assets/Items/Icons";
    private const string RoomDir = "Assets/Puzzle/Rooms";

    private static readonly Color[] KeyColors =
    {
        new Color(1f, 0.45f, 0.35f), new Color(0.4f, 0.8f, 1f), new Color(0.75f, 0.75f, 0.8f), new Color(0.5f, 0.9f, 0.4f),
        new Color(0.8f, 0.5f, 1f), new Color(1f, 0.85f, 0.35f), new Color(1f, 0.6f, 0.9f),
    };

    public static string Build()
    {
        StringBuilder sb = new StringBuilder();

        // 1. 아이템
        EnsureItem("CON_OXYGEN", "산소통", "마우스 오른쪽 버튼으로 쓰면 산소가 50 차요.", ItemType.Consumable, 20, DrawIcon("CON_OXYGEN", 0, Color.white));
        EnsureItem("CON_MEDKIT", "회복 키트", "마우스 오른쪽 버튼으로 쓰면 체력이 40 차요.", ItemType.Consumable, 20, DrawIcon("CON_MEDKIT", 0, Color.white));
        for (int n = 1; n <= 7; n++)
            EnsureItem("KEY_" + n, n + "번 방 열쇠", n + "번 방 문을 여는 열쇠예요. 문 앞에서 F를 누르면 쓰고 열려요.", ItemType.Quest, 1, DrawIcon("KEY_" + n, 1, KeyColors[n - 1]));
        sb.AppendLine("아이템 9개 준비(산소통, 회복 키트, 열쇠 7)");

        // 2. 방 열쇠 연결 + 레시피
        var recipes = new List<CraftRecipeDatabase.Recipe>
        {
            Recipe("CON_OXYGEN", 1, ("MAT_002", 2), ("MAT_003", 1)),     // 얼음 2 + 고철 1
            Recipe("CON_MEDKIT", 1, ("MAT_004", 2), ("MAT_005", 1)),     // 유기물 2 + 수정 1
        };
        for (int n = 1; n <= 7; n++)
        {
            RoomData room = AssetDatabase.LoadAssetAtPath<RoomData>(RoomDir + "/Room_" + n + ".asset");
            if (room == null) { sb.AppendLine("방 자료 없음: Room_" + n); continue; }
            room.keyItemId = "KEY_" + n;
            EditorUtility.SetDirty(room);

            var ings = new List<CraftRecipeDatabase.Ingredient>();
            foreach (RoomData.Requirement r in room.requirements)
                ings.Add(new CraftRecipeDatabase.Ingredient { itemId = r.itemId, count = r.count });
            recipes.Add(new CraftRecipeDatabase.Recipe { resultItemId = "KEY_" + n, resultAmount = 1, ingredients = ings.ToArray() });
        }

        string recPath = "Assets/Resources/CraftRecipes.asset";
        CraftRecipeDatabase db = AssetDatabase.LoadAssetAtPath<CraftRecipeDatabase>(recPath);
        if (db == null) { db = ScriptableObject.CreateInstance<CraftRecipeDatabase>(); AssetDatabase.CreateAsset(db, recPath); }
        db.recipes = recipes.ToArray();
        EditorUtility.SetDirty(db);
        sb.AppendLine("레시피 " + recipes.Count + "개");
        AssetDatabase.SaveAssets();

        // 3. 게임 씬
        Transform canvas = GameObject.Find("Canvas").transform;
        GameObject player = GameObject.FindWithTag("Player");
        if (player.GetComponent<ConsumableUser>() == null) player.AddComponent<ConsumableUser>();

        // 산소: 총량을 줄이고, 기지에서 저절로 차지 않게 한다
        PlayerStatus status = Object.FindFirstObjectByType<PlayerStatus>();
        SerializedObject sso = new SerializedObject(status);
        sso.FindProperty("maxOxygen").floatValue = 70f;
        sso.ApplyModifiedPropertiesWithoutUndo();
        OxygenSystem oxy = player.GetComponent<OxygenSystem>();
        SerializedObject oso = new SerializedObject(oxy);
        oso.FindProperty("refillPerSecond").floatValue = 0f;
        oso.ApplyModifiedPropertiesWithoutUndo();
        sb.AppendLine("산소 총량 70, 기지 자동 충전 0");

        BuildBench(sb);
        BuildScreen(canvas, db, sb);
        UpdateTutorialText(sb);

        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        EditorSceneManager.SaveScene(canvas.gameObject.scene);
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }

    private static CraftRecipeDatabase.Recipe Recipe(string result, int amount, params (string id, int count)[] ing)
    {
        var list = new List<CraftRecipeDatabase.Ingredient>();
        foreach (var i in ing) list.Add(new CraftRecipeDatabase.Ingredient { itemId = i.id, count = i.count });
        return new CraftRecipeDatabase.Recipe { resultItemId = result, resultAmount = amount, ingredients = list.ToArray() };
    }

    // ---------- 아이템 ----------

    private static void EnsureItem(string id, string displayName, string desc, ItemType type, int maxStack, Sprite icon)
    {
        ItemDatabase db = Resources.Load<ItemDatabase>("ItemDatabase");
        ItemData item = null;
        foreach (ItemData it in db.items) if (it != null && it.id == id) item = it;
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(item, "Assets/Items/Item_" + id + ".asset");
            db.items.Add(item);
        }
        item.id = id; item.displayName = displayName; item.description = desc;
        item.icon = icon; item.type = type; item.maxStack = maxStack;
        EditorUtility.SetDirty(item);
        EditorUtility.SetDirty(db);
    }

    // ---------- 아이콘 그리기 (128x128, 배경 투명) ----------

    private const int S = 128;

    private static Sprite DrawIcon(string id, int kind, Color accent)
    {
        Color32[] px = new Color32[S * S];
        Color outline = new Color(0.08f, 0.1f, 0.16f);

        if (kind == 0 && id == "CON_OXYGEN")
        {
            RoundRect(px, 40, 18, 88, 98, 10, outline);
            RoundRect(px, 43, 21, 85, 95, 8, new Color(0.62f, 0.9f, 1f));
            RoundRect(px, 43, 21, 58, 95, 8, new Color(0.45f, 0.78f, 0.95f));
            Rect(px, 43, 38, 85, 46, new Color(0.15f, 0.45f, 0.7f));       // 띠
            Rect(px, 43, 66, 85, 74, new Color(0.15f, 0.45f, 0.7f));
            RoundRect(px, 52, 96, 76, 112, 4, outline);                     // 꼭지
            RoundRect(px, 54, 98, 74, 110, 3, new Color(0.75f, 0.78f, 0.82f));
            Circle(px, 64, 56, 9, outline); Circle(px, 64, 56, 7, new Color(0.95f, 1f, 1f)); // 계기판
            Rect(px, 63, 56, 65, 62, new Color(0.9f, 0.2f, 0.2f));
        }
        else if (kind == 0)
        {
            RoundRect(px, 18, 24, 110, 92, 8, outline);
            RoundRect(px, 21, 27, 107, 89, 6, new Color(0.96f, 0.97f, 1f));
            RoundRect(px, 42, 90, 86, 106, 5, outline);                     // 손잡이
            RoundRect(px, 46, 90, 82, 102, 3, new Color(0.7f, 0.74f, 0.8f));
            Rect(px, 56, 38, 72, 82, new Color(0.9f, 0.18f, 0.2f));         // 십자
            Rect(px, 40, 52, 88, 68, new Color(0.9f, 0.18f, 0.2f));
        }
        else
        {
            Color gold = new Color(1f, 0.82f, 0.25f), goldDark = new Color(0.7f, 0.5f, 0.1f);
            Circle(px, 44, 64, 28, outline); Circle(px, 44, 64, 25, gold);
            Circle(px, 44, 64, 11, new Color(0, 0, 0, 0)); ClearCircle(px, 44, 64, 11);
            Circle(px, 44, 64, 7, accent);                                   // 방마다 다른 색의 보석
            RoundRect(px, 66, 56, 116, 72, 3, outline); RoundRect(px, 68, 58, 114, 70, 2, gold);
            RoundRect(px, 94, 40, 104, 58, 2, outline); RoundRect(px, 96, 42, 102, 58, 1, goldDark);
            RoundRect(px, 106, 44, 116, 58, 2, outline); RoundRect(px, 108, 46, 114, 58, 1, goldDark);
        }

        Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        tex.SetPixels32(px); tex.Apply();
        string path = IconDir + "/" + id + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path);
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Point;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void Put(Color32[] px, int x, int y, Color c)
    {
        if (x < 0 || y < 0 || x >= S || y >= S) return;
        px[y * S + x] = c;
    }

    private static void Rect(Color32[] px, int x0, int y0, int x1, int y1, Color c)
    {
        for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) Put(px, x, y, c);
    }

    private static void Circle(Color32[] px, int cx, int cy, int r, Color c)
    {
        for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) if (x * x + y * y <= r * r) Put(px, cx + x, cy + y, c);
    }

    private static void ClearCircle(Color32[] px, int cx, int cy, int r)
    {
        for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) if (x * x + y * y <= r * r) { int X = cx + x, Y = cy + y; if (X >= 0 && Y >= 0 && X < S && Y < S) px[Y * S + X] = new Color32(0, 0, 0, 0); }
    }

    private static void RoundRect(Color32[] px, int x0, int y0, int x1, int y1, int r, Color c)
    {
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                int dx = Mathf.Max(Mathf.Max(x0 + r - x, 0), x - (x1 - 1 - r));
                int dy = Mathf.Max(Mathf.Max(y0 + r - y, 0), y - (y1 - 1 - r));
                if (dx * dx + dy * dy <= r * r) Put(px, x, y, c);
            }
    }

    // ---------- 제작대 모델 ----------

    private static void BuildBench(StringBuilder sb)
    {
        Transform baseRoot = GameObject.Find("Base").transform;
        Transform old = baseRoot.Find("CraftingBench");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        Material steel = LoadMat("ShellSteel"), dark = LoadMat("ShellDark"), cyan = LoadMat("ShellCyan"), hazard = LoadMat("ShellHazard");
        Material orange = EnsureMat("ShellOrange", new Color(0.95f, 0.5f, 0.12f));

        GameObject bench = new GameObject("CraftingBench");
        bench.transform.SetParent(baseRoot, true);
        bench.transform.position = new Vector3(-20f, 7.5f, 80f);
        bench.AddComponent<CraftingBench>();

        // 탁자: 상판 + 다리 + 아래 선반
        Box("Top", bench.transform, new Vector3(0, 4.1f, 0), new Vector3(10f, 0.9f, 5f), steel, true);
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Box("Leg", bench.transform, new Vector3(sx * 4.4f, 1.8f, sz * 2f), new Vector3(0.9f, 3.6f, 0.9f), dark, false);
        Box("Shelf", bench.transform, new Vector3(0, 1.6f, 0), new Vector3(9.2f, 0.4f, 4.4f), dark, false);

        // 뒤쪽 콘솔 화면 (기울어진 판 + 빛나는 화면)
        GameObject console = Box("Console", bench.transform, new Vector3(0, 6.2f, 1.9f), new Vector3(7f, 3.6f, 0.6f), dark, false);
        console.transform.localRotation = Quaternion.Euler(-12f, 0, 0);
        GameObject screen = Box("Screen", console.transform, new Vector3(0, 0, -0.55f), new Vector3(0.88f, 0.8f, 0.2f), cyan, false);
        screen.transform.localScale = new Vector3(0.88f, 0.8f, 0.5f);

        // 위에 올려둔 것들: 산소통, 회복 키트, 공구
        Box("TankBody", bench.transform, new Vector3(-3.4f, 5.4f, -0.6f), new Vector3(1.4f, 2.0f, 1.4f), cyan, false);
        Box("TankTop", bench.transform, new Vector3(-3.4f, 6.6f, -0.6f), new Vector3(0.7f, 0.5f, 0.7f), steel, false);
        Box("Medkit", bench.transform, new Vector3(3.2f, 4.8f, -0.8f), new Vector3(2.4f, 1.0f, 1.8f), steel, false);
        Box("MedkitCross1", bench.transform, new Vector3(3.2f, 5.32f, -0.8f), new Vector3(1.2f, 0.1f, 0.4f), orange, false);
        Box("MedkitCross2", bench.transform, new Vector3(3.2f, 5.32f, -0.8f), new Vector3(0.4f, 0.1f, 1.2f), orange, false);
        Box("ToolHandle", bench.transform, new Vector3(0.4f, 4.7f, -1.2f), new Vector3(2.4f, 0.35f, 0.5f), orange, false);
        Box("ToolHead", bench.transform, new Vector3(1.8f, 4.8f, -1.2f), new Vector3(0.7f, 0.7f, 0.7f), steel, false);
        Box("StripeL", bench.transform, new Vector3(-4.6f, 3.6f, -2.52f), new Vector3(0.9f, 0.4f, 0.06f), hazard, false);
        Box("StripeR", bench.transform, new Vector3(4.6f, 3.6f, -2.52f), new Vector3(0.9f, 0.4f, 0.06f), hazard, false);

        // 작업 불빛
        GameObject lo = new GameObject("BenchLight");
        lo.transform.SetParent(bench.transform, false);
        lo.transform.localPosition = new Vector3(0, 8f, -1.5f);
        Light l = lo.AddComponent<Light>();
        l.type = LightType.Point; l.color = new Color(0.5f, 0.95f, 1f); l.range = 16f; l.intensity = 40f; l.shadows = LightShadows.None;

        sb.AppendLine("제작대 놓음: " + bench.transform.position);
    }

    private static Material LoadMat(string n)
    {
        return AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/BaseShell/" + n + ".mat");
    }

    private static Material EnsureMat(string n, Color c)
    {
        string path = "Assets/Art/BaseShell/" + n + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.3f);
        EditorUtility.SetDirty(m);
        return m;
    }

    private static GameObject Box(string name, Transform parent, Vector3 localPos, Vector3 size, Material mat, bool collider)
    {
        GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cube);
        c.name = name;
        if (!collider) Object.DestroyImmediate(c.GetComponent<Collider>());
        c.transform.SetParent(parent, false);
        c.transform.localPosition = localPos;
        c.transform.localScale = size;
        c.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return c;
    }

    // ---------- 제작 화면 ----------

    private static void BuildScreen(Transform canvas, CraftRecipeDatabase db, StringBuilder sb)
    {
        Transform ex = canvas.Find("CraftingScreen");
        if (ex != null) Object.DestroyImmediate(ex.gameObject);

        TMP_FontAsset font = null;
        Transform menu = canvas.Find("MonitorMenuPanel");
        if (menu != null) { TextMeshProUGUI any = menu.GetComponentInChildren<TextMeshProUGUI>(true); if (any != null) font = any.font; }

        GameObject root = new GameObject("CraftingScreen", typeof(RectTransform));
        root.transform.SetParent(canvas, false);
        Stretch(root.GetComponent<RectTransform>());
        CraftingScreen screen = root.AddComponent<CraftingScreen>();

        GameObject panel = new GameObject("Panel", typeof(RectTransform));
        panel.transform.SetParent(root.transform, false);
        Stretch(panel.GetComponent<RectTransform>());

        Image(panel.transform, "Dim", new Color(0f, 0f, 0f, 0.55f), Vector2.zero, Vector2.zero);
        RectTransform window = Image(panel.transform, "Window", new Color(0.07f, 0.09f, 0.13f, 0.97f), Vector2.zero, new Vector2(1100f, 660f));
        Outline ol = window.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(0.3f, 0.85f, 1f, 0.8f); ol.effectDistance = new Vector2(2f, -2f);

        Text(window, "Title", font, "제작대", 40, new Color(0.85f, 0.97f, 1f), TextAlignmentOptions.Left, -530f + 200f, 285f, 400f, 56f);
        Text(window, "Hint", font, "Esc 또는 F로 닫기", 22, new Color(0.65f, 0.75f, 0.8f), TextAlignmentOptions.Right, 530f - 300f, 285f, 600f, 40f, true);

        int n = db.recipes.Length;
        var buttons = new Button[n]; var icons = new UnityEngine.UI.Image[n]; var labels = new TextMeshProUGUI[n];
        for (int i = 0; i < n; i++)
        {
            float y = 210f - i * 58f;
            RectTransform row = Image(window, "Recipe_" + i, new Color(0.1f, 0.14f, 0.2f, 0.9f), new Vector2(-330f, y), new Vector2(400f, 52f));
            Button b = row.gameObject.AddComponent<Button>();
            b.targetGraphic = row.GetComponent<UnityEngine.UI.Image>();
            buttons[i] = b;

            RectTransform ic = Image(row, "Icon", Color.white, new Vector2(-170f, 0f), new Vector2(44f, 44f));
            ic.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            icons[i] = ic.GetComponent<UnityEngine.UI.Image>();

            TextMeshProUGUI lb = Text(row, "Label", font, "", 28, Color.white, TextAlignmentOptions.Left, -130f + 160f, 0f, 320f, 48f);
            labels[i] = lb;
        }

        RectTransform dIcon = Image(window, "DetailIcon", Color.white, new Vector2(-30f, 170f), new Vector2(120f, 120f));
        TextMeshProUGUI dName = Text(window, "DetailName", font, "", 40, Color.white, TextAlignmentOptions.Left, 70f + 230f, 190f, 460f, 60f);
        TextMeshProUGUI dDesc = Text(window, "DetailDesc", font, "", 26, new Color(0.75f, 0.85f, 0.9f), TextAlignmentOptions.TopLeft, -90f + 300f, 90f, 600f, 80f);
        dDesc.enableWordWrapping = true;
        TextMeshProUGUI dIng = Text(window, "Ingredients", font, "", 30, Color.white, TextAlignmentOptions.TopLeft, -90f + 300f, -50f, 600f, 220f);
        dIng.richText = true; dIng.enableWordWrapping = true;

        RectTransform cb = Image(window, "CraftButton", new Color(0.12f, 0.45f, 0.6f, 1f), new Vector2(210f, -225f), new Vector2(320f, 70f));
        Button craft = cb.gameObject.AddComponent<Button>();
        craft.targetGraphic = cb.GetComponent<UnityEngine.UI.Image>();
        ColorBlock cbk = craft.colors; cbk.disabledColor = new Color(0.3f, 0.3f, 0.3f, 0.8f); craft.colors = cbk;
        Text(cb, "Label", font, "제작", 36, Color.white, TextAlignmentOptions.Center, 0f, 0f, 300f, 60f);

        TextMeshProUGUI msg = Text(window, "Message", font, "", 26, new Color(1f, 0.9f, 0.6f), TextAlignmentOptions.Center, 210f, -290f, 600f, 40f);
        msg.richText = true;
        dName.richText = true;

        SerializedObject so = new SerializedObject(screen);
        so.FindProperty("panel").objectReferenceValue = panel;
        SetArray(so.FindProperty("recipeButtons"), buttons);
        SetArray(so.FindProperty("recipeIcons"), icons);
        SetArray(so.FindProperty("recipeLabels"), labels);
        so.FindProperty("detailIcon").objectReferenceValue = dIcon.GetComponent<UnityEngine.UI.Image>();
        so.FindProperty("detailName").objectReferenceValue = dName;
        so.FindProperty("detailDesc").objectReferenceValue = dDesc;
        so.FindProperty("ingredientText").objectReferenceValue = dIng;
        so.FindProperty("craftButton").objectReferenceValue = craft;
        so.FindProperty("messageText").objectReferenceValue = msg;
        so.ApplyModifiedPropertiesWithoutUndo();

        panel.SetActive(false);
        canvas.Find("PauseMenu").SetAsLastSibling();
        sb.AppendLine("제작 화면 만듦: 목록 " + n + "줄");
    }

    private static void SetArray<T>(SerializedProperty p, T[] items) where T : Object
    {
        p.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    private static RectTransform Image(Transform parent, string name, Color color, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        if (size == Vector2.zero) Stretch(rt);
        else { rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.sizeDelta = size; rt.anchoredPosition = pos; }
        go.GetComponent<UnityEngine.UI.Image>().color = color;
        return rt;
    }

    private static TextMeshProUGUI Text(Transform parent, string name, TMP_FontAsset font, string text, float size, Color color, TextAlignmentOptions align, float x, float y, float w, float h, bool dummy = false)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h); rt.anchoredPosition = new Vector2(x, y);
        TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text; t.fontSize = size; t.color = color; t.alignment = align; t.raycastTarget = false; t.enableWordWrapping = false;
        return t;
    }

    // ---------- 안내창 글자 ----------

    private static void UpdateTutorialText(StringBuilder sb)
    {
        TutorialGuide guide = Object.FindFirstObjectByType<TutorialGuide>(FindObjectsInactive.Include);
        if (guide == null) return;

        SerializedObject so = new SerializedObject(guide);
        SerializedProperty it = so.GetIterator();
        bool changed = false;
        while (it.Next(true))
        {
            if (it.propertyType != SerializedPropertyType.String) continue;
            string s = it.stringValue;
            if (s.Contains("기지로 돌아오면 다시 채워집니다"))
            {
                it.stringValue = s.Replace("전투장에서는 산소가 줄어듭니다.\n기지로 돌아오면 다시 채워집니다.",
                    "산소는 담장 밖에서 줄어듭니다.\n제작대(F)에서 재료로 산소통을 만들어\n마우스 오른쪽 버튼으로 쓰세요.");
                changed = true;
            }
            if (s.Contains("방 문") || s.Contains("재료로 문"))
                sb.AppendLine("안내 글 확인 필요: " + s.Replace("\n", " / "));
        }
        if (changed) so.ApplyModifiedPropertiesWithoutUndo();
        sb.AppendLine(changed ? "안내창 산소 설명 수정" : "안내창 산소 설명 못 찾음");
    }
}

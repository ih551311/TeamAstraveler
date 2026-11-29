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
/// 무기를 핫바 아이템으로 만들고(그림 굽기 + 아이템 정의), Tab 인벤토리 화면을 Canvas에 만든다.
/// 열려 있는 게임 씬(MoonBaseScene)에서 실행한다. 다시 실행해도 같은 결과가 나온다.
/// </summary>
public static class InventoryScreenBuilder
{
    private const string IconDir = "Assets/Items/Icons";

    public static string Build()
    {
        StringBuilder sb = new StringBuilder();
        BattlePlayer player = Object.FindFirstObjectByType<BattlePlayer>();
        SerializedObject pso = new SerializedObject(player);
        SerializedProperty weapons = pso.FindProperty("weapons");

        // 1. 무기 그림과 아이템 정의
        string[] ids = { "WPN_SWORD", "WPN_GUN" };
        for (int i = 0; i < ids.Length && i < weapons.arraySize; i++)
        {
            SerializedProperty w = weapons.GetArrayElementAtIndex(i);
            Transform model = w.FindPropertyRelative("model").objectReferenceValue as Transform;
            string name = w.FindPropertyRelative("displayName").stringValue;
            w.FindPropertyRelative("itemId").stringValue = ids[i];

            Sprite icon = RenderIcon(model, ids[i], i == 0 ? new Vector3(-40f, 35f, 0f) : new Vector3(-20f, 40f, 0f));
            EnsureItem(ids[i], name, icon);
            sb.AppendLine("무기 아이템 " + ids[i] + " (" + name + ") 그림 " + (icon != null));
        }
        pso.ApplyModifiedPropertiesWithoutUndo();

        // 2. 쓰지 않는 화면 정리
        Transform canvas = GameObject.Find("Canvas").transform;
        foreach (string n in new[] { "InventoryPopup", "WeaponText", "InventoryScreen" })
        {
            Transform t = canvas.Find(n);
            if (t != null) { Object.DestroyImmediate(t.gameObject); sb.AppendLine("지움: " + n); }
        }

        // 3. 인벤토리 화면
        BuildScreen(canvas, sb);

        // 4. 안내창 글자
        UpdateTutorialText(sb);

        // 5. BattleManager가 지운 글자를 붙들지 않게
        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        EditorSceneManager.SaveScene(canvas.gameObject.scene);
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }

    // ---------- 무기 그림 ----------

    private static Sprite RenderIcon(Transform model, string id, Vector3 euler)
    {
        string path = IconDir + "/" + id + ".png";
        if (model == null) return null;

        // 화면 밖 멀리에 복사본을 놓고 찍는다
        Vector3 origin = new Vector3(4000f, 4000f, 4000f);
        GameObject root = new GameObject("IconStage");
        root.transform.position = origin;
        GameObject copy = Object.Instantiate(model.gameObject, root.transform);
        copy.SetActive(true);
        copy.transform.localPosition = Vector3.zero;
        copy.transform.localRotation = Quaternion.Euler(euler);
        copy.transform.localScale = Vector3.one;
        foreach (TrailRenderer tr in copy.GetComponentsInChildren<TrailRenderer>(true)) tr.enabled = false;

        Bounds b = default; bool has = false;
        foreach (Renderer r in copy.GetComponentsInChildren<Renderer>())
        {
            if (r is TrailRenderer) continue;
            if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
        }

        GameObject lightObj = new GameObject("IconLight");
        lightObj.transform.SetParent(root.transform, false);
        lightObj.transform.rotation = Quaternion.Euler(35f, -30f, 0f);
        Light light = lightObj.AddComponent<Light>();
        light.type = LightType.Directional; light.intensity = 1.6f; light.shadows = LightShadows.None;

        GameObject camObj = new GameObject("IconCam");
        camObj.transform.SetParent(root.transform, false);
        Camera cam = camObj.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        float size = Mathf.Max(b.extents.x, b.extents.y, b.extents.z) * 1.15f;
        cam.orthographicSize = size;
        cam.transform.position = b.center + new Vector3(0f, 0f, -size * 4f);
        cam.transform.rotation = Quaternion.identity;
        cam.nearClipPlane = 0.1f; cam.farClipPlane = size * 10f;

        RenderTexture rt = new RenderTexture(256, 256, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render(); cam.Render();
        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(256, 256, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, 256, 256), 0, 0); tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(path, tex.EncodeToPNG());

        Object.DestroyImmediate(tex);
        rt.Release(); Object.DestroyImmediate(rt);
        Object.DestroyImmediate(root);

        AssetDatabase.ImportAsset(path);
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ---------- 아이템 정의 ----------

    private static void EnsureItem(string id, string displayName, Sprite icon)
    {
        ItemDatabase db = Resources.Load<ItemDatabase>("ItemDatabase");
        string dbPath = AssetDatabase.GetAssetPath(db);

        ItemData existing = null;
        foreach (ItemData it in db.items) if (it != null && it.id == id) existing = it;

        if (existing == null)
        {
            existing = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(existing, "Assets/Items/Item_" + id + ".asset");
            db.items.Add(existing);
        }
        existing.id = id;
        existing.displayName = displayName;
        existing.icon = icon;
        existing.type = ItemType.Equipment;
        existing.maxStack = 1;
        EditorUtility.SetDirty(existing);
        EditorUtility.SetDirty(db);
    }

    // ---------- 인벤토리 화면 ----------

    private static void BuildScreen(Transform canvas, StringBuilder sb)
    {
        Transform hotbarPanel = canvas.Find("HotbarPanel");
        GameObject slotTemplate = hotbarPanel.Find("Slot1").gameObject;

        // 글꼴은 모니터 메뉴 글자와 같은 것을 쓴다
        TMP_FontAsset font = null;
        Transform menu = canvas.Find("MonitorMenuPanel");
        if (menu != null) { TextMeshProUGUI any = menu.GetComponentInChildren<TextMeshProUGUI>(true); if (any != null) font = any.font; }

        GameObject root = new GameObject("InventoryScreen", typeof(RectTransform));
        root.transform.SetParent(canvas, false);
        Stretch(root.GetComponent<RectTransform>());
        InventoryScreen screen = root.AddComponent<InventoryScreen>();

        // 켜고 끄는 패널(이 안에 모든 것을 넣는다)
        GameObject panel = new GameObject("Panel", typeof(RectTransform));
        panel.transform.SetParent(root.transform, false);
        Stretch(panel.GetComponent<RectTransform>());

        // 뒤를 어둡게 + 클릭이 뒤로 새지 않게
        MakeImage("Dim", panel.transform, new Color(0f, 0f, 0f, 0.55f), Vector2.zero, Vector2.zero, true);

        RectTransform window = MakeImage("Window", panel.transform, new Color(0.07f, 0.09f, 0.13f, 0.96f), Vector2.zero, new Vector2(900f, 600f), true);
        Outline outline = window.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.3f, 0.85f, 1f, 0.8f);
        outline.effectDistance = new Vector2(2f, -2f);

        MakeText("Title", window, font, "인벤토리", 38, new Color(0.85f, 0.97f, 1f), TextAlignmentOptions.Left, new Vector2(-430f, 262f), new Vector2(500f, 56f));
        MakeText("Hint", window, font, "Tab 또는 Esc로 닫기  ·  칸을 끌어서 옮겨요", 22, new Color(0.65f, 0.75f, 0.8f), TextAlignmentOptions.Right, new Vector2(430f, 262f), new Vector2(560f, 40f));

        // 인벤토리 칸 10 x 3
        const int cols = 10, rows = 3;
        const float step = 82f;
        var storage = new List<HotbarSlotUI>();
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                Vector2 pos = new Vector2(-4.5f * step + c * step, 148f - r * step);
                storage.Add(CloneSlot(slotTemplate, window, "Slot_" + (r * cols + c + 1).ToString("00"), pos));
            }

        MakeText("HotbarLabel", window, font, "핫바  (숫자 1~0, 마우스 휠로 고르기)", 24, new Color(0.65f, 0.85f, 0.95f), TextAlignmentOptions.Left, new Vector2(-436f, -78f), new Vector2(700f, 36f));

        // 핫바 한 줄
        var hot = new List<HotbarSlotUI>();
        for (int c = 0; c < cols; c++)
        {
            Vector2 pos = new Vector2(-4.5f * step + c * step, -140f);
            hot.Add(CloneSlot(slotTemplate, window, "Hot_" + (c + 1).ToString("00"), pos));
        }

        TextMeshProUGUI tooltip = MakeText("Tooltip", window, font, "", 28, Color.white, TextAlignmentOptions.Center, new Vector2(0f, -236f), new Vector2(700f, 44f));

        SerializedObject so = new SerializedObject(screen);
        so.FindProperty("panel").objectReferenceValue = panel;
        so.FindProperty("tooltipText").objectReferenceValue = tooltip;
        SerializedProperty sp = so.FindProperty("storageSlots");
        sp.arraySize = storage.Count;
        for (int i = 0; i < storage.Count; i++) sp.GetArrayElementAtIndex(i).objectReferenceValue = storage[i];
        SerializedProperty hp = so.FindProperty("hotbarSlots");
        hp.arraySize = hot.Count;
        for (int i = 0; i < hot.Count; i++) hp.GetArrayElementAtIndex(i).objectReferenceValue = hot[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        panel.SetActive(false);
        canvas.Find("PauseMenu").SetAsLastSibling();
        sb.AppendLine("인벤토리 화면 만듦: 칸 " + storage.Count + " + 핫바 " + hot.Count);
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

    private static TextMeshProUGUI MakeText(string name, Transform parent, TMP_FontAsset font, string text, float size, Color color, TextAlignmentOptions align, Vector2 pos, Vector2 box)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = box; rt.anchoredPosition = pos;
        TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text; t.fontSize = size; t.color = color; t.alignment = align; t.raycastTarget = false;
        t.enableWordWrapping = false;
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
        return go.GetComponent<HotbarSlotUI>();
    }

    // ---------- 안내창 글자 ----------

    private static void UpdateTutorialText(StringBuilder sb)
    {
        TutorialGuide guide = Object.FindFirstObjectByType<TutorialGuide>(FindObjectsInactive.Include);
        if (guide == null) return;
        foreach (TMP_Text t in guide.GetComponentsInChildren<TMP_Text>(true))
        {
            if (t.text != null && t.text.Contains("무기 교체"))
            {
                t.text = t.text.Replace("무기 교체 :  Q", "무기 교체 :  숫자 1~0 / 마우스 휠 (핫바)\n인벤토리 :  Tab");
                EditorUtility.SetDirty(t);
                sb.AppendLine("안내창 글자 수정");
            }
        }
    }
}


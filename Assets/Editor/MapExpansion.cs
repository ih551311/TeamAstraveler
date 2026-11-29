using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 맵을 3x3 타일(1800 x 1800)로 넓히고, 모니터에 넣을 지도를 만든다. 단계마다 따로 실행한다.
/// 이웃 타일은 원래 지형을 좌우/앞뒤로 뒤집은 것이라 이음새가 끊기지 않는다.
/// </summary>
public static class MapExpansion
{
    private const string SrcPath = "Assets/Battle/LunarTerrain.asset";
    private const string Dir = "Assets/Scenes/MoonBase_Terrain";
    private const float Tile = 600f;

    // ===================== 1단계: 뒤집은 지형 3종 =====================

    public static string Step1_Variants()
    {
        StringBuilder sb = new StringBuilder();
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Scenes", "MoonBase_Terrain");

        string[] names = { "Tile_X", "Tile_Z", "Tile_XZ" };
        bool[] flipX = { true, false, true };
        bool[] flipZ = { false, true, true };

        for (int v = 0; v < 3; v++)
        {
            string path = Dir + "/" + names[v] + ".asset";
            if (AssetDatabase.LoadAssetAtPath<TerrainData>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CopyAsset(SrcPath, path);
            TerrainData td = AssetDatabase.LoadAssetAtPath<TerrainData>(path);
            td.size = new Vector3(Tile, 110f, Tile);

            int res = td.heightmapResolution;
            float[,] h = td.GetHeights(0, 0, res, res);
            float[,] n = new float[res, res];
            for (int z = 0; z < res; z++)
                for (int x = 0; x < res; x++)
                    n[z, x] = h[flipZ[v] ? res - 1 - z : z, flipX[v] ? res - 1 - x : x];
            td.SetHeights(0, 0, n);

            int aw = td.alphamapWidth, ah = td.alphamapHeight, al = td.alphamapLayers;
            float[,,] a = td.GetAlphamaps(0, 0, aw, ah);
            float[,,] na = new float[ah, aw, al];
            for (int z = 0; z < ah; z++)
                for (int x = 0; x < aw; x++)
                    for (int l = 0; l < al; l++)
                        na[z, x, l] = a[flipZ[v] ? ah - 1 - z : z, flipX[v] ? aw - 1 - x : x, l];
            td.SetAlphamaps(0, 0, na);
            EditorUtility.SetDirty(td);
            sb.AppendLine(names[v] + " 만듦");
        }
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }

    // ===================== 2단계: 타일 8개 놓기 =====================

    public static string Step2_Tiles()
    {
        StringBuilder sb = new StringBuilder();
        Terrain center = GameObject.Find("LunarTerrain").GetComponent<Terrain>();

        Transform old = GameObject.Find("TerrainTiles") != null ? GameObject.Find("TerrainTiles").transform : null;
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject parent = new GameObject("TerrainTiles");
        TerrainData tx = AssetDatabase.LoadAssetAtPath<TerrainData>(Dir + "/Tile_X.asset");
        TerrainData tz = AssetDatabase.LoadAssetAtPath<TerrainData>(Dir + "/Tile_Z.asset");
        TerrainData txz = AssetDatabase.LoadAssetAtPath<TerrainData>(Dir + "/Tile_XZ.asset");

        var grid = new Dictionary<Vector2Int, Terrain>();
        grid[Vector2Int.zero] = center;
        for (int i = -1; i <= 1; i++)
            for (int j = -1; j <= 1; j++)
            {
                if (i == 0 && j == 0) continue;
                TerrainData td = (i != 0 && j != 0) ? txz : (i != 0 ? tx : tz);
                GameObject go = Terrain.CreateTerrainGameObject(td);
                go.name = "Tile_" + i + "_" + j;
                go.transform.SetParent(parent.transform, false);
                go.transform.position = new Vector3(-Tile * 0.5f + Tile * i, 0f, -Tile * 0.5f + Tile * j);
                go.layer = center.gameObject.layer;

                Terrain t = go.GetComponent<Terrain>();
                t.materialTemplate = center.materialTemplate;
                t.heightmapPixelError = center.heightmapPixelError;
                t.basemapDistance = center.basemapDistance;
                t.drawInstanced = center.drawInstanced;
                t.shadowCastingMode = center.shadowCastingMode;
                t.groupingID = 0;
                t.allowAutoConnect = true;
                grid[new Vector2Int(i, j)] = t;
            }

        foreach (var kv in grid)
        {
            Vector2Int p = kv.Key;
            grid.TryGetValue(p + new Vector2Int(-1, 0), out Terrain left);
            grid.TryGetValue(p + new Vector2Int(0, 1), out Terrain top);
            grid.TryGetValue(p + new Vector2Int(1, 0), out Terrain right);
            grid.TryGetValue(p + new Vector2Int(0, -1), out Terrain bottom);
            kv.Value.SetNeighbors(left, top, right, bottom);
        }

        // 바깥 벽: 3배로
        foreach (Transform w in GameObject.Find("EdgeWalls").transform)
        {
            Vector3 pos = w.position;
            bool ns = Mathf.Abs(pos.z) > Mathf.Abs(pos.x);
            if (Mathf.Abs(pos.x) > 400f || Mathf.Abs(pos.z) > 400f) continue;   // 이미 키운 벽은 건너뜀
            pos.x *= 3f; pos.z *= 3f; w.position = pos;
            BoxCollider bc = w.GetComponent<BoxCollider>();
            Vector3 s = bc.size;
            if (ns) s.x *= 3f; else s.z *= 3f;
            bc.size = s;
        }

        sb.AppendLine("타일 " + (grid.Count - 1) + "개 놓음, 벽 3배");
        EditorSceneManager.MarkSceneDirty(parent.scene);
        EditorSceneManager.SaveScene(parent.scene);
        return sb.ToString();
    }

    // ===================== 3단계: 바위 더 놓기 =====================

    private static bool HeightAt(float x, float z, out float y)
    {
        foreach (Terrain t in Terrain.activeTerrains)
        {
            Vector3 p = t.transform.position, s = t.terrainData.size;
            if (x >= p.x && x <= p.x + s.x && z >= p.z && z <= p.z + s.z)
            {
                y = t.SampleHeight(new Vector3(x, 0f, z)) + p.y;
                return true;
            }
        }
        y = 0f;
        return false;
    }

    public static string Step3_Rocks(int perTile)
    {
        Transform rocksRoot = GameObject.Find("Rocks").transform;

        // 이전에 늘린 바위는 지우고 다시 놓는다
        for (int i = rocksRoot.childCount - 1; i >= 0; i--)
            if (rocksRoot.GetChild(i).name.Contains("_far")) Object.DestroyImmediate(rocksRoot.GetChild(i).gameObject);

        var sources = new List<Transform>();
        var offsets = new List<float>();
        foreach (Transform r in rocksRoot)
        {
            if (HeightAt(r.position.x, r.position.z, out float gy)) { sources.Add(r); offsets.Add(r.position.y - gy); }
        }

        System.Random rng = new System.Random(21);
        int added = 0;
        for (int i = -1; i <= 1; i++)
            for (int j = -1; j <= 1; j++)
            {
                if (i == 0 && j == 0) continue;
                float cx = Tile * i, cz = Tile * j;
                for (int k = 0; k < perTile; k++)
                {
                    float x = cx + ((float)rng.NextDouble() - 0.5f) * (Tile - 20f);
                    float z = cz + ((float)rng.NextDouble() - 0.5f) * (Tile - 20f);
                    if (!HeightAt(x, z, out float gy)) continue;
                    int s = rng.Next(sources.Count);
                    GameObject c = Object.Instantiate(sources[s].gameObject, rocksRoot);
                    c.name = sources[s].name + "_far" + added;
                    float sc = 0.8f + (float)rng.NextDouble() * 0.6f;
                    c.transform.localScale = sources[s].localScale * sc;
                    c.transform.position = new Vector3(x, gy + offsets[s] * sc, z);
                    c.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f) * sources[s].rotation;
                    added++;
                }
            }
        EditorSceneManager.MarkSceneDirty(rocksRoot.gameObject.scene);
        return "바위 " + added + "개 추가, 전체 " + rocksRoot.childCount + "개";
    }

    // ===================== 4단계: 스포너 =====================

    public static string Step4_Spawners(int total)
    {
        StringBuilder sb = new StringBuilder();
        Transform root = GameObject.Find("Spawners").transform;
        var list = new List<Transform>();
        foreach (Transform s in root) list.Add(s);

        // 큰 맵 쪽에 새로 놓은 것은 지우고 처음 18개만 남긴다
        for (int i = list.Count - 1; i >= 18; i--) { Object.DestroyImmediate(list[i].gameObject); list.RemoveAt(i); }

        System.Random rng = new System.Random(33);
        var positions = new List<Vector3>();
        foreach (Transform s in list) positions.Add(s.position);

        for (int tries = 0; tries < 20000 && positions.Count < total; tries++)
        {
            float x = ((float)rng.NextDouble() * 2f - 1f) * 860f;
            float z = ((float)rng.NextDouble() * 2f - 1f) * 860f;
            if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) < 330f) continue;        // 가운데 타일은 처음 18개가 맡는다
            if (!HeightAt(x, z, out float y)) continue;

            Terrain tile = null;
            foreach (Terrain t in Terrain.activeTerrains)
            {
                Vector3 p = t.transform.position;
                if (x >= p.x && x <= p.x + Tile && z >= p.z && z <= p.z + Tile) { tile = t; break; }
            }
            if (tile == null) continue;
            Vector3 n = tile.terrainData.GetInterpolatedNormal((x - tile.transform.position.x) / Tile, (z - tile.transform.position.z) / Tile);
            if (n.y < 0.9f) continue;

            bool near = false;
            foreach (Vector3 q in positions) if (new Vector2(q.x - x, q.z - z).magnitude < 150f) { near = true; break; }
            if (near) continue;
            positions.Add(new Vector3(x, y, z));
        }

        for (int i = list.Count; i < positions.Count; i++)
        {
            GameObject c = Object.Instantiate(list[0].gameObject, root);
            c.name = "Spawner_" + (i + 1).ToString("00");
            c.transform.position = positions[i];
            list.Add(c.transform);
        }
        sb.AppendLine("스포너 " + list.Count + "곳");
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        return sb.ToString();
    }

    // ===================== 5단계: 지도 그림 굽기 =====================

    public static string Step5_BakeMap()
    {
        const int Size = 2048;
        string dir = "Assets/UI/Map";
        if (!AssetDatabase.IsValidFolder("Assets/UI")) AssetDatabase.CreateFolder("Assets", "UI");
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/UI", "Map");

        GameObject camObj = new GameObject("MapBakeCam");
        Camera cam = camObj.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 900f;
        cam.nearClipPlane = 1f; cam.farClipPlane = 3000f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.04f, 0.05f, 0.07f);
        camObj.transform.position = new Vector3(0f, 1400f, 0f);
        camObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        RenderTexture rt = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render(); cam.Render();
        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
        tex.Apply();
        RenderTexture.active = null;

        // 살짝 청록빛으로 물들이고 대비를 올려서 지도처럼 보이게 한다
        Color[] px = tex.GetPixels();
        for (int i = 0; i < px.Length; i++)
        {
            Color c = px[i];
            float g = (c.r + c.g + c.b) / 3f;
            g = Mathf.Clamp01((g - 0.25f) * 1.5f + 0.2f);
            px[i] = new Color(g * 0.78f, g * 0.95f, g * 1.05f, 1f);
        }
        tex.SetPixels(px); tex.Apply();

        string path = dir + "/MoonMap.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        rt.Release(); Object.DestroyImmediate(rt);
        Object.DestroyImmediate(camObj);

        AssetDatabase.ImportAsset(path);
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        imp.textureType = TextureImporterType.Sprite;
        imp.mipmapEnabled = false;
        imp.maxTextureSize = 2048;
        imp.textureCompression = TextureImporterCompression.Compressed;
        imp.SaveAndReimport();
        return "지도 그림 저장: " + path + " (" + new FileInfo(path).Length / 1024 + " KB)";
    }

    // ===================== 6단계: 지도 화면 =====================

    private const int S = 64;

    private static Sprite MakeSprite(string name, System.Action<Color32[]> draw)
    {
        Color32[] px = new Color32[S * S];
        draw(px);
        Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        tex.SetPixels32(px); tex.Apply();
        string path = "Assets/UI/Map/" + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        imp.textureType = TextureImporterType.Sprite;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void Px(Color32[] px, int x, int y, Color c) { if (x >= 0 && y >= 0 && x < S && y < S) px[y * S + x] = c; }

    public static string Step6_MapUi()
    {
        StringBuilder sb = new StringBuilder();
        Sprite map = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Map/MoonMap.png");

        // 화살표 (위를 향함), 기지 표시(노란 테두리 사각형), 적 점(빨강)
        Sprite arrow = MakeSprite("MapPlayer", px =>
        {
            for (int y = 4; y < 60; y++)
            {
                float half = (60 - y) * 0.45f;
                for (int x = 32 - (int)half - 3; x <= 32 + (int)half + 3; x++)
                {
                    bool inner = Mathf.Abs(x - 32) <= half - 1 && y > 8 && y < 56 && y > 4 + 3;
                    Px(px, x, y, inner ? new Color(0.3f, 0.95f, 1f) : new Color(0.05f, 0.1f, 0.15f));
                }
            }
        });
        Sprite square = MakeSprite("MapBase", px =>
        {
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
                {
                    bool border = x < 5 || y < 5 || x >= S - 5 || y >= S - 5;
                    Px(px, x, y, border ? new Color(1f, 0.85f, 0.2f, 1f) : new Color(1f, 0.85f, 0.2f, 0.18f));
                }
        });

        Transform canvas = GameObject.Find("Canvas").transform;
        Transform exOld = canvas.Find("MapPanel");
        if (exOld != null) Object.DestroyImmediate(exOld.gameObject);

        TMP_FontAsset font = null;
        Transform menu = canvas.Find("MonitorMenuPanel");
        TextMeshProUGUI anyText = menu.GetComponentInChildren<TextMeshProUGUI>(true);
        if (anyText != null) font = anyText.font;

        // 지도 창
        GameObject panel = new GameObject("MapPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(MapView));
        panel.transform.SetParent(canvas, false);
        RectTransform prt = panel.GetComponent<RectTransform>();
        prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f); prt.sizeDelta = new Vector2(1100f, 840f); prt.anchoredPosition = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.11f, 0.98f);
        Outline ol = panel.GetComponent<Outline>(); ol.effectColor = new Color(0.3f, 0.85f, 1f, 0.8f); ol.effectDistance = new Vector2(2f, -2f);

        Txt(panel.transform, "Title", font, "ASTRAVELER  지도", 38, new Color(0.85f, 0.97f, 1f), TextAlignmentOptions.Left, -490f + 300f, 385f, 600f, 54f);

        RectTransform mapRt = Img(panel.transform, "Map", map, Color.white, new Vector2(-170f, -25f), new Vector2(720f, 720f));
        mapRt.gameObject.AddComponent<Outline>().effectColor = new Color(0.3f, 0.85f, 1f, 0.6f);

        RectTransform baseM = Img(mapRt, "BaseMarker", square, Color.white, Vector2.zero, new Vector2(40f, 40f));
        RectTransform player = Img(mapRt, "PlayerMarker", arrow, Color.white, Vector2.zero, new Vector2(30f, 30f));

        // 오른쪽: 내 위치와 범례
        TextMeshProUGUI info = Txt(panel.transform, "Info", font, "", 28, Color.white, TextAlignmentOptions.TopLeft, 380f, 255f, 300f, 130f);
        info.enableWordWrapping = true;
        Img(panel.transform, "LegendPlayer", arrow, Color.white, new Vector2(260f, 130f), new Vector2(30f, 30f));
        Txt(panel.transform, "LegendPlayerText", font, "나 (바라보는 쪽)", 24, Color.white, TextAlignmentOptions.Left, 290f + 125f, 130f, 250f, 36f);
        Img(panel.transform, "LegendBase", square, Color.white, new Vector2(260f, 80f), new Vector2(28f, 28f));
        Txt(panel.transform, "LegendBaseText", font, "기지", 24, Color.white, TextAlignmentOptions.Left, 290f + 125f, 80f, 250f, 36f);
        TextMeshProUGUI north = Txt(panel.transform, "NorthText", font, "지도의 위쪽이 북쪽이에요.\n기지 문은 북쪽에 있어요.", 22, new Color(0.65f, 0.8f, 0.85f), TextAlignmentOptions.TopLeft, 380f, -60f, 300f, 100f);
        north.enableWordWrapping = true;

        // 뒤로 버튼
        RectTransform backRt = Img(panel.transform, "BackButton", null, new Color(0.12f, 0.45f, 0.6f, 1f), new Vector2(395f, -355f), new Vector2(200f, 64f));
        Button back = backRt.gameObject.AddComponent<Button>();
        back.targetGraphic = backRt.GetComponent<Image>();
        Txt(backRt, "Label", font, "뒤로", 32, Color.white, TextAlignmentOptions.Center, 0f, 0f, 180f, 56f);

        // MapView 연결
        MapView view = panel.GetComponent<MapView>();
        SerializedObject vso = new SerializedObject(view);
        vso.FindProperty("mapRect").objectReferenceValue = mapRt;
        vso.FindProperty("playerMarker").objectReferenceValue = player;
        vso.FindProperty("baseMarker").objectReferenceValue = baseM;
        vso.FindProperty("infoText").objectReferenceValue = info;
        vso.ApplyModifiedPropertiesWithoutUndo();

        // 모니터 메뉴에 "지도 보기" 단추
        MonitorMenu monitor = Object.FindFirstObjectByType<MonitorMenu>();
        Transform cipherBtn = menu.Find("Button_Cipher");
        Transform mapBtn = menu.Find("Button_Map");
        if (mapBtn != null) Object.DestroyImmediate(mapBtn.gameObject);
        GameObject nb = Object.Instantiate(cipherBtn.gameObject, menu);
        nb.name = "Button_Map";
        Button nbBtn = nb.GetComponent<Button>();
        nbBtn.onClick = new Button.ButtonClickedEvent();
        UnityEventTools.AddPersistentListener(nbBtn.onClick, monitor.OnClickMap);
        nb.GetComponentInChildren<TextMeshProUGUI>(true).text = "지도 보기";
        nb.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 30f);
        cipherBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -85f);

        back.onClick = new Button.ButtonClickedEvent();
        UnityEventTools.AddPersistentListener(back.onClick, monitor.OnClickBack);

        SerializedObject mso = new SerializedObject(monitor);
        mso.FindProperty("mapPanel").objectReferenceValue = panel;
        mso.ApplyModifiedPropertiesWithoutUndo();

        panel.SetActive(false);
        canvas.Find("PauseMenu").SetAsLastSibling();
        sb.AppendLine("지도 화면과 모니터 단추 만듦");
        EditorSceneManager.MarkSceneDirty(panel.scene);
        EditorSceneManager.SaveScene(panel.scene);
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }

    // ===================== 7단계: 안 가 본 곳을 가리는 안개 =====================

    public static string Step7_Fog()
    {
        StringBuilder sb = new StringBuilder();
        Transform canvas = GameObject.Find("Canvas").transform;
        Transform panel = canvas.Find("MapPanel");
        Transform mapRt = panel.Find("Map");

        Transform oldFog = mapRt.Find("Fog");
        if (oldFog != null) Object.DestroyImmediate(oldFog.gameObject);

        GameObject go = new GameObject("Fog", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        go.transform.SetParent(mapRt, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        go.GetComponent<RawImage>().raycastTarget = false;
        go.transform.SetSiblingIndex(0);   // 지도 그림 바로 위, 표시들 아래

        SerializedObject so = new SerializedObject(panel.GetComponent<MapView>());
        so.FindProperty("fogImage").objectReferenceValue = go.GetComponent<RawImage>();
        so.ApplyModifiedPropertiesWithoutUndo();

        // 안내 글자
        Transform north = panel.Find("NorthText");
        TextMeshProUGUI t = north.GetComponent<TextMeshProUGUI>();
        t.text = "지도의 위쪽이 북쪽이에요.\n기지 문은 북쪽에 있어요.\n가 본 곳만 지도에 밝혀져요.";

        // 플레이어에 길잡이 붙이기
        GameObject player = GameObject.FindWithTag("Player");
        if (player.GetComponent<MapFogTracker>() == null) player.AddComponent<MapFogTracker>();

        sb.AppendLine("안개와 길잡이 만듦");
        EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
        EditorSceneManager.SaveScene(panel.gameObject.scene);
        return sb.ToString();
    }

    private static RectTransform Img(Transform parent, string name, Sprite sprite, Color color, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.sizeDelta = size; rt.anchoredPosition = pos;
        Image img = go.GetComponent<Image>();
        img.sprite = sprite; img.color = color; img.raycastTarget = false;
        if (sprite == null) img.raycastTarget = true;
        return rt;
    }

    private static TextMeshProUGUI Txt(Transform parent, string name, TMP_FontAsset font, string text, float size, Color color, TextAlignmentOptions align, float x, float y, float w, float h)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.sizeDelta = new Vector2(w, h); rt.anchoredPosition = new Vector2(x, y);
        TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text; t.fontSize = size; t.color = color; t.alignment = align; t.raycastTarget = false; t.enableWordWrapping = false;
        return t;
    }
}

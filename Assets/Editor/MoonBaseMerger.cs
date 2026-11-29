using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 기지(TestScene)와 전투장(LunarBattleScene)을 한 씬(MoonBaseScene)으로 합치는 도구.
/// 원래 두 씬은 건드리지 않고 새 씬을 만든다. 단계마다 따로 실행한다.
/// </summary>
public static class MoonBaseMerger
{
    public const string BattlePath = "Assets/Scenes/LunarBattleScene.unity";
    public const string BasePath = "Assets/Scenes/TestScene.unity";
    public const string NewPath = "Assets/Scenes/MoonBaseScene.unity";

    // 지형을 이 배수로 키운다 (기지가 200x200이라 400x400 지형은 좁다)
    public const float TerrainScale = 1.5f;
    // 기지 가운데가 올 세계 좌표(x, z)
    public static readonly Vector2 BaseCenterWorld = Vector2.zero;
    // 원래 기지 씬에서 기지 가운데(벽 기준)
    public static readonly Vector2 BaseCenterOld = new Vector2(-0.29f, 114f);
    public const float BaseFloorOld = -19.82f;     // 원래 기지 바닥 높이
    public const float PlateauHalf = 112f;         // 평평하게 깎을 반 크기(벽 102 + 여유)
    public const float RampWidth = 70f;            // 평지에서 원래 지형으로 이어지는 경사 폭

    // ===================== 1단계: 새 씬과 지형 =====================

    public static string Step1_SceneAndTerrain()
    {
        StringBuilder sb = new StringBuilder();

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(NewPath) != null) AssetDatabase.DeleteAsset(NewPath);
        AssetDatabase.CopyAsset(BattlePath, NewPath);
        Scene scene = EditorSceneManager.OpenScene(NewPath, OpenSceneMode.Single);

        Terrain terrain = Object.FindFirstObjectByType<Terrain>();
        TerrainData oldData = terrain.terrainData;
        string oldPath = AssetDatabase.GetAssetPath(oldData);
        string newDataPath = "Assets/Scenes/MoonBaseScene_TerrainData.asset";
        if (AssetDatabase.LoadAssetAtPath<TerrainData>(newDataPath) != null) AssetDatabase.DeleteAsset(newDataPath);
        AssetDatabase.CopyAsset(oldPath, newDataPath);
        TerrainData td = AssetDatabase.LoadAssetAtPath<TerrainData>(newDataPath);
        terrain.terrainData = td;
        terrain.GetComponent<TerrainCollider>().terrainData = td;
        sb.AppendLine("지형 데이터 복사: " + oldPath + " -> " + newDataPath);

        // 바위의 땅 위 높이를 원래 지형 기준으로 기억해 둔다
        Transform rocksRoot = GameObject.Find("Rocks").transform;
        var rockOffset = new Dictionary<Transform, float>();
        foreach (Transform r in rocksRoot)
            rockOffset[r] = r.position.y - OldHeight(terrain, td, r.position, 1f);
        var spawnerOffset = new Dictionary<Transform, float>();
        foreach (Transform s in GameObject.Find("Spawners").transform)
            spawnerOffset[s] = s.position.y - OldHeight(terrain, td, s.position, 1f);

        // 원래 높이 격자를 읽어 둔다
        int res = td.heightmapResolution;
        float[,] orig = td.GetHeights(0, 0, res, res);
        float oldSizeX = td.size.x, sizeY = td.size.y;

        // 평지 높이 H: 새 지형에서 기지 자리(벽 안쪽)의 평균 높이
        float newSize = oldSizeX * TerrainScale;
        float step = newSize / (res - 1);
        double sum = 0; int count = 0;
        for (int zi = 0; zi < res; zi++)
            for (int xi = 0; xi < res; xi++)
            {
                float x = -newSize * 0.5f + xi * step, z = -newSize * 0.5f + zi * step;
                if (Mathf.Abs(x - BaseCenterWorld.x) < 100f && Mathf.Abs(z - BaseCenterWorld.y) < 100f) { sum += orig[zi, xi] * sizeY; count++; }
            }
        float H = Mathf.Round((float)(sum / count) * 2f) / 2f;
        sb.AppendLine("기지 바닥 높이 H=" + H + " (평균 " + (sum / count).ToString("F2") + ")");
        SessionState.SetFloat("MoonBase_H", H);

        // 지형 크기 키우기 + 평지 만들기
        td.size = new Vector3(newSize, sizeY, newSize);
        terrain.transform.position = new Vector3(-newSize * 0.5f, 0f, -newSize * 0.5f);

        float plateau = (H - 0.2f) / sizeY;
        float[,] heights = new float[res, res];
        for (int zi = 0; zi < res; zi++)
            for (int xi = 0; xi < res; xi++)
            {
                float x = -newSize * 0.5f + xi * step - BaseCenterWorld.x;
                float z = -newSize * 0.5f + zi * step - BaseCenterWorld.y;
                float dx = Mathf.Max(Mathf.Abs(x) - PlateauHalf, 0f), dz = Mathf.Max(Mathf.Abs(z) - PlateauHalf, 0f);
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(d / RampWidth));
                heights[zi, xi] = Mathf.Lerp(plateau, orig[zi, xi], t);
            }
        td.SetHeights(0, 0, heights);
        EditorUtility.SetDirty(td);

        // 바위: 위치를 배수로 늘리고 땅에 맞춘다. 기지 근처는 지운다.
        int removed = 0;
        var rocks = new List<Transform>();
        foreach (Transform r in rocksRoot) rocks.Add(r);
        foreach (Transform r in rocks)
        {
            Vector3 p = r.position; p.x *= TerrainScale; p.z *= TerrainScale;
            if (Mathf.Abs(p.x) < PlateauHalf + 20f && Mathf.Abs(p.z) < PlateauHalf + 20f) { Object.DestroyImmediate(r.gameObject); removed++; continue; }
            p.y = terrain.SampleHeight(p) + terrain.transform.position.y + rockOffset[r];
            r.position = p;
        }
        sb.AppendLine("바위 " + rocks.Count + "개 중 " + removed + "개 제거");

        // 바위를 더 놓는다 (지형이 넓어졌으니)
        System.Random rng = new System.Random(5);
        List<Transform> keep = new List<Transform>();
        foreach (Transform r in rocksRoot) keep.Add(r);
        int added = 0;
        for (int i = 0; i < 130 && keep.Count > 0; i++)
        {
            float x = (float)(rng.NextDouble() * 2 - 1) * (newSize * 0.5f - 15f);
            float z = (float)(rng.NextDouble() * 2 - 1) * (newSize * 0.5f - 15f);
            if (Mathf.Abs(x) < PlateauHalf + 20f && Mathf.Abs(z) < PlateauHalf + 20f) continue;
            Transform src = keep[rng.Next(keep.Count)];
            GameObject c = Object.Instantiate(src.gameObject, rocksRoot);
            c.name = src.name + "_x" + added;
            float off = rockOffset.ContainsKey(src) ? rockOffset[src] : 0f;
            c.transform.position = new Vector3(x, terrain.SampleHeight(new Vector3(x, 0, z)) + off, z);
            c.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f) * (src.rotation);
            added++;
        }
        sb.AppendLine("바위 " + added + "개 추가");

        // 외곽 벽
        foreach (Transform w in GameObject.Find("EdgeWalls").transform)
        {
            Vector3 p = w.position; p.x *= TerrainScale; p.z *= TerrainScale; w.position = p;
            BoxCollider bc = w.GetComponent<BoxCollider>();
            if (bc != null)
            {
                Vector3 s = bc.size;
                if (Mathf.Abs(p.x) > Mathf.Abs(p.z)) s.z *= TerrainScale; else s.x *= TerrainScale;
                bc.size = s;
            }
            else sb.AppendLine("벽 " + w.name + " 에 BoxCollider 없음 (자식 확인)");
        }

        // 출구 비콘은 이제 필요 없다
        foreach (string n in new[] { "ExitPortal", "ExitLight" })
        {
            GameObject g = GameObject.Find(n);
            if (g != null) Object.DestroyImmediate(g);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }

    // 원래 크기(400) 기준 높이: 새 데이터가 아직 안 바뀐 상태에서만 쓴다
    private static float OldHeight(Terrain terrain, TerrainData td, Vector3 world, float unused)
    {
        return terrain.SampleHeight(world);
    }

    // ===================== 3단계: 기지 옮기기 =====================

    private static void BuildMap(GameObject src, GameObject dst, Dictionary<Object, Object> map)
    {
        if (src == null || dst == null) return;
        map[src] = dst;
        foreach (Component c in src.GetComponents<Component>())
        {
            if (c == null) continue;
            Component dc = dst.GetComponent(c.GetType());
            if (dc != null) map[c] = dc;
        }
        foreach (Transform child in src.transform)
        {
            Transform dchild = dst.transform.Find(child.name);
            if (dchild != null) BuildMap(child.gameObject, dchild.gameObject, map);
        }
    }

    // 컴포넌트가 어느 오브젝트에 붙어 있는지 같은 '뼈대' 속성은 절대 바꾸면 안 된다
    private static bool IsStructural(string name)
    {
        return name == "m_GameObject" || name == "m_Script" || name == "m_Father" || name == "m_Children"
            || name == "m_PrefabInstance" || name == "m_PrefabAsset" || name == "m_CorrespondingSourceObject";
    }

    private static GameObject Root(Scene scene, string name)
    {
        foreach (GameObject g in scene.GetRootGameObjects()) if (g.name == name) return g;
        return null;
    }

    private const string LogPath = "C:/TeamAstraveler1/Astraveler_Build/merge_log.txt";

    /// <summary>5초 제한에 걸리지 않게 에디터가 한가할 때 실행하고, 결과는 로그 파일에 적는다.</summary>
    public static string Step3_Async()
    {
        System.IO.File.WriteAllText(LogPath, "RUNNING");
        EditorApplication.delayCall += () =>
        {
            string result;
            try { result = Step3_MergeBase(); }
            catch (System.Exception e) { result = "오류: " + e; }
            System.IO.File.WriteAllText(LogPath, result);
        };
        return "예약됨";
    }

    public static string Step3_MergeBase()
    {
        StringBuilder sb = new StringBuilder();
        Scene dst = SceneManager.GetActiveScene();
        if (dst.path != NewPath) return "열린 씬이 " + dst.path + " 입니다. MoonBaseScene을 먼저 여세요.";
        float H = SessionState.GetFloat("MoonBase_H", 7.5f);

        Scene src = EditorSceneManager.OpenScene(BasePath, OpenSceneMode.Additive);

        GameObject srcCanvas = Root(src, "Canvas");
        srcCanvas.name = "BaseCanvas";
        GameObject dstCanvas = Root(dst, "Canvas");
        GameObject srcPlayer = Root(src, "Player"), dstPlayer = Root(dst, "Player");
        GameObject srcCam = Root(src, "Main Camera"), dstCam = Root(dst, "Main Camera");

        // 겹치는 것들은 전투 씬 것으로 이어 붙인다
        var map = new Dictionary<Object, Object>();
        BuildMap(srcPlayer, dstPlayer, map);
        BuildMap(srcCam, dstCam, map);
        BuildMap(Root(src, "PlayerSliderUpdate"), Root(dst, "PlayerSliderUpdate"), map);
        BuildMap(Root(src, "Directional Light"), Root(dst, "Directional Light"), map);
        string[] duplicateUi = { "PlayerStatus", "HotbarPanel", "PauseMenu" };
        foreach (string n in duplicateUi)
            BuildMap(srcCanvas.transform.Find(n).gameObject, dstCanvas.transform.Find(n).gameObject, map);

        Vector3 oldPlayerPos = srcPlayer.transform.position;

        // 기지 쪽 물건을 전투 씬으로 옮긴다
        string[] baseNames = { "Vessel Map", "TestMonitor", "AgentManager", "RoomDoors", "BaseInterior", "OxygenNotice", "RoomDecor" };
        var moved = new List<GameObject>();
        foreach (string n in baseNames)
        {
            GameObject g = Root(src, n);
            if (g == null) { sb.AppendLine("없음: " + n); continue; }
            SceneManager.MoveGameObjectToScene(g, dst);
            moved.Add(g);
        }
        SceneManager.MoveGameObjectToScene(srcCanvas, dst);

        // 참조 바꿔 이어 붙이기
        int replaced = 0;
        foreach (GameObject root in dst.GetRootGameObjects())
            foreach (MonoBehaviour c in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (c == null) continue;
                if (map.ContainsKey(c) || map.ContainsKey(c.gameObject)) continue;   // 곧 지워질 겹치는 것들은 건드리지 않는다
                SerializedObject so = new SerializedObject(c);
                SerializedProperty it = so.GetIterator();
                bool changed = false;
                while (it.Next(true))
                {
                    if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                    if (IsStructural(it.name)) continue;
                    Object v = it.objectReferenceValue;
                    if (v != null && map.TryGetValue(v, out Object nv) && nv != v) { it.objectReferenceValue = nv; changed = true; replaced++; }
                }
                if (changed) so.ApplyModifiedPropertiesWithoutUndo();
            }
        sb.AppendLine("참조 " + replaced + "개를 전투 씬 쪽으로 바꿈");

        // 아직 옛 씬(TestScene)을 가리키는 참조가 남았나 확인
        int leftover = 0;
        foreach (GameObject root in dst.GetRootGameObjects())
            foreach (MonoBehaviour c in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (c == null) continue;
                SerializedObject so = new SerializedObject(c);
                SerializedProperty it = so.GetIterator();
                while (it.Next(true))
                {
                    if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                    if (IsStructural(it.name)) continue;
                    Object v = it.objectReferenceValue;
                    if (v == null) continue;
                    GameObject vg = v is Component vc ? vc.gameObject : v as GameObject;
                    if (vg != null && vg.scene == src) { leftover++; sb.AppendLine("남은 참조: " + c.gameObject.name + "/" + c.GetType().Name + "." + it.propertyPath + " -> " + vg.name); }
                }
            }
        sb.AppendLine("남은 옛 참조 " + leftover + "개");

        // 기지를 한 묶음(Base)으로 만들어 지형 위에 놓는다
        GameObject baseRoot = new GameObject("Base");
        foreach (GameObject g in moved) g.transform.SetParent(baseRoot.transform, true);
        Vector3 T = new Vector3(BaseCenterWorld.x - BaseCenterOld.x, H - BaseFloorOld, BaseCenterWorld.y - BaseCenterOld.y);
        baseRoot.transform.position = T;
        sb.AppendLine("기지 이동량 T=" + T);

        // 기지 안쪽 구역 중심도 같이 옮긴다 (직접 적힌 세계 좌표라서)
        GameObject zoneObj = GameObject.Find("BaseInterior");
        BaseInteriorZone zone = zoneObj.GetComponent<BaseInteriorZone>();
        SerializedObject zso = new SerializedObject(zone);
        Vector3 zc = zso.FindProperty("center").vector3Value;
        zso.FindProperty("center").vector3Value = new Vector3(zc.x + T.x, H, zc.z + T.z);
        zso.ApplyModifiedPropertiesWithoutUndo();

        // 산소 시스템에 기지 구역을 알려 준다
        OxygenSystem oxy = dstPlayer.GetComponent<OxygenSystem>();
        SerializedObject oso = new SerializedObject(oxy);
        oso.FindProperty("safeZone").objectReferenceValue = zone;
        oso.ApplyModifiedPropertiesWithoutUndo();

        // 플레이어는 기지 문 안쪽 시작 위치에
        Vector3 spawn = oldPlayerPos + T;
        dstPlayer.transform.position = spawn;
        dstPlayer.transform.rotation = Quaternion.identity;
        Rigidbody rb = dstPlayer.GetComponent<Rigidbody>();
        if (rb != null) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
        sb.AppendLine("플레이어 시작 위치 " + spawn);

        // 화면(UI) 합치기: 기지 쪽에만 있던 것은 전투 씬 Canvas 아래로
        var kids = new List<Transform>();
        foreach (Transform t in srcCanvas.transform) kids.Add(t);
        int moveCount = 0;
        foreach (Transform t in kids)
        {
            if (System.Array.IndexOf(duplicateUi, t.name) >= 0) continue;
            t.SetParent(dstCanvas.transform, false);
            moveCount++;
        }
        Object.DestroyImmediate(srcCanvas);
        dstCanvas.transform.Find("PauseMenu").SetAsLastSibling();
        sb.AppendLine("UI " + moveCount + "개를 Canvas로 옮김");

        // 옛 기지 씬은 저장하지 않고 닫는다
        EditorSceneManager.CloseScene(src, true);

        EditorSceneManager.MarkSceneDirty(dst);
        EditorSceneManager.SaveScene(dst);
        return sb.ToString();
    }

    // ===================== 2단계: 스포너 =====================

    public static string Step2_Spawners()
    {
        StringBuilder sb = new StringBuilder();
        Terrain terrain = Object.FindFirstObjectByType<Terrain>();
        Transform spawnersRoot = GameObject.Find("Spawners").transform;
        var spawners = new List<Transform>();
        foreach (Transform s in spawnersRoot) spawners.Add(s);

        float half = terrain.terrainData.size.x * 0.5f;
        System.Random rng = new System.Random(11);
        var chosen = new List<Vector3>();
        int want = 18;
        for (int tries = 0; tries < 6000 && chosen.Count < want; tries++)
        {
            float x = (float)(rng.NextDouble() * 2 - 1) * (half - 25f);
            float z = (float)(rng.NextDouble() * 2 - 1) * (half - 25f);
            if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) < PlateauHalf + 45f) continue;   // 기지와 경사 밖
            Vector3 n = terrain.terrainData.GetInterpolatedNormal((x + half) / (half * 2f), (z + half) / (half * 2f));
            if (n.y < 0.9f) continue;
            bool near = false;
            foreach (Vector3 c in chosen) if (new Vector2(c.x - x, c.z - z).magnitude < 85f) { near = true; break; }
            if (near) continue;
            float y = terrain.SampleHeight(new Vector3(x, 0, z)) + terrain.transform.position.y;
            chosen.Add(new Vector3(x, y, z));
        }
        sb.AppendLine("자리 " + chosen.Count + "곳 고름");

        for (int i = 0; i < chosen.Count; i++)
        {
            Transform t;
            if (i < spawners.Count) t = spawners[i];
            else
            {
                GameObject c = Object.Instantiate(spawners[i % spawners.Count].gameObject, spawnersRoot);
                c.name = "Spawner_" + (i + 1).ToString("00");
                t = c.transform;
            }
            t.position = chosen[i];
        }
        for (int i = chosen.Count; i < spawners.Count; i++) Object.DestroyImmediate(spawners[i].gameObject);

        Scene scene = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return sb.ToString();
    }
}

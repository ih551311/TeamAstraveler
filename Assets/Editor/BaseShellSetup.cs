using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 기지의 정문(미닫이 두 짝)과 천장(지붕 + 천장 조명)을 만든다. 열려 있는 게임 씬에서 실행한다.
/// 다시 실행하면 이전에 만든 것을 지우고 새로 만든다.
/// </summary>
public static class BaseShellSetup
{
    private const string MatDir = "Assets/Art/BaseShell";

    // 현재 씬 기준 좌표 (기지는 바닥 7.5, 담장 윗면 24, 문 열린 곳 x -8.25~8.3, 담장 안쪽 면 z 96.67)
    private const float Floor = 7.5f;
    private const float WallTop = 24f;
    private const float GateZ = 96.67f;
    private const float GateX = 0.025f;
    private const float OpenTop = 19.75f;

    public static string Build()
    {
        StringBuilder sb = new StringBuilder();
        Transform baseRoot = GameObject.Find("Base").transform;

        foreach (string n in new[] { "BaseGate", "BaseRoof" })
        {
            Transform old = baseRoot.Find(n);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Art", "BaseShell");

        Material steel = Mat("ShellSteel", new Color(0.33f, 0.38f, 0.46f), Color.black, 0.5f, 0.35f);
        Material dark = Mat("ShellDark", new Color(0.12f, 0.14f, 0.18f), Color.black, 0.4f, 0.3f);
        Material roof = Mat("ShellRoof", new Color(0.42f, 0.46f, 0.52f), Color.black, 0.3f, 0.3f);
        Material hazard = Mat("ShellHazard", new Color(0.95f, 0.72f, 0.1f), Color.black, 0f, 0.3f);
        Material cyan = Mat("ShellCyan", new Color(0.2f, 0.85f, 1f), new Color(0.3f, 1.4f, 2.2f), 0f, 0.6f);
        Material panel = Mat("ShellPanel", new Color(0.9f, 0.97f, 1f), new Color(0.85f, 0.95f, 1.05f), 0f, 0.5f);
        Material status = Mat("ShellStatus", new Color(1f, 0.2f, 0.15f), new Color(3f, 0.6f, 0.45f), 0f, 0.5f);

        // ---------- 정문 ----------
        GameObject gate = new GameObject("BaseGate");
        gate.transform.SetParent(baseRoot, true);
        gate.transform.position = new Vector3(GateX, Floor, GateZ);
        BaseGate gateScript = gate.AddComponent<BaseGate>();

        // 문짝은 문 구멍 윗변보다 0.55 높게 만들어서, 밖에서 올려다봐도 문짝과 벽 사이 틈으로 뒤쪽이 보이지 않게 한다
        float leafW = 9f, leafH = OpenTop - Floor + 0.55f, leafT = 1f;
        Transform left = MakeLeaf("LeftLeaf", gate.transform, -leafW * 0.5f, leafW, leafH, leafT, steel, dark, hazard, cyan, true);
        Transform right = MakeLeaf("RightLeaf", gate.transform, leafW * 0.5f, leafW, leafH, leafT, steel, dark, hazard, cyan, false);

        // 문 통로 안쪽을 깨끗한 판으로 덮는다. 원래 건물 모델의 문틀 면이 겹쳐 있어서(같은 자리에 면이 두 개)
        // 지글지글 깨져 보이던 것을 가린다. 판은 원래 면보다 0.05 안쪽에 둔다.
        BuildGateFrame(gate.transform, steel, cyan);

        // 문 위 상태등: 안쪽 벽면에 붙여서, 밖에서는 문짝에 가려 보이지 않게 한다
        GameObject light = GameObject.CreatePrimitive(PrimitiveType.Cube);
        light.name = "StatusLight";
        Object.DestroyImmediate(light.GetComponent<Collider>());
        light.transform.SetParent(gate.transform, false);
        light.transform.localPosition = new Vector3(0f, leafH + 0.9f, -0.26f);
        light.transform.localScale = new Vector3(4.5f, 0.5f, 0.5f);
        light.GetComponent<MeshRenderer>().sharedMaterial = status;
        light.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        SerializedObject gso = new SerializedObject(gateScript);
        gso.FindProperty("leftLeaf").objectReferenceValue = left;
        gso.FindProperty("rightLeaf").objectReferenceValue = right;
        gso.FindProperty("statusLight").objectReferenceValue = light.GetComponent<Renderer>();
        gso.ApplyModifiedPropertiesWithoutUndo();
        sb.AppendLine("정문 만듦: 문짝 폭 " + leafW + " 높이 " + leafH);

        // ---------- 천장 ----------
        GameObject roofRoot = new GameObject("BaseRoof");
        roofRoot.transform.SetParent(baseRoot, true);
        roofRoot.transform.position = new Vector3(0f, WallTop, 0f);

        // 지붕 판(충돌 있음)
        GameObject slab = Cube("RoofSlab", roofRoot.transform, new Vector3(0f, 0.75f, 0f), new Vector3(206f, 1.5f, 206f), roof, true);

        // 윗면 가장자리 턱과 이음선
        float half = 103f;
        Cube("RimN", roofRoot.transform, new Vector3(0f, 2.1f, half - 0.7f), new Vector3(206f, 1.2f, 1.4f), steel, false);
        Cube("RimS", roofRoot.transform, new Vector3(0f, 2.1f, -half + 0.7f), new Vector3(206f, 1.2f, 1.4f), steel, false);
        Cube("RimE", roofRoot.transform, new Vector3(half - 0.7f, 2.1f, 0f), new Vector3(1.4f, 1.2f, 206f), steel, false);
        Cube("RimW", roofRoot.transform, new Vector3(-half + 0.7f, 2.1f, 0f), new Vector3(1.4f, 1.2f, 206f), steel, false);
        for (int i = -2; i <= 2; i++)
        {
            Cube("SeamX" + i, roofRoot.transform, new Vector3(i * 34f, 1.55f, 0f), new Vector3(0.5f, 0.12f, 200f), dark, false);
            Cube("SeamZ" + i, roofRoot.transform, new Vector3(0f, 1.57f, i * 34f), new Vector3(200f, 0.12f, 0.5f), dark, false);
        }

        // 지붕 위 환기구와 표지등
        Vector2[] vents = { new Vector2(-60, -50), new Vector2(60, -50), new Vector2(-60, 50), new Vector2(60, 50), new Vector2(0, -75), new Vector2(0, 20) };
        for (int i = 0; i < vents.Length; i++)
        {
            Cube("Vent" + i, roofRoot.transform, new Vector3(vents[i].x, 3.0f, vents[i].y), new Vector3(9f, 3f, 9f), steel, false);
            Cube("VentTop" + i, roofRoot.transform, new Vector3(vents[i].x, 4.6f, vents[i].y), new Vector3(7f, 0.4f, 7f), dark, false);
            Cube("VentGlow" + i, roofRoot.transform, new Vector3(vents[i].x, 4.9f, vents[i].y), new Vector3(5f, 0.2f, 0.6f), cyan, false);
        }

        // 천장 아래 조명판과 조명 (5 x 5)
        GameObject lights = new GameObject("CeilingLights");
        lights.transform.SetParent(roofRoot.transform, false);
        int lightCount = 0;
        for (int ix = -2; ix <= 2; ix++)
            for (int iz = -2; iz <= 2; iz++)
            {
                Vector3 p = new Vector3(ix * 40f, -0.2f, iz * 40f);
                // 가운데 홀 천창 자리에는 조명판을 두지 않는다 (구멍으로 하얀 판이 보인다). 불빛만 둔다.
                if (!(ix == 0 && iz == 0))
                {
                    GameObject pn = Cube("Panel_" + ix + "_" + iz, lights.transform, p, new Vector3(10f, 0.4f, 10f), panel, false);
                    pn.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }

                GameObject lo = new GameObject("Light_" + ix + "_" + iz);
                lo.transform.SetParent(lights.transform, false);
                lo.transform.localPosition = new Vector3(p.x, -3.5f, p.z);
                Light l = lo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(0.85f, 0.95f, 1f);
                l.range = 62f;
                l.intensity = 140f;
                l.shadows = LightShadows.None;
                lightCount++;
            }

        sb.AppendLine("천장 만듦: 지붕 판 + 조명 " + lightCount + "개");
        EditorUtility.SetDirty(roofRoot);

        UnityEngine.SceneManagement.Scene scene = baseRoot.gameObject.scene;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }

    // 문 통로(벽 두께 z 96.67 ~ 102.86, 구멍 x -8.25 ~ 8.3, 높이 7.5 ~ 19.75) 안쪽 면을 덮는 판
    private const float GateOuterZ = 102.86f;
    private const float GateLeftX = -8.25f, GateRightX = 8.3f;

    private static void BuildGateFrame(Transform gate, Material steel, Material cyan)
    {
        GameObject frame = new GameObject("Frame");
        frame.transform.SetParent(gate, false);

        float depth = GateOuterZ - GateZ;                    // 통로 길이
        float zc = depth * 0.5f;                             // 통로 가운데(문 기준)
        float h = OpenTop - Floor;                           // 구멍 높이
        float lx = GateLeftX - GateX + 0.05f, rx = GateRightX - GateX - 0.05f;
        float width = GateRightX - GateLeftX;

        Cube("JambL", frame.transform, new Vector3(lx, h * 0.5f, zc), new Vector3(0.1f, h, depth + 0.02f), steel, false);
        Cube("JambR", frame.transform, new Vector3(rx, h * 0.5f, zc), new Vector3(0.1f, h, depth + 0.02f), steel, false);
        Cube("Header", frame.transform, new Vector3((lx + rx) * 0.5f, h - 0.05f, zc), new Vector3(width, 0.1f, depth + 0.02f), steel, false);

        // 바깥 벽면에서 문 구멍 둘레에 테두리 판을 붙인다. 원래 모델의 바깥면도 구멍 가장자리에 면이 겹쳐
        // 깜빡이는 줄무늬가 보여서, 그 위를 0.06 앞에서 덮는다.
        float tw = 1.4f, tz = depth + 0.06f;
        Cube("TrimL", frame.transform, new Vector3(lx - 0.05f - tw * 0.5f, (h + tw) * 0.5f, tz), new Vector3(tw, h + tw, 0.1f), steel, false);
        Cube("TrimR", frame.transform, new Vector3(rx + 0.05f + tw * 0.5f, (h + tw) * 0.5f, tz), new Vector3(tw, h + tw, 0.1f), steel, false);
        Cube("TrimTop", frame.transform, new Vector3((lx + rx) * 0.5f, h + tw * 0.5f, tz), new Vector3(width + tw * 2f, tw, 0.1f), steel, false);

        // 바깥쪽 가장자리에 빛 띠 (입구를 알아보기 쉽게)
        float ez = depth - 0.15f;
        Cube("GlowL", frame.transform, new Vector3(lx + 0.08f, h * 0.5f, ez), new Vector3(0.08f, h - 0.4f, 0.14f), cyan, false);
        Cube("GlowR", frame.transform, new Vector3(rx - 0.08f, h * 0.5f, ez), new Vector3(0.08f, h - 0.4f, 0.14f), cyan, false);
        Cube("GlowTop", frame.transform, new Vector3((lx + rx) * 0.5f, h - 0.13f, ez), new Vector3(width - 0.6f, 0.08f, 0.14f), cyan, false);
    }

    private static Transform MakeLeaf(string name, Transform parent, float centerX, float w, float h, float t, Material steel, Material dark, Material hazard, Material cyan, bool isLeft)
    {
        GameObject leaf = new GameObject(name);
        leaf.transform.SetParent(parent, false);
        // 문짝은 담장 안쪽 면 바로 앞에 붙는다 (옆으로 열릴 때 벽을 따라 미끄러진다)
        leaf.transform.localPosition = new Vector3(centerX, h * 0.5f, -t * 0.5f - 0.1f);

        BoxCollider bc = leaf.AddComponent<BoxCollider>();
        bc.size = new Vector3(w, h, t);

        Cube("Body", leaf.transform, Vector3.zero, new Vector3(w, h, t), steel, false);
        Cube("TopBand", leaf.transform, new Vector3(0f, h * 0.5f - 0.5f, -t * 0.5f - 0.03f), new Vector3(w - 0.4f, 0.8f, 0.1f), dark, false);
        Cube("Hazard", leaf.transform, new Vector3(0f, -h * 0.5f + 0.6f, -t * 0.5f - 0.04f), new Vector3(w - 0.4f, 0.9f, 0.1f), hazard, false);
        for (int i = 0; i < 6; i++)   // 비스듬한 줄무늬 느낌의 검은 조각
            Cube("HazardStripe" + i, leaf.transform, new Vector3(-w * 0.5f + 0.9f + i * 1.45f, -h * 0.5f + 0.6f, -t * 0.5f - 0.06f), new Vector3(0.5f, 0.95f, 0.1f), dark, false);
        // 문이 만나는 가운데 쪽에 세로 조명 띠
        float edge = isLeft ? w * 0.5f - 0.45f : -w * 0.5f + 0.45f;
        Cube("EdgeGlow", leaf.transform, new Vector3(edge, 0f, -t * 0.5f - 0.05f), new Vector3(0.28f, h - 3.2f, 0.1f), cyan, false);
        // 가운데 가로 보강대
        Cube("Rib", leaf.transform, new Vector3(0f, 0f, -t * 0.5f - 0.03f), new Vector3(w - 0.4f, 0.35f, 0.1f), dark, false);
        return leaf.transform;
    }

    private static GameObject Cube(string name, Transform parent, Vector3 localPos, Vector3 size, Material mat, bool keepCollider)
    {
        GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cube);
        c.name = name;
        if (!keepCollider) Object.DestroyImmediate(c.GetComponent<Collider>());
        c.transform.SetParent(parent, false);
        c.transform.localPosition = localPos;
        c.transform.localScale = size;
        c.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return c;
    }

    private static Material Mat(string name, Color color, Color emission, float metallic, float smooth)
    {
        string path = MatDir + "/" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smooth);
        if (emission.maxColorComponent > 0f)
        {
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            mat.SetColor("_EmissionColor", emission);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }
}

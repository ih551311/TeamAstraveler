using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 전투장의 "기지로 돌아가기" 장치(귀환 비콘)를 로우폴리 모양으로 만든다.
/// 육각 받침대 + 기둥 3개 + 둥둥 뜬 수정. 모양과 색을 바꾸려면 이 파일을 고치고 다시 실행한다.
/// </summary>
public static class ReturnBeaconBuilder
{
    private const string Dir = "Assets/Art/ReturnBeacon";

    // 모서리가 각진(면마다 법선이 다른) 메쓰를 쌓는 도우미
    private class Poly
    {
        public List<Vector3> v = new List<Vector3>();
        public List<Vector3> n = new List<Vector3>();
        public List<int> t = new List<int>();

        public void Tri(Matrix4x4 m, Vector3 a, Vector3 b, Vector3 c, Vector3 center)
        {
            a = m.MultiplyPoint3x4(a); b = m.MultiplyPoint3x4(b); c = m.MultiplyPoint3x4(c); center = m.MultiplyPoint3x4(center);
            Vector3 nor = Vector3.Cross(b - a, c - a).normalized;
            if (Vector3.Dot(nor, a - center) < 0f) { Vector3 tmp = b; b = c; c = tmp; nor = -nor; }
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            n.Add(nor); n.Add(nor); n.Add(nor);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        public Mesh ToMesh(string name)
        {
            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    private static Vector3 Ring(int i, int sides, float r, float y, float off)
    {
        float a = off + Mathf.PI * 2f * i / sides;
        return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
    }

    /// <summary>다각형 기둥 (바닥 y=0, 위 y=h)</summary>
    private static void Prism(Poly p, Matrix4x4 m, int sides, float r, float h, float off = 0f)
    {
        Vector3 c = new Vector3(0, h * 0.5f, 0);
        Vector3 bc = Vector3.zero, tc = new Vector3(0, h, 0);
        for (int i = 0; i < sides; i++)
        {
            int j = (i + 1) % sides;
            Vector3 b0 = Ring(i, sides, r, 0, off), b1 = Ring(j, sides, r, 0, off);
            Vector3 t0 = Ring(i, sides, r, h, off), t1 = Ring(j, sides, r, h, off);
            p.Tri(m, b0, t0, t1, c); p.Tri(m, b0, t1, b1, c);
            p.Tri(m, tc, t0, t1, c);
            p.Tri(m, bc, b0, b1, c);
        }
    }

    /// <summary>뾰족한 뿔 (바닥 y=0, 꼭대기 y=h)</summary>
    private static void Pyramid(Poly p, Matrix4x4 m, int sides, float r, float h, float off = 0f)
    {
        Vector3 c = new Vector3(0, h * 0.3f, 0);
        Vector3 apex = new Vector3(0, h, 0);
        for (int i = 0; i < sides; i++)
        {
            int j = (i + 1) % sides;
            Vector3 b0 = Ring(i, sides, r, 0, off), b1 = Ring(j, sides, r, 0, off);
            p.Tri(m, apex, b0, b1, c);
            p.Tri(m, Vector3.zero, b0, b1, c);
        }
    }

    private static void Box(Poly p, Matrix4x4 m, Vector3 size)
    {
        Vector3 h = size * 0.5f;
        Vector3[] c = new Vector3[8];
        for (int i = 0; i < 8; i++) c[i] = new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z);
        int[,] quads = { { 0, 1, 3, 2 }, { 4, 5, 7, 6 }, { 0, 1, 5, 4 }, { 2, 3, 7, 6 }, { 0, 2, 6, 4 }, { 1, 3, 7, 5 } };
        for (int q = 0; q < 6; q++)
        {
            p.Tri(m, c[quads[q, 0]], c[quads[q, 1]], c[quads[q, 2]], Vector3.zero);
            p.Tri(m, c[quads[q, 0]], c[quads[q, 2]], c[quads[q, 3]], Vector3.zero);
        }
    }

    private static void Octahedron(Poly p, Matrix4x4 m, float rx, float ry)
    {
        Vector3[] a = { new Vector3(rx, 0, 0), new Vector3(0, 0, rx), new Vector3(-rx, 0, 0), new Vector3(0, 0, -rx) };
        Vector3 top = new Vector3(0, ry, 0), bot = new Vector3(0, -ry, 0);
        for (int i = 0; i < 4; i++)
        {
            Vector3 b0 = a[i], b1 = a[(i + 1) % 4];
            p.Tri(m, top, b0, b1, Vector3.zero);
            p.Tri(m, bot, b0, b1, Vector3.zero);
        }
    }

    private static Material MakeMat(string name, Color color, Color emission, float metallic, float smooth)
    {
        string path = Dir + "/" + name + ".mat";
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

    private static Mesh Save(Mesh mesh)
    {
        string path = Dir + "/" + mesh.name + ".asset";
        Mesh old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    private static GameObject Part(Transform parent, string name, Mesh mesh, Material mat)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    /// <summary>비콘 프리팹을 만든다 (땅이 y=0인 기준)</summary>
    public static GameObject BuildPrefab()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Art", "ReturnBeacon");

        Material steel = MakeMat("BeaconSteel", new Color(0.17f, 0.19f, 0.24f), Color.black, 0.5f, 0.35f);
        Material plate = MakeMat("BeaconPlate", new Color(0.32f, 0.37f, 0.45f), Color.black, 0.4f, 0.3f);
        Material glow = MakeMat("BeaconGlow", new Color(0.2f, 0.85f, 1f), new Color(0.3f, 1.4f, 2.2f), 0f, 0.6f);

        Matrix4x4 I = Matrix4x4.identity;

        // 받침대 (육각 2단)
        Poly basePoly = new Poly();
        Prism(basePoly, I, 6, 5.6f, 0.5f);
        Poly platePoly = new Poly();
        Prism(platePoly, Matrix4x4.Translate(new Vector3(0, 0.5f, 0)), 6, 4.4f, 0.25f);

        // 기둥 3개 (몸통은 강철, 끝은 빛남)
        Poly pylonPoly = new Poly();
        Poly glowPoly = new Poly();
        for (int i = 0; i < 3; i++)
        {
            float a = Mathf.Deg2Rad * (90f + 120f * i);
            Vector3 pos = new Vector3(Mathf.Cos(a) * 4.9f, 0.5f, Mathf.Sin(a) * 4.9f);
            Prism(pylonPoly, Matrix4x4.Translate(pos), 4, 0.55f, 3.2f, Mathf.PI / 4f);
            Pyramid(glowPoly, Matrix4x4.Translate(pos + new Vector3(0, 3.2f, 0)), 4, 0.55f, 0.9f, Mathf.PI / 4f);
        }

        // 바닥 둘레의 빛나는 띠 6개
        for (int i = 0; i < 6; i++)
        {
            float a = Mathf.Deg2Rad * (60f * i + 30f);
            Vector3 pos = new Vector3(Mathf.Cos(a) * 3.75f, 0.78f, Mathf.Sin(a) * 3.75f);
            Quaternion rot = Quaternion.Euler(0f, -(60f * i + 30f + 90f), 0f);
            Box(glowPoly, Matrix4x4.TRS(pos, rot, Vector3.one), new Vector3(3.6f, 0.06f, 0.22f));
        }

        // 떠 있는 수정
        Poly crystalPoly = new Poly();
        Octahedron(crystalPoly, I, 0.9f, 1.7f);

        GameObject root = new GameObject("ReturnBeacon");
        Part(root.transform, "Base", Save(basePoly.ToMesh("BeaconBase")), steel);
        Part(root.transform, "Plate", Save(platePoly.ToMesh("BeaconPlate")), plate);
        Part(root.transform, "Pylons", Save(pylonPoly.ToMesh("BeaconPylons")), steel);
        Part(root.transform, "Glow", Save(glowPoly.ToMesh("BeaconGlowParts")), glow);
        GameObject crystal = Part(root.transform, "Crystal", Save(crystalPoly.ToMesh("BeaconCrystal")), glow);
        crystal.transform.localPosition = new Vector3(0, 3.6f, 0);
        crystal.AddComponent<BeaconSpin>();

        GameObject lightObj = new GameObject("Light");
        lightObj.transform.SetParent(root.transform, false);
        lightObj.transform.localPosition = new Vector3(0, 3.6f, 0);
        Light light = lightObj.AddComponent<Light>();
        light.type = LightType.Point; light.color = new Color(0.4f, 0.9f, 1f);
        light.range = 16f; light.intensity = 3f; light.shadows = LightShadows.None;

        string prefabPath = "Assets/Prefabs/Battle/ReturnBeacon.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        return prefab;
    }

    /// <summary>프리팹을 만들고, 열려 있는 전투 씬의 ExitPortal(둥근 판)을 이것으로 바꾼다.</summary>
    public static string ApplyToScene()
    {
        GameObject prefab = BuildPrefab();
        SceneExit exit = Object.FindFirstObjectByType<SceneExit>();
        if (exit == null) return "SceneExit 없음";
        Transform t = exit.transform;

        // 땅 높이 찾기
        float groundY = t.position.y - 0.1f;
        if (Physics.Raycast(new Vector3(t.position.x, 200f, t.position.z), Vector3.down, out RaycastHit hit, 400f)) groundY = hit.point.y;

        MeshRenderer mr = t.GetComponent<MeshRenderer>();
        MeshFilter mf = t.GetComponent<MeshFilter>();
        if (mr != null) Object.DestroyImmediate(mr);
        if (mf != null) Object.DestroyImmediate(mf);
        for (int i = t.childCount - 1; i >= 0; i--) Object.DestroyImmediate(t.GetChild(i).gameObject);

        t.localScale = Vector3.one;
        t.position = new Vector3(t.position.x, groundY, t.position.z);

        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, t);
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localRotation = Quaternion.identity;

        SerializedObject so = new SerializedObject(exit);
        so.FindProperty("prompt").stringValue = "F  기지로 돌아가기";
        so.FindProperty("interactiveDistance").floatValue = 14f;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(t.gameObject.scene);
        EditorSceneManager.SaveScene(t.gameObject.scene);
        return "적용 완료 groundY=" + groundY;
    }
}

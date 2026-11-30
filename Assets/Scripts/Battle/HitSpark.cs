using UnityEngine;

/// <summary>
/// 맞았을 때 튀는 복셀(네모 블록) 조각. 반듯하게 놓인 작은 블록 여러 개가 사방으로 튀었다가,
/// 계단처럼 한 단계씩 작아지며 사라진다. 둥근 불빛이나 피 같은 표현은 쓰지 않는다.
/// </summary>
public class HitSpark : MonoBehaviour
{
    private const float Life = 0.36f;
    private const float Cell = 0.5f;    // 블록 한 칸 크기 (이 게임은 캐릭터가 커서 작은 블록은 안 보인다)

    private Vector3 velocity;
    private float age;
    private int size;   // 블록 크기(칸 수) 1~3

    public static void Spawn(Vector3 position, Color color)
    {
        Material mat = Resources.Load<Material>("Battle/Spark");

        // 가운데 큰 블록 하나(번쩍이는 하얀색)와 사방으로 튀는 작은 블록들
        Make(position, Vector3.zero, 3, Color.Lerp(color, Color.white, 0.7f), mat, 0.12f);

        Vector3[] dirs =
        {
            new Vector3(1, 0, 0), new Vector3(-1, 0, 0), new Vector3(0, 1, 0), new Vector3(0, 0.3f, 1), new Vector3(0, 0.3f, -1),
            new Vector3(1, 1, 0), new Vector3(-1, 1, 0), new Vector3(0, 1, 1), new Vector3(0, 1, -1),
            new Vector3(1, 0.3f, 1), new Vector3(-1, 0.3f, 1), new Vector3(1, 0.3f, -1), new Vector3(-1, 0.3f, -1),
        };
        for (int i = 0; i < dirs.Length; i++)
        {
            int s = i % 3 == 0 ? 2 : 1;
            Color c = i % 4 == 0 ? Color.Lerp(color, Color.white, 0.5f) : color;
            Make(position, dirs[i].normalized * Random.Range(11f, 19f) + Vector3.up * 4f, s, c, mat, Life);
        }
    }

    private static void Make(Vector3 position, Vector3 velocity, int size, Color color, Material mat, float life)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Spark";
        go.transform.position = position;
        go.transform.rotation = Quaternion.identity;   // 늘 반듯하게 (복셀처럼)
        go.transform.localScale = Vector3.one * Cell * size;

        Collider col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);

        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        if (mat != null)
        {
            renderer.sharedMaterial = mat;
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            block.SetColor("_EmissionColor", color * 2.5f);
            renderer.SetPropertyBlock(block);
        }
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        HitSpark spark = go.AddComponent<HitSpark>();
        spark.velocity = velocity;
        spark.size = size;
        spark.life = life;
    }

    private float life = Life;

    private void Update()
    {
        age += Time.unscaledDeltaTime;   // 히트스톱으로 시간이 느려져도 조각은 제때 사라진다
        if (age >= life) { Destroy(gameObject); return; }

        float dt = Time.unscaledDeltaTime;
        velocity += Vector3.down * 34f * dt;
        transform.position += velocity * dt;

        // 계단처럼 한 칸씩 작아진다
        float left = 1f - age / life;
        int cells = Mathf.Max(1, Mathf.CeilToInt(size * left));
        transform.localScale = Vector3.one * Cell * cells * (left < 0.2f ? 0.6f : 1f);
    }
}

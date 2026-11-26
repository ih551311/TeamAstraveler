using UnityEngine;

/// <summary>
/// 맞았을 때 튀는 작은 불꽃. 발광 조각 몇 개가 사방으로 튀었다가 작아지며 사라진다.
/// </summary>
public class HitSpark : MonoBehaviour
{
    private const float Life = 0.4f;

    private Vector3 velocity;
    private float age;
    private Vector3 startScale;

    public static void Spawn(Vector3 position, Color color)
    {
        Material mat = Resources.Load<Material>("Battle/Spark");

        for (int i = 0; i < 7; i++)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Spark";
            go.transform.position = position;
            go.transform.localScale = Vector3.one * Random.Range(0.25f, 0.5f);
            go.transform.rotation = Random.rotation;

            Collider col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);

            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (mat != null)
            {
                renderer.sharedMaterial = mat;
                MaterialPropertyBlock block = new MaterialPropertyBlock();
                block.SetColor("_BaseColor", color);
                block.SetColor("_EmissionColor", color * 3f);
                renderer.SetPropertyBlock(block);
            }

            HitSpark spark = go.AddComponent<HitSpark>();
            spark.velocity = Random.onUnitSphere * Random.Range(8f, 16f) + Vector3.up * 5f;
            spark.startScale = go.transform.localScale;
        }
    }

    private void Update()
    {
        age += Time.deltaTime;
        if (age >= Life) { Destroy(gameObject); return; }

        velocity += Vector3.down * 30f * Time.deltaTime;
        transform.position += velocity * Time.deltaTime;
        transform.localScale = startScale * (1f - age / Life);
    }
}

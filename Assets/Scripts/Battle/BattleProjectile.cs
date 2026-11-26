using UnityEngine;

/// <summary>
/// 총에서 나가는 플라즈마 탄. 날아가다 적이나 땅에 닿으면 불꽃을 내고 사라진다.
/// 빠른 탄이 얇은 몸을 뚫고 지나가지 않게 매 프레임 이동 거리만큼 훑어서 맞았는지 본다.
/// </summary>
public class BattleProjectile : MonoBehaviour
{
    private const float MaxLife = 3f;

    private Vector3 velocity;
    private int damage;
    private Color color;
    private Transform owner;
    private float age;

    public static void Spawn(Vector3 position, Vector3 direction, float speed, int damage, Color color, Transform owner)
    {
        // 복셀 모양 탄 프리팹(Resources/Battle/PlasmaBolt)이 있으면 그것을 쓰고, 없으면 길쭉한 네모를 쓴다
        GameObject prefab = Resources.Load<GameObject>("Battle/PlasmaBolt");
        GameObject go;

        if (prefab != null)
        {
            go = Instantiate(prefab, position, Quaternion.LookRotation(direction));
            go.name = "PlasmaBolt";
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "PlasmaBolt";
            go.transform.position = position;
            go.transform.rotation = Quaternion.LookRotation(direction);
            go.transform.localScale = new Vector3(0.3f, 0.3f, 1.6f);

            Material mat = Resources.Load<Material>("Battle/Spark");
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (mat != null)
            {
                renderer.sharedMaterial = mat;
                MaterialPropertyBlock block = new MaterialPropertyBlock();
                block.SetColor("_BaseColor", color);
                block.SetColor("_EmissionColor", color * 4f);
                renderer.SetPropertyBlock(block);
            }
        }

        foreach (Collider col in go.GetComponentsInChildren<Collider>()) Destroy(col);
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        BattleProjectile p = go.AddComponent<BattleProjectile>();
        p.velocity = direction.normalized * speed;
        p.damage = damage;
        p.color = color;
        p.owner = owner;
    }

    private void Update()
    {
        age += Time.deltaTime;
        if (age > MaxLife) { Destroy(gameObject); return; }

        Vector3 step = velocity * Time.deltaTime;
        float distance = step.magnitude;

        RaycastHit[] hits = Physics.SphereCastAll(transform.position, 0.4f, velocity.normalized, distance, ~0, QueryTriggerInteraction.Ignore);

        RaycastHit nearest = default;
        bool found = false;
        float best = float.MaxValue;
        foreach (RaycastHit hit in hits)
        {
            if (owner != null && hit.collider.transform.IsChildOf(owner)) continue;
            if (hit.collider.GetComponentInParent<BattleProjectile>() != null) continue;
            if (hit.distance < best) { best = hit.distance; nearest = hit; found = true; }
        }

        if (found)
        {
            BattleEnemy enemy = nearest.collider.GetComponentInParent<BattleEnemy>();
            if (enemy != null) enemy.TakeDamage(damage, transform.position - velocity.normalized * 2f);

            Vector3 point = nearest.point == Vector3.zero ? transform.position : nearest.point;
            HitSpark.Spawn(point, color);
            Destroy(gameObject);
            return;
        }

        transform.position += step;
    }
}

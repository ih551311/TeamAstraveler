using UnityEngine;

/// <summary>
/// 거미가 멀리서 쏘는 침(독액). 곧게 날아가다가 플레이어에게 맞으면 피해를 주고, 땅이나 바위에 닿으면 터진다.
/// 다른 적에게는 맞지 않는다. 옆으로 움직이면 피할 수 있다.
/// </summary>
public class EnemyProjectile : MonoBehaviour
{
    private const float Radius = 0.7f;
    private const float MaxLife = 5f;

    /// <summary>지금까지 쏜 침의 수 (시험할 때 확인하는 용도)</summary>
    public static int SpawnedCount { get; private set; }

    private Vector3 direction;
    private float speed;
    private float damage;
    private Color color;
    private float age;
    private Transform owner;

    public static EnemyProjectile Spawn(Vector3 origin, Vector3 direction, float speed, float damage, Color color, Transform owner)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "EnemySpit";
        go.transform.position = origin;
        go.transform.localScale = Vector3.one * 1.1f;

        Collider col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);

        // 빛나는 재질(맞았을 때 불꽃과 같은 것)에 색만 입힌다
        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        Material mat = Resources.Load<Material>("Battle/Spark");
        if (mat != null)
        {
            renderer.sharedMaterial = mat;
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            block.SetColor("_EmissionColor", color * 4f);
            renderer.SetPropertyBlock(block);
        }
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        EnemyProjectile p = go.AddComponent<EnemyProjectile>();
        p.direction = direction.normalized;
        p.speed = speed;
        p.damage = damage;
        p.color = color;
        p.owner = owner;
        SpawnedCount++;
        return p;
    }

    private void Update()
    {
        age += Time.deltaTime;
        if (age >= MaxLife) { Destroy(gameObject); return; }

        float step = speed * Time.deltaTime;

        // 프레임마다 앞으로 쓸어 보면서 무엇에 맞았는지 본다 (빠르게 날아가도 뚫고 지나가지 않는다)
        RaycastHit[] hits = Physics.SphereCastAll(transform.position, Radius, direction, step, ~0, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        RaycastHit bestHit = default;
        bool found = false;

        foreach (RaycastHit hit in hits)
        {
            if (owner != null && hit.collider.transform.IsChildOf(owner)) continue;
            if (hit.collider.GetComponentInParent<BattleEnemy>() != null) continue;   // 다른 적에게는 맞지 않는다
            if (hit.collider.GetComponentInParent<ResourceDrop>() != null) continue;  // 떨어진 재료도 지나간다
            if (hit.distance < best) { best = hit.distance; bestHit = hit; found = true; }
        }

        if (found)
        {
            BattlePlayer player = bestHit.collider.GetComponentInParent<BattlePlayer>();
            if (player != null) player.TakeDamage(damage);

            HitSpark.Spawn(bestHit.point, color);
            Destroy(gameObject);
            return;
        }

        transform.position += direction * step;
    }
}

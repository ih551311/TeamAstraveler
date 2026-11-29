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
        GameObject go = new GameObject("EnemySpit");
        go.transform.position = origin;

        // 복셀(작은 네모 블록) 덩어리: 가운데 큰 블록 + 사방에 작은 블록 + 꼬리 두 개
        Material mat = Resources.Load<Material>("Battle/Spark");
        Vector3[] cells =
        {
            Vector3.zero,
            new Vector3(0.6f, 0, 0), new Vector3(-0.6f, 0, 0),
            new Vector3(0, 0.6f, 0), new Vector3(0, -0.6f, 0),
            new Vector3(0, 0, 0.6f), new Vector3(0, 0, -0.6f),
            new Vector3(0.3f, 0.3f, -1.2f), new Vector3(-0.3f, -0.3f, -1.8f),
        };
        for (int i = 0; i < cells.Length; i++)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(cube.GetComponent<Collider>());
            cube.transform.SetParent(go.transform, false);
            cube.transform.localPosition = cells[i];
            float s = i == 0 ? 0.8f : (i >= 7 ? 0.35f : 0.5f);
            cube.transform.localScale = Vector3.one * s;

            MeshRenderer renderer = cube.GetComponent<MeshRenderer>();
            if (mat != null)
            {
                renderer.sharedMaterial = mat;
                MaterialPropertyBlock block = new MaterialPropertyBlock();
                Color c = i == 0 ? color : Color.Lerp(color, Color.white, 0.25f);
                block.SetColor("_BaseColor", c);
                block.SetColor("_EmissionColor", c * 4f);
                renderer.SetPropertyBlock(block);
            }
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        go.transform.rotation = Quaternion.LookRotation(direction);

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
        transform.Rotate(0f, 0f, 360f * Time.deltaTime, Space.Self);   // 빙글빙글 돌며 날아간다
    }
}

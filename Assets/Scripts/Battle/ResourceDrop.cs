using System;
using UnityEngine;
using GameFramework.Gameplay;

/// <summary>
/// 전투장에 떨어져 있는 우주 재료(운석, 얼음, 고철, 유기물). 적이 떨어뜨리거나 바닥에 놓여 있다.
/// 플레이어가 가까이 오면 끌려와서 인벤토리에 들어간다. 문을 여는 재료로 쓴다.
/// </summary>
public class ResourceDrop : MonoBehaviour
{
    public static event Action<string, int> Collected;

    private const float PickupRange = 3f;

    private string itemId;
    private int amount;
    private float pullRange = 14f;
    private Transform player;
    private float spawnTime;
    private Vector3 basePos;

    // 재료마다 쓰는 모델(Resources/Prefab) 이름과 모델이 없을 때의 색
    private static string ModelName(string id)
    {
        switch (id)
        {
            case "MAT_001": return "Meteorite";
            case "MAT_002": return "Ice";
            case "MAT_003": return "Scrap";
            case "MAT_004": return "OS";
            default: return null;
        }
    }

    private static Color FallbackColor(string id)
    {
        switch (id)
        {
            case "MAT_001": return new Color(0.55f, 0.5f, 0.45f);
            case "MAT_002": return new Color(0.6f, 0.9f, 1f);
            case "MAT_003": return new Color(1f, 0.6f, 0.2f);
            case "MAT_004": return new Color(0.4f, 1f, 0.45f);
            case "MAT_005": return new Color(0.75f, 0.4f, 1f);     // 수정
            case "MAT_006": return new Color(0.5f, 1f, 0.95f);     // 헬륨 가스
            case "MAT_007": return new Color(1f, 0.35f, 0.15f);    // 마그마석
            case "MAT_008": return new Color(0.8f, 0.85f, 0.9f);   // 티타늄
            case "MAT_009": return new Color(1f, 0.9f, 0.3f);      // 에너지 핵
            case "MAT_010": return new Color(0.7f, 0.75f, 1f);     // 별가루
            default: return Color.white;
        }
    }

    public static ResourceDrop Spawn(Vector3 position, string itemId, int amount, float pullRange = 14f)
    {
        GameObject go = null;

        string modelName = ModelName(itemId);
        GameObject prefab = modelName != null ? Resources.Load<GameObject>("Prefab/" + modelName) : null;

        if (prefab != null)
        {
            go = Instantiate(prefab, position, Quaternion.identity);

            // 원래 줍기 스크립트와 충돌체는 떼고, 크기를 맞춘다
            foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>()) Destroy(mb);
            foreach (Collider c in go.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (Rigidbody rb in go.GetComponentsInChildren<Rigidbody>()) Destroy(rb);

            Bounds b = new Bounds(go.transform.position, Vector3.zero);
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            float size = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (size > 0.001f) go.transform.localScale *= 2.6f / size;
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 1.6f;
            go.transform.rotation = Quaternion.Euler(45f, 45f, 0f);
            Destroy(go.GetComponent<Collider>());

            Material mat = Resources.Load<Material>("Battle/Spark");
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (mat != null)
            {
                renderer.sharedMaterial = mat;
                Color c = FallbackColor(itemId);
                MaterialPropertyBlock block = new MaterialPropertyBlock();
                block.SetColor("_BaseColor", c);
                block.SetColor("_EmissionColor", c * 1.5f);
                renderer.SetPropertyBlock(block);
            }
        }

        go.name = "Resource_" + itemId;
        ResourceDrop drop = go.AddComponent<ResourceDrop>();
        drop.itemId = itemId;
        drop.amount = amount;
        drop.pullRange = pullRange;
        return drop;
    }

    private void Start()
    {
        spawnTime = Time.time;
        basePos = transform.position;
    }

    private void Update()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
        }

        transform.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);

        Vector3 target = basePos + Vector3.up * Mathf.Sin((Time.time - spawnTime) * 2.5f) * 0.35f;

        if (player != null && Time.time - spawnTime > 0.4f)
        {
            Vector3 chest = player.position + Vector3.up * 2f;
            float dist = Vector3.Distance(transform.position, chest);

            if (dist < PickupRange)
            {
                Collect();
                return;
            }

            if (dist < pullRange)
            {
                basePos = Vector3.MoveTowards(basePos, chest, (10f + (pullRange - dist) * 2f) * Time.deltaTime);
                target = basePos;
            }
        }

        transform.position = target;
    }

    private void Collect()
    {
        InventoryManager inventory = InventoryManager.Instance;
        if (inventory != null) inventory.AddItem(itemId, amount);

        Collected?.Invoke(itemId, amount);
        Destroy(gameObject);
    }
}

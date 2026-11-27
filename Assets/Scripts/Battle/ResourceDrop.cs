using System;
using UnityEngine;
using GameFramework.Gameplay;

/// <summary>
/// 전투장에 떨어져 있는 우주 재료. 적이 떨어뜨리거나 바닥에 놓여 있다.
/// 3D 로우폴리 모델(Resources/Drops/MAT_xxx)로 보이고, 플레이어가 가까이 오면 끌려와서 인벤토리에 들어간다.
/// 주우면 Collected 이벤트가 나가고 화면(PickupToast)에 "무엇을 얻었다"가 뜬다.
/// </summary>
public class ResourceDrop : MonoBehaviour
{
    public static event Action<string, int> Collected;

    private const float PickupRange = 3f;
    private const float PopTime = 0.35f;

    private string itemId;
    private int amount;
    private float pullRange = 14f;
    private Transform player;
    private float spawnTime;
    private Vector3 basePos;
    private Vector3 finalScale = Vector3.one;

    public static ResourceDrop Spawn(Vector3 position, string itemId, int amount, float pullRange = 14f)
    {
        GameObject prefab = Resources.Load<GameObject>("Drops/" + itemId);
        GameObject go;

        if (prefab != null)
        {
            go = Instantiate(prefab, position, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));

            // 크기를 맞춘다 (가장 긴 쪽이 약 3.6 — 키 6인 플레이어 옆에서 잘 보이게)
            Bounds b = new Bounds(go.transform.position, Vector3.zero);
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            float size = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (size > 0.001f) go.transform.localScale *= 3.6f / size;
        }
        else
        {
            // 모델이 없으면 네모로라도 보이게 한다
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 1.6f;
            Destroy(go.GetComponent<Collider>());
        }

        go.name = "Resource_" + itemId;
        ResourceDrop drop = go.AddComponent<ResourceDrop>();
        drop.itemId = itemId;
        drop.amount = amount;
        drop.pullRange = pullRange;
        drop.finalScale = go.transform.localScale;
        return drop;
    }

    private void Start()
    {
        spawnTime = Time.time;
        basePos = transform.position;
        transform.localScale = finalScale * 0.05f;   // 톡 튀어나오며 커진다
    }

    private void Update()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
        }

        float age = Time.time - spawnTime;

        // 튀어나오는 연출: 작았다가 살짝 넘치게 커졌다가 제 크기로
        if (age < PopTime)
        {
            float t = age / PopTime;
            transform.localScale = finalScale * Mathf.Lerp(0.05f, 1f, 1f - (1f - t) * (1f - t)) * (1f + 0.15f * Mathf.Sin(t * Mathf.PI));
        }
        else
        {
            transform.localScale = finalScale;
        }

        transform.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);

        Vector3 target = basePos + Vector3.up * (Mathf.Sin(age * 2.5f) * 0.35f + Mathf.Min(age / PopTime, 1f) * 0.6f);

        if (player != null && age > 0.5f)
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

        Sfx.Play("pickup");
        Collected?.Invoke(itemId, amount);
        Destroy(gameObject);
    }
}

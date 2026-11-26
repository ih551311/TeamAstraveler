using System;
using UnityEngine;
using GameFramework.Gameplay;

/// <summary>
/// 적이 떨어뜨리는 아이템. 플레이어가 가까이 오면 끌려와서 인벤토리에 들어간다.
/// </summary>
public class KeyDrop : MonoBehaviour
{
    public static event Action<string, int> Collected;

    private const float PullRange = 14f;
    private const float PickupRange = 2.5f;

    private string itemId;
    private int amount;
    private Transform player;
    private float spawnTime;
    private Vector3 basePos;

    public static KeyDrop Spawn(Vector3 position, string itemId, int amount)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "KeyDrop";
        go.transform.position = position;
        go.transform.localScale = Vector3.one * (1.2f + 0.3f * amount);
        go.transform.rotation = Quaternion.Euler(45f, 45f, 0f);

        Collider col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Material mat = Resources.Load<Material>("Battle/KeyDrop");
        if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;

        KeyDrop drop = go.AddComponent<KeyDrop>();
        drop.itemId = itemId;
        drop.amount = amount;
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

        transform.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);

        Vector3 target = basePos + Vector3.up * Mathf.Sin((Time.time - spawnTime) * 3f) * 0.4f;

        if (player != null && Time.time - spawnTime > 0.4f)
        {
            Vector3 chest = player.position + Vector3.up * 2f;
            float dist = Vector3.Distance(transform.position, chest);

            if (dist < PickupRange)
            {
                Collect();
                return;
            }

            if (dist < PullRange)
            {
                basePos = Vector3.MoveTowards(basePos, chest, (10f + (PullRange - dist) * 2f) * Time.deltaTime);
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

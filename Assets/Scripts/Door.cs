using UnityEngine;
using UnityEngine.InputSystem;
using GameFramework.Gameplay;

/// <summary>
/// 방 문. 가까이 가서 F를 누르면 필요한 아이템을 소모하고 열린다.
/// 열리면 그 방의 글자 조각을 얻는다(FragmentCollection).
/// </summary>
public class Door : MonoBehaviour
{
    [Header("방 정보")]
    [SerializeField] private RoomData room;

    [Header("상호작용")]
    [Tooltip("문 표면에서 이 거리 안이면 F로 열 수 있다. 문 앞 벽 때문에 너무 가까이 못 갈 수 있어 넉넉히 잡는다.")]
    [SerializeField] private float interactiveDistance = 6.0f;
    [SerializeField] private Key interactKey = Key.F;

    [Header("열리는 모습")]
    [Tooltip("열릴 때 꺼질 오브젝트. 비워 두면 이 문 오브젝트 자체가 꺼진다.")]
    [SerializeField] private GameObject openTarget;
    [SerializeField] private bool debugLog = true;

    private Transform playerTransform;
    private Collider doorCollider;
    private bool isOpen;

    public bool IsOpen => isOpen;
    public RoomData Room => room;

    private void Start()
    {
        doorCollider = GetComponent<Collider>();
        FindPlayer();

        // 이미 연 방이면 처음부터 열어 둔다 (씬을 다시 불러왔을 때)
        if (FragmentCollection.Has(room))
            Open(false);
    }

    private void Update()
    {
        if (isOpen) return;

        if (playerTransform == null)
        {
            FindPlayer();
            return;
        }

        // 문이 크고 높이가 달라서 중심까지의 3D 거리를 쓰면 가까이 가도 멀다고 나온다.
        // 문의 가장 가까운 점까지의 수평 거리로 잰다.
        Vector3 playerPos = playerTransform.position;
        Vector3 nearest = doorCollider != null ? doorCollider.ClosestPoint(playerPos) : transform.position;
        nearest.y = playerPos.y;
        if (Vector3.Distance(nearest, playerPos) > interactiveDistance) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard[interactKey].wasPressedThisFrame) return;

        TryOpen();
    }

    private void TryOpen()
    {
        if (room == null)
        {
            Debug.LogWarning($"[Door] {name}: Room Data가 비어 있다.");
            return;
        }

        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null) return;

        if (!inventory.Has(room.requiredItemId, room.requiredCount))
        {
            int have = inventory.GetCount(room.requiredItemId);
            if (debugLog)
                Debug.Log($"[Door] 열 수 없음: {room.requiredItemId} {have}/{room.requiredCount}");
            return;
        }

        inventory.RemoveItem(room.requiredItemId, room.requiredCount);
        FragmentCollection.Add(room);
        Open(true);
    }

    private void Open(bool announce)
    {
        isOpen = true;

        if (announce && debugLog)
            Debug.Log($"[Door] {room.displayName} 열림. 글자 조각 획득: \"{room.fragment}\"");

        GameObject target = openTarget != null ? openTarget : gameObject;
        target.SetActive(false);
    }

    private void FindPlayer()
    {
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
            playerTransform = playerObj.transform;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactiveDistance);
    }
}

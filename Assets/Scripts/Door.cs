using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using GameFramework.Gameplay;

/// <summary>
/// 방 문. 가까이 가서 F를 누르면 필요한 재료를 소모하고 열린다.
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

    [Header("안내 글자 (Canvas에 만들어 둔 것)")]
    [SerializeField] private TextMeshProUGUI promptText;

    [Header("열리는 모습")]
    [Tooltip("열릴 때 꺼질 오브젝트. 비워 두면 이 문 오브젝트 자체가 꺼진다.")]
    [SerializeField] private GameObject openTarget;
    [Tooltip("양옆으로 미끄러져 열리는 두 쪽(비워 두면 열릴 때 그냥 사라진다)")]
    [SerializeField] private Transform leftLeaf;
    [SerializeField] private Transform rightLeaf;
    [SerializeField] private float slideDistance = 5.2f;
    [SerializeField] private float slideSeconds = 0.7f;
    [SerializeField] private bool debugLog = true;

    [Header("문이 열리기 전에는 숨길 것")]
    [Tooltip("방 안의 글자와 불빛처럼, 문틈으로 미리 보이면 안 되는 오브젝트. 문이 열릴 때 켜진다.")]
    [SerializeField] private GameObject[] hiddenUntilOpen;

    private Transform playerTransform;
    private Collider doorCollider;
    private bool isOpen;

    public bool IsOpen => isOpen;
    public RoomData Room => room;

    private void Awake()
    {
        // 문틈으로 방 안이 미리 보이지 않게 먼저 꺼 둔다 (이미 연 방이면 Start에서 다시 켜진다)
        SetHiddenObjects(false);
    }

    private void SetHiddenObjects(bool visible)
    {
        if (hiddenUntilOpen == null) return;
        foreach (GameObject go in hiddenUntilOpen)
            if (go != null) go.SetActive(visible);
    }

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
        bool near = Vector3.Distance(nearest, playerPos) <= interactiveDistance;

        ShowPrompt(near);
        if (!near) return;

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

        // 열쇠가 정해진 방은 제작대에서 만든 열쇠가 있어야 열리고, 열쇠는 사라진다
        if (!string.IsNullOrEmpty(room.keyItemId))
        {
            if (!inventory.Has(room.keyItemId, 1))
            {
                Sfx.Play("door_deny");
                BattleManager.Notice("열쇠가 필요해요. 제작대에서 만들 수 있어요", 2.4f);
                if (debugLog) Debug.Log($"[Door] 열 수 없음. 필요한 열쇠: {DescribeNeeds(inventory)}");
                return;
            }

            // 열쇠를 가지고만 있으면 안 되고, 핫바에서 골라 손에 들고 있어야 한다
            if (!IsHoldingKey())
            {
                Sfx.Play("door_deny");
                BattleManager.Notice("열쇠를 손에 들어 주세요 (핫바에서 고르기)", 2.6f);
                return;
            }

            inventory.RemoveItem(room.keyItemId, 1);
            Sfx.Play3D("unlock", transform.position, 80f);   // 철컥, 잠금이 풀린 뒤에 문이 열린다
            FragmentCollection.Add(room);
            Open(true);
            return;
        }

        // 재료를 모두 갖췄는지 본다
        if (room.requirements != null)
        {
            foreach (RoomData.Requirement need in room.requirements)
            {
                if (need == null || string.IsNullOrEmpty(need.itemId)) continue;
                if (inventory.Has(need.itemId, need.count)) continue;

                Sfx.Play("door_deny");
                if (debugLog) Debug.Log($"[Door] 열 수 없음. 필요한 재료: {DescribeNeeds(inventory)}");
                return;
            }

            foreach (RoomData.Requirement need in room.requirements)
            {
                if (need == null || string.IsNullOrEmpty(need.itemId)) continue;
                inventory.RemoveItem(need.itemId, need.count);
            }
        }

        FragmentCollection.Add(room);
        Open(true);
    }

    private Hotbar hotbar;

    /// <summary>이 방의 열쇠를 지금 손에 들고 있는가 (핫바에서 고른 칸이 그 열쇠)</summary>
    private bool IsHoldingKey()
    {
        if (room == null || string.IsNullOrEmpty(room.keyItemId)) return true;
        if (hotbar == null) hotbar = FindFirstObjectByType<Hotbar>();
        return hotbar != null && hotbar.GetSlotItemId(hotbar.SelectedIndex) == room.keyItemId;
    }

    // 문 가까이 가면 화면에 필요한 재료를 보여 준다 (글자는 Canvas에 만들어 둔 것을 연결해서 쓴다)
    private static Door promptOwner;

    private void ShowPrompt(bool near)
    {
        if (promptText == null) return;

        if (near)
        {
            promptOwner = this;
            InventoryManager inventory = InventoryManager.Instance;
            bool hasKeyRule = !string.IsNullOrEmpty(room != null ? room.keyItemId : null);
            if (!hasKeyRule) promptText.text = "F  문 열기\n필요한 재료  " + DescribeNeeds(inventory);
            else if (inventory != null && inventory.Has(room.keyItemId, 1))
                promptText.text = IsHoldingKey() ? "F  열쇠로 문 열기" : "열쇠를 손에 들어 주세요\n(핫바에서 " + DescribeNeeds(inventory).Replace(" 1/1", "") + " 칸 고르기)";
            else promptText.text = "F  문 열기\n필요한 열쇠  " + DescribeNeeds(inventory);
            promptText.gameObject.SetActive(true);
        }
        else if (promptOwner == this)
        {
            promptOwner = null;
            promptText.gameObject.SetActive(false);
        }
    }

    private void OnDisable()
    {
        if (promptOwner == this)
        {
            promptOwner = null;
            if (promptText != null) promptText.gameObject.SetActive(false);
        }
    }

    // "운석 1/3, 얼음 0/2" 같은 글자
    public string DescribeNeeds(InventoryManager inventory)
    {
        var sb = new StringBuilder();
        if (room == null) return "없음";

        // 열쇠가 정해진 방은 열쇠 하나만 보여 준다
        if (!string.IsNullOrEmpty(room.keyItemId))
        {
            var key = inventory != null && inventory.Database != null ? inventory.Database.Get(room.keyItemId) : null;
            string keyLabel = key != null && !string.IsNullOrEmpty(key.displayName) ? key.displayName : room.keyItemId;
            int haveKey = inventory != null ? inventory.GetCount(room.keyItemId) : 0;
            return keyLabel + " " + haveKey + "/1";
        }

        if (room.requirements == null) return "없음";

        foreach (RoomData.Requirement need in room.requirements)
        {
            if (need == null || string.IsNullOrEmpty(need.itemId)) continue;
            if (sb.Length > 0) sb.Append(", ");

            var data = inventory != null && inventory.Database != null ? inventory.Database.Get(need.itemId) : null;
            string label = data != null && !string.IsNullOrEmpty(data.displayName) ? data.displayName : need.itemId;
            int have = inventory != null ? inventory.GetCount(need.itemId) : 0;
            sb.Append(label).Append(' ').Append(have).Append('/').Append(need.count);
        }

        return sb.Length > 0 ? sb.ToString() : "없음";
    }

    private void Open(bool announce)
    {
        isOpen = true;
        SetHiddenObjects(true);   // 방 안의 글자가 보이기 시작한다
        if (announce) Invoke(nameof(PlaySlideSound), 0.45f);   // 잠금 소리 다음에 문이 미끄러지는 소리

        if (announce && debugLog)
            Debug.Log($"[Door] {room.displayName} 열림. 글자 조각 획득: \"{room.fragment}\"");

        // 열렸으니 안내 글자는 끈다
        if (promptOwner == this)
        {
            promptOwner = null;
            if (promptText != null) promptText.gameObject.SetActive(false);
        }

        // 방금 열었으면 두 쪽이 양옆으로 열리는 모습을 보여 주고, 이미 열려 있던 문은 바로 치운다
        if (announce && leftLeaf != null && rightLeaf != null && gameObject.activeInHierarchy)
        {
            if (doorCollider != null) doorCollider.enabled = false;
            StartCoroutine(SlideOpen());
        }
        else
        {
            HideDoor();
        }
    }

    private void PlaySlideSound()
    {
        Sfx.Play3D("door_open", transform.position, 80f);
    }

    private System.Collections.IEnumerator SlideOpen()
    {
        yield return new WaitForSeconds(0.45f);   // 철컥 하고 잠금이 풀린 다음에 열리기 시작한다 (미끄러지는 소리와 맞춤)

        Vector3 leftStart = leftLeaf.localPosition;
        Vector3 rightStart = rightLeaf.localPosition;

        for (float t = 0f; t < slideSeconds; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / slideSeconds);
            leftLeaf.localPosition = leftStart + Vector3.left * (slideDistance * k);
            rightLeaf.localPosition = rightStart + Vector3.right * (slideDistance * k);
            yield return null;
        }

        HideDoor();
    }

    private void HideDoor()
    {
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

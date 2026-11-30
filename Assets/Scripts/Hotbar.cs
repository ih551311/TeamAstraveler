using System;
using UnityEngine;
using UnityEngine.InputSystem;
using GameFramework.Data;
using GameFramework.Gameplay;

public class Hotbar : MonoBehaviour
{
    [Header("핫바 설정")]
    [SerializeField] private int slotCount = 9;
    [SerializeField] private bool debugLog = true;           // 핫바 UI 확인용 Console 로그

    [Header("인벤토리 (Tab) 칸")]
    [Tooltip("핫바 아래에 더 있는 칸 수. 핫바 10칸 + 이 칸 수가 가방 전체 크기다")]
    [SerializeField] private int storageSlots = 30;
    [Tooltip("게임을 켜면 핫바 앞쪽 칸에 처음부터 들어 있는 아이템(무기). 개수와 상관없이 늘 있다")]
    [SerializeField] private string[] startItems = { "WPN_SWORD", "WPN_GUN" };

    [Header("연결")]
    [SerializeField] private PlayerItemInteraction itemInteraction;

    private string[] slots;                                  // 칸마다 아이템 id (빈 칸은 null). 앞쪽 slotCount칸이 핫바, 나머지는 인벤토리
    private int selectedIndex = 0;
    private string lastHeldId = null;

    public int SlotCount => slotCount;                       // 핫바 칸 수
    public int TotalSlots => slots.Length;                   // 핫바 + 인벤토리 칸 수
    public int SelectedIndex => selectedIndex;
    public string GetSlotItemId(int index) => (index >= 0 && index < slots.Length) ? slots[index] : null;

    /// <summary>무기 아이템 id인가 (무기는 가방(InventoryManager)이 아니라 칸에만 있고 개수와 상관없이 늘 있다)</summary>
    public static bool IsWeaponId(string id) => !string.IsNullOrEmpty(id) && id.StartsWith("WPN_");

    // 핫바 UI가 구독해서 화면을 갱신할 수 있다
    public event Action OnHotbarChanged;

    private void Awake()
    {
        slotCount = Mathf.Max(1, slotCount);
        slots = new string[slotCount + Mathf.Max(0, storageSlots)];

        if (startItems != null)
            for (int i = 0; i < startItems.Length && i < slots.Length; i++) slots[i] = startItems[i];

        if (itemInteraction == null)
            itemInteraction = FindAnyObjectByType<PlayerItemInteraction>();
    }

    private void Update()
    {
        bool changed = SyncWithInventory();

        HandleNumberKeys();
        HandleScroll();

        RefreshHeldItem();

        if (changed) OnHotbarChanged?.Invoke();
    }

    // ===================== 선택 =====================

    public void SelectSlot(int index)
    {
        index = ((index % slotCount) + slotCount) % slotCount;   // 범위를 벗어나면 반대편으로 순환
        if (index == selectedIndex) return;

        selectedIndex = index;
        RefreshHeldItem();
        OnHotbarChanged?.Invoke();
    }

    // ===================== 칸 맞바꾸기 (드래그 앤 드롭용) =====================

    public void SwapSlots(int a, int b)
    {
        if (a == b) return;
        if (a < 0 || b < 0) return;
        if (a >= slots.Length || b >= slots.Length) return;

        string temp = slots[a];
        slots[a] = slots[b];
        slots[b] = temp;

        RefreshHeldItem();              // 들고 있던 칸이 바뀌었으면 손에 든 아이템도 갱신
        OnHotbarChanged?.Invoke();
    }

    private void HandleNumberKeys()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        int keyCount = Mathf.Min(slotCount, 9);
        for (int i = 0; i < keyCount; i++)
        {
            if (keyboard[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame)
            {
                SelectSlot(i);
                return;
            }
        }

        // 10번째 칸은 숫자키 0
        if (slotCount >= 10 && keyboard[Key.Digit0].wasPressedThisFrame)
            SelectSlot(9);
    }

    private void HandleScroll()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.leftCtrlKey.isPressed) return;   // Ctrl+휠은 카메라 줌에 쓴다

        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        float scroll = mouse.scroll.ReadValue().y;
        if (Mathf.Approximately(scroll, 0f)) return;

        if (scroll > 0f)
        {
            SelectSlot(selectedIndex - 1);                       // 휠 위로: 이전 칸
        }
        else
        {
            SelectSlot(selectedIndex + 1);                       // 휠 아래로: 다음 칸 (마인크래프트 방식)
        }
    }

    // ===================== 들고 있는 아이템 갱신 =====================

    private void RefreshHeldItem()
    {
        string id = slots[selectedIndex] ?? "";
        if (id == lastHeldId) return;

        lastHeldId = id;

        if (itemInteraction != null)
            itemInteraction.SetHeldItem(id);

        if (debugLog)
            Debug.Log($"[Hotbar] 선택: {selectedIndex + 1}번 칸 / 들고 있는 아이템: {(id == "" ? "없음" : id)}");
    }

    // ===================== 인벤토리와 동기화 =====================

    private bool SyncWithInventory()
    {
        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null) return false;

        bool changed = false;

        // 1. 다 쓴 아이템의 칸을 비운다
        for (int i = 0; i < slots.Length; i++)
        {
            if (string.IsNullOrEmpty(slots[i]) || IsWeaponId(slots[i])) continue;   // 무기는 다 쓰는 게 아니라서 그대로 둔다

            if (inventory.GetCount(slots[i]) <= 0)
            {
                slots[i] = null;
                changed = true;
            }
        }

        // 2. 칸에 없는 새 아이템을 첫 번째 빈 칸에 넣는다 (핫바가 먼저, 그다음 인벤토리)
        foreach (ItemStack stack in inventory.Stacks)
        {
            if (stack.count <= 0 || IsInHotbar(stack.itemId)) continue;

            // 재료와 열쇠는 인벤토리 칸에, 산소통·회복 키트 같은 쓰는 아이템은 핫바에 먼저 넣는다
            var data = inventory.Database != null ? inventory.Database.Get(stack.itemId) : null;
            // (열쇠는 손에 들고 문을 열어야 해서 핫바에 들어간다)
            bool toStorage = data != null && data.type == ItemType.Material;
            int empty = toStorage ? FindEmptySlotFrom(slotCount) : FindEmptySlotFrom(0);
            if (empty < 0) empty = FindEmptySlotFrom(0);
            if (empty < 0) break;                                // 빈 칸이 없으면 더 넣지 않는다

            slots[empty] = stack.itemId;
            changed = true;
        }

        return changed;
    }

    private bool IsInHotbar(string itemId)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == itemId) return true;
        }
        return false;
    }

    // from번 칸부터 뒤로 첫 빈 칸을 찾는다 (끝까지 없으면 -1)
    private int FindEmptySlotFrom(int from)
    {
        for (int i = from; i < slots.Length; i++)
        {
            if (string.IsNullOrEmpty(slots[i])) return i;
        }
        return -1;
    }
}
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using GameFramework.Gameplay;

/// <summary>
/// 보급 상자 화면. 위쪽이 상자 칸, 아래쪽이 내 가방과 핫바다(마인크래프트 상자처럼).
/// 상자 칸을 가방 쪽으로 끌어다 놓거나 클릭하면 꺼내고, "전부 꺼내기"로 한 번에 꺼낸다. Esc, F, Tab으로 닫는다.
/// 화면(칸, 버튼, 글자)은 SupplyCrateSetup 도구가 Canvas에 만들어 둔 것을 연결해서 쓴다.
/// </summary>
public class CrateScreen : MonoBehaviour
{
    [Header("연결 (Canvas에 만들어 둔 것)")]
    [SerializeField] private GameObject panel;
    [SerializeField] private CrateSlotUI[] crateSlots;
    [SerializeField] private HotbarSlotUI[] storageSlots;   // 내 가방 칸 (핫바 번호 다음부터)
    [SerializeField] private HotbarSlotUI[] hotbarSlots;
    [Tooltip("상자 칸을 여기에 끌어다 놓으면 꺼낸다 (가방과 핫바를 덮는 영역)")]
    [SerializeField] private RectTransform bagArea;
    [SerializeField] private Button takeAllButton;
    [SerializeField] private TextMeshProUGUI emptyText;     // 상자가 비었을 때 보이는 글자
    [SerializeField] private TextMeshProUGUI tooltipText;   // 마우스를 올린 칸의 아이템 이름

    public static CrateScreen Instance { get; private set; }
    public static bool IsOpen { get; private set; }
    public static int LastCloseFrame { get; private set; } = -1;

    private Hotbar hotbar;
    private ThirdPersonCamera orbitCamera;
    private GravityPlayerController playerController;
    private SupplyCrate crate;
    private int openFrame = -1;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        hotbar = FindAnyObjectByType<Hotbar>();
        orbitCamera = FindAnyObjectByType<ThirdPersonCamera>();
        playerController = FindAnyObjectByType<GravityPlayerController>();

        Canvas rootCanvas = GetComponentInParent<Canvas>();
        if (rootCanvas != null) rootCanvas = rootCanvas.rootCanvas;

        for (int i = 0; i < crateSlots.Length; i++) crateSlots[i].Init(this, i, rootCanvas);
        if (hotbar != null)
        {
            for (int i = 0; i < hotbarSlots.Length; i++) hotbarSlots[i].Init(hotbar, i, rootCanvas);
            for (int i = 0; i < storageSlots.Length; i++) storageSlots[i].Init(hotbar, hotbar.SlotCount + i, rootCanvas);
        }

        takeAllButton.onClick.AddListener(TakeAll);
        if (panel != null) panel.SetActive(false);
    }

    private void OnDisable()
    {
        if (crate != null) Close();
    }

    private void Update()
    {
        if (crate == null) return;
        if (Time.frameCount == openFrame) return;   // 열 때 누른 F가 같은 프레임에 바로 닫아 버리지 않게

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && (keyboard[Key.Escape].wasPressedThisFrame || keyboard[Key.F].wasPressedThisFrame || keyboard[Key.Tab].wasPressedThisFrame))
            Close();
        else
            Refresh();
    }

    public void Open(SupplyCrate target)
    {
        if (crate != null || target == null || hotbar == null) return;

        crate = target;
        IsOpen = true;
        openFrame = Time.frameCount;
        Sfx.Play("ui_open");
        if (panel != null) panel.SetActive(true);

        // 열려 있는 동안은 카메라가 돌지 않고 캐릭터가 걷지 않게 멈춘다 (인벤토리, 제작대와 같은 방식)
        if (orbitCamera != null) orbitCamera.enabled = false;
        if (playerController != null) playerController.ChangeState(PlayerState.Interact);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Refresh();
    }

    private void Close()
    {
        crate = null;
        IsOpen = false;
        LastCloseFrame = Time.frameCount;
        Sfx.Play("ui_close");
        if (panel != null) panel.SetActive(false);
        if (tooltipText != null) tooltipText.text = "";

        if (orbitCamera != null) orbitCamera.enabled = true;
        if (playerController != null) playerController.ChangeState(PlayerState.Normal);
    }

    // ===================== 꺼내기 =====================

    public void Take(int index)
    {
        if (crate == null) return;
        Sfx.Play(crate.Take(index) ? "pickup" : "ui_deny");
        Refresh();
    }

    private void TakeAll()
    {
        if (crate == null) return;
        Sfx.Play(crate.TakeAll() ? "pickup" : "ui_deny");
        Refresh();
    }

    /// <summary>화면의 이 자리가 가방 영역 위인가 (상자 칸을 끌어다 놓을 때 쓴다)</summary>
    public bool IsOverBag(Vector2 screenPosition)
    {
        return bagArea != null && RectTransformUtility.RectangleContainsScreenPoint(bagArea, screenPosition);
    }

    // ===================== 화면 갱신 =====================

    private void Refresh()
    {
        IReadOnlyList<ItemStack> items = crate.Items;
        for (int i = 0; i < crateSlots.Length; i++)
        {
            if (i < items.Count) crateSlots[i].Show(items[i].itemId, items[i].count);
            else crateSlots[i].Show("", 0);
        }

        InventoryManager inventory = InventoryManager.Instance;
        for (int i = 0; i < hotbarSlots.Length; i++) RefreshBagSlot(hotbarSlots[i], i, inventory);
        for (int i = 0; i < storageSlots.Length; i++) RefreshBagSlot(storageSlots[i], hotbar.SlotCount + i, inventory);

        takeAllButton.interactable = items.Count > 0;
        if (emptyText != null) emptyText.gameObject.SetActive(items.Count == 0);

        if (tooltipText != null)
        {
            string id = CrateSlotUI.Hovered != null ? CrateSlotUI.Hovered.ItemId
                      : HotbarSlotUI.Hovered != null ? hotbar.GetSlotItemId(HotbarSlotUI.Hovered.Index) : null;
            tooltipText.text = string.IsNullOrEmpty(id) ? "" : HotbarUI.GetDisplayName(id);
        }
    }

    private void RefreshBagSlot(HotbarSlotUI slot, int index, InventoryManager inventory)
    {
        string id = hotbar.GetSlotItemId(index);
        int count = (inventory != null && !string.IsNullOrEmpty(id)) ? inventory.GetCount(id) : 0;
        slot.Refresh(id, count, index == hotbar.SelectedIndex);
    }
}

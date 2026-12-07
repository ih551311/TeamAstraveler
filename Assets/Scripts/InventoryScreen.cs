using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using GameFramework.Gameplay;

/// <summary>
/// 마인크래프트 같은 인벤토리 화면. Tab으로 열고 닫는다(Esc로도 닫힌다).
/// 위쪽 큰 칸들이 인벤토리, 아래 한 줄이 핫바(1~0번 칸)다. 칸을 끌어서 서로 맞바꿀 수 있다.
/// 화면(칸, 배경)은 InventoryScreenBuilder가 Canvas에 만들어 둔 것을 연결해서 쓴다.
/// </summary>
public class InventoryScreen : MonoBehaviour
{
    [Header("연결 (Canvas에 만들어 둔 것)")]
    [SerializeField] private GameObject panel;
    [SerializeField] private HotbarSlotUI[] storageSlots;   // 인벤토리 칸 (핫바 번호 다음부터)
    [SerializeField] private HotbarSlotUI[] hotbarSlots;    // 아래 핫바 줄
    [SerializeField] private TextMeshProUGUI tooltipText;   // 마우스를 올린 칸의 아이템 이름

    [SerializeField] private Key toggleKey = Key.Tab;

    /// <summary>인벤토리가 열려 있는가</summary>
    public static bool IsOpen { get; private set; }
    public static int LastCloseFrame { get; private set; } = -1;

    private Hotbar hotbar;
    private ThirdPersonCamera orbitCamera;
    private GravityPlayerController playerController;
    private bool open;

    private void Start()
    {
        hotbar = FindAnyObjectByType<Hotbar>();
        orbitCamera = FindAnyObjectByType<ThirdPersonCamera>();
        playerController = FindAnyObjectByType<GravityPlayerController>();

        Canvas rootCanvas = GetComponentInParent<Canvas>();
        if (rootCanvas != null) rootCanvas = rootCanvas.rootCanvas;

        if (hotbar != null)
        {
            for (int i = 0; i < hotbarSlots.Length; i++) hotbarSlots[i].Init(hotbar, i, rootCanvas);
            for (int i = 0; i < storageSlots.Length; i++) storageSlots[i].Init(hotbar, hotbar.SlotCount + i, rootCanvas);
        }

        if (panel != null) panel.SetActive(false);
    }

    private void OnDisable()
    {
        if (open) Close();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || hotbar == null) return;

        if (open)
        {
            if (keyboard[toggleKey].wasPressedThisFrame || keyboard[Key.Escape].wasPressedThisFrame) Close();
            else Refresh();
            return;
        }

        if (!keyboard[toggleKey].wasPressedThisFrame) return;
        if (MonitorMenu.IsOpen || CraftingScreen.IsOpen || TutorialGuide.IsOpen || PauseMenu.IsPaused || LoadingScreen.IsLoading) return;
        if (CrateScreen.IsOpen || CrateScreen.LastCloseFrame == Time.frameCount) return;   // 상자 화면을 Tab으로 닫을 때 인벤토리가 바로 열리지 않게
        if (BattlePlayer.Instance != null && BattlePlayer.Instance.IsDead) return;

        Open();
    }

    private void Open()
    {
        open = true;
        IsOpen = true;
        Sfx.Play("ui_open");
        if (panel != null) panel.SetActive(true);

        // 열어 둔 동안은 카메라가 돌지 않고 캐릭터가 걷지 않게 멈춘다 (모니터 메뉴와 같은 방식)
        if (orbitCamera != null) orbitCamera.enabled = false;
        if (playerController != null) playerController.ChangeState(PlayerState.Interact);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Refresh();
    }

    private void Close()
    {
        open = false;
        IsOpen = false;
        Sfx.Play("ui_close");
        LastCloseFrame = Time.frameCount;
        if (panel != null) panel.SetActive(false);
        if (tooltipText != null) tooltipText.text = "";

        if (orbitCamera != null) orbitCamera.enabled = true;
        if (playerController != null) playerController.ChangeState(PlayerState.Normal);
    }

    // 칸마다 아이템 그림과 개수를 갱신하고, 마우스를 올린 칸의 이름을 보여 준다
    private void Refresh()
    {
        InventoryManager inventory = InventoryManager.Instance;

        for (int i = 0; i < hotbarSlots.Length; i++) RefreshSlot(hotbarSlots[i], i, inventory);
        for (int i = 0; i < storageSlots.Length; i++) RefreshSlot(storageSlots[i], hotbar.SlotCount + i, inventory);

        if (tooltipText != null)
        {
            HotbarSlotUI hovered = HotbarSlotUI.Hovered;
            string id = hovered != null ? hotbar.GetSlotItemId(hovered.Index) : null;
            tooltipText.text = string.IsNullOrEmpty(id) ? "" : HotbarUI.GetDisplayName(id);
        }
    }

    private void RefreshSlot(HotbarSlotUI slot, int index, InventoryManager inventory)
    {
        string id = hotbar.GetSlotItemId(index);
        int count = (inventory != null && !string.IsNullOrEmpty(id)) ? inventory.GetCount(id) : 0;
        slot.Refresh(id, count, index == hotbar.SelectedIndex);
    }
}

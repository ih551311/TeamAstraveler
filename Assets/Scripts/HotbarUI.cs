using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;
using GameFramework.Gameplay;

/// <summary>
/// 핫바 화면. 칸 10개와 선택한 아이템 이름 글자는 Canvas에 만들어 둔 것을 연결해서 쓴다.
/// 마인크래프트처럼 숫자키 1~9와 0, 마우스 휠로 칸을 고르고, Alt를 누른 채 드래그해서 칸을 맞바꾼다.
/// </summary>
public class HotbarUI : MonoBehaviour
{
    [Header("연결 (Canvas에 만들어 둔 것)")]
    [SerializeField] private Hotbar hotbar;
    [SerializeField] private HotbarSlotUI[] slots;
    [Tooltip("선택한 칸의 아이템 이름을 잠깐 보여 주는 글자")]
    [SerializeField] private TextMeshProUGUI selectedNameText;
    [SerializeField] private float nameShowSeconds = 1.6f;

    [Header("드래그용 커서 해제")]
    [SerializeField] private bool useCursorUnlockKey = true;  // 커서가 잠겨 있을 때, 이 키를 누르는 동안 커서를 풀어 준다
    [SerializeField] private Key cursorUnlockKey = Key.LeftAlt;

    public static bool IsCursorFree { get; private set; }     // 커서가 풀려 있는 동안 true (카메라가 확인한다)
    public static bool IsPointerOverUI { get; private set; }  // 마우스가 UI 위에 있는 동안 true

    // 공격 스크립트가 확인한다: 핫바를 조작하는 클릭이면 공격하지 않는다
    public static bool IsBlockingGameplayClick => IsCursorFree || IsPointerOverUI;

    private bool cursorFree;
    private CursorLockMode previousLockState;
    private bool previousCursorVisible;
    private int lastSelectedIndex = -1;
    private string lastSelectedId = "";
    private float nameTimer;

    private void Start()
    {
        if (hotbar == null) hotbar = FindAnyObjectByType<Hotbar>();
        if (hotbar == null)
        {
            Debug.LogWarning("[HotbarUI] Hotbar를 찾을 수 없습니다.");
            enabled = false;
            return;
        }

        if (FindAnyObjectByType<EventSystem>() == null)
            Debug.LogWarning("[HotbarUI] 씬에 EventSystem이 없습니다. 드래그와 클릭이 동작하려면 필요합니다.");

        Canvas rootCanvas = GetComponentInParent<Canvas>();
        if (rootCanvas != null) rootCanvas = rootCanvas.rootCanvas;

        for (int i = 0; i < slots.Length; i++)
            slots[i].Init(hotbar, i, rootCanvas);

        if (selectedNameText != null) selectedNameText.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        IsCursorFree = false;
        IsPointerOverUI = false;
    }

    private void Update()
    {
        if (hotbar == null) return;

        InventoryManager inventory = InventoryManager.Instance;

        for (int i = 0; i < slots.Length && i < hotbar.SlotCount; i++)
        {
            string id = hotbar.GetSlotItemId(i);
            int count = (inventory != null && !string.IsNullOrEmpty(id)) ? inventory.GetCount(id) : 0;

            slots[i].Refresh(id, count, i == hotbar.SelectedIndex);
        }

        UpdateSelectedName();
    }

    // 칸을 바꾸면 그 칸의 아이템 이름이 잠깐 떠오른다 (마인크래프트처럼)
    private void UpdateSelectedName()
    {
        if (selectedNameText == null) return;

        string id = hotbar.GetSlotItemId(hotbar.SelectedIndex) ?? "";
        if (hotbar.SelectedIndex != lastSelectedIndex || id != lastSelectedId)
        {
            lastSelectedIndex = hotbar.SelectedIndex;
            lastSelectedId = id;
            selectedNameText.text = GetDisplayName(id);
            selectedNameText.gameObject.SetActive(id != "");
            nameTimer = nameShowSeconds;
        }

        if (nameTimer > 0f)
        {
            nameTimer -= Time.deltaTime;
            if (nameTimer <= 0f) selectedNameText.gameObject.SetActive(false);
        }
    }

    // 드래그를 하려면 커서가 보여야 하므로, 지정한 키를 누르는 동안 커서를 풀어 준다
    private void LateUpdate()
    {
        // 마우스가 UI 위에 있는지 매 프레임 기록해 둔다 (입력 콜백 안에서 직접 확인하면 오류가 나므로)
        IsPointerOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        if (!useCursorUnlockKey) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        bool wantFree = keyboard[cursorUnlockKey].isPressed || HotbarSlotUI.IsDragging;
        IsCursorFree = wantFree;

        if (wantFree && !cursorFree)
        {
            previousLockState = Cursor.lockState;
            previousCursorVisible = Cursor.visible;
            cursorFree = true;
        }

        if (wantFree)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (cursorFree)
        {
            Cursor.lockState = previousLockState;
            Cursor.visible = previousCursorVisible;
            cursorFree = false;
        }
    }

    // ===================== 공용 도우미 =====================

    public static string GetDisplayName(string id)
    {
        if (string.IsNullOrEmpty(id)) return "";

        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null || inventory.Database == null) return id;

        var data = inventory.Database.Get(id);
        if (data == null) return id;
        return string.IsNullOrEmpty(data.displayName) ? data.name : data.displayName;
    }

    public static Sprite GetIcon(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;

        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null || inventory.Database == null) return null;

        var data = inventory.Database.Get(id);
        return data != null ? data.icon : null;
    }
}

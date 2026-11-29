using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 핫바 한 칸의 화면. 칸의 모양(배경, 아이콘, 개수, 번호, 선택 테두리)은 Canvas에 만들어 둔 것을 연결해서 쓴다.
/// 클릭으로 칸을 고르고, Alt를 누른 채 드래그해서 두 칸을 맞바꾼다.
/// </summary>
public class HotbarSlotUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    public static bool IsDragging { get; private set; }

    [Header("칸 모양 (Canvas에 만들어 둔 것)")]
    [SerializeField] private Image background;
    [SerializeField] private Image icon;
    [SerializeField] private TextMeshProUGUI countText;
    [SerializeField] private TextMeshProUGUI numberText;
    [Tooltip("선택된 칸에만 보이는 테두리")]
    [SerializeField] private GameObject selectedFrame;

    [Header("색")]
    [SerializeField] private Color normalColor = new Color(0f, 0f, 0f, 0.55f);
    [SerializeField] private Color selectedColor = new Color(0.12f, 0.3f, 0.45f, 0.9f);

    public int Index { get; private set; }

    private Hotbar hotbar;
    private Canvas rootCanvas;
    private GameObject ghost;

    private bool firstRefresh = true;
    private string lastId = "";
    private int lastCount = -1;
    private bool lastSelected;
    private Sprite currentSprite;

    public void Init(Hotbar hotbar, int index, Canvas rootCanvas)
    {
        this.hotbar = hotbar;
        Index = index;
        this.rootCanvas = rootCanvas;

        if (numberText != null)
            numberText.text = index >= hotbar.SlotCount ? "" : (index < 9 ? (index + 1).ToString() : "0");   // 인벤토리 칸에는 번호가 없다
    }

    /// <summary>지금 마우스가 올라가 있는 칸 (인벤토리 화면의 이름표가 쓴다)</summary>
    public static HotbarSlotUI Hovered { get; private set; }

    public void OnPointerEnter(PointerEventData eventData) { Hovered = this; }
    public void OnPointerExit(PointerEventData eventData) { if (Hovered == this) Hovered = null; }

    // 값이 바뀐 경우에만 화면을 갱신한다
    public void Refresh(string id, int count, bool selected)
    {
        id = id ?? "";

        bool idChanged = firstRefresh || id != lastId;
        if (!idChanged && count == lastCount && selected == lastSelected) return;

        if (idChanged)
        {
            currentSprite = HotbarUI.GetIcon(id);
            if (icon != null)
            {
                icon.sprite = currentSprite;
                icon.enabled = id != "" && currentSprite != null;
            }
        }

        if (countText != null)
            countText.text = (id != "" && count > 1) ? count.ToString() : "";   // 2개 이상일 때만 개수 표시

        if (background != null) background.color = selected ? selectedColor : normalColor;
        if (selectedFrame != null) selectedFrame.SetActive(selected);
        transform.localScale = selected ? Vector3.one * 1.1f : Vector3.one;

        firstRefresh = false;
        lastId = id;
        lastCount = count;
        lastSelected = selected;
    }

    // ===================== 클릭 =====================

    public void OnPointerClick(PointerEventData eventData)
    {
        if (hotbar != null && Index < hotbar.SlotCount) hotbar.SelectSlot(Index);   // 인벤토리 칸은 고르는 칸이 아니다
    }

    // ===================== 드래그 앤 드롭 =====================

    public void OnBeginDrag(PointerEventData eventData)
    {
        // 빈 칸은 드래그할 수 없다
        if (hotbar == null || string.IsNullOrEmpty(hotbar.GetSlotItemId(Index))) return;

        ghost = new GameObject("HotbarDragGhost", typeof(RectTransform), typeof(Image));
        ghost.transform.SetParent(rootCanvas.transform, false);
        ghost.transform.SetAsLastSibling();

        ghost.GetComponent<RectTransform>().sizeDelta = ((RectTransform)transform).sizeDelta * 0.8f;

        Image image = ghost.GetComponent<Image>();
        image.sprite = currentSprite;
        image.color = new Color(1f, 1f, 1f, 0.75f);
        image.raycastTarget = false;                 // 드롭 대상 감지를 막지 않도록

        ghost.transform.position = eventData.position;
        IsDragging = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (ghost != null) ghost.transform.position = eventData.position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        CleanupGhost();
    }

    public void OnDrop(PointerEventData eventData)
    {
        HotbarSlotUI from = eventData.pointerDrag != null ? eventData.pointerDrag.GetComponent<HotbarSlotUI>() : null;
        if (from == null || from == this || hotbar == null) return;

        hotbar.SwapSlots(from.Index, Index);
    }

    private void OnDisable()
    {
        CleanupGhost();
        if (Hovered == this) Hovered = null;
    }

    private void CleanupGhost()
    {
        if (ghost != null) Destroy(ghost);
        ghost = null;
        IsDragging = false;
    }
}

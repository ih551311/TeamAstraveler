using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 상자 화면의 상자 칸 하나. 칸을 가방 쪽으로 끌어다 놓거나 클릭하면 그 묶음을 통째로 꺼낸다.
/// 칸의 모양(아이콘, 개수)은 Canvas에 만들어 둔 것을 연결해서 쓴다.
/// </summary>
public class CrateSlotUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image icon;
    [SerializeField] private TextMeshProUGUI countText;

    /// <summary>지금 마우스가 올라가 있는 상자 칸 (이름표가 쓴다)</summary>
    public static CrateSlotUI Hovered { get; private set; }

    public string ItemId { get; private set; } = "";

    private CrateScreen screen;
    private int index;
    private Canvas rootCanvas;
    private GameObject ghost;

    public void Init(CrateScreen screen, int index, Canvas rootCanvas)
    {
        this.screen = screen;
        this.index = index;
        this.rootCanvas = rootCanvas;
    }

    public void Show(string id, int count)
    {
        ItemId = id ?? "";
        if (icon != null)
        {
            icon.sprite = HotbarUI.GetIcon(ItemId);
            icon.enabled = icon.sprite != null;
        }
        if (countText != null) countText.text = (ItemId != "" && count > 1) ? count.ToString() : "";
    }

    public void OnPointerEnter(PointerEventData eventData) { Hovered = this; }
    public void OnPointerExit(PointerEventData eventData) { if (Hovered == this) Hovered = null; }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (ItemId != "" && screen != null) screen.Take(index);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (ItemId == "" || rootCanvas == null) return;   // 빈 칸은 끌 수 없다

        ghost = new GameObject("CrateDragGhost", typeof(RectTransform), typeof(Image));
        ghost.transform.SetParent(rootCanvas.transform, false);
        ghost.transform.SetAsLastSibling();
        ghost.GetComponent<RectTransform>().sizeDelta = ((RectTransform)transform).sizeDelta * 0.8f;

        Image image = ghost.GetComponent<Image>();
        image.sprite = icon != null ? icon.sprite : null;
        image.color = new Color(1f, 1f, 1f, 0.75f);
        image.raycastTarget = false;
        ghost.transform.position = eventData.position;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (ghost != null) ghost.transform.position = eventData.position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (ghost == null) return;
        CleanupGhost();
        if (screen != null && screen.IsOverBag(eventData.position)) screen.Take(index);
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
    }
}

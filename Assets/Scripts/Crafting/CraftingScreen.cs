using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using GameFramework.Gameplay;

/// <summary>
/// 제작 화면. 왼쪽 목록에서 만들 것을 고르면 오른쪽에 필요한 재료가 보이고, "제작"을 누르면 재료를 쓰고 아이템을 얻는다.
/// 열쇠는 이미 연 방이거나 이미 가지고 있으면 만들지 않는다.
/// 화면(칸, 버튼, 글자)은 CraftingSetup 도구가 Canvas에 만들어 둔 것을 연결해서 쓴다.
/// </summary>
public class CraftingScreen : MonoBehaviour
{
    [Header("연결 (Canvas에 만들어 둔 것)")]
    [SerializeField] private GameObject panel;
    [SerializeField] private Button[] recipeButtons;
    [SerializeField] private Image[] recipeIcons;
    [SerializeField] private TextMeshProUGUI[] recipeLabels;
    [SerializeField] private Image detailIcon;
    [SerializeField] private TextMeshProUGUI detailName;
    [SerializeField] private TextMeshProUGUI detailDesc;
    [SerializeField] private TextMeshProUGUI ingredientText;
    [SerializeField] private Button craftButton;
    [SerializeField] private TextMeshProUGUI messageText;

    public static CraftingScreen Instance { get; private set; }
    public static bool IsOpen { get; private set; }
    public static int LastCloseFrame { get; private set; } = -1;

    private const string Good = "<color=#8CFFA8>";
    private const string Bad = "<color=#FF8C8C>";
    private const string Gold = "<color=#FFD84A>";
    private const string Gray = "<color=#8A9AA5>";

    private CraftRecipeDatabase database;
    private ThirdPersonCamera orbitCamera;
    private GravityPlayerController playerController;
    private bool open;
    private int openFrame = -1;
    private int selected;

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
        database = CraftRecipeDatabase.Load();
        orbitCamera = FindAnyObjectByType<ThirdPersonCamera>();
        playerController = FindAnyObjectByType<GravityPlayerController>();

        for (int i = 0; i < recipeButtons.Length; i++)
        {
            int index = i;
            recipeButtons[i].onClick.AddListener(() => { selected = index; Sfx.Play("ui_click"); Refresh(); });
        }
        craftButton.onClick.AddListener(Craft);

        if (panel != null) panel.SetActive(false);
    }

    private void OnDisable()
    {
        if (open) Close();
    }

    private void Update()
    {
        if (!open) return;
        if (Time.frameCount == openFrame) return;   // 열 때 누른 F가 같은 프레임에 바로 닫아 버리지 않게

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && (keyboard[Key.Escape].wasPressedThisFrame || keyboard[Key.F].wasPressedThisFrame || keyboard[Key.Tab].wasPressedThisFrame))
            Close();
    }

    public void Open()
    {
        if (open || database == null || database.recipes == null) return;

        open = true;
        IsOpen = true;
        Sfx.Play("ui_open");
        openFrame = Time.frameCount;
        selected = Mathf.Clamp(selected, 0, Mathf.Max(0, database.recipes.Length - 1));
        if (panel != null) panel.SetActive(true);
        if (messageText != null) messageText.text = "";

        // 열려 있는 동안은 카메라가 돌지 않고 캐릭터가 걷지 않게 멈춘다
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

        if (orbitCamera != null) orbitCamera.enabled = true;
        if (playerController != null) playerController.ChangeState(PlayerState.Normal);
    }

    // ===================== 화면 갱신 =====================

    private void Refresh()
    {
        InventoryManager inventory = InventoryManager.Instance;
        int count = database.recipes.Length;

        for (int i = 0; i < recipeButtons.Length; i++)
        {
            bool has = i < count;
            recipeButtons[i].gameObject.SetActive(has);
            if (!has) continue;

            CraftRecipeDatabase.Recipe r = database.recipes[i];
            bool can = CanCraft(r, inventory, out string why);
            // 이미 만든(가지고 있는) 열쇠는 노란 [보유], 이미 쓴(방을 연) 열쇠는 회색 [사용 완료]로 표시한다
            string tag = "";
            int state = KeyState(r, inventory);
            if (state == 1) tag = "  " + Gold + "[보유]</color>";
            else if (state == 2) tag = "  " + Gray + "[사용 완료]</color>";
            recipeLabels[i].text = (can ? Good + "● </color>" : "") + ItemName(r.resultItemId) + tag;
            recipeIcons[i].sprite = HotbarUI.GetIcon(r.resultItemId);
            recipeIcons[i].enabled = recipeIcons[i].sprite != null;

            // 고른 칸은 밝게
            Image bg = recipeButtons[i].targetGraphic as Image;
            if (bg != null) bg.color = i == selected ? new Color(0.12f, 0.35f, 0.5f, 0.95f) : new Color(0.1f, 0.14f, 0.2f, 0.9f);
        }

        if (selected < 0 || selected >= count) return;
        CraftRecipeDatabase.Recipe sel = database.recipes[selected];
        var data = inventory != null && inventory.Database != null ? inventory.Database.Get(sel.resultItemId) : null;

        detailIcon.sprite = HotbarUI.GetIcon(sel.resultItemId);
        detailIcon.enabled = detailIcon.sprite != null;
        int selState = KeyState(sel, inventory);
        detailName.text = ItemName(sel.resultItemId) + (sel.resultAmount > 1 ? "  x" + sel.resultAmount : "")
            + (selState == 1 ? "  " + Gold + "[보유 중]</color>" : selState == 2 ? "  " + Gray + "[사용 완료]</color>" : "");
        detailDesc.text = data != null ? data.description : "";

        var sb = new StringBuilder("필요한 재료\n");
        foreach (CraftRecipeDatabase.Ingredient ing in sel.ingredients)
        {
            int have = inventory != null ? inventory.GetCount(ing.itemId) : 0;
            string color = have >= ing.count ? Good : Bad;
            sb.Append(color).Append(ItemName(ing.itemId)).Append("  ").Append(have).Append(" / ").Append(ing.count).Append("</color>\n");
        }
        ingredientText.text = sb.ToString();

        bool ok = CanCraft(sel, inventory, out string reason);
        craftButton.interactable = ok;
        if (!ok && messageText != null && string.IsNullOrEmpty(messageText.text)) messageText.text = reason;
    }

    // 열쇠 상태: 0 = 열쇠가 아니거나 아직 안 만듦, 1 = 만들어서 가지고 있음, 2 = 이미 문을 열어서 필요 없음
    private int KeyState(CraftRecipeDatabase.Recipe r, InventoryManager inventory)
    {
        if (!r.resultItemId.StartsWith("KEY_")) return 0;
        foreach (Door door in FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (door.Room == null || door.Room.keyItemId != r.resultItemId) continue;
            if (door.IsOpen || FragmentCollection.Has(door.Room)) return 2;
        }
        return inventory != null && inventory.GetCount(r.resultItemId) > 0 ? 1 : 0;
    }

    private string ItemName(string id)
    {
        string n = HotbarUI.GetDisplayName(id);
        return string.IsNullOrEmpty(n) ? id : n;
    }

    // ===================== 제작 =====================

    private bool CanCraft(CraftRecipeDatabase.Recipe r, InventoryManager inventory, out string reason)
    {
        reason = "";
        if (inventory == null) { reason = "가방을 찾지 못했어요"; return false; }

        // 열쇠: 이미 연 방, 이미 가진 열쇠는 만들지 않는다
        foreach (Door door in FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (door.Room == null || door.Room.keyItemId != r.resultItemId) continue;
            if (door.IsOpen || FragmentCollection.Has(door.Room)) { reason = "이미 연 방이에요"; return false; }
            if (inventory.GetCount(r.resultItemId) > 0) { reason = "이미 만든 열쇠예요. 핫바에서 골라 손에 들고 문을 여세요"; return false; }
        }

        foreach (CraftRecipeDatabase.Ingredient ing in r.ingredients)
            if (!inventory.Has(ing.itemId, ing.count)) { reason = "재료가 모자라요"; return false; }

        return true;
    }

    private void Craft()
    {
        InventoryManager inventory = InventoryManager.Instance;
        CraftRecipeDatabase.Recipe r = database.recipes[selected];
        if (!CanCraft(r, inventory, out string reason))
        {
            Sfx.Play("door_deny");
            if (messageText != null) messageText.text = reason;
            return;
        }

        foreach (CraftRecipeDatabase.Ingredient ing in r.ingredients) inventory.RemoveItem(ing.itemId, ing.count);
        inventory.AddItem(r.resultItemId, r.resultAmount);

        Sfx.Play("craft_done");
        if (messageText != null) messageText.text = Good + ItemName(r.resultItemId) + "을(를) 만들었어요</color>";
        Refresh();
    }
}

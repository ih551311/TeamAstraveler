using UnityEngine;
using UnityEngine.InputSystem;
using GameFramework.Gameplay;

/// <summary>
/// 핫바에서 고른 소비 아이템을 마우스 오른쪽 버튼으로 쓴다.
/// 산소통은 산소를, 회복 키트는 체력을 채운다. 이미 가득이면 쓰지 않고 알려 준다.
/// 플레이어 오브젝트에 붙인다. 숫자는 Inspector에서 바꾼다.
/// </summary>
public class ConsumableUser : MonoBehaviour
{
    [Header("산소통")]
    [SerializeField] private string oxygenItemId = "CON_OXYGEN";
    [SerializeField] private float oxygenAmount = 40f;

    [Header("회복 키트")]
    [SerializeField] private string medkitItemId = "CON_MEDKIT";
    [SerializeField] private float healAmount = 30f;

    [SerializeField] private float cooldown = 0.6f;

    private Hotbar hotbar;
    private float nextUse;

    private void Start()
    {
        hotbar = GetComponent<Hotbar>();
    }

    private void Update()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || hotbar == null || !mouse.rightButton.wasPressedThisFrame) return;
        TryUseSelected();
    }

    /// <summary>핫바에서 고른 칸의 소비 아이템을 쓴다 (마우스 오른쪽 버튼이 부른다)</summary>
    public void TryUseSelected()
    {
        if (hotbar == null) hotbar = GetComponent<Hotbar>();
        if (hotbar == null) return;
        if (Time.time < nextUse) return;
        if (MonitorMenu.IsOpen || InventoryScreen.IsOpen || CraftingScreen.IsOpen || CrateScreen.IsOpen || PauseMenu.IsPaused || TutorialGuide.IsOpen || LoadingScreen.IsLoading) return;
        if (BattlePlayer.Instance != null && BattlePlayer.Instance.IsDead) return;

        string id = hotbar.GetSlotItemId(hotbar.SelectedIndex);
        if (string.IsNullOrEmpty(id)) return;

        PlayerStatus status = PlayerStatus.Instance;
        InventoryManager inventory = InventoryManager.Instance;
        if (status == null || inventory == null) return;

        if (id == oxygenItemId)
        {
            if (status.CurrentOxygen >= status.MaxOxygen - 0.5f) { Say("산소가 이미 가득해요"); return; }
            if (!inventory.RemoveItem(id, 1)) return;
            status.ModifyOxygen(oxygenAmount);
            Used("산소 +" + Mathf.RoundToInt(oxygenAmount));
        }
        else if (id == medkitItemId)
        {
            if (status.CurrentHealth >= status.MaxHealth - 0.5f) { Say("체력이 이미 가득해요"); return; }
            if (!inventory.RemoveItem(id, 1)) return;
            status.ModifyHealth(healAmount);
            Used("체력 +" + Mathf.RoundToInt(healAmount));
        }
    }

    private void Used(string message)
    {
        nextUse = Time.time + cooldown;
        Sfx.Play("use_item");
        BattleManager.Notice(message, 1.4f);
    }

    private void Say(string message)
    {
        nextUse = Time.time + cooldown;
        BattleManager.Notice(message, 1.4f);
    }
}

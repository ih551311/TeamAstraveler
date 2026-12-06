#if DEMO_BUILD
using UnityEngine;
using GameFramework.Gameplay;

/// <summary>
/// 시연용 빌드(DEMO_BUILD)에서만 들어가는 코드. 에디터와 보통 빌드에는 없다.
/// 게임을 켤 때마다 처음부터 시작하고, 모든 아이템을 10개씩 넣어 준다.
/// 저장 파일도 따로 쓴다(SaveManager의 demo_save_0.dat). 그래서 원래 저장은 건드리지 않는다.
/// </summary>
public static class DemoStart
{
    private const int Amount = 10;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        ProgressSaver.NewGame();   // 저장을 지우고 처음 상태로 만든 뒤 GiveItems를 부른다
    }

    /// <summary>열쇠를 뺀 모든 아이템을 10개씩 넣는다 (무기는 가방이 아니라 핫바에 늘 있어서 뺀다)</summary>
    public static void GiveItems()
    {
        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null || inventory.Database == null) return;

        int kinds = 0;
        foreach (var item in inventory.Database.items)
        {
            if (item == null || string.IsNullOrEmpty(item.id) || Hotbar.IsWeaponId(item.id)) continue;
            if (item.id.StartsWith("KEY_")) continue;   // 열쇠는 주지 않는다 (직접 만들어야 한다)
            inventory.AddItem(item.id, Amount);
            kinds++;
        }
        Debug.Log($"[Demo] 아이템 {kinds}종을 {Amount}개씩 넣었어요.");
    }
}
#endif

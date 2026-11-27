using UnityEngine;
using GameFramework.Gameplay;

/// <summary>
/// 임시: 게임을 켜고 처음 모니터 방에 들어왔을 때 재료를 한 번만 준다(시험용).
/// 인벤토리는 씬을 옮겨도 남아서, 같은 게임 안에서는 다시 주지 않는다.
/// 시험이 끝나면 씬의 TempStarterMaterials 오브젝트를 지우면 된다.
/// </summary>
public class TempStarterMaterials : MonoBehaviour
{
    [SerializeField] private string[] itemIds =
    {
        "MAT_001", "MAT_002", "MAT_003", "MAT_004", "MAT_005",
        "MAT_006", "MAT_007", "MAT_008", "MAT_009", "MAT_010",
    };
    [SerializeField] private int amountEach = 5;

    private static bool given;

    private void Start()
    {
        if (given) return;
        if (InventoryManager.Instance == null) return;

        given = true;
        foreach (string id in itemIds) InventoryManager.Instance.AddItem(id, amountEach);
        Debug.Log("[임시] 시작 재료 지급: 10종 x " + amountEach);
    }
}

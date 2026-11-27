using UnityEngine;
using GameFramework.Gameplay;

/// <summary>
/// 임시: 새 게임을 시작하고 처음 모니터 방에 들어왔을 때 재료를 한 번만 준다(시험용).
/// 줬는지는 저장 파일에 기억해서, 이어하기를 해도 다시 주지 않는다.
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

    private void Start()
    {
        if (InventoryManager.Instance == null || !ProgressSaver.HasInstance) return;
        if (ProgressSaver.Instance.StarterGiven) return;

        ProgressSaver.Instance.StarterGiven = true;
        foreach (string id in itemIds) InventoryManager.Instance.AddItem(id, amountEach);
        Debug.Log("[임시] 시작 재료 지급: 10종 x " + amountEach);
    }
}

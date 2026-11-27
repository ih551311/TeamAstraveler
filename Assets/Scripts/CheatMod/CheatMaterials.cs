using UnityEngine;
using GameFramework.Gameplay;

/// <summary>
/// 시험용 치트: 우주 재료(운석, 얼음, 고철, 유기물)를 한꺼번에 얻는다.
/// 치트 패널(F1)의 버튼 OnClick에서 GiveMaterials를 부른다.
/// </summary>
public class CheatMaterials : MonoBehaviour
{
    [SerializeField] private string[] itemIds = { "MAT_001", "MAT_002", "MAT_003", "MAT_004" };
    [SerializeField] private int amountEach = 5;

    public void GiveMaterials()
    {
        if (InventoryManager.Instance == null) return;

        foreach (string id in itemIds) InventoryManager.Instance.AddItem(id, amountEach);
        Debug.Log("[Cheat] 재료 4종 +" + amountEach + "씩");
    }
}

using System;
using UnityEngine;

/// <summary>
/// 제작대에서 만들 수 있는 것의 목록(레시피). 결과 아이템과 필요한 재료를 적어 둔다.
/// 재료와 결과는 ItemDatabase에 등록된 아이템 id여야 한다. 수정은 Resources/CraftRecipes 에셋에서 한다.
/// </summary>
[CreateAssetMenu(menuName = "Crafting/Recipe Database", fileName = "CraftRecipes")]
public class CraftRecipeDatabase : ScriptableObject
{
    [Serializable]
    public class Ingredient
    {
        [Tooltip("ItemData의 id (예: MAT_001)")]
        public string itemId;
        [Min(1)] public int count = 1;
    }

    [Serializable]
    public class Recipe
    {
        [Tooltip("만들어지는 아이템의 id")]
        public string resultItemId;
        [Min(1)] public int resultAmount = 1;
        public Ingredient[] ingredients;
    }

    public Recipe[] recipes;

    public static CraftRecipeDatabase Load()
    {
        return Resources.Load<CraftRecipeDatabase>("CraftRecipes");
    }
}

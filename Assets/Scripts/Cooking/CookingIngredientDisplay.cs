using System.Collections.Generic;
using UnityEngine;

public sealed class CookingIngredientDisplay : MonoBehaviour
{
    private void Awake()
    {
        DishRecipe recipe = DishCatalog.Selected;
        var requiredIngredients = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
        foreach (string ingredient in recipe.ingredients.Split(','))
            requiredIngredients.Add(ingredient.Trim());

        Transform panel = transform.Find("IngredientPanel");
        if (panel == null) return;

        var visibleIngredients = new List<RectTransform>();
        foreach (Transform child in panel)
        {
            bool isRequired = requiredIngredients.Contains(child.name);
            child.gameObject.SetActive(isRequired);
            if (isRequired)
            {
                RectTransform rect = child as RectTransform;
                if (rect != null) visibleIngredients.Add(rect);
            }
        }

        float spacing = 42f;
        for (int i = 0; i < visibleIngredients.Count; i++)
            visibleIngredients[i].anchoredPosition = new Vector2(-18f, (visibleIngredients.Count - 1) * spacing * 0.5f - i * spacing);
    }
}

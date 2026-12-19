// ============================================================
// 必要な食材の表示（CookingIngredientDisplay）
// 選んだ料理に必要な食材だけをパネルに表示し、足りない食材はアイコンを新しく作る。
// ※元のコードは一切変更せず、日本語コメントだけを追加した版。
// ============================================================

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class CookingIngredientDisplay : MonoBehaviour
{
    // 選んだ料理に必要な食材だけを表示し、並び位置をそろえる
    private void Awake()
    {
        DishRecipe recipe = DishCatalog.Selected;
        var requiredIngredients = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
        foreach (string ingredient in recipe.ingredients.Split(','))
            requiredIngredients.Add(ingredient.Trim());

        Transform panel = transform.Find("IngredientPanel");
        if (panel == null) return;

        Image panelImage = panel.GetComponent<Image>();
        if (panelImage != null)
        {
            Color panelColor = panelImage.color;
            panelColor.a = 0.35f;
            panelImage.color = panelColor;
        }

        var visibleIngredients = new List<RectTransform>();
        Transform cookingArea = transform.Find("CookingArea");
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

        foreach (string ingredient in requiredIngredients)
        {
            if (string.IsNullOrWhiteSpace(ingredient) || panel.Find(ingredient) != null) continue;
            RectTransform item = CreateIngredientIcon(panel, ingredient);
            item.GetComponent<IngredientDrag>().cookingArea = cookingArea as RectTransform;
            item.gameObject.SetActive(true);
            visibleIngredients.Add(item);
        }

        float spacing = 42f;
        for (int i = 0; i < visibleIngredients.Count; i++)
            visibleIngredients[i].anchoredPosition = new Vector2(-18f, (visibleIngredients.Count - 1) * spacing * 0.5f - i * spacing);
    }

    // パネルに無い食材のアイコン（色付き四角＋名前ラベル）を新しく作る
    private static RectTransform CreateIngredientIcon(Transform parent, string ingredient)
    {
        var item = new GameObject(ingredient, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        item.SetActive(false);
        item.transform.SetParent(parent, false);
        item.AddComponent<IngredientDrag>();
        var rect = item.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(28f, 28f);

        Image image = item.GetComponent<Image>();
        image.color = ingredient == "Egg" ? new Color32(255, 227, 140, 255) : new Color32(232, 198, 145, 255);
        image.raycastTarget = true;

        var labelObject = new GameObject("IngredientLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(item.transform, false);
        TMP_Text label = labelObject.GetComponent<TMP_Text>();
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = new Vector2(1f, 0f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.pivot = new Vector2(0f, 0.5f);
        labelRect.anchoredPosition = new Vector2(5f, 0f);
        labelRect.sizeDelta = new Vector2(56f, 28f);
        label.text = ingredient;
        label.font = TMP_Settings.defaultFontAsset;
        label.fontSize = 10f;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        return rect;
    }
}

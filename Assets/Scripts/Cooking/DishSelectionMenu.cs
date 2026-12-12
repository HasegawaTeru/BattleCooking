using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Builds the recipe rows and category filters from the Excel-exported catalog.</summary>
public sealed class DishSelectionMenu : MonoBehaviour
{
    [SerializeField] private Button[] dishButtons;
    [SerializeField] private Button cookButton;
    [SerializeField] private TMP_Text detailsTitle;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text ingredientsText;
    [SerializeField] private TMP_Text stepsText;
    [SerializeField] private Image dishSwatch;

    private readonly List<Button> categoryButtons = new List<Button>();
    private DishCategory? activeCategory;

    private void Awake()
    {
        if (DishCatalog.Recipes.Length == 0) return;
        if (detailsTitle == null) detailsTitle = FindText("DishDetailsPanel/DishTitle");
        if (descriptionText == null) descriptionText = FindText("DishDetailsPanel/Description");
        if (ingredientsText == null) ingredientsText = FindText("DishDetailsPanel/Ingredients");
        if (stepsText == null) stepsText = FindText("DishDetailsPanel/Steps");
        if (dishSwatch == null)
        {
            Transform swatch = transform.Find("DishSelectionRoot/DishDetailsPanel/DishSwatch");
            if (swatch != null) dishSwatch = swatch.GetComponent<Image>();
        }
        if (cookButton == null)
        {
            Transform button = transform.Find("DishSelectionRoot/DishDetailsPanel/CookThisDishButton");
            if (button != null) cookButton = button.GetComponent<Button>();
        }

        dishButtons = EnsureDishButtons();
        BuildCategoryButtons();
        for (int i = 0; i < dishButtons.Length; i++)
        {
            int recipeIndex = i;
            Button button = dishButtons[i];
            if (button == null) continue;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => SelectDish(recipeIndex));
            SetRecipeLabel(button, DishCatalog.Recipes[i]);
        }
        if (cookButton != null)
        {
            cookButton.onClick.RemoveAllListeners();
            cookButton.onClick.AddListener(() => SceneManager.LoadScene("CookingScene"));
        }

        int selected = Mathf.Clamp(DishCatalog.SelectedIndex, 0, DishCatalog.Recipes.Length - 1);
        SelectDish(selected);
        ApplyCategory(null);
    }

    private Button[] EnsureDishButtons()
    {
        Transform list = transform.Find("DishSelectionRoot/DishListPanel");
        if (list == null) return new Button[DishCatalog.Recipes.Length];

        var existing = new List<Button>();
        for (int i = 0; i < list.childCount; i++)
        {
            Transform child = list.GetChild(i);
            Button button = child.GetComponent<Button>();
            if (button != null && child.name != "DishCategoryTabs") existing.Add(button);
        }
        if (existing.Count == 0) return new Button[DishCatalog.Recipes.Length];

        Button template = existing[0];
        while (existing.Count < DishCatalog.Recipes.Length)
        {
            Button clone = Instantiate(template, list, false);
            clone.gameObject.name = "RecipeButton_" + existing.Count;
            existing.Add(clone);
        }

        var buttons = new Button[DishCatalog.Recipes.Length];
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i] = existing[i];
            buttons[i].gameObject.name = "RecipeButton_" + i;
            RectTransform rect = buttons[i].GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.055f, 0.645f - i * 0.12f);
            rect.anchorMax = new Vector2(0.945f, 0.735f - i * 0.12f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
        for (int i = buttons.Length; i < existing.Count; i++) existing[i].gameObject.SetActive(false);
        return buttons;
    }

    private void BuildCategoryButtons()
    {
        Transform list = transform.Find("DishSelectionRoot/DishListPanel");
        if (list == null) return;
        Transform tabs = list.Find("DishCategoryTabs");
        if (tabs == null)
        {
            var root = new GameObject("DishCategoryTabs", typeof(RectTransform));
            root.transform.SetParent(list, false);
            tabs = root.transform;
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.04f, 0.77f);
            rootRect.anchorMax = new Vector2(0.96f, 0.86f);
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;
        }

        string[] labels = { "すべて", "攻撃系", "回復系", "その他" };
        DishCategory?[] categories = { null, DishCategory.Attack, DishCategory.Recovery, DishCategory.Other };
        while (tabs.childCount < labels.Length)
        {
            int index = tabs.childCount;
            Button button = CreateCategoryButton(tabs, labels[index], index);
            categoryButtons.Add(button);
        }
        categoryButtons.Clear();
        for (int i = 0; i < labels.Length; i++)
        {
            Button button = tabs.GetChild(i).GetComponent<Button>();
            if (button == null) continue;
            int tabIndex = i;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => ApplyCategory(categories[tabIndex]));
            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            if (label != null) label.text = labels[i];
            categoryButtons.Add(button);
        }
    }

    private Button CreateCategoryButton(Transform parent, string label, int index)
    {
        var go = new GameObject("Category_" + index, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        float width = 1f / 4f;
        rect.anchorMin = new Vector2(index * width, 0f);
        rect.anchorMax = new Vector2((index + 1) * width, 1f);
        rect.offsetMin = new Vector2(2f, 0f);
        rect.offsetMax = new Vector2(-2f, 0f);
        Image image = go.GetComponent<Image>();
        image.color = new Color32(63, 76, 81, 255);
        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;
        var textObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(go.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        TMP_Text text = textObject.GetComponent<TMP_Text>();
        text.text = label;
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = 13f;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return button;
    }

    private void SetRecipeLabel(Button button, DishRecipe recipe)
    {
        TMP_Text label = button.transform.Find("Label")?.GetComponent<TMP_Text>();
        if (label != null) label.text = recipe.name;
        TMP_Text ingredients = button.transform.Find("RowIngredients")?.GetComponent<TMP_Text>();
        if (ingredients != null) ingredients.text = "• " + recipe.ingredients;
    }

    private TMP_Text FindText(string path)
    {
        Transform child = transform.Find("DishSelectionRoot/" + path);
        return child != null ? child.GetComponent<TMP_Text>() : null;
    }

    private void ApplyCategory(DishCategory? category)
    {
        DishCategory? previousCategory = activeCategory;
        activeCategory = category;
        int firstVisible = -1;
        for (int i = 0; i < DishCatalog.Recipes.Length; i++)
        {
            bool visible = !category.HasValue || DishCatalog.Recipes[i].category == category.Value;
            if (dishButtons[i] != null) dishButtons[i].gameObject.SetActive(visible);
            if (visible && firstVisible < 0) firstVisible = i;
        }
        for (int i = 0; i < categoryButtons.Count; i++)
        {
            Image image = categoryButtons[i].targetGraphic as Image;
            if (image != null) image.color = i == CategoryIndex(category)
                ? new Color32(59, 106, 130, 255)
                : new Color32(63, 76, 81, 255);
        }

        if (firstVisible >= 0 && previousCategory != category)
            SelectDish(firstVisible);
        else
            RefreshSelectedHighlight();
    }

    private static int CategoryIndex(DishCategory? category)
    {
        return !category.HasValue ? 0 : category.Value == DishCategory.Attack ? 1 :
            category.Value == DishCategory.Recovery ? 2 : 3;
    }

    private void SelectDish(int index)
    {
        DishCatalog.SelectedIndex = index;
        DishRecipe recipe = DishCatalog.Selected;
        if (detailsTitle != null) detailsTitle.text = recipe.name + "  " + new string('*', recipe.rarity);
        if (descriptionText != null) descriptionText.text = recipe.description + "\n" + recipe.effect;
        if (ingredientsText != null) ingredientsText.text = recipe.ingredients;
        if (dishSwatch != null) dishSwatch.color = ParseColor(recipe.accentHex);
        if (stepsText != null) stepsText.text = BuildRoute(recipe);
        RefreshSelectedHighlight();
    }

    private void RefreshSelectedHighlight()
    {
        for (int i = 0; i < dishButtons.Length; i++)
        {
            Image image = dishButtons[i] != null ? dishButtons[i].targetGraphic as Image : null;
            if (image != null)
                image.color = i == DishCatalog.SelectedIndex
                    ? new Color32(67, 111, 132, 255)
                    : new Color32(55, 65, 70, 255);
        }
    }

    private static string BuildRoute(DishRecipe recipe)
    {
        var route = new System.Text.StringBuilder();
        route.Append("分類: ").AppendLine(recipe.category == DishCategory.Attack ? "攻撃系" :
            recipe.category == DishCategory.Recovery ? "回復系" : "その他");
        route.Append("道具: ").AppendLine(recipe.tools);
        for (int i = 0; i < recipe.steps.Length; i++)
        {
            DishStep step = recipe.steps[i];
            string action = step.input == DishInputKind.Cut ? "クリック連打" :
                step.input == DishInputKind.FryTiming ? "タイミングクリック" :
                step.input == DishInputKind.MixWheel ? "マウスホイール" :
                step.input == DishInputKind.BoilKeys ? "キー順入力" :
                step.input == DishInputKind.RollAlternating ? "左右クリック交互" : "長押し";
            route.Append(step.label).Append(" - ").Append(action);
            if (step.input == DishInputKind.Cut || step.input == DishInputKind.MixWheel || step.input == DishInputKind.RollAlternating)
                route.Append(" x").Append(step.mashCount);
            if (i < recipe.steps.Length - 1) route.AppendLine();
        }
        return route.ToString();
    }

    private static Color ParseColor(string html)
    {
        Color color;
        return ColorUtility.TryParseHtmlString(html, out color) ? color : Color.white;
    }
}

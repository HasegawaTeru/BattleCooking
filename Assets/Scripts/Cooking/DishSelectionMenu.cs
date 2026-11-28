using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Connects the scene-authored dish selection UI to the recipe data.</summary>
public sealed class DishSelectionMenu : MonoBehaviour
{
    [SerializeField] private Button[] dishButtons;
    [SerializeField] private Button cookButton;
    [SerializeField] private TMP_Text detailsTitle;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text ingredientsText;
    [SerializeField] private TMP_Text stepsText;
    [SerializeField] private Image dishSwatch;

    private readonly List<Image> rowBackgrounds = new List<Image>();

    private void Awake()
    {
        if (dishButtons == null || dishButtons.Length != DishCatalog.Recipes.Length)
            dishButtons = FindDishButtons();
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

        if (dishButtons != null)
        {
            for (int i = 0; i < dishButtons.Length; i++)
            {
                int index = i;
                if (dishButtons[i] == null) continue;
                rowBackgrounds.Add(dishButtons[i].targetGraphic as Image);
                dishButtons[i].onClick.AddListener(() => SelectDish(index));
            }
        }
        if (cookButton != null) cookButton.onClick.AddListener(() => SceneManager.LoadScene("CookingScene"));
        SelectDish(Mathf.Clamp(DishCatalog.SelectedIndex, 0, DishCatalog.Recipes.Length - 1));
    }

    private Button[] FindDishButtons()
    {
        var buttons = new Button[DishCatalog.Recipes.Length];
        for (int i = 0; i < buttons.Length; i++)
        {
            string objectName = DishCatalog.Recipes[i].name.Replace(" ", "") + "Button";
            Transform button = transform.Find("DishSelectionRoot/DishListPanel/" + objectName);
            if (button != null) buttons[i] = button.GetComponent<Button>();
        }
        return buttons;
    }

    private TMP_Text FindText(string path)
    {
        Transform child = transform.Find("DishSelectionRoot/" + path);
        return child != null ? child.GetComponent<TMP_Text>() : null;
    }

    private void SelectDish(int index)
    {
        DishCatalog.SelectedIndex = index;
        DishRecipe recipe = DishCatalog.Selected;
        for (int i = 0; i < rowBackgrounds.Count; i++)
        {
            if (rowBackgrounds[i] != null)
                rowBackgrounds[i].color = i == index
                    ? new Color32(67, 111, 132, 255)
                    : new Color32(55, 65, 70, 255);
        }

        if (detailsTitle != null)
            detailsTitle.text = recipe.name + "  " + new string('*', recipe.rarity);
        if (descriptionText != null)
            descriptionText.text = recipe.description + "\n" + recipe.effect;
        if (ingredientsText != null) ingredientsText.text = recipe.ingredients;
        if (dishSwatch != null) dishSwatch.color = ParseColor(recipe.accentHex);
        if (stepsText != null) stepsText.text = BuildRoute(recipe);
    }

    private static string BuildRoute(DishRecipe recipe)
    {
        var route = new System.Text.StringBuilder();
        route.Append("Tools: ").AppendLine(recipe.tools);
        for (int i = 0; i < recipe.steps.Length; i++)
        {
            DishStep step = recipe.steps[i];
            string action = step.input == DishInputKind.Mash ? "Mash" :
                step.input == DishInputKind.Hold ? "Hold" : "Timing";
            if (i > 0) route.Append("   >   ");
            route.Append(step.label).Append(" - ").Append(action);
            if (step.input == DishInputKind.Mash) route.Append(" x").Append(step.mashCount);
            if (i == 1 || i == recipe.steps.Length - 1) route.AppendLine();
        }
        return route.ToString();
    }

    private static Color ParseColor(string html)
    {
        Color color;
        return ColorUtility.TryParseHtmlString(html, out color) ? color : Color.white;
    }
}

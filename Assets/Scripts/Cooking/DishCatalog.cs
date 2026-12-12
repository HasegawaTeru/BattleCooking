using System;
using System.Collections.Generic;
using UnityEngine;

public enum DishInputKind
{
    Cut,
    FryTiming,
    MixWheel,
    BoilKeys,
    RollAlternating,
    Hold,
}

public enum DishCategory
{
    Attack,
    Recovery,
    Other,
}

[Serializable]
public sealed class DishStep
{
    public readonly string label;
    public readonly DishInputKind input;
    public readonly int mashCount;

    public DishStep(string label, DishInputKind input, int mashCount = 5)
    {
        this.label = label;
        this.input = input;
        this.mashCount = mashCount;
    }
}

[Serializable]
public sealed class DishRecipe
{
    public readonly string name;
    public readonly string description;
    public readonly string ingredients;
    public readonly int rarity;
    public readonly string tools;
    public readonly string effect;
    public readonly string accentHex;
    public readonly DishCategory category;
    public readonly DishStep[] steps;

    public DishRecipe(string name, string description, string ingredients, int rarity, string tools, string effect,
        string accentHex, DishCategory category, params DishStep[] steps)
    {
        this.name = name;
        this.description = description;
        this.ingredients = ingredients;
        this.rarity = rarity;
        this.tools = tools;
        this.effect = effect;
        this.accentHex = accentHex;
        this.category = category;
        this.steps = steps;
    }
}

/// <summary>Loads recipes exported from the team's Excel recipe workbook.</summary>
public static class DishCatalog
{
    [Serializable]
    private sealed class RecipeFile
    {
        public RecipeData[] recipes = Array.Empty<RecipeData>();
    }

    [Serializable]
    private sealed class RecipeData
    {
        public string name = "";
        public string description = "";
        public string ingredients = "";
        public int rarity = 1;
        public string tools = "";
        public string effect = "";
        public string accentHex = "#D9835B";
        public string category = "Other";
        public StepData[] steps = Array.Empty<StepData>();
    }

    [Serializable]
    private sealed class StepData
    {
        public string label = "";
        public string input = "Cut";
        public int mashCount = 1;
    }

    public static int SelectedIndex { get; set; }

    private static DishRecipe[] recipesCache;

    // recipes.json を作り直したあとに古い料理が残らないよう、
    // 再生のたびにキャッシュを捨てて読み直す。
    public static DishRecipe[] Recipes
    {
        get { return recipesCache ?? (recipesCache = LoadRecipes()); }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache()
    {
        recipesCache = null;
        SelectedIndex = 0;
    }

    public static DishRecipe Selected
    {
        get { return Recipes[Math.Max(0, Math.Min(SelectedIndex, Recipes.Length - 1))]; }
    }

    private static DishRecipe[] LoadRecipes()
    {
        TextAsset data = Resources.Load<TextAsset>("Cooking/recipes");
        if (data == null)
        {
            Debug.LogError("Cooking/recipes.json is missing. Export the recipes from the Excel workbook.");
            return Array.Empty<DishRecipe>();
        }

        RecipeFile file;
        try
        {
            file = JsonUtility.FromJson<RecipeFile>(data.text);
        }
        catch (Exception exception)
        {
            Debug.LogError("Could not parse Cooking/recipes.json: " + exception.Message);
            return Array.Empty<DishRecipe>();
        }

        if (file == null || file.recipes == null || file.recipes.Length == 0)
        {
            Debug.LogError("Cooking/recipes.json contains no recipes.");
            return Array.Empty<DishRecipe>();
        }

        var recipes = new List<DishRecipe>();
        foreach (RecipeData recipe in file.recipes)
        {
            if (recipe == null || string.IsNullOrWhiteSpace(recipe.name)) continue;
            DishCategory category;
            if (!Enum.TryParse(recipe.category, true, out category)) category = DishCategory.Other;

            var steps = new List<DishStep>();
            if (recipe.steps != null)
            {
                foreach (StepData step in recipe.steps)
                {
                    if (step == null) continue;
                    DishInputKind input;
                    if (!Enum.TryParse(step.input, true, out input)) input = DishInputKind.Cut;
                    steps.Add(new DishStep(step.label ?? "", input, Math.Max(1, step.mashCount)));
                }
            }
            if (steps.Count == 0) continue;
            recipes.Add(new DishRecipe(recipe.name, recipe.description ?? "", recipe.ingredients ?? "", recipe.rarity,
                recipe.tools ?? "", recipe.effect ?? "", recipe.accentHex ?? "#D9835B", category, steps.ToArray()));
        }
        return recipes.ToArray();
    }
}

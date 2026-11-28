using System;

public enum DishInputKind
{
    Mash,
    Hold,
    Timing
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
    public readonly DishStep[] steps;

    public DishRecipe(string name, string description, string ingredients, int rarity, string tools, string effect,
        string accentHex, params DishStep[] steps)
    {
        this.name = name;
        this.description = description;
        this.ingredients = ingredients;
        this.rarity = rarity;
        this.tools = tools;
        this.effect = effect;
        this.accentHex = accentHex;
        this.steps = steps;
    }
}

/// <summary>Dish choices shared by the selection menu and cooking minigame.</summary>
public static class DishCatalog
{
    public static int SelectedIndex { get; set; }

    public static readonly DishRecipe[] Recipes =
    {
        new DishRecipe("Beef Steak", "A hearty steak seared until golden and rested until tender.",
            "Beef", 1, "Frying Pan", "High recovery, attack power up", "#D9835B",
            new DishStep("Season the steak", DishInputKind.Mash, 3),
            new DishStep("Sear the steak", DishInputKind.Timing),
            new DishStep("Flip the steak", DishInputKind.Timing),
            new DishStep("Rest the steak", DishInputKind.Hold)),
        new DishRecipe("Carrot Rapee", "A light, refreshing grated carrot salad.",
            "Carrot", 1, "Knife", "Low recovery, jump power up", "#E58C45",
            new DishStep("Shred the carrots", DishInputKind.Mash, 6),
            new DishStep("Salt and drain the carrots", DishInputKind.Hold),
            new DishStep("Mix in the dressing", DishInputKind.Mash, 4))
    };

    public static DishRecipe Selected
    {
        get { return Recipes[Math.Max(0, Math.Min(SelectedIndex, Recipes.Length - 1))]; }
    }
}

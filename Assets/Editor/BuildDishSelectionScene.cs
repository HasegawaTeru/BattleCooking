using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class BuildDishSelectionScene
{
    private const string ScenePath = "Assets/Scenes/Cooking/SelecScene.unity";
    private const string CookingScenePath = "Assets/Scenes/Cooking/CookingScene.unity";

    [MenuItem("Tools/Battle Cooking/Rebuild Dish Selection UI")]
    public static void Rebuild()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (scene.isDirty)
            {
                Debug.LogError("Save the current scene before rebuilding the dish selection UI.");
                return;
            }
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        GameObject canvasObject = GameObject.Find("Canvas");
        if (canvasObject == null)
        {
            Debug.LogError("SelecScene needs a Canvas before rebuilding its selection UI.");
            return;
        }

        Transform root = canvasObject.transform.Find("DishSelectionRoot");
        if (root != null) Object.DestroyImmediate(root.gameObject);
        Build();
    }

    [MenuItem("Tools/Battle Cooking/Build Dish Selection UI In Scene")]
    public static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            Debug.LogError("Open SelecScene before building its dish selection UI.");
            return;
        }

        GameObject canvasObject = GameObject.Find("Canvas");
        Canvas canvas = canvasObject != null ? canvasObject.GetComponent<Canvas>() : null;
        if (canvas == null)
        {
            Debug.LogError("SelecScene needs a Canvas before building the selection UI.");
            return;
        }
        if (canvas.transform.Find("DishSelectionRoot") != null)
        {
            Debug.Log("Dish selection UI is already present in SelecScene.");
            return;
        }

        foreach (Transform child in canvas.transform)
            child.gameObject.SetActive(false);

        var root = MakePanel(canvas.transform, "DishSelectionRoot", Vector2.zero, Vector2.one,
            new Color32(20, 27, 34, 255));
        MakePanel(root.transform, "Header", new Vector2(0.035f, 0.925f), new Vector2(0.965f, 0.99f),
            new Color32(20, 27, 34, 0));
        MakeText(root.transform, "Title", "COOKING", 30, new Color32(246, 231, 202, 255),
            TextAlignmentOptions.MidlineLeft, new Vector2(0.045f, 0.925f), new Vector2(0.42f, 0.99f));
        MakeText(root.transform, "Subtitle", "Choose a dish to prepare", 16, new Color32(176, 190, 199, 255),
            TextAlignmentOptions.MidlineRight, new Vector2(0.58f, 0.925f), new Vector2(0.955f, 0.99f));

        var listPanel = MakePanel(root.transform, "DishListPanel", new Vector2(0.035f, 0.07f), new Vector2(0.39f, 0.91f),
            new Color32(39, 48, 54, 255));
        MakeText(listPanel.transform, "ListHeading", "RECIPES", 15, new Color32(231, 190, 119, 255),
            TextAlignmentOptions.MidlineLeft, new Vector2(0.07f, 0.87f), new Vector2(0.93f, 0.96f));

        var dishButtons = new Button[DishCatalog.Recipes.Length];
        for (int i = 0; i < dishButtons.Length; i++)
        {
            float top = 0.84f - i * 0.135f;
            dishButtons[i] = MakeButton(listPanel.transform, DishCatalog.Recipes[i].name,
                new Vector2(0.055f, top - 0.105f), new Vector2(0.945f, top),
                new Color32(55, 65, 70, 255), 15);
            AddDishIngredients(dishButtons[i], DishCatalog.Recipes[i].ingredients);
        }

        var details = MakePanel(root.transform, "DishDetailsPanel", new Vector2(0.42f, 0.07f), new Vector2(0.965f, 0.91f),
            new Color32(54, 48, 42, 255));
        MakeText(details.transform, "DetailsEyebrow", "DISH DETAILS", 14,
            new Color32(231, 190, 119, 255), TextAlignmentOptions.MidlineLeft,
            new Vector2(0.07f, 0.88f), new Vector2(0.93f, 0.96f));
        MakePanel(details.transform, "DishSwatch", new Vector2(0.07f, 0.68f), new Vector2(0.26f, 0.85f),
            new Color32(217, 131, 91, 255));
        MakeText(details.transform, "DishMark", "01", 24, new Color32(255, 238, 191, 255),
            TextAlignmentOptions.Center, new Vector2(0.07f, 0.68f), new Vector2(0.26f, 0.85f));
        MakeText(details.transform, "DishTitle", "", 25, new Color32(250, 239, 218, 255),
            TextAlignmentOptions.MidlineLeft, new Vector2(0.31f, 0.75f), new Vector2(0.93f, 0.86f));
        MakeText(details.transform, "Description", "", 15, new Color32(213, 207, 195, 255),
            TextAlignmentOptions.TopLeft, new Vector2(0.31f, 0.62f), new Vector2(0.93f, 0.75f));
        MakePanel(details.transform, "Divider", new Vector2(0.07f, 0.59f), new Vector2(0.93f, 0.595f),
            new Color32(113, 96, 75, 255));
        MakeText(details.transform, "IngredientsHeading", "INGREDIENTS", 13,
            new Color32(231, 190, 119, 255), TextAlignmentOptions.MidlineLeft,
            new Vector2(0.07f, 0.49f), new Vector2(0.93f, 0.56f));
        MakeText(details.transform, "Ingredients", "", 16, new Color32(244, 238, 224, 255),
            TextAlignmentOptions.MidlineLeft, new Vector2(0.07f, 0.42f), new Vector2(0.93f, 0.49f));
        MakeText(details.transform, "StepsHeading", "MINIGAME ROUTE", 13,
            new Color32(231, 190, 119, 255), TextAlignmentOptions.MidlineLeft,
            new Vector2(0.07f, 0.32f), new Vector2(0.93f, 0.39f));
        MakeText(details.transform, "Steps", "", 15, new Color32(244, 238, 224, 255),
            TextAlignmentOptions.TopLeft, new Vector2(0.07f, 0.17f), new Vector2(0.93f, 0.32f));
        var cookButton = MakeButton(details.transform, "COOK THIS DISH",
            new Vector2(0.48f, 0.055f), new Vector2(0.93f, 0.145f), new Color32(57, 105, 139, 255), 17);
        MakeText(details.transform, "SelectedLabel", "SELECTED", 11,
            new Color32(175, 190, 195, 255), TextAlignmentOptions.MidlineLeft,
            new Vector2(0.07f, 0.075f), new Vector2(0.42f, 0.125f));

        var menu = canvas.GetComponent<DishSelectionMenu>();
        if (menu == null) menu = canvas.gameObject.AddComponent<DishSelectionMenu>();
        var serializedMenu = new SerializedObject(menu);
        SetObject(serializedMenu, "dishButtons", dishButtons);
        SetObject(serializedMenu, "cookButton", cookButton);
        SetObject(serializedMenu, "detailsTitle", FindText(details.transform, "DishTitle"));
        SetObject(serializedMenu, "descriptionText", FindText(details.transform, "Description"));
        SetObject(serializedMenu, "ingredientsText", FindText(details.transform, "Ingredients"));
        SetObject(serializedMenu, "stepsText", FindText(details.transform, "Steps"));
        SetObject(serializedMenu, "dishSwatch", details.transform.Find("DishSwatch").GetComponent<Image>());
        serializedMenu.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Dish selection UI was saved into SelecScene. Edit its Canvas hierarchy to change the layout.");
    }

    [MenuItem("Tools/Battle Cooking/Attach Cooking Controller To Scene")]
    public static void AttachCookingController()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != CookingScenePath)
        {
            if (scene.isDirty)
            {
                Debug.LogError("Save or discard the current scene changes before attaching the cooking controller.");
                return;
            }
            scene = EditorSceneManager.OpenScene(CookingScenePath, OpenSceneMode.Single);
        }

        GameObject canvasObject = GameObject.Find("Canvas");
        if (canvasObject == null)
        {
            Debug.LogError("CookingScene needs a Canvas before attaching the cooking controller.");
            return;
        }

        var controller = canvasObject.GetComponent<CookingGameController>();
        if (controller == null) controller = canvasObject.AddComponent<CookingGameController>();
        EditorUtility.SetDirty(canvasObject);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("CookingGameController was saved on the CookingScene Canvas.");
    }

    [MenuItem("Tools/Battle Cooking/Arrange Cooking Instructions")]
    public static void ArrangeCookingInstructions()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != CookingScenePath)
        {
            if (scene.isDirty)
            {
                Debug.LogError("Save or discard the current scene changes before arranging the cooking UI.");
                return;
            }
            scene = EditorSceneManager.OpenScene(CookingScenePath, OpenSceneMode.Single);
        }

        TMP_Text instruction = GameObject.Find("InstructionText")?.GetComponent<TMP_Text>();
        TMP_Text status = GameObject.Find("StatusText")?.GetComponent<TMP_Text>();
        if (instruction == null || status == null)
        {
            Debug.LogError("CookingScene needs InstructionText and StatusText objects.");
            return;
        }

        RectTransform instructionRect = instruction.rectTransform;
        instructionRect.anchoredPosition = new Vector2(0f, 194f);
        instructionRect.sizeDelta = new Vector2(520f, 76f);
        instruction.fontSize = 26f;

        RectTransform statusRect = status.rectTransform;
        statusRect.anchoredPosition = new Vector2(-5f, 112f);
        statusRect.sizeDelta = new Vector2(380f, 34f);
        status.fontSize = 24f;

        EditorUtility.SetDirty(instruction.gameObject);
        EditorUtility.SetDirty(status.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Cooking instructions and progress status were spaced apart in the scene.");
    }

    private static void SetObject(SerializedObject serialized, string name, Object value)
    {
        serialized.FindProperty(name).objectReferenceValue = value;
    }

    private static void SetObject(SerializedObject serialized, string name, Object[] values)
    {
        SerializedProperty array = serialized.FindProperty(name);
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    private static TMP_Text FindText(Transform parent, string name)
    {
        return parent.Find(name).GetComponent<TMP_Text>();
    }

    private static GameObject MakePanel(Transform parent, string name, Vector2 min, Vector2 max, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        go.GetComponent<Image>().color = color;
        return go;
    }

    private static TMP_Text MakeText(Transform parent, string name, string value, float size, Color color,
        TextAlignmentOptions alignment, Vector2 min, Vector2 max)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        var text = go.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    private static Button MakeButton(Transform parent, string label, Vector2 min, Vector2 max, Color color, float size)
    {
        var go = MakePanel(parent, label.Replace(" ", "") + "Button", min, max, color);
        var button = go.AddComponent<Button>();
        button.targetGraphic = go.GetComponent<Image>();
        button.transition = Selectable.Transition.ColorTint;
        button.colors = new ColorBlock
        {
            normalColor = color,
            highlightedColor = new Color(1f, 0.82f, 0.55f, 1f),
            pressedColor = new Color(0.82f, 0.68f, 0.49f, 1f),
            selectedColor = color,
            disabledColor = color,
            colorMultiplier = 1f,
            fadeDuration = 0.12f
        };
        MakeText(go.transform, "Label", label, size, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
        return button;
    }

    private static void AddDishIngredients(Button button, string ingredients)
    {
        Transform nameLabel = button.transform.Find("Label");
        if (nameLabel != null)
        {
            RectTransform nameRect = nameLabel.GetComponent<RectTransform>();
            nameRect.anchorMax = new Vector2(0.62f, 1f);
            nameRect.offsetMin = new Vector2(12f, 0f);
            nameRect.offsetMax = Vector2.zero;
            TMP_Text nameText = nameLabel.GetComponent<TMP_Text>();
            if (nameText != null) nameText.alignment = TextAlignmentOptions.MidlineLeft;
        }

        TMP_Text ingredientsText = MakeText(button.transform, "RowIngredients", "• " + ingredients, 12,
            new Color32(206, 211, 205, 255), TextAlignmentOptions.MidlineRight,
            new Vector2(0.62f, 0f), new Vector2(0.96f, 1f));
        ingredientsText.margin = new Vector4(0f, 0f, 10f, 0f);
    }
}

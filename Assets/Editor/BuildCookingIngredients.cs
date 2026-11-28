using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildCookingIngredients
{
    private const string ScenePath = "Assets/Scenes/Cooking/CookingScene.unity";

    [MenuItem("Tools/Battle Cooking/Arrange Cooking Ingredients")]
    public static void Arrange()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (scene.isDirty)
            {
                Debug.LogError("Save the current scene before arranging its ingredients.");
                return;
            }
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        GameObject canvas = GameObject.Find("Canvas");
        Transform panel = canvas != null ? canvas.transform.Find("IngredientPanel") : null;
        if (panel == null)
        {
            Debug.LogError("CookingScene needs Canvas/IngredientPanel.");
            return;
        }

        ArrangeIngredient(panel, "Meat", "Beef", new Color32(245, 75, 75, 255));
        ArrangeIngredient(panel, "Carrot", "Carrot", new Color32(255, 145, 35, 255));
        ArrangeIngredient(panel, "Mushroom", "Mushroom", new Color32(220, 220, 220, 255));

        CookingIngredientDisplay display = canvas.GetComponent<CookingIngredientDisplay>();
        if (display == null) display = canvas.AddComponent<CookingIngredientDisplay>();
        EditorUtility.SetDirty(canvas);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Cooking ingredients were arranged on the blue panel and linked to each recipe.");
    }

    private static void ArrangeIngredient(Transform panel, string oldName, string ingredientName, Color color)
    {
        GameObject item = GameObject.Find(oldName);
        if (item == null) return;

        item.name = ingredientName;
        RectTransform rect = item.GetComponent<RectTransform>();
        rect.SetParent(panel, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(24f, 24f);

        var image = item.GetComponent<UnityEngine.UI.Image>();
        if (image != null)
        {
            image.color = color;
            image.raycastTarget = true;
        }

        TMP_Text label = item.transform.Find("IngredientLabel")?.GetComponent<TMP_Text>();
        if (label == null)
        {
            var labelObject = new GameObject("IngredientLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(item.transform, false);
            label = labelObject.GetComponent<TMP_Text>();
        }

        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = new Vector2(1f, 0f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.pivot = new Vector2(0f, 0.5f);
        labelRect.anchoredPosition = new Vector2(5f, 0f);
        labelRect.sizeDelta = new Vector2(50f, 28f);
        label.text = ingredientName;
        label.font = TMP_Settings.defaultFontAsset;
        label.fontSize = 10f;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        item.transform.SetAsLastSibling();
        EditorUtility.SetDirty(item);
    }
}

using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class BuildResultScene
{
    private const string ResultScenePath = "Assets/Scenes/Cooking/ResultScene.unity";

    [MenuItem("Tools/Battle Cooking/Build Result Scene UI")]
    public static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ResultScenePath)
        {
            if (scene.isDirty)
            {
                Debug.LogError("Save the current scene before building the result UI.");
                return;
            }
            scene = EditorSceneManager.OpenScene(ResultScenePath, OpenSceneMode.Single);
        }

        EnsureEventSystemInputModule();
        if (GameObject.Find("ResultCanvas") != null)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Result scene UI is already present.");
            return;
        }

        var canvasObject = new GameObject("ResultCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(800, 600);

        MakeText(canvas.transform, "ResultText", "CLEAR", 64, new Vector2(0.2f, 0.55f), new Vector2(0.8f, 0.8f));
        GameObject buttonObject = new GameObject("BackToSelectButton", typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.SetParent(canvas.transform, false);
        buttonRect.anchorMin = new Vector2(0.35f, 0.25f);
        buttonRect.anchorMax = new Vector2(0.65f, 0.4f);
        buttonRect.offsetMin = Vector2.zero;
        buttonRect.offsetMax = Vector2.zero;
        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.12f, 0.32f, 0.5f, 1f);
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        MakeText(buttonObject.transform, "Label", "Back to Select", 24, Vector2.zero, Vector2.one);

        new GameObject("CookingResultController").AddComponent<CookingResultController>();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Result scene UI was saved with CLEAR/FAILURE and a return button.");
    }

    private static void EnsureEventSystemInputModule()
    {
        EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>();
        if (eventSystem == null)
            eventSystem = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();

        StandaloneInputModule legacyModule = eventSystem.GetComponent<StandaloneInputModule>();
        if (legacyModule != null) Object.DestroyImmediate(legacyModule);

        InputSystemUIInputModule inputModule = eventSystem.GetComponent<InputSystemUIInputModule>();
        if (inputModule == null)
        {
            inputModule = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
        }
    }

    private static TMP_Text MakeText(Transform parent, string name, string value, float size, Vector2 anchorMin, Vector2 anchorMax)
    {
        var textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        TMP_Text text = textObject.GetComponent<TMP_Text>();
        text.text = value;
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = size;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }
}

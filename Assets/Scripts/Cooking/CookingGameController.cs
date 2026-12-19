// ============================================================
// 調理ミニゲーム本体（CookingGameController）
// 選んだ料理の工程を順番に進め、工程ごとの入力（連打・長押し・タイミング等）を受け付ける。
// 全工程が終われば成功、焦がせば失敗として、どちらも ResultScene へ移動する。
// ※元のコードは一切変更せず、日本語コメントだけを追加した版。
// ============================================================

using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

/// <summary>Drives the cooking minigame controls already present in CookingScene.</summary>
public sealed class CookingGameController : MonoBehaviour
{
    private readonly List<DishStep> steps = new List<DishStep>();
    private Button mashButton, holdButton, timingButton, actionButton;
    private Slider progressSlider;
    private TMP_Text instructionText, statusText;
    private RectTransform cookingArea;
    private Image cookingAreaImage;
    private Image kitchenBackground, stationBackground;
    private Sprite boardSprite, panSprite, kitchenSprite;
    private RectTransform timingGuideRect, timingCursorOutlineRect, timingCursorRect;
    private GameObject timingGuideRoot;
    private int stepIndex, mashProgress;
    private int sequenceProgress;
    private int alternatingProgress;
    private float holdProgress, timingClock;
    private bool holding, finished, burned;
    private bool nextRollIsLeft = true;
    private bool placementPromptShown;
    private readonly Key[] boilSequence = { Key.A, Key.S, Key.D, Key.F };
    private string selectedDishName = "";

    // 初期化：画面のボタン・テキストを探し、タイミング表示と背景を作り、レシピを読み込んで最初の工程を表示する
    private void Awake()
    {
        mashButton = FindButton("MashButton");
        holdButton = FindButton("HoldButton");
        timingButton = FindButton("TimingButton");
        actionButton = FindButton("ActionButton");
        progressSlider = FindObjectOfType<Slider>();
        instructionText = FindText("InstructionText");
        statusText = FindText("StatusText");
        CreateTimingGuide();
        GameObject areaObject = GameObject.Find("CookingArea");
        if (areaObject != null)
        {
            cookingArea = areaObject.GetComponent<RectTransform>();
            cookingAreaImage = areaObject.GetComponent<Image>();
        }

        boardSprite = LoadSprite("Cooking/ChoppingBoard");
        panSprite = LoadSprite("Cooking/FryingPan");
        kitchenSprite = LoadSprite("Cooking/KitchenBackground");
        CreateStationImages();

        if (mashButton != null) mashButton.onClick.AddListener(OnMash);
        if (timingButton != null) timingButton.onClick.AddListener(OnTiming);
        if (actionButton != null) actionButton.onClick.AddListener(OnAction);
        AddHoldEvents(holdButton);
        AddHoldEvents(actionButton);
        BuildRecipe();
        ShowStep();
    }

    // 名前でボタンを探す（無ければ null）
    private static Button FindButton(string name)
    {
        var go = GameObject.Find(name);
        return go != null ? go.GetComponent<Button>() : null;
    }

    // 名前でテキストを探す（無ければ null）
    private static TMP_Text FindText(string name)
    {
        var go = GameObject.Find(name);
        return go != null ? go.GetComponent<TMP_Text>() : null;
    }

    // 選ばれた料理（DishCatalog.Selected）の工程を steps にコピーする
    private void BuildRecipe()
    {
        DishRecipe selectedRecipe = DishCatalog.Selected;
        selectedDishName = selectedRecipe.name;
        steps.Clear();
        steps.AddRange(selectedRecipe.steps);
    }

    // 毎フレームの処理：食材が置かれるまでは待機し、工程の種類ごとに入力を見る
    private void Update()
    {
        if (finished || burned || steps.Count == 0) return;
        if (!AreRequiredIngredientsPlaced())
        {
            holding = false;
            if (!placementPromptShown)
            {
                placementPromptShown = true;
                if (instructionText != null) instructionText.text = "Drag the ingredient from the blue tray to the white area.";
                if (statusText != null) statusText.text = "Place the ingredient to begin";
                SetProgress(0f);
            }
            return;
        }
        if (placementPromptShown)
        {
            placementPromptShown = false;
            ShowStep();
        }
        if (Current.input == DishInputKind.Hold && holding)
        {
            holdProgress += Time.deltaTime / 1.6f;
            SetProgress(holdProgress);
            if (holdProgress >= 1f) AdvanceStep();
        }
        else if (Current.input == DishInputKind.FryTiming)
        {
            timingClock += Time.deltaTime;
            // The moving meter represents the moment to tap; missing a full cycle burns the dish.
            float phase = Mathf.PingPong(timingClock / 1.4f, 1f);
            SetProgress(phase);
            if (timingClock >= 5.6f) Burn("Missed the timing!");
        }
        else if (Current.input == DishInputKind.MixWheel)
        {
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                float turns = Mathf.Abs(mouse.scroll.ReadValue().y) / 120f;
                if (turns > 0f) AddProgress(turns, Current.mashCount);
            }
        }
        else if (Current.input == DishInputKind.BoilKeys)
        {
            ReadBoilSequence();
        }
        else if (Current.input == DishInputKind.RollAlternating)
        {
            ReadAlternatingClicks();
        }
    }

    // 今の工程（steps が空なら null）
    private DishStep Current
    {
        get { return steps.Count == 0 ? null : steps[Mathf.Clamp(stepIndex, 0, steps.Count - 1)]; }
    }

    // 必要な食材が全部、調理エリアに置かれたか確認する
    private bool AreRequiredIngredientsPlaced()
    {
        foreach (string ingredient in DishCatalog.Selected.ingredients.Split(','))
        {
            string required = ingredient.Trim();
            if (required.Length == 0) continue;
            GameObject item = GameObject.Find(required);
            IngredientDrag drag = item != null ? item.GetComponent<IngredientDrag>() : null;
            if (drag == null || !drag.IsPlaced) return false;
        }
        return true;
    }

    // 連打（切る）工程：クリック回数を数え、必要回数に達したら次の工程へ
    private void OnMash()
    {
        if (finished || burned || Current == null || !AreRequiredIngredientsPlaced() || Current.input != DishInputKind.Cut) return;
        mashProgress++;
        SetProgress((float)mashProgress / Current.mashCount);
        if (mashProgress >= Current.mashCount) AdvanceStep();
    }

    // 汎用アクションボタン：工程に合わせて連打／タイミング処理へ振り分ける
    private void OnAction()
    {
        if (Current == null) return;
        if (Current.input == DishInputKind.Cut) OnMash();
        else if (Current.input == DishInputKind.FryTiming) OnTiming();
    }

    // タイミング工程：ゲージが緑の範囲（38%〜62%）なら成功、外れたら焦げる
    private void OnTiming()
    {
        if (finished || burned || Current == null || !AreRequiredIngredientsPlaced() || Current.input != DishInputKind.FryTiming) return;
        float phase = Mathf.PingPong(timingClock / 1.4f, 1f);
        // A successful click lands near the center of the gauge; otherwise the ingredient scorches.
        if (phase >= 0.38f && phase <= 0.62f) AdvanceStep();
        else Burn("Bad timing! The dish burned!");
    }

    // 進捗を加算する共通処理（マウスホイール等から使う）
    private void AddProgress(float amount, int target)
    {
        mashProgress += Mathf.Max(1, Mathf.RoundToInt(amount));
        SetProgress((float)mashProgress / target);
        if (mashProgress >= target) AdvanceStep();
    }

    // ゆでる工程：A→S→D→F の順にキーを押す
    private void ReadBoilSequence()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || sequenceProgress >= boilSequence.Length) return;
        if (keyboard[boilSequence[sequenceProgress]].wasPressedThisFrame)
        {
            sequenceProgress++;
            SetProgress((float)sequenceProgress / boilSequence.Length);
            if (sequenceProgress >= boilSequence.Length) AdvanceStep();
        }
    }

    // 巻く工程：左右クリックを交互に押す
    private void ReadAlternatingClicks()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;
        bool left = mouse.leftButton.wasPressedThisFrame;
        bool right = mouse.rightButton.wasPressedThisFrame;
        if (!left && !right) return;
        bool expectedClick = nextRollIsLeft ? left : right;
        if (!expectedClick)
        {
            if (statusText != null) statusText.text = "Alternate left and right clicks!";
            return;
        }
        nextRollIsLeft = !nextRollIsLeft;
        alternatingProgress++;
        SetProgress((float)alternatingProgress / Current.mashCount);
        if (alternatingProgress >= Current.mashCount) AdvanceStep();
    }

    // 長押し判定のため、ボタンに「押した／離した」イベントを付ける
    private void AddHoldEvents(Button button)
    {
        if (button == null) return;
        var trigger = button.gameObject.GetComponent<EventTrigger>();
        if (trigger == null) trigger = button.gameObject.AddComponent<EventTrigger>();
        if (trigger.triggers == null) trigger.triggers = new List<EventTrigger.Entry>();
        AddTrigger(trigger, EventTriggerType.PointerDown, _ => holding = true);
        AddTrigger(trigger, EventTriggerType.PointerUp, _ => holding = false);
        AddTrigger(trigger, EventTriggerType.PointerExit, _ => holding = false);
    }

    // EventTrigger に1件分のイベントを追加する共通処理
    private static void AddTrigger(EventTrigger trigger, EventTriggerType type, Action<BaseEventData> callback)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(data => callback(data));
        trigger.triggers.Add(entry);
    }

    // 次の工程へ進む。全工程が終わったら成功として ResultScene へ移動する
    private void AdvanceStep()
    {
        stepIndex++;
        mashProgress = 0;
        sequenceProgress = 0;
        alternatingProgress = 0;
        nextRollIsLeft = true;
        holdProgress = 0f;
        timingClock = 0f;
        holding = false;
        if (stepIndex >= steps.Count)
        {
            finished = true;
            SetProgress(1f);
            if (instructionText != null) instructionText.text = "Ready to serve!";
            if (statusText != null) statusText.text = selectedDishName + " complete!";
            // 成功を記録して結果画面へ（この行自体は元のコード）
            CookingResultController.LastCookSucceeded = true;
            SceneManager.LoadScene("ResultScene");
            return;
        }
        ShowStep();
    }

    // 今の工程に合わせて、背景・ボタン・指示文・進捗表示を切り替える
    private void ShowStep()
    {
        if (steps.Count == 0) return;
        var step = Current;
        bool frying = ((step.input == DishInputKind.FryTiming || step.input == DishInputKind.Hold) && selectedDishName == "Beef Steak")
            || (step.input == DishInputKind.BoilKeys && selectedDishName == "ゆでる");
        if (stationBackground != null) stationBackground.sprite = frying ? panSprite : boardSprite;
        PositionCookingArea(frying);
        SetButtonVisible(mashButton, step.input == DishInputKind.Cut);
        SetButtonVisible(holdButton, step.input == DishInputKind.Hold);
        SetButtonVisible(timingButton, step.input == DishInputKind.FryTiming);
        SetButtonVisible(actionButton, false);
        if (timingGuideRoot != null) timingGuideRoot.SetActive(step.input == DishInputKind.FryTiming);
        if (instructionText != null)
        {
            string action = GetActionPrompt(step.input);
            instructionText.text = action + "\n" + step.label + "!";
        }
        if (step.input == DishInputKind.FryTiming && instructionText != null)
            instructionText.text = "Click when the red marker is inside the green band (38%-62%).\n" + step.label + "!";
        if (step.input == DishInputKind.BoilKeys && instructionText != null)
            instructionText.text = "Press keys in order: A > S > D > F\n" + step.label + "!";
        if (step.input == DishInputKind.RollAlternating && instructionText != null)
            instructionText.text = "Alternate left and right clicks\n" + step.label + "!";
        if (statusText != null) statusText.text = selectedDishName + "  " + (stepIndex + 1) + " / " + steps.Count;
        SetProgress(0f);
    }

    // 工程の入力種類ごとに、画面に出す操作説明文を返す
    private static string GetActionPrompt(DishInputKind input)
    {
        switch (input)
        {
            case DishInputKind.Cut: return "Click rapidly";
            case DishInputKind.FryTiming: return "Click at the right time";
            case DishInputKind.MixWheel: return "Turn the mouse wheel";
            case DishInputKind.BoilKeys: return "Press the keys in order";
            case DishInputKind.RollAlternating: return "Alternate left and right clicks";
            default: return "Press and hold";
        }
    }

    // タイミング工程用のゲージ（緑の成功範囲・MIN/MAX表示・マーカー）をコードで作る
    private void CreateTimingGuide()
    {
        if (progressSlider == null) return;
        progressSlider.interactable = false;
        RectTransform sliderRect = progressSlider.GetComponent<RectTransform>();
        sliderRect.anchoredPosition = new Vector2(0f, 72f);
        sliderRect.sizeDelta = new Vector2(360f, 42f);

        timingGuideRoot = new GameObject("TimingGuide", typeof(RectTransform));
        timingGuideRoot.transform.SetParent(sliderRect.parent, false);
        timingGuideRect = timingGuideRoot.GetComponent<RectTransform>();
        timingGuideRect.anchorMin = sliderRect.anchorMin;
        timingGuideRect.anchorMax = sliderRect.anchorMax;
        timingGuideRect.pivot = sliderRect.pivot;
        timingGuideRect.anchoredPosition = sliderRect.anchoredPosition;
        timingGuideRect.sizeDelta = sliderRect.sizeDelta;
        timingGuideRect.SetSiblingIndex(sliderRect.GetSiblingIndex() + 1);

        CreateGuideImage("GreenSuccessRange", new Vector2(0.38f, 0.27f), new Vector2(0.62f, 0.73f),
            new Color(0.12f, 0.85f, 0.32f, 0.78f));
        CreateGuideImage("LowerLimit", new Vector2(0.38f, 0.18f), new Vector2(0.38f, 0.82f),
            new Color(1f, 0.86f, 0.16f, 1f), 4f);
        CreateGuideImage("UpperLimit", new Vector2(0.62f, 0.18f), new Vector2(0.62f, 0.82f),
            new Color(1f, 0.86f, 0.16f, 1f), 4f);
        CreateGuideLabel("MinimumLabel", "MIN 38%", 0.38f);
        CreateGuideLabel("MaximumLabel", "MAX 62%", 0.62f);
        timingCursorOutlineRect = CreateGuideImage("MarkerOutline", new Vector2(0f, 0.12f), new Vector2(0f, 0.88f),
            new Color(0f, 0f, 0f, 1f), 10f).rectTransform;
        timingCursorRect = CreateGuideImage("CurrentMarker", new Vector2(0f, 0.12f), new Vector2(0f, 0.88f),
            new Color(1f, 0.18f, 0.08f, 1f), 5f).rectTransform;
        timingGuideRoot.SetActive(false);
        UpdateTimingCursor();
    }

    // ゲージ用の色付き画像を1つ作る共通処理
    private Image CreateGuideImage(string objectName, Vector2 anchorMin, Vector2 anchorMax, Color color, float width = 0f)
    {
        var imageObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imageObject.transform.SetParent(timingGuideRect, false);
        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        if (width > 0f) rect.sizeDelta = new Vector2(width, 0f);
        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    // ゲージ用の「MIN 38%」などのラベルを作る
    private void CreateGuideLabel(string objectName, string labelText, float x)
    {
        var labelObject = new GameObject(objectName + "Background", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        labelObject.transform.SetParent(timingGuideRect, false);
        RectTransform backgroundRect = labelObject.GetComponent<RectTransform>();
        backgroundRect.anchorMin = new Vector2(x, 0.5f);
        backgroundRect.anchorMax = new Vector2(x, 0.5f);
        backgroundRect.anchoredPosition = new Vector2(0f, -34f);
        backgroundRect.sizeDelta = new Vector2(82f, 22f);
        Image background = labelObject.GetComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.82f);
        background.raycastTarget = false;

        var textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(timingGuideRect, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(x, 0.5f);
        rect.anchorMax = new Vector2(x, 0.5f);
        rect.anchoredPosition = new Vector2(0f, -34f);
        rect.sizeDelta = new Vector2(78f, 20f);
        TMP_Text text = textObject.GetComponent<TMP_Text>();
        if (instructionText != null) text.font = instructionText.font;
        text.text = labelText;
        text.fontSize = 12f;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
    }

    // ゲージのマーカー位置を、今の進捗（スライダーの値）に合わせる
    private void UpdateTimingCursor()
    {
        if (timingGuideRect == null || progressSlider == null) return;
        float value = progressSlider.normalizedValue;
        if (timingCursorOutlineRect != null)
        {
            timingCursorOutlineRect.anchorMin = new Vector2(value, 0.12f);
            timingCursorOutlineRect.anchorMax = new Vector2(value, 0.88f);
        }
        if (timingCursorRect != null)
        {
            timingCursorRect.anchorMin = new Vector2(value, 0.12f);
            timingCursorRect.anchorMax = new Vector2(value, 0.88f);
        }
    }

    // 調理エリアの位置と大きさを、焼く工程かどうかで切り替える
    private void PositionCookingArea(bool frying)
    {
        if (cookingArea == null) return;
        // Artwork is 1920x1080 and displayed inside the 800x600 reference canvas.
        cookingArea.anchoredPosition = frying ? new Vector2(0f, -52f) : new Vector2(0f, -158f);
        cookingArea.sizeDelta = frying ? new Vector2(320f, 120f) : new Vector2(400f, 100f);
        if (cookingAreaImage != null)
        {
            Color color = cookingAreaImage.color;
            color.a = 0.22f;
            cookingAreaImage.color = color;
        }
    }

    // Resources フォルダから画像を読み込んで Sprite にする
    private static Sprite LoadSprite(string path)
    {
        Texture2D texture = Resources.Load<Texture2D>(path);
        return texture == null ? null : Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
    }

    // キッチン背景と、まな板／フライパンの画像を画面に作る
    private void CreateStationImages()
    {
        if (kitchenSprite == null || boardSprite == null || panSprite == null) return;
        var canvas = GetComponent<Canvas>();
        if (canvas == null) return;
        foreach (Transform child in canvas.transform)
            if (child.name == "Background") child.gameObject.SetActive(false);
        kitchenBackground = CreateImage("KitchenBackground", canvas.transform, kitchenSprite);
        stationBackground = CreateImage("CookingStation", canvas.transform, boardSprite);
        kitchenBackground.transform.SetAsFirstSibling();
        stationBackground.transform.SetSiblingIndex(1);
    }

    // 画面いっぱいに広がる画像を1つ作る共通処理
    private static Image CreateImage(string objectName, Transform parent, Sprite sprite)
    {
        var go = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        var image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    // ボタンの表示／非表示を切り替える（null なら何もしない）
    private static void SetButtonVisible(Button button, bool visible)
    {
        if (button != null) button.gameObject.SetActive(visible);
    }

    // 焦がしたとき：失敗として ResultScene へ移動する
    private void Burn(string message)
    {
        burned = true;
        holding = false;
        if (instructionText != null) instructionText.text = "Burned!";
        if (statusText != null) statusText.text = message;
        // 失敗を記録して結果画面へ（この行自体は元のコード）
        CookingResultController.LastCookSucceeded = false;
        SceneManager.LoadScene("ResultScene");
    }

    // 進捗スライダーを設定し、タイミングマーカーも一緒に動かす
    private void SetProgress(float value)
    {
        if (progressSlider != null)
        {
            progressSlider.value = Mathf.Clamp01(value);
            UpdateTimingCursor();
        }
    }
}
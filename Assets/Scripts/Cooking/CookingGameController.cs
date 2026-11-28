using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>Drives the cooking minigame controls already present in CookingScene.</summary>
public sealed class CookingGameController : MonoBehaviour
{
    private readonly List<DishStep> steps = new List<DishStep>();
    private Button mashButton, holdButton, timingButton, actionButton;
    private Slider progressSlider;
    private TMP_Text instructionText, statusText;
    private int stepIndex, mashProgress;
    private float holdProgress, timingClock;
    private bool holding, finished, burned;
    private string selectedDishName = "";

    private void Awake()
    {
        mashButton = FindButton("MashButton");
        holdButton = FindButton("HoldButton");
        timingButton = FindButton("TimingButton");
        actionButton = FindButton("ActionButton");
        progressSlider = FindObjectOfType<Slider>();
        instructionText = FindText("InstructionText");
        statusText = FindText("StatusText");

        if (mashButton != null) mashButton.onClick.AddListener(OnMash);
        if (timingButton != null) timingButton.onClick.AddListener(OnTiming);
        if (actionButton != null) actionButton.onClick.AddListener(OnAction);
        AddHoldEvents(holdButton);
        AddHoldEvents(actionButton);
        BuildRecipe();
        ShowStep();
    }

    private static Button FindButton(string name)
    {
        var go = GameObject.Find(name);
        return go != null ? go.GetComponent<Button>() : null;
    }

    private static TMP_Text FindText(string name)
    {
        var go = GameObject.Find(name);
        return go != null ? go.GetComponent<TMP_Text>() : null;
    }

    private void BuildRecipe()
    {
        DishRecipe selectedRecipe = DishCatalog.Selected;
        selectedDishName = selectedRecipe.name;
        steps.Clear();
        steps.AddRange(selectedRecipe.steps);
    }

    private void Update()
    {
        if (finished || burned || steps.Count == 0) return;
        if (Current.input == DishInputKind.Hold && holding)
        {
            holdProgress += Time.deltaTime / 1.6f;
            SetProgress(holdProgress);
            if (holdProgress >= 1f) AdvanceStep();
        }
        else if (Current.input == DishInputKind.Timing)
        {
            timingClock += Time.deltaTime;
            // The moving meter represents the moment to tap; missing a full cycle burns the dish.
            float phase = Mathf.PingPong(timingClock / 1.4f, 1f);
            SetProgress(phase);
            if (timingClock >= 5.6f) Burn("Missed the timing!");
        }
    }

    private DishStep Current
    {
        get { return steps.Count == 0 ? null : steps[Mathf.Clamp(stepIndex, 0, steps.Count - 1)]; }
    }

    private void OnMash()
    {
        if (finished || burned || Current == null || Current.input != DishInputKind.Mash) return;
        mashProgress++;
        SetProgress((float)mashProgress / Current.mashCount);
        if (mashProgress >= Current.mashCount) AdvanceStep();
    }

    private void OnAction()
    {
        if (Current == null) return;
        if (Current.input == DishInputKind.Mash) OnMash();
        else if (Current.input == DishInputKind.Timing) OnTiming();
    }

    private void OnTiming()
    {
        if (finished || burned || Current == null || Current.input != DishInputKind.Timing) return;
        float phase = Mathf.PingPong(timingClock / 1.4f, 1f);
        // A successful click lands near the center of the gauge; otherwise the ingredient scorches.
        if (phase >= 0.38f && phase <= 0.62f) AdvanceStep();
        else Burn("Bad timing! The dish burned!");
    }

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

    private static void AddTrigger(EventTrigger trigger, EventTriggerType type, Action<BaseEventData> callback)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(data => callback(data));
        trigger.triggers.Add(entry);
    }

    private void AdvanceStep()
    {
        stepIndex++;
        mashProgress = 0;
        holdProgress = 0f;
        timingClock = 0f;
        holding = false;
        if (stepIndex >= steps.Count)
        {
            finished = true;
            SetProgress(1f);
            if (instructionText != null) instructionText.text = "Ready to serve!";
            if (statusText != null) statusText.text = selectedDishName + " complete!";
            CookingResultController.LastCookSucceeded = true;
            SceneManager.LoadScene("ResultScene");
            return;
        }
        ShowStep();
    }

    private void ShowStep()
    {
        if (steps.Count == 0) return;
        var step = Current;
        if (instructionText != null)
        {
            string action = step.input == DishInputKind.Mash ? "Mash repeatedly" : step.input == DishInputKind.Hold ? "Press and hold" : "Tap at the right time";
            instructionText.text = action + "\n" + step.label + "!";
        }
        if (statusText != null) statusText.text = selectedDishName + "  " + (stepIndex + 1) + " / " + steps.Count;
        SetProgress(0f);
    }

    private void Burn(string message)
    {
        burned = true;
        holding = false;
        if (instructionText != null) instructionText.text = "Burned!";
        if (statusText != null) statusText.text = message;
        CookingResultController.LastCookSucceeded = false;
        SceneManager.LoadScene("ResultScene");
    }

    private void SetProgress(float value)
    {
        if (progressSlider != null) progressSlider.value = Mathf.Clamp01(value);
    }
}

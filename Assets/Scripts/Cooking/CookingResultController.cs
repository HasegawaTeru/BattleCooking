using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class CookingResultController : MonoBehaviour
{
    public static bool LastCookSucceeded { get; set; }

    private void Awake()
    {
        TMP_Text resultText = GameObject.Find("ResultText")?.GetComponent<TMP_Text>();
        if (resultText != null)
            resultText.text = LastCookSucceeded ? "CLEAR" : "FAILURE";

        Button backButton = GameObject.Find("BackToSelectButton")?.GetComponent<Button>();
        if (backButton != null)
            backButton.onClick.AddListener(() => SceneManager.LoadScene("SelecScene"));
    }
}

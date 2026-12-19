// ============================================================
// 調理の結果画面（CookingResultController）
// 成功なら「CLEAR」、失敗なら「FAILURE」を表示し、戻るボタンで次のシーンへ移動する。
// ※元のコードは一切変更せず、日本語コメントだけを追加した版。
// ※送ってもらった時点では戻り先は "SelecScene"。町に戻す変更（"TownScene"）をした場合は、
//   このファイルで上書きせず、その1か所は変更後のままにすること。
// ============================================================

using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class CookingResultController : MonoBehaviour
{
    // 調理が成功したかどうか。static なのでシーンをまたいでも値が残り、結果画面で読める
    public static bool LastCookSucceeded { get; set; }

    // 結果テキストに CLEAR／FAILURE を表示し、戻るボタンに移動先を設定する
    private void Awake()
    {
        TMP_Text resultText = GameObject.Find("ResultText")?.GetComponent<TMP_Text>();
        if (resultText != null)
            resultText.text = LastCookSucceeded ? "CLEAR" : "FAILURE";

        Button backButton = GameObject.Find("BackToSelectButton")?.GetComponent<Button>();
        if (backButton != null)
            // ※ここが戻り先。町に戻すなら "TownScene" に変えた版を使うこと
            backButton.onClick.AddListener(() => SceneManager.LoadScene("SelecScene"));
    }
}

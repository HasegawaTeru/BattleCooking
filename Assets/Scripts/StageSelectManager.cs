using UnityEngine;

public class StageSelectManager : MonoBehaviour
{
    // ステージ選択画面
    [SerializeField] private GameObject stageSelectPanel;

    // 料理選択画面
    [SerializeField] private GameObject cookingSelectPanel;

    // 料理詳細画面
    [SerializeField] private GameObject cookingDetailPanel;

    // 現在の画面番号
    private int currentPanel = 0;

    // 初期化
    private void Start()
    {
        // ステージ選択画面を表示
        stageSelectPanel.SetActive(false);

        // 他の画面は非表示
        cookingSelectPanel.SetActive(false);
        cookingDetailPanel.SetActive(false);
    }

    // ステージ選択画面を開く
    public void OpenStageSelect()
    {
        stageSelectPanel.SetActive(true);
        currentPanel = 0;
    }

    // ステージ1を選択
    public void SelectStage1()
    {
        // ステージ選択画面を閉じる
        stageSelectPanel.SetActive(false);

        // 料理選択画面を開く
        cookingSelectPanel.SetActive(true);

        // 現在の画面を更新
        currentPanel = 1;
    }

    public void SelectCooking()
    {
        cookingSelectPanel.SetActive(false);
        cookingDetailPanel.SetActive(true);
        currentPanel = 2;
    }

    // 画面を戻す
    private void Update()
    {
        // Escキーが押されたか確認
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            // 料理詳細画面の場合
            if (currentPanel == 2)
            {
                cookingDetailPanel.SetActive(false);
                cookingSelectPanel.SetActive(true);

                currentPanel = 1;
            }
            // 料理選択画面の場合
            else if (currentPanel == 1)
            {
                cookingSelectPanel.SetActive(false);
                stageSelectPanel.SetActive(true);

                currentPanel = 0;
            }
            else if (currentPanel == 0)
            {
                stageSelectPanel.SetActive(false);
            }
        }
    }

}
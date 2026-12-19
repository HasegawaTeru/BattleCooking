using UnityEngine;
using UnityEngine.SceneManagement;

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

    // マップ選択画面
    [SerializeField] private GameObject mapSelectPanel;

    // 選んだステージとマップの番号
    private int selectedStage = 0;
    private int selectedMap = 0;


    // 初期化
    private void Start()
    {
        // ステージ選択画面を表示
        stageSelectPanel.SetActive(false);

        // 他の画面は非表示
        cookingSelectPanel.SetActive(false);
        cookingDetailPanel.SetActive(false);

        // マップ選択
        mapSelectPanel.SetActive(false);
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
        Debug.Log("Stage1Buttonが押された");

        // ステージ選択画面を閉じる
        stageSelectPanel.SetActive(false);

        // マップ選択画面を開く
        mapSelectPanel.SetActive(true);

        selectedStage = 1;

        currentPanel = 1;
    }

    // マップを選択（ボタンから番号を受け取る）
    public void SelectMap(int mapNumber)
    {
        selectedMap = mapNumber;
        Debug.Log("ステージ" + selectedStage + " マップ" + selectedMap + " を選択");

        // マップ選択画面を閉じる
        mapSelectPanel.SetActive(false);

        // 料理選択画面を開く
        cookingSelectPanel.SetActive(true);

        currentPanel = 2;
    }

    public void SelectCooking()
    {
        cookingSelectPanel.SetActive(false);
        cookingDetailPanel.SetActive(true);
        currentPanel = 3;
    }

    // ゲームスタート
    public void GameStart()
    {
        Debug.Log("ゲームスタート ステージ" + selectedStage + " マップ" + selectedMap);

        // 選択中のボタンを解除してからシーンを切り替える
        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);

        SceneManager.LoadScene("StageScene");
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
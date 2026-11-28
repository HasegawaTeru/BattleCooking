
using UnityEngine;
using UnityEngine.InputSystem;

public class TemporaryPlayer : MonoBehaviour
{
    // 移動速度
    [SerializeField] private float moveSpeed = 5f;

    // Rigidbody2D
    private Rigidbody2D rb;

    // 移動方向
    private float moveInput;


    // 建物を調べられる距離
    [SerializeField] private float interactDistance = 2f;

    // 調べられる建物
    private Building nearbyBuilding;


    // 調べたときに表示するメッセージ
    private string message = "";

    // メッセージの表示時間
    private float messageTimer = 0f;



    // 最大HP
    [SerializeField] private int maxHP = 100;

    // 現在のHP
    private int currentHP = 100;



    // 自宅メニューのオブジェクト
    [SerializeField] private GameObject homeMenu;

    // 自宅メニューが開いているか
    private bool isHomeMenuOpen = false;

    // メニューの選択番号
    private int homeMenuSelect = 0;



    // 初期化
    private void Start()
    {
        // Rigidbody2Dを取得
        rb = GetComponent<Rigidbody2D>();

        // 自宅メニューを最初は非表示にする
        homeMenu.SetActive(false);
    }

    // キー入力
    private void Update()
    {
        moveInput = 0f;

        // 左移動
        if (Keyboard.current.leftArrowKey.isPressed ||
            Keyboard.current.aKey.isPressed)
        {
            moveInput = -1f;
        }

        // 右移動
        if (Keyboard.current.rightArrowKey.isPressed ||
            Keyboard.current.dKey.isPressed)
        {
            moveInput = 1f;
        }

        // 近くに建物があるか確認
        CheckNearbyBuilding();

        // Eキーが押されたか確認
        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            // 近くに建物があるか確認
            if (nearbyBuilding != null)
            {
                // 建物の名前を取得
                string name = nearbyBuilding.GetBuildingName();

                // 建物ごとに処理を分ける
                if (name == "Home")
                {
                    // メニューの開閉を切り替える
                    isHomeMenuOpen = !isHomeMenuOpen;

                    // 最初は回復を選択
                    homeMenuSelect = 0;

                    // HomeMenuの表示を切り替える
                    homeMenu.SetActive(isHomeMenuOpen);
                }
                else if (name == "調理場")
                {
                    message = "調理場を調べた！";
                }
                else if (name == "掲示板")
                {
                    message = "掲示板を確認した！";
                }
                else
                {
                    message = "知らない建物：" + name;
                }

                // メッセージの表示時間を設定
                messageTimer = 3f;
            }
        }

        // メッセージが表示されている間
        if (messageTimer > 0f)
        {
            // 経過時間分タイマーを減らす
            messageTimer -= Time.deltaTime;
        }

        // タイマーが終了したら
        if (messageTimer <= 0f)
        {
            // メッセージを消す
            message = "";
        }

        if (isHomeMenuOpen)
        {
            // メニュー操作の処理

            // Escキーでメニューを閉じる
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                isHomeMenuOpen = false;
            }
        }

    }

    // 移動処理
    private void FixedUpdate()
    {
        rb.velocity = new Vector2(
            moveInput * moveSpeed,
            rb.velocity.y
        );
    }

    // 近くにある建物を探す
    private void CheckNearbyBuilding()
    {
        // 近くの建物を一旦リセット
        nearbyBuilding = null;

        // シーン内のすべての建物を取得
        Building[] buildings = FindObjectsOfType<Building>();

        // 建物を一つずつ確認
        foreach (Building building in buildings)
        {
            // プレイヤーと建物の距離を調べる
            float distance = Vector2.Distance(
                transform.position,
                building.transform.position
            );

            // 調べられる距離なら、その建物を保存
            if (distance <= interactDistance)
            {
                nearbyBuilding = building;
                break;
            }
        }
    }

    // 調べる案内を表示
    private void OnGUI()
    {
        // 近くに建物がある場合
        if (nearbyBuilding != null)
        {
            GUI.Label(
                new Rect(20, 20, 300, 40),
                "Eキー：調べる" + nearbyBuilding.GetBuildingName()
            );
        }

        // メッセージがある場合
        if (message != "")
        {
            GUI.Label(
                new Rect(20, 60, 400, 40),
                message
            );
        }
    }

    // HPを回復する
    private void RecoverHP(int amount)
    {
        // HPを回復
        currentHP += amount;

        // 最大HPを超えないようにする
        if (currentHP > maxHP)
        {
            currentHP = maxHP;
        }

        // 回復結果を表示
        message = amount + "回復した！ 現在のHP：" + currentHP;

        // メッセージを3秒表示
        messageTimer = 3f;
    }

}
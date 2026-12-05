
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


    // 調理場メニューのオブジェクト
    [SerializeField] private GameObject cookingMenu;

    // 調理場メニューが開いているか
    private bool isCookingMenuOpen = false;


    // ステージ選択画面の管理
    [SerializeField] private StageSelectManager stageSelectManager;



    // 初期化
    private void Start()
    {
        // Rigidbody2Dを取得
        rb = GetComponent<Rigidbody2D>();

        // 自宅メニューを最初は非表示にする
        homeMenu.SetActive(false);

        // 調理場メニューを最初は非表示にする
        cookingMenu.SetActive(false);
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
                else if (name == "CookingPlace")
                {
                    // 調理場メニューを開く
                    isCookingMenuOpen = true;

                    // メニューを表示
                    cookingMenu.SetActive(true);

                    // 仮メッセージを表示
                    message = "調理場を開きました！";

                    // メッセージを3秒表示
                    messageTimer = 1f;
                }
                else if (name == "BulletinBoard")
                {
                    // ステージ選択画面を開く
                    stageSelectManager.OpenStageSelect();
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

        // HomeMenuOpenが開いている場合
        if (isHomeMenuOpen)
        {
            // メニュー操作の処理

            // Escキーで閉じる
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                // メニューを閉じる
                isHomeMenuOpen = false;
                // 表示を消す
                homeMenu.SetActive(false);
            }
        }

        // CookingMenuが開いている場合
        if (isCookingMenuOpen)
        {
            // Escキーで閉じる
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                // メニューを閉じる
                isCookingMenuOpen = false;
                // 表示を消す
                cookingMenu.SetActive(false);
            }
        }

    }

    // 移動処理
    private void FixedUpdate()
    {
        // HomeMenuかCookingMenuが開いている間
        if (isHomeMenuOpen || isCookingMenuOpen)
        {
            // 横移動を止める
            rb.velocity = new Vector2(
                0f,
                rb.velocity.y
            );
        }
        else
        {
            // 通常の移動
            rb.velocity = new Vector2(
                moveInput * moveSpeed,
                rb.velocity.y
            );
        }
    }

    // 近くにある建物を探す
    private void CheckNearbyBuilding()
    {
        // 近くの建物を一旦リセット
        nearbyBuilding = null;

        // プレイヤーの周囲にあるColliderを取得
        Collider2D[] colliders = Physics2D.OverlapCircleAll(
            transform.position,
            interactDistance
        );

        // 見つかったColliderを一つずつ確認
        foreach (Collider2D col in colliders)
        {
            // Colliderに付いているBuildingを取得
            Building building = col.GetComponent<Building>();

            // Buildingが見つかった場合
            if (building != null)
            {
                // 調べられる建物として保存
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

        // メニューが開いている場合
        if (isHomeMenuOpen || isCookingMenuOpen)
        {
            // 閉じる案内を表示
            GUI.Label(
                new Rect(20, 100, 300, 40),
                "Escキーで閉じる"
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
    public void RecoverHP(int amount)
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
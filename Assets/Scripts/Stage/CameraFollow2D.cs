using UnityEngine;

// ステージ用カメラ追従スクリプト。
// 使い方:
// 1. このファイルを Assets/Scripts/Stage/ に入れる
// 2. StageScene の Main Camera に Add Component -> Camera Follow 2D
// 3. 再生すると、JSONから生成された Player を自動で見つけて追いかける
//
// Player は StageLoader が生成するので、Inspector で割り当てなくてよい。
// ステージの端では、StageLoader のデータ (width / height) を見て
// カメラがステージの外へ行きすぎないよう止める。

public class CameraFollow2D : MonoBehaviour
{
    [Header("追いかける相手")]
    // 空なら名前が Player で始まるオブジェクトを自動で探す
    public Transform target;
    public string targetNamePrefix = "Player";

    [Header("追従の感じ")]
    // Player からどれだけずらして見るか (x: 先読み方向, y: 高さ)
    public Vector2 offset = new Vector2(2f, 1.5f);
    // 小さいほどゆっくり、大きいほどぴったり付いてくる
    public float smoothTime = 0.25f;
    // 進んでいる方向へ少し先を見る量
    public float lookAhead = 1.5f;

    [Header("ステージ端で止める")]
    public bool clampToStage = true;

    Camera cam;
    Rigidbody2D targetBody;
    Vector3 velocity;
    bool snapped;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void LateUpdate()
    {
        if (target == null)
        {
            FindTarget();
            if (target == null) return;
        }

        Vector3 goal = target.position + new Vector3(offset.x, offset.y, 0f);

        // 進んでいる方向を少し先に見る
        if (targetBody != null)
            goal.x += Mathf.Clamp(targetBody.linearVelocity.x * 0.25f, -lookAhead, lookAhead);

        goal.z = transform.position.z;
        goal = ClampToStage(goal);

        if (!snapped)
        {
            // 最初だけ一瞬で合わせる (スタート位置から始めるため)
            transform.position = goal;
            snapped = true;
            return;
        }

        transform.position = Vector3.SmoothDamp(transform.position, goal, ref velocity, smoothTime);
    }

    void FindTarget()
    {
        foreach (var go in FindObjectsByType<GameObject>(FindObjectsSortMode.None))
        {
            if (go.name.StartsWith(targetNamePrefix))
            {
                target = go.transform;
                targetBody = go.GetComponent<Rigidbody2D>();
                snapped = false;
                return;
            }
        }
    }

    Vector3 ClampToStage(Vector3 goal)
    {
        if (!clampToStage || cam == null || !cam.orthographic) return goal;

        var loader = FindFirstObjectByType<StageLoader>();
        if (loader == null || loader.CurrentData == null) return goal;

        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;
        float stageWidth = loader.CurrentData.width * loader.CurrentData.tileSize;
        float stageHeight = loader.CurrentData.height * loader.CurrentData.tileSize;

        // ステージが画面より小さい方向は、真ん中に固定する
        goal.x = stageWidth <= halfWidth * 2f
            ? stageWidth * 0.5f
            : Mathf.Clamp(goal.x, halfWidth, stageWidth - halfWidth);
        goal.y = stageHeight <= halfHeight * 2f
            ? stageHeight * 0.5f
            : Mathf.Clamp(goal.y, halfHeight, stageHeight - halfHeight);
        return goal;
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

// 魔獣食堂 Battle COOKING ステージエディタの書き出しJSONを読み込むスクリプト。
//
// 複数ステージの使い方:
// 1. エディタで書き出したJSONを Unity の Assets/Resources/Stages/ に入れる
//    例: Assets/Resources/Stages/stage-1-1.json
//        Assets/Resources/Stages/stage-1-2.json
// 2. 空の GameObject にこのスクリプトを付け、Inspector で
//    tilePrefabs / objectPrefabs にプレハブを割り当てる
// 3. ステージ選択画面のボタンで StageSelection.Region / StageNo を入れてから
//    ステージ用シーンへ移動する。再生時にその番号のJSONが読み込まれる
// 4. 同じシーンのまま切り替えたいときは LoadStage(地域, 番号) を呼ぶ
//
// 旧方式との互換: Inspector の stageJson にJSONが割り当てられていれば、
// 番号よりそちらを優先して読み込む (今までの単一ステージの使い方のまま)。

[Serializable]
public class StageData
{
    public string game;
    public int formatVersion;
    public string name;
    public int region;
    public int stageNo;
    public string recommendedDishEffect; // none / jump / speed / attack / heal
    public string unlockNote;
    public string memo;
    public int width;
    public int height;
    public int tileSize;
    // legend は辞書形式で JsonUtility では受けられないので書かない (無視される)
    public string[] tiles;               // 上段から下段の順。#=地面 W=壁・高台 F=落下する床 C=脆い壁 o=穴 .=空
    public StageObjectData[] objects;
}

[Serializable]
public class StageObjectData
{
    public string type;        // start, boss, tomato_slime, carrot_slime, potato_slime, onion_slime,
                               // white_fish, red_fish, boar, cow, pig,
                               // wheat, rosemary, olive, grass, chest
    public string label;       // 日本語表示名 (例: トマトスライム)
    public int x;              // 左から0始まり
    public int yFromTop;       // 上から0始まり
    public int yFromBottom;    // 下から0始まり。そのままY座標に使える
    public string note;        // 配置メモ (宝箱では中身)
}

// ステージ選択画面からステージ用シーンへ、選んだ番号を持っていくための置き場所。
// シーンをまたいでも消えない (static)。料理の DishCatalog.SelectedIndex と同じ考え方。
public static class StageSelection
{
    public static int Region = 1;
    public static int StageNo = 1;
}

public class StageLoader : MonoBehaviour
{
    [Header("旧方式 (割り当てると番号より優先)")]
    public TextAsset stageJson;

    [Header("番号で読む方式")]
    // Resources の中のフォルダ名。JSONは Assets/Resources/Stages/ に入れる
    public string resourcesFolder = "Stages";
    // StageSelection を使わず、Inspector の番号で固定したいときは false にする
    public bool useSelection = true;
    public int region = 1;
    public int stageNo = 1;

    [Serializable]
    public class TilePrefab
    {
        public string ch;          // "#", "W", "F", "C", "o"
        public GameObject prefab;
    }

    [Serializable]
    public class ObjPrefab
    {
        public string type;        // "start", "boss", "tomato_slime" など
        public GameObject prefab;
    }

    public TilePrefab[] tilePrefabs;
    public ObjPrefab[] objectPrefabs;

    // プレハブのピボットが中心なら 0.5f にする。左下が原点なら 0 のまま。
    public float pivotOffset = 0.5f;

    [Header("仮表示 (プレハブがまだないとき)")]
    // プレハブが割り当てられていない地形・オブジェクトを、色つき四角で仮表示する。
    // 本物のプレハブを割り当てれば、そちらが優先される。
    public bool usePlaceholderWhenNoPrefab = true;
    // 読み込み後に Main Camera をスタート位置へ寄せる (全体確認用)。
    public bool moveCameraToStart = true;

    // いま読み込んでいるステージのデータ (おすすめ料理や名前を画面に出すとき用)
    public StageData CurrentData { get; private set; }

    void Start()
    {
        if (stageJson != null)
        {
            BuildFromJson(stageJson.text);
        }
        else if (useSelection)
        {
            LoadStage(StageSelection.Region, StageSelection.StageNo);
        }
        else
        {
            LoadStage(region, stageNo);
        }
    }

    // 番号を指定してステージを読み込む。同じシーンでの切り替えにも使える。
    // 読めたら true、JSONがなければ false (前のステージはそのまま残る)。
    public bool LoadStage(int regionNo, int stageNumber)
    {
        string path = $"{resourcesFolder}/stage-{regionNo}-{stageNumber}";
        TextAsset json = Resources.Load<TextAsset>(path);
        if (json == null)
        {
            Debug.LogError($"ステージ {regionNo}-{stageNumber} のJSONがない。" +
                           $"Assets/Resources/{path}.json に入っているか確認してほしい。");
            return false;
        }

        region = regionNo;
        stageNo = stageNumber;
        BuildFromJson(json.text);
        return true;
    }

    // 前のステージで作ったものを全部消す。
    // 生成したタイルや敵は全部このオブジェクトの子にしてあるので、子を消すだけでよい。
    public void ClearStage()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;
            child.SetActive(false); // Destroy はフレーム終わりに効くので、先に隠して重なりを防ぐ
            Destroy(child);
        }
        CurrentData = null;
    }

    void BuildFromJson(string jsonText)
    {
        StageData data = JsonUtility.FromJson<StageData>(jsonText);
        if (data == null || data.tiles == null)
        {
            Debug.LogError("ステージJSONを読めなかった。書き出し形式が合っているか確認してほしい。");
            return;
        }

        ClearStage();
        CurrentData = data;

        var tileMap = new Dictionary<string, GameObject>();
        if (tilePrefabs != null)
            foreach (var t in tilePrefabs)
                if (t != null && !string.IsNullOrEmpty(t.ch)) tileMap[t.ch] = t.prefab;

        var objMap = new Dictionary<string, GameObject>();
        if (objectPrefabs != null)
            foreach (var o in objectPrefabs)
                if (o != null && !string.IsNullOrEmpty(o.type)) objMap[o.type] = o.prefab;

        // 地形タイル
        for (int row = 0; row < data.tiles.Length; row++)
        {
            string line = data.tiles[row];
            int y = data.height - 1 - row; // 上原点 -> 下原点
            for (int x = 0; x < line.Length; x++)
            {
                string ch = line[x].ToString();
                if (ch == ".") continue;
                var pos = new Vector3(x + pivotOffset, y + pivotOffset, 0) * data.tileSize;
                if (tileMap.TryGetValue(ch, out var p) && p != null)
                {
                    Instantiate(p, pos, Quaternion.identity, transform);
                }
                else if (usePlaceholderWhenNoPrefab)
                {
                    // 地面(#)と壁(W)は見た目だけ作り、当たり判定は後で横にまとめる。
                    // 1マスごとの判定だと継ぎ目に引っかかって歩行が止まるため。
                    CreatePlaceholder("Tile_" + ch, pos, data.tileSize, TileColor(ch),
                        ch != "o" && ch != "#" && ch != "W");
                }
            }
        }

        // 地面(#)と壁(W)の当たり判定を、横に続く分だけ1つの箱にまとめる。
        // 継ぎ目がなくなるので、歩いていて引っかかって止まることがなくなる。
        // プレハブが割り当てられたタイルは対象外 (プレハブ側の判定を使う)。
        for (int row = 0; row < data.tiles.Length; row++)
        {
            string line = data.tiles[row];
            int y = data.height - 1 - row;
            int runStart = -1;
            for (int x = 0; x <= line.Length; x++)
            {
                bool solid = x < line.Length
                    && (line[x] == '#' || line[x] == 'W')
                    && !(tileMap.TryGetValue(line[x].ToString(), out var tp) && tp != null);
                if (solid && runStart < 0) runStart = x;
                if (!solid && runStart >= 0)
                {
                    CreateMergedCollider(runStart, x - 1, y, data.tileSize);
                    runStart = -1;
                }
            }
        }

        // 敵・採取物・宝箱・スタート・ボス
        if (data.objects != null)
        {
            foreach (var o in data.objects)
            {
                var pos = new Vector3(o.x + pivotOffset, o.yFromBottom + pivotOffset, 0) * data.tileSize;
                if (objMap.TryGetValue(o.type, out var p) && p != null)
                {
                    Instantiate(p, pos, Quaternion.identity, transform);
                }
                else if (usePlaceholderWhenNoPrefab)
                {
                    float size = o.type == "boss" ? data.tileSize * 1.6f : data.tileSize * 0.8f;
                    CreatePlaceholder("Obj_" + o.type, pos, size, ObjectColor(o.type), false);
                }
                // start は主人公をその位置へ移動、chest は o.note が中身、などは type で分岐する
            }
        }

        if (moveCameraToStart) MoveCameraToStart(data);

        Debug.Log($"{data.name} 地域{data.region}-{data.stageNo} おすすめ:{data.recommendedDishEffect}");
    }

    void MoveCameraToStart(StageData data)
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Vector3 target = new Vector3(8f, data.height * 0.5f, cam.transform.position.z);
        if (data.objects != null)
            foreach (var o in data.objects)
                if (o.type == "start")
                    target = new Vector3(o.x + 6f, o.yFromBottom + 3f, cam.transform.position.z);
        cam.transform.position = target;
        if (cam.orthographic) cam.orthographicSize = 7f;
    }

    static Sprite placeholderSprite;

    static Sprite PlaceholderSprite()
    {
        if (placeholderSprite != null) return placeholderSprite;
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        placeholderSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        return placeholderSprite;
    }

    void CreatePlaceholder(string objectName, Vector3 pos, float size, Color color, bool solid)
    {
        var go = new GameObject(objectName);
        go.transform.SetParent(transform, false);
        go.transform.position = pos;
        go.transform.localScale = new Vector3(size, size, 1f);
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = PlaceholderSprite();
        renderer.color = color;
        if (solid)
        {
            go.AddComponent<BoxCollider2D>().sharedMaterial = NoFriction();
            // Player の接地判定 (GroundCheck) は Ground レイヤーを見る想定なので、
            // 仮表示の地面も同じレイヤーにする。これがないとジャンプできない。
            int groundLayer = LayerMask.NameToLayer("Ground");
            go.layer = groundLayer >= 0 ? groundLayer : 3;
        }
    }

    static PhysicsMaterial2D noFrictionMaterial;

    // 摩擦0の物理マテリアル。壁に張り付いて止まるのを防ぐ。
    static PhysicsMaterial2D NoFriction()
    {
        if (noFrictionMaterial == null)
            noFrictionMaterial = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
        return noFrictionMaterial;
    }

    void CreateMergedCollider(int xFrom, int xTo, int y, float tileSize)
    {
        var go = new GameObject("GroundCollider");
        go.transform.SetParent(transform, false);
        float width = (xTo - xFrom + 1) * tileSize;
        go.transform.position = new Vector3(
            (xFrom + (xTo - xFrom + 1) * 0.5f) * tileSize,
            (y + 0.5f) * tileSize, 0f);
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(width, tileSize);
        col.sharedMaterial = NoFriction();
        int groundLayer = LayerMask.NameToLayer("Ground");
        go.layer = groundLayer >= 0 ? groundLayer : 3;
    }

    static Color TileColor(string ch)
    {
        switch (ch)
        {
            case "#": return new Color(0.45f, 0.75f, 0.35f); // 地面: 緑
            case "W": return new Color(0.55f, 0.45f, 0.35f); // 壁・高台: 茶
            case "F": return new Color(0.95f, 0.80f, 0.35f); // 落下床: 黄
            case "C": return new Color(0.85f, 0.55f, 0.30f); // 脆い壁: 橙
            case "o": return new Color(0.25f, 0.25f, 0.30f); // 穴: 濃灰
            default: return Color.gray;
        }
    }

    static Color ObjectColor(string type)
    {
        switch (type)
        {
            case "start": return new Color(0.20f, 0.90f, 0.40f);
            case "boss": return new Color(0.75f, 0.20f, 0.85f);
            case "chest": return new Color(0.95f, 0.75f, 0.20f);
            case "tomato_slime": return new Color(0.95f, 0.30f, 0.25f);
            case "carrot_slime": return new Color(0.98f, 0.55f, 0.15f);
            case "potato_slime": return new Color(0.80f, 0.65f, 0.40f);
            case "onion_slime": return new Color(0.90f, 0.85f, 0.95f);
            case "white_fish": return new Color(0.85f, 0.92f, 1.00f);
            case "red_fish": return new Color(0.90f, 0.35f, 0.45f);
            case "boar": return new Color(0.45f, 0.30f, 0.20f);
            case "cow": return new Color(0.95f, 0.95f, 0.95f);
            case "pig": return new Color(0.98f, 0.70f, 0.80f);
            default: return new Color(0.60f, 0.90f, 0.55f); // 採取物など
        }
    }
}

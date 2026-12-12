using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// Excel「料理マスター」シートをCSV UTF-8で保存した recipes.csv から、
// DishCatalog が読む Assets/Resources/Cooking/recipes.json を作り直す。
// 使い方: recipes.csv を Assets/Data/ に入れ、
// メニュー Tools → Battle Cooking → 料理CSVからrecipes.jsonを作る を押すだけ。
// CSVの形: 1行目=項目名、2行目=日本語見出し(読み飛ばす)、3行目から料理データ。
// steps 列は「工程名|操作ID|回数」を ; でつないだ形。
// 操作ID: Cut / FryTiming / MixWheel / BoilKeys / RollAlternating / Hold
// category: Attack / Recovery / Other
public static class ImportRecipesCsv
{
    private const string CsvPath = "Assets/Data/recipes.csv";
    private const string JsonPath = "Assets/Resources/Cooking/recipes.json";

    [Serializable]
    private sealed class RecipeFile
    {
        public RecipeData[] recipes = Array.Empty<RecipeData>();
    }

    [Serializable]
    private sealed class RecipeData
    {
        public string name = "";
        public string description = "";
        public string ingredients = "";
        public int rarity = 1;
        public string tools = "";
        public string effect = "";
        public string accentHex = "#D9835B";
        public string category = "Other";
        public StepData[] steps = Array.Empty<StepData>();
    }

    [Serializable]
    private sealed class StepData
    {
        public string label = "";
        public string input = "Cut";
        public int mashCount = 1;
    }

    [MenuItem("Tools/Battle Cooking/料理CSVからrecipes.jsonを作る")]
    public static void Import()
    {
        if (!File.Exists(CsvPath))
        {
            EditorUtility.DisplayDialog("料理CSV取り込み",
                CsvPath + " が見つかりません。\nExcelの料理マスターシートをCSV UTF-8で保存して、Assets/Data/ に入れてください。", "OK");
            return;
        }

        var lines = File.ReadAllLines(CsvPath, Encoding.UTF8);
        if (lines.Length < 3)
        {
            EditorUtility.DisplayDialog("料理CSV取り込み", "CSVにデータ行がありません。", "OK");
            return;
        }

        var header = ParseCsvLine(lines[0].TrimStart('\uFEFF'));
        var col = new Dictionary<string, int>();
        for (int i = 0; i < header.Count; i++) col[header[i].Trim()] = i;

        var recipes = new List<RecipeData>();
        for (int r = 2; r < lines.Length; r++)
        {
            if (string.IsNullOrWhiteSpace(lines[r])) continue;
            var cells = ParseCsvLine(lines[r]);
            string Get(string key) =>
                col.TryGetValue(key, out var i) && i < cells.Count ? cells[i].Trim() : "";

            string name = Get("name");
            if (string.IsNullOrEmpty(name)) continue;

            var steps = new List<StepData>();
            foreach (var part in Get("steps").Split(';'))
            {
                var t = part.Trim();
                if (t.Length == 0) continue;
                var kv = t.Split('|');
                if (kv.Length != 3)
                {
                    Debug.LogWarning($"[料理CSV] {name} の工程の書き方が違います: \"{t}\" (工程名|操作ID|回数 の形にしてください)");
                    continue;
                }
                string input = kv[1].Trim();
                if (!Enum.TryParse<DishInputKind>(input, true, out _))
                {
                    Debug.LogWarning($"[料理CSV] {name} の操作IDが違います: \"{input}\" (Cut/FryTiming/MixWheel/BoilKeys/RollAlternating/Hold)");
                    continue;
                }
                steps.Add(new StepData
                {
                    label = kv[0].Trim(),
                    input = input,
                    mashCount = Math.Max(1, ParseInt(kv[2].Trim(), 1)),
                });
            }
            if (steps.Count == 0)
            {
                Debug.LogWarning($"[料理CSV] {name} は工程が空なので読み飛ばしました。");
                continue;
            }

            string category = Get("category");
            if (!Enum.TryParse<DishCategory>(category, true, out _)) category = "Other";

            recipes.Add(new RecipeData
            {
                name = name,
                description = Get("description"),
                ingredients = Get("ingredients"),
                rarity = Math.Max(1, ParseInt(Get("rarity"), 1)),
                tools = Get("tools"),
                effect = Get("effect"),
                accentHex = string.IsNullOrEmpty(Get("accentHex")) ? "#D9835B" : Get("accentHex"),
                category = category,
                steps = steps.ToArray(),
            });
        }

        if (recipes.Count == 0)
        {
            EditorUtility.DisplayDialog("料理CSV取り込み", "読み込める料理がありませんでした。Consoleの警告を見てください。", "OK");
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(JsonPath));
        string json = JsonUtility.ToJson(new RecipeFile { recipes = recipes.ToArray() }, true);
        // 前より料理が減ったときに古い内容が残らないよう、先に消してから書き直す。
        if (File.Exists(JsonPath)) File.Delete(JsonPath);
        File.WriteAllText(JsonPath, json, new UTF8Encoding(false));
        AssetDatabase.ImportAsset(JsonPath, ImportAssetOptions.ForceUpdate);
        AssetDatabase.Refresh();

        // 書き出したファイルが本当にこの件数になっているか読み戻して確かめる。
        var check = JsonUtility.FromJson<RecipeFile>(File.ReadAllText(JsonPath, Encoding.UTF8));
        int written = check != null && check.recipes != null ? check.recipes.Length : 0;
        var names = new List<string>();
        foreach (var recipe in recipes) names.Add(recipe.name);
        Debug.Log($"[料理CSV] {written} 件を書き出しました: " + string.Join(" / ", names));
        EditorUtility.DisplayDialog("料理CSV取り込み",
            $"完了しました。料理 {written} 件を {JsonPath} に書き出しました。\n" +
            string.Join(" / ", names) +
            "\n\n再生中だった場合は、一度止めてから再生し直してください。", "OK");
    }

    private static int ParseInt(string s, int fallback) =>
        int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : fallback;

    // ダブルクォートで囲まれたカンマ入りセルにも対応する簡易CSVパーサ
    private static List<string> ParseCsvLine(string line)
    {
        var cells = new List<string>();
        var sb = new StringBuilder();
        bool inQuotes = false;
        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                    else inQuotes = false;
                }
                else sb.Append(c);
            }
            else if (c == '"') inQuotes = true;
            else if (c == ',') { cells.Add(sb.ToString()); sb.Clear(); }
            else sb.Append(c);
        }
        cells.Add(sb.ToString());
        return cells;
    }
}

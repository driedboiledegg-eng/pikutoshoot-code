using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 地面タイルのセットアップを自動化するメニュー
//
// ①「レイヤーセットを作成（素材フォルダから）」
//    Assets/assets/ground/L1〜L4 の画像を読み込み、依頼書の既定値で
//    GroundLayerSet を作る（既にあれば素材だけ入れ直し、数値は残す）
// ②「シーンに地面タイルを追加」
//    開いているシーンに GroundTileGenerator を置き、
//    レイヤーセットと、隠す旧背景（MidLayer・SideDecorationLayer）を自動で割り当てる
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class GroundSetupMenu
{
    const string GroundRoot = "Assets/assets/ground";
    const string SetFolder = "Assets/Resources/GroundData";
    const string SetPath = SetFolder + "/Ground_Continent01_Forest.asset";

    // 層ごとの素材フォルダと既定値（依頼書 2-3）
    static readonly (string folder, System.Action<GroundLayerDef> preset)[] Layers =
    {
        ("L1_base", d =>
        {
            // 全面・シームレス・回転なし
            d.useNoise = false; d.density = 1f;
            d.randomRotate = false; d.randomFlip = false;
        }),
        ("L2_moss", d =>
        {
            // ノイズが中程度の場所に、広めに
            d.useNoise = true; d.noiseScale = 0.08f; d.octaves = 2;
            d.noiseMin = 0.45f; d.noiseMax = 0.62f; d.density = 0.35f;
            // ★ 斜め上視点の素材は回転すると草が横倒しになるので、反転だけにする
            d.randomRotate = false; d.randomFlip = true;
        }),
        ("L3_undergrowth", d =>
        {
            // ノイズが高い場所に、狭めに
            d.useNoise = true; d.noiseScale = 0.15f; d.octaves = 2;
            d.noiseMin = 0.66f; d.noiseMax = 1f; d.density = 0.35f;
            d.randomRotate = false; d.randomFlip = true;
        }),
        ("L4_decor", d =>
        {
            // ごくまばらに
            d.useNoise = false; d.density = 0.015f;
            d.randomRotate = false; d.randomFlip = true;
        }),
    };

    [MenuItem("Tools/地面タイル/レイヤーセットを作成（素材フォルダから）")]
    static void CreateLayerSet()
    {
        GroundLayerSet set = AssetDatabase.LoadAssetAtPath<GroundLayerSet>(SetPath);
        bool isNew = set == null;

        if (isNew)
        {
            if (!AssetDatabase.IsValidFolder(SetFolder))
            {
                Directory.CreateDirectory(SetFolder);
                AssetDatabase.Refresh();
            }
            set = ScriptableObject.CreateInstance<GroundLayerSet>();
        }

        for (int i = 0; i < Layers.Length; i++)
        {
            if (set.layers.Count <= i)
            {
                GroundLayerDef def = new GroundLayerDef { layerName = Layers[i].folder };
                Layers[i].preset(def);
                set.layers.Add(def);
            }
            // ★ 素材は毎回フォルダの中身で入れ直す（数値は残す）
            GroundLayerDef layer = set.layers[i];
            layer.sprites = LoadSprites($"{GroundRoot}/{Layers[i].folder}");
            ApplyPatternFromNames(layer);
        }

        if (isNew) AssetDatabase.CreateAsset(set, SetPath);
        EditorUtility.SetDirty(set);
        AssetDatabase.SaveAssets();

        Selection.activeObject = set;
        Debug.Log($"地面レイヤーセットを{(isNew ? "作成" : "更新")}しました：{SetPath}");
    }

    static List<Sprite> LoadSprites(string folder)
    {
        List<Sprite> sprites = new List<Sprite>();
        if (!AssetDatabase.IsValidFolder(folder)) return sprites;

        foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { folder }))
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid));
            if (sprite != null) sprites.Add(sprite);
        }
        sprites.Sort((a, b) => string.Compare(a.name, b.name, System.StringComparison.Ordinal));
        return sprites;
    }

    // ★ pixel_snap.py --split の出力（名前_r00_c00）なら、行数・列数を読み取って模様モードにする。
    //   名前順に並べてあるので、spritesは「模様ごと → 上の行から → 左から」の順になる
    static readonly System.Text.RegularExpressions.Regex SplitName =
        new System.Text.RegularExpressions.Regex(@"_r(\d+)_c(\d+)$");

    static void ApplyPatternFromNames(GroundLayerDef layer)
    {
        int maxRow = -1, maxCol = -1;
        foreach (Sprite sprite in layer.sprites)
        {
            var m = SplitName.Match(sprite.name);
            if (!m.Success)
            {
                // 分割タイルでない素材が混ざっていれば通常モード
                if (layer.IsPattern)
                {
                    layer.patternColumns = layer.patternRows = 1;
                    Debug.Log($"{layer.layerName}：分割タイル以外が含まれるため、模様モードを解除しました");
                }
                return;
            }
            maxRow = Mathf.Max(maxRow, int.Parse(m.Groups[1].Value));
            maxCol = Mathf.Max(maxCol, int.Parse(m.Groups[2].Value));
        }
        if (maxRow < 0) return;

        layer.patternColumns = maxCol + 1;
        layer.patternRows = maxRow + 1;
        layer.randomRotate = false;
        layer.randomFlip = false;
        Debug.Log($"{layer.layerName}：模様モード（{layer.patternColumns}×{layer.patternRows}枚）を設定しました");
    }

    [MenuItem("Tools/地面タイル/シーンに地面タイルを追加")]
    static void AddToScene()
    {
        GroundTileGenerator existing = Object.FindObjectOfType<GroundTileGenerator>();
        if (existing != null)
        {
            Selection.activeObject = existing.gameObject;
            Debug.Log("このシーンには既に GroundTileGenerator があります");
            return;
        }

        GroundLayerSet set = AssetDatabase.LoadAssetAtPath<GroundLayerSet>(SetPath);
        if (set == null)
        {
            CreateLayerSet();
            set = AssetDatabase.LoadAssetAtPath<GroundLayerSet>(SetPath);
        }

        GameObject obj = new GameObject("GroundTiles");
        Undo.RegisterCreatedObjectUndo(obj, "地面タイルを追加");

        GroundTileGenerator generator = obj.AddComponent<GroundTileGenerator>();
        generator.defaultLayerSet = set;
        generator.stageScrollManager = Object.FindObjectOfType<StageScrollManager>();

        // ★ 置き換える旧背景（見つかったものだけ）
        foreach (string name in new[] { "MidLayer", "SideDecorationLayer" })
        {
            GameObject legacy = GameObject.Find(name);
            if (legacy != null) generator.legacyBackgrounds.Add(legacy);
        }

        EditorSceneManager.MarkSceneDirty(obj.scene);
        Selection.activeObject = obj;
        Debug.Log($"GroundTiles を追加しました（隠す旧背景：{generator.legacyBackgrounds.Count}件）。シーンを保存してください");
    }
}

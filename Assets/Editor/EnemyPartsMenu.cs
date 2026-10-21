using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 部品に分けた敵の絵を、敵の Prefab に取り込むメニュー
//
// 「Tools/敵/部品の見た目を取り込む（見回り兵）」
//   Tools/build_enemy_parts.py が作った Assets/assets/enemies/<名前>/（組み上げた姿・parts/・layout.json）を読み、
//   ・体の絵（Circle）を「組み上げた姿」にし、体の中心が当たり判定の中心に来るよう下へずらす
//   ・EnemyPartsVisual を付けて、部品の絵・位置・順番・役割を書き込む
//   ・赤い目の位置を、兜の暗がりに合わせる（EnemyVisualController の overrideEyeAnchor）
// 何度実行してもよい（毎回入れ直す）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class EnemyPartsMenu
{
    const string EnemyArt = "Assets/assets/enemies";
    const string EnemyPrefabs = "Assets/Prefab/Enemy";
    const float PixelsPerUnit = 32f;

    [System.Serializable]
    class Layout
    {
        public string name;
        public int width, height;
        public LayoutPart[] parts;
        public float[] eye;
    }

    [System.Serializable]
    class LayoutPart
    {
        public string name, role;
        public int order;
        public float x, y;
    }

    [MenuItem("Tools/敵/部品の見た目を取り込む（見回り兵）")]
    static void PatrolGuard() => Apply("patrol_guard", "見回り兵_槍", "見回り兵_弓");

    static void Apply(string artName, params string[] prefabNames)
    {
        string folder = $"{EnemyArt}/{artName}";
        string layoutPath = $"{folder}/layout.json";
        if (!File.Exists(layoutPath))
        {
            Debug.LogError($"部品の配置が見つかりません：{layoutPath}（先に python3 Tools/build_enemy_parts.py を実行）");
            return;
        }
        Layout layout = JsonUtility.FromJson<Layout>(File.ReadAllText(layoutPath));
        Sprite assembled = AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/{artName}_00.png");
        if (assembled == null)
        {
            Debug.LogError($"組み上げた姿が見つかりません：{folder}/{artName}_00.png（Unity の取り込みが終わってから実行）");
            return;
        }

        List<EnemyPartsVisual.Part> parts = new List<EnemyPartsVisual.Part>();
        foreach (LayoutPart lp in layout.parts)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/parts/{lp.name}.png");
            if (sprite == null)
            {
                Debug.LogWarning($"部品の絵が見つかりません：{folder}/parts/{lp.name}.png");
                continue;
            }
            parts.Add(new EnemyPartsVisual.Part
            {
                name = lp.name,
                sprite = sprite,
                offset = new Vector2(lp.x, lp.y),
                order = lp.order,
                role = ParseRole(lp.role),
            });
        }

        foreach (string prefabName in prefabNames)
        {
            string path = $"{EnemyPrefabs}/{prefabName}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                Debug.LogWarning($"敵が見つかりません：{path}");
                continue;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            SpriteRenderer body = FindBody(root);
            if (body == null)
            {
                Debug.LogWarning($"{prefabName}：体の絵（Circle）が見つかりません");
                PrefabUtility.UnloadPrefabContents(root);
                continue;
            }

            // 体の絵を組み上げた姿に。足元ピボットなので、絵の中心が当たり判定の中心（ルート）に来るよう下げる
            body.sprite = assembled;
            Vector3 lp0 = body.transform.localPosition;
            body.transform.localPosition = new Vector3(lp0.x, -layout.height / 2f / PixelsPerUnit, lp0.z);

            EnemyPartsVisual visual = root.GetComponent<EnemyPartsVisual>();
            if (visual == null) visual = root.AddComponent<EnemyPartsVisual>();
            visual.body = body;
            visual.parts = new List<EnemyPartsVisual.Part>(parts);

            // 赤い目：兜の暗がりへ
            if (layout.eye != null && layout.eye.Length == 2)
            {
                EnemyVisualController ev = root.GetComponent<EnemyVisualController>();
                if (ev == null) ev = root.AddComponent<EnemyVisualController>();
                ev.overrideEyeAnchor = true;
                ev.eyeAnchor = new Vector2(layout.eye[0], layout.eye[1]);
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log($"{prefabName}：部品の見た目（{artName}、部品{parts.Count}つ）を取り込みました");
        }
        AssetDatabase.SaveAssets();
    }

    // 体の絵：Circle という名前の SpriteRenderer（無ければ、敵の層でいちばん大きい絵）
    static SpriteRenderer FindBody(GameObject root)
    {
        SpriteRenderer best = null;
        float largest = 0f;
        foreach (SpriteRenderer sr in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.gameObject.name == "Circle") return sr;
            if (sr.sortingLayerID != SortingLayer.NameToID("Enemy") || sr.sprite == null) continue;
            float area = sr.sprite.bounds.size.x * sr.sprite.bounds.size.y;
            if (area > largest) { largest = area; best = sr; }
        }
        return best;
    }

    static EnemyPartsVisual.Role ParseRole(string role) => role switch
    {
        "head" => EnemyPartsVisual.Role.Head,
        "shoulder" => EnemyPartsVisual.Role.Shoulder,
        "hand" => EnemyPartsVisual.Role.Hand,
        "skirt" => EnemyPartsVisual.Role.Skirt,
        "hang" => EnemyPartsVisual.Role.Hang,
        _ => EnemyPartsVisual.Role.Body,
    };
}

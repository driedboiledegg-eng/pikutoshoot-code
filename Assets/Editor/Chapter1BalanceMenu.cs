using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 1章の敵を整えるメニュー（値・Wave はすべて【仮】。docs/DESIGN.md「武器の個性」）
//
// 「Tools/ストーリー/1章の敵を整える（同じ武器・武器持ちを減らす）」
//   ① 敵とプレイヤーは同じ武器を使う：鍬・手斧・門番の槍は、敵も「投げる」武器にする
//      （敵用の武器データを遠距離にし、農民・木こり・村の門番の近接の部品を、遠距離の部品に付け替える）。
//      粗末な槍（0章）は、0章の遠近の説明のため、敵もプレイヤーも近接のまま。
//   ② 奪える武器があふれていたので、武器を持つ敵をかなり減らす。数合わせは武器を持たない「名もなき民」。
//      1つのステージで武器を持つ敵は2〜3体だけにし、序盤ほど敵の数も少なくする。
// 「1章を作成」のメニューの後に実行する。何度実行しても同じ結果になる（Wave は毎回作り直す）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter1BalanceMenu
{
    const string WeaponFolder = "Assets/Resources/WeaponData/Chapter1";
    const string EnemyFolder = "Assets/Prefab/Enemy";
    const string StageFolder = "Assets/Resources/StageData";
    const string RangedEnemyTemplate = "Assets/Prefab/Enemy/見回り兵_弓.prefab";   // 2026-10-23 弓兵（部品の動きの前の敵）は消した   // 遠距離の部品（EnemyWeapon）の設定の手本

    [MenuItem("Tools/ストーリー/1章の敵を整える（同じ武器・武器持ちを減らす）")]
    static void Apply()
    {
        // ━━━ ① 敵も投げる ━━━
        // 敵は、プレイヤーより遅い弾・長い間隔にする（よけられるように）
        WeaponData hoe = Thrown("E_Hoe", "P_Hoe", 5.0f, 0.4f, 1.5f, 2.0f, 4.5f);
        WeaponData axe = Thrown("E_HandAxe", "P_HandAxe", 5.0f, 0.3f, 1.2f, 1.5f, 5.5f);
        WeaponData gateSpear = Thrown("E_GateSpear", "P_GateSpear", 6.0f, 0.3f, 1.0f, 1.4f, 7f);

        ToRanged("農民", hoe);
        ToRanged("木こり", axe);
        ToRanged("村の門番", gateSpear);

        // ━━━ ② Wave：武器を持つ敵は少なく。数合わせは名もなき民 ━━━
        GameObject people = Load("名もなき民");
        GameObject farmer = Load("農民");          // 鍬（投げる）
        GameObject cutter = Load("農民");          // 2026-10-23 草刈り（部品の動きの前の敵）は消したので農民で
        GameObject herder = Load("木こり");        // 2026-10-23 牧夫（同上）は消したので木こりで
        GameObject woodcutter = Load("木こり");    // 手斧（投げる）
        GameObject teller = Load("占い師");        // ファイヤーボール（武器なし）
        GameObject cleric = Load("聖職者");        // ヒール（武器なし）
        GameObject gatekeeper = Load("村の門番");  // 門番の槍（投げる）
        GameObject chief = Load("村長");           // 木剣（近接）
        GameObject beastmaster = Load("魔族の動物使い");
        if (people == null) return;

        // ① 森の入口：いちばん少なく。武器持ちは鍬・鎌の2体だけ
        Rebuild("Stage1_Data", st =>
        {
            Wave(st, "畑の外れ", 2.6f, 0.45f, (people, 2));
            Wave(st, "草むら", 2.4f, 0.5f, (people, 2), (farmer, 1));
            Wave(st, "牧草地", 2.2f, 0.5f, (people, 2), (cutter, 1));
        });
        // ② 石橋の関：手斧・熊手。占い師が初めて出る
        Rebuild("Stage2_Data", st =>
        {
            Wave(st, "石橋", 2.4f, 0.45f, (people, 3));
            Wave(st, "木こり", 2.3f, 0.5f, (people, 2), (woodcutter, 1));
            Wave(st, "占い師", 2.1f, 0.5f, (people, 2), (herder, 1), (teller, 1));
        });
        // ③ 大門：鍬と、中ボスの門番（投げ槍）
        Rebuild("Stage3_Data", st =>
        {
            Wave(st, "門の前", 2.3f, 0.45f, (people, 3), (teller, 1));
            Wave(st, "聖職者", 2.2f, 0.5f, (people, 2), (cleric, 1), (farmer, 1));
            Wave(st, "門番", 2f, 0.4f, (gatekeeper, 1), (people, 2), (cleric, 1));
        });
        // ④ 村の広場：鎌と、ボスの村長（木剣）
        Rebuild("Stage4_Data", st =>
        {
            Wave(st, "広場", 2.2f, 0.45f, (people, 3), (cutter, 1));
            Wave(st, "人だかり", 2.1f, 0.5f, (people, 3), (cleric, 1));
            Wave(st, "村長", 2f, 0.4f, (chief, 1), (people, 2), (teller, 1));
        });
        // ⑤ 森の奥：熊手・手斧と、動物使い
        Rebuild("Stage5_Data", st =>
        {
            Wave(st, "森の小道", 2.2f, 0.45f, (people, 3), (herder, 1));
            Wave(st, "獣の気配", 2f, 0.5f, (people, 2), (woodcutter, 1), (teller, 1));
            Wave(st, "動物使い", 2f, 0.4f, (beastmaster, 1), (people, 2));
        });

        AssetDatabase.SaveAssets();
        Debug.Log("1章の敵を整えました（鍬・手斧・門番の槍を敵も投げる／武器を持つ敵を減らした。値は【仮】）");
    }

    // 敵用の武器を「投げる」遠距離にする。弾と回転はプレイヤー用（P_～）と同じ
    static WeaponData Thrown(string enemyFile, string playerFile, float range,
                             float firing, float postFire, float charging, float projectileSpeed)
    {
        WeaponData enemy = AssetDatabase.LoadAssetAtPath<WeaponData>($"{WeaponFolder}/{enemyFile}.asset");
        WeaponData player = AssetDatabase.LoadAssetAtPath<WeaponData>($"{WeaponFolder}/{playerFile}.asset");
        if (enemy == null || player == null)
        {
            Debug.LogWarning($"武器が見つかりません：{enemyFile} / {playerFile}（先に「1章を作成」と「0章・1章の武器に個性を付ける」を実行）");
            return enemy;
        }
        if (player.projectilePrefab == null)
            Debug.LogWarning($"{playerFile} に弾がありません（先に「Tools/武器/0章・1章の武器に個性を付ける」を実行）");

        enemy.moveType = WeaponMoveType.Ranged;
        enemy.rangedMotion = RangedMotion.Throw;
        enemy.projectilePrefab = player.projectilePrefab;
        enemy.projectileSpinSpeed = player.projectileSpinSpeed;
        enemy.projectileSpeed = projectileSpeed;
        enemy.attackRange = range;
        enemy.firingDuration = firing;
        enemy.postFireDuration = postFire;
        enemy.chargingDuration = charging;
        EditorUtility.SetDirty(enemy);
        return enemy;
    }

    // 敵の近接の部品（EnemyMeleeWeapon）を外して、遠距離の部品（EnemyWeapon）を付ける
    static void ToRanged(string enemyName, WeaponData weapon)
    {
        if (weapon == null) return;
        string path = $"{EnemyFolder}/{enemyName}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
        {
            Debug.LogWarning($"敵が見つかりません：{path}");
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        Vector2 offset = new Vector2(0.5f, 0f);
        foreach (EnemyMeleeWeapon melee in root.GetComponentsInChildren<EnemyMeleeWeapon>(true))
        {
            if (melee.weaponData != null && melee.weaponData.weaponType == WeaponType.Defense) continue;   // 盾は残す
            offset = melee.weaponOffset;
            Object.DestroyImmediate(melee);
        }

        EnemyWeapon ranged = root.GetComponent<EnemyWeapon>();
        if (ranged == null)
        {
            ranged = root.AddComponent<EnemyWeapon>();
            // 弓兵の遠距離の部品の設定を手本に写す（武器のデータ以外の細かい値）
            GameObject template = AssetDatabase.LoadAssetAtPath<GameObject>(RangedEnemyTemplate);
            EnemyWeapon sample = template != null ? template.GetComponent<EnemyWeapon>() : null;
            if (sample != null) EditorUtility.CopySerialized(sample, ranged);
        }
        ranged.weaponData = weapon;
        ranged.attackRange = weapon.attackRange;
        ranged.weaponOffset = offset;

        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }

    static GameObject Load(string enemyName)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}/{enemyName}.prefab");
        if (prefab == null) Debug.LogWarning($"敵が見つかりません：{enemyName}（先に「1章を作成」を実行）");
        return prefab;
    }

    // ステージの Wave を作り直す（名前・説明・報酬などはそのまま）
    static void Rebuild(string file, System.Action<StageData> fillWaves)
    {
        StageData stage = AssetDatabase.LoadAssetAtPath<StageData>($"{StageFolder}/{file}.asset");
        if (stage == null)
        {
            Debug.LogWarning($"ステージが見つかりません：{file}（先に「1章を作成」を実行）");
            return;
        }
        stage.waves.Clear();
        stage.enemies.Clear();
        fillWaves(stage);
        Chapter0SetupMenu.FillEnemyList(stage);
        EditorUtility.SetDirty(stage);
    }

    static void Wave(StageData stage, string name, float interval, float scroll, params (GameObject, int)[] entries)
    {
        List<(GameObject, int)> valid = new List<(GameObject, int)>();
        foreach ((GameObject, int) e in entries)
            if (e.Item1 != null) valid.Add(e);
        stage.waves.Add(Chapter0SetupMenu.NewWave(name, interval, scroll, false, valid.ToArray()));
    }
}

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
//   ② （以前は古い5ステージの Wave も作り直していた。古いステージは 2026-10-23 に消した）
// 「1章を作成」のメニューの後に実行する。何度実行しても同じ結果になる（Wave は毎回作り直す）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter1BalanceMenu
{
    const string WeaponFolder = "Assets/Resources/WeaponData/Chapter1";
    const string EnemyFolder = "Assets/Prefab/Enemy";
    const string RangedEnemyTemplate = "Assets/Prefab/Enemy/見回り兵_弓.prefab";   // 2026-10-23 弓兵（部品の動きの前の敵）は消した   // 遠距離の部品（EnemyWeapon）の設定の手本

    [MenuItem("Tools/ストーリー/1章の敵を整える（同じ武器・武器持ちを減らす）")]
    static void Apply()
    {
        // ━━━ ① 敵も投げる ━━━
        // 敵は、プレイヤーより遅い弾・長い間隔にする（よけられるように）
        WeaponData hoe = Thrown("E_Hoe", "P_Hoe", 5.0f, 0.4f, 1.5f, 2.0f, 4.5f);
        WeaponData axe = Thrown("E_HandAxe", "P_HandAxe", 5.0f, 0.3f, 1.2f, 1.5f, 5.5f);
        WeaponData gateSpear = Thrown("E_GateSpear", "P_GateSpear", 5.5f, 0.24f, 1.5f, 2.46f, 7f);   // ★ 2026-12-08 球を遅く（14→7。速くて盾をすり抜けた）・攻撃の間隔 3.3→4.2 秒
        if (gateSpear != null) gateSpear.bigShotPower = 1f;   // ★ 2026-12-08 3 本目の大槍も威力は同じ（2 倍だと弾の力が盾を上回って抜けた。絵の大きさはそのまま）

        ToRanged("農民", hoe);
        ToRanged("木こり", axe);
        ToRanged("村の門番", gateSpear);

        // ━━━ ② 以前は、古い1章の5ステージ（Stage1〜5_Data）の Wave をここで作り直していた。
        //   2026-10-23：古い5ステージは消した（今の1章は C1_Stage01〜12。Wave は「1章の12ステージを作る」のメニュー）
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
}

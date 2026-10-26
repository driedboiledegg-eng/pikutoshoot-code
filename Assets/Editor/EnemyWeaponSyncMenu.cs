using UnityEditor;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 敵の武器を、プレイヤーの武器とまったく同じ仕様にする（2026-10-25）
//
// 「Tools/武器/敵の武器をプレイヤーと同じにする」
//   ・敵用の武器（E_～。奪うと手に入る P_～ が stealResult にある物）に、P_～ の中身を写す（レベルごとの威力の数値だけは敵用のまま）
//     （種類・動き・回数・間隔・射程・弾・レベルごとの威力…）。名前・説明・奪える物・奪える確率だけは敵用のまま
//   ・近接と遠距離が入れ替わった武器（手斧＝近接に、熊手＝遠距離に）は、その武器を持つ敵の部品
//     （EnemyMeleeWeapon ⇔ EnemyWeapon）も付け替える
// 武器の値を変えた後（「0章・1章の武器に個性を付ける」の後）に実行する。何度実行しても同じ結果になる。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class EnemyWeaponSyncMenu
{
    const string EnemyFolder = "Assets/Prefab/Enemy";
    const string RangedTemplate = "Assets/Prefab/Enemy/見回り兵_弓.prefab";
    const string MeleeTemplate = "Assets/Prefab/Enemy/見回り兵_槍.prefab";

    [MenuItem("Tools/武器/敵の武器をプレイヤーと同じにする")]
    static void Apply()
    {
        int copied = 0, swapped = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:WeaponData", new[] { "Assets/Resources/WeaponData" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            WeaponData enemy = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
            if (enemy == null || !enemy.name.StartsWith("E_") || enemy.stealResult == null) continue;
            CopyFromPlayer(enemy, enemy.stealResult);
            copied++;
        }
        AssetDatabase.SaveAssets();

        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { EnemyFolder }))
            if (FixComponents(AssetDatabase.GUIDToAssetPath(guid))) swapped++;

        AssetDatabase.SaveAssets();
        Debug.Log($"敵の武器をプレイヤーと同じにしました（武器 {copied} 個、部品を付け替えた敵 {swapped} 体）");
    }

    static void CopyFromPlayer(WeaponData enemy, WeaponData player)
    {
        string name = enemy.weaponName, desc = enemy.description;
        WeaponData steal = enemy.stealResult;
        float chance = enemy.stealChance;
        string assetName = enemy.name;

        // ★ 2026-10-25：威力（レベルごとの数値）は敵用のまま。プレイヤーは「装備している武器の基礎攻撃力の合計 × 参照率」、
        //   敵は「武器の基礎攻撃力 ＋ 敵の基礎攻撃力 × 参照率」と計算が違うので、同じ数値を写すと敵の一撃が大きく変わる
        WeaponLevelData[] enemyLevels = enemy.levelData;
        EditorUtility.CopySerialized(player, enemy);
        if (enemyLevels != null && enemyLevels.Length > 0) enemy.levelData = enemyLevels;

        enemy.name = assetName;
        enemy.weaponName = name;
        enemy.description = desc;
        enemy.stealResult = steal;
        enemy.stealChance = chance;
        EditorUtility.SetDirty(enemy);
    }

    // 敵の武器の部品が、武器の種類（近接・遠距離）と合っていなければ付け替える
    static bool FixComponents(string path)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        bool changed = false;

        foreach (EnemyMeleeWeapon melee in root.GetComponentsInChildren<EnemyMeleeWeapon>(true))
        {
            if (melee.weaponData == null || melee.weaponData.moveType == WeaponMoveType.Melee) continue;
            WeaponData data = melee.weaponData;
            Vector2 offset = melee.weaponOffset;
            GameObject owner = melee.gameObject;
            Object.DestroyImmediate(melee);
            EnemyWeapon ranged = owner.AddComponent<EnemyWeapon>();
            CopyTemplate(RangedTemplate, ranged);
            ranged.weaponData = data;
            ranged.attackRange = data.attackRange;
            ranged.weaponOffset = offset;
            changed = true;
        }

        foreach (EnemyWeapon ranged in root.GetComponentsInChildren<EnemyWeapon>(true))
        {
            if (ranged.weaponData == null || ranged.weaponData.moveType != WeaponMoveType.Melee) continue;
            WeaponData data = ranged.weaponData;
            Vector2 offset = ranged.weaponOffset;
            GameObject owner = ranged.gameObject;
            Object.DestroyImmediate(ranged);
            EnemyMeleeWeapon melee = owner.AddComponent<EnemyMeleeWeapon>();
            CopyTemplate(MeleeTemplate, melee);
            melee.weaponData = data;
            melee.attackRange = data.attackRange;
            melee.weaponOffset = offset;
            changed = true;
        }

        if (changed) PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
        return changed;
    }

    // 手本の敵の部品の細かい値（ヒットの演出など）を写す
    static void CopyTemplate<T>(string templatePath, T target) where T : Component
    {
        GameObject template = AssetDatabase.LoadAssetAtPath<GameObject>(templatePath);
        T sample = template != null ? template.GetComponentInChildren<T>(true) : null;
        if (sample != null) EditorUtility.CopySerialized(sample, target);
    }
}

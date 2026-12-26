using UnityEditor;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 0章を作り直す（2026-10-23、docs/CHAPTER0_PLAN.md）
//
// 「Tools/ストーリー/0章を作り直す」
//   ・盾兵：槍の見回り兵（部品の見た目）を元に作る。持つのは粗末な木の盾（敵）。部品の動きの前の盾持ちの村人・見回りの長は消した
//   ・石：射程を短く、軌道を小さく（近づかれる前に倒せるが、弓には届かない）
//   ・3つのステージの Wave を作り直す（毎回上書き）
//     ① 目覚め（名もなき民1・倒れない）→ 石（名もなき民3）→ 猪（猪1：幻猪の突進を落とす。2026-11-15）→ 弓（弓の見回り兵1：弓を落とす）
//     ② 外れ（名もなき民3・弓1）→ うさぎ（名もなき民2・野うさぎ1：脱兎を落とす）→ 槍と盾（槍の見回り兵1・盾兵1：槍と盾を落とす）
//     ③ 矢（弓2・名もなき民2：盾で矢を消す）→ 槍（槍2・名もなき民1：盾で槍を受け止める）→ 見回り兵（ボスの演出つきの弓の見回り兵）
//   ・何を落とすかは Wave ではなく、0章の決まり（EnemyController：持っていない物だけ必ず落とす。ほかは落とさない）で決まる
// 何度実行してもよい。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter0RebuildMenu
{
    const string EnemyFolder = "Assets/Prefab/Enemy";
    const string WeaponFolder = "Assets/Resources/WeaponData/Chapter0";
    const string Chapter0Folder = "Assets/Resources/Chapter0";
    const string ProfileShield = "Assets/Resources/StoryData/Profile_ShieldVillager.asset";
    const string HealSkillPath = "Assets/Resources/SkillData/HealSkill_Data.asset";

    [MenuItem("Tools/ストーリー/0章を作り直す（2026-10-23）")]
    static void Rebuild()
    {
        // ─── 石：射程を短く、軌道を小さく ───
        WeaponData stone = Load<WeaponData>($"{WeaponFolder}/P_Stone.asset");
        if (stone != null)
        {
            stone.attackRange = 4f;     // 2026-10-25：2.8→3.7。2026-11-05：アセットは 4.81 になっていたのを 4 に（溜めの最中に普通の弾を撃ってしまい、溜め撃ちが分かりにくかった）
            stone.defaultRadius = 0.6f;
            stone.altRadius = 1.3f;
            EditorUtility.SetDirty(stone);
        }

        // ─── 敵 ───
        GameObject nameless = Load<GameObject>($"{EnemyFolder}/名もなき民.prefab");
        GameObject bow = Load<GameObject>($"{EnemyFolder}/見回り兵_弓.prefab");
        GameObject chief = Load<GameObject>($"{EnemyFolder}/見回りの長.prefab");   // ★ 2026-12-26 弓の見回り兵の写し（HP・名前・人物の記録だけ違う）
        GameObject spear = Load<GameObject>($"{EnemyFolder}/見回り兵_槍.prefab");
        GameObject boar = Load<GameObject>($"{EnemyFolder}/猪.prefab");
        GameObject hare = Load<GameObject>($"{EnemyFolder}/野うさぎ.prefab");
        GameObject shield = CreateShieldSoldier(spear);

        // ─── ステージ ───
        StageData s1 = Load<StageData>($"{Chapter0Folder}/Stage0_Data.asset");
        StageData s2 = Load<StageData>($"{Chapter0Folder}/Stage0_2_Data.asset");
        StageData s3 = Load<StageData>($"{Chapter0Folder}/Stage0_3_Data.asset");

        if (s1 != null)
        {
            s1.waves.Clear();
            s1.waves.Add(Chapter0SetupMenu.NewWave("目覚め", 1f, 0.35f, false, (nameless, 1)));
            // ★ 2026-12-26 長押し（囲まれる）→ 奪う（弓）。並び方・待ち方は Chapter0Tutorial.Stage1 が決める（波の順番を変えたら、そちらも直す）
            s1.waves.Add(Chapter0SetupMenu.NewWave("ひとりずつ", 2.5f, 0.4f, false, (nameless, 2)));
            s1.waves.Add(Chapter0SetupMenu.NewWave("囲まれる", 0.1f, 0.4f, false, (nameless, 5)));
            s1.waves.Add(Chapter0SetupMenu.NewWave("もう一度", 0.1f, 0.4f, false, (nameless, 4)));
            s1.waves.Add(Chapter0SetupMenu.NewWave("弓", 2f, 0.4f, false, (bow, 1)));
            s1.waves.Add(Chapter0SetupMenu.NewWave("遠い敵", 0.1f, 0.4f, false, (nameless, 3)));
            s1.weaponPickups.RemoveAll(p => p.weapon == stone);
            Finish(s1, null);
        }
        if (s2 != null)
        {
            s2.waves.Clear();
            // ★ 2026-12-26 スキル（猪から奪う → 1 列 → 狙う）。並び方・待ち方は Chapter0Tutorial.Stage2 が決める（波の順番を変えたら、そちらも直す）
            s2.waves.Add(Chapter0SetupMenu.NewWave("猪", 1f, 0.4f, false, (boar, 1)));
            s2.waves[0].fastForwardDistance = 0f;   // 次の列も、船の間から出てくる（地面を進めない）
            s2.waves.Add(Chapter0SetupMenu.NewWave("一列", 0.1f, 0.4f, false, (nameless, 4)));
            s2.waves.Add(Chapter0SetupMenu.NewWave("狙う", 0.1f, 1.3f, false, (nameless, 4)));
            s2.waves.Add(Chapter0SetupMenu.NewWave("うさぎ", 2.2f, 0.45f, false, (nameless, 2), (hare, 1)));
            s2.waves.Add(Chapter0SetupMenu.NewWave("槍と盾", 2f, 0.45f, false, (spear, 1), (shield, 1), (nameless, 1)));
            Finish(s2, null);
        }
        if (s3 != null)
        {
            s3.waves.Clear();
            s3.waves.Add(Chapter0SetupMenu.NewWave("矢", 2.4f, 0.4f, false, (bow, 2), (nameless, 2)));
            s3.waves.Add(Chapter0SetupMenu.NewWave("槍", 2.2f, 0.45f, false, (spear, 2), (nameless, 1)));
            // ★ 2026-11-16 ボスの波は 1 体だけ（溜め撃ちの案内で、ほかの敵に攻撃が吸われる・「遠くの敵を狙う」などの個性でボスを撃たないことがあった）
            WaveData boss = Chapter0SetupMenu.NewWave("見回りの長", 2f, 0.4f, true, (chief, 1));
            boss.specialWaveText = "見回りの長";
            s3.waves.Add(boss);
            Finish(s3, Load<SkillData>(HealSkillPath));
        }

        AssetDatabase.SaveAssets();
        Debug.Log("0章を作り直しました（盾兵・石の射程・3ステージのWave）。docs/CHAPTER0_PLAN.md");
    }

    static void Finish(StageData stage, SkillData grantSkill)
    {
        stage.homeEquipWeapon = null;     // ホームでの装備はチュートリアル（HomeTutorial）が案内する
        stage.grantSkill = grantSkill;
        stage.enemies.Clear();
        Chapter0SetupMenu.FillEnemyList(stage);
        EditorUtility.SetDirty(stage);
    }

    // 盾兵：槍の見回り兵（部品の見た目）を写し、持つ物を盾に、硬く遅くする
    static GameObject CreateShieldSoldier(GameObject spearPatrol)
    {
        string path = $"{EnemyFolder}/盾兵.prefab";
        if (Load<GameObject>(path) == null)
        {
            if (spearPatrol == null) { Debug.LogError("槍の見回り兵が無いので、盾兵を作れません"); return null; }
            AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(spearPatrol), path);
            AssetDatabase.ImportAsset(path);
        }
        WeaponData enemyShield = Load<WeaponData>($"{WeaponFolder}/E_CrudeShield.asset");
        GameObject contents = PrefabUtility.LoadPrefabContents(path);
        foreach (EnemyMeleeWeapon w in contents.GetComponentsInChildren<EnemyMeleeWeapon>(true))
            if (enemyShield != null) w.weaponData = enemyShield;
        EnemyController ec = contents.GetComponent<EnemyController>();
        if (ec != null)
        {
            EnemyProfile p = Load<EnemyProfile>(ProfileShield);
            if (p != null) ec.profile = p;
            ec.maxHP = 55f;
            ec.moveSpeed = 0.5f;
            ec.goldDrop = 12;
            ec.dropItems.Clear();
            ec.dropSkills.Clear();
        }
        contents.name = "盾兵";
        PrefabUtility.SaveAsPrefabAsset(contents, path);
        PrefabUtility.UnloadPrefabContents(contents);
        return Load<GameObject>(path);
    }

    static T Load<T>(string path) where T : Object
    {
        T a = AssetDatabase.LoadAssetAtPath<T>(path);
        if (a == null) Debug.LogWarning($"見つかりません：{path}");
        return a;
    }
}

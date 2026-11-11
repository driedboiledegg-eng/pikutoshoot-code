using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 1章に後から足す敵（2026-11-10）：羊飼い（投石紐 E1_Sling）・見張り番（投石器 E1_SlingStaff）
//   投石紐・投石器は持つ敵がいなかったので、どこでも手に入らなかった（TEST_CHECKLIST その155）。
//
// 「Tools/ストーリー/1章の羊飼い・見張り番を作る（投石紐・投石器）」
//   絵：docs/CHAPTER1_PROMPTS.md → python3 Tools/build_enemy_parts.py Tools/enemy_parts/shepherd.json（watchman.json）
//   ① 敵の Prefab を作る（Chapter0SetupMenu.CreateEnemy。絵が無ければ作らない）、部品の見た目を取り込む
//   ② 1章のステージの Wave に足す（既にあるステージのデータに足すだけ。Wave は作り直さない）
//      羊飼い：5 村の畑「干し草」・6 市の立つ広場「人だかり」　見張り番：4 村の大門「柵の前」・9 森へ続く道「村の外れ」
//   何度実行しても同じ結果（Prefab があれば見た目だけ入れ直し、Wave に既にいれば足さない）
//   「1章の12ステージを作成」で Wave を作り直した時も、AddToWaves で同じ場所に入る
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter1NewEnemiesMenu
{
    const string WeaponFolder = "Assets/Resources/WeaponData/Chapter1";
    const string StoryData = "Assets/Resources/StoryData";
    const string EnemyArt = "Assets/assets/enemies";
    const string StageFolder = "Assets/Resources/StageData";

    // 敵の名前・絵のフォルダ・プロフィール・【仮】の数値（HP・速さ・攻撃力・ゴールド・止まる距離）
    struct Spec { public string name, art, profile, weapon; public float hp, speed, power, keep; public int gold; }
    static readonly Spec[] Specs =
    {
        new Spec { name = "羊飼い", art = "shepherd", profile = "Profile_Shepherd", weapon = "E1_Sling", hp = 40f, speed = 0.65f, power = 7f, gold = 10, keep = 4.5f },
        new Spec { name = "見張り番", art = "watchman", profile = "Profile_Watchman", weapon = "E1_SlingStaff", hp = 55f, speed = 0.6f, power = 6f, gold = 12, keep = 3f },
    };

    // どのステージ（1始まり）のどの Wave に何体足すか
    static readonly (string enemy, int stage, string wave, int count)[] Places =
    {
        ("羊飼い", 5, "干し草", 1), ("羊飼い", 6, "人だかり", 1),
        ("見張り番", 4, "柵の前", 1), ("見張り番", 9, "村の外れ", 1),
    };

    [MenuItem("Tools/ストーリー/1章の羊飼い・見張り番を作る（投石紐・投石器）")]
    static void Create()
    {
        int made = 0;
        foreach (Spec s in Specs)
        {
            string spritePath = $"{EnemyArt}/{s.art}/{s.art}_00.png";
            if (AssetDatabase.LoadAssetAtPath<Sprite>(spritePath) == null)
            {
                Debug.LogWarning($"{s.name}：絵がありません：{spritePath}（docs/CHAPTER1_PROMPTS.md で作り、python3 Tools/build_enemy_parts.py Tools/enemy_parts/{s.art}.json を実行）");
                continue;
            }
            WeaponData weapon = AssetDatabase.LoadAssetAtPath<WeaponData>($"{WeaponFolder}/{s.weapon}.asset");
            if (weapon == null)
            {
                Debug.LogWarning($"{s.name}：武器がありません：{WeaponFolder}/{s.weapon}.asset");
                continue;
            }
            string profile = EnsureProfile(s.profile, s.name);
            float keep = s.keep;
            Chapter0SetupMenu.CreateEnemy(s.name, spritePath, null, profile, s.hp, s.speed, s.power, s.gold,
                EnemyMovementType.KeepDistance, weapon, null, obj =>
                {
                    EnemyController ec = obj.GetComponent<EnemyController>();
                    if (ec != null) ec.keepDistanceRange = keep;
                    EnemyWeapon rw = obj.GetComponent<EnemyWeapon>();
                    if (rw != null) rw.attackRange = weapon.attackRange;
                });
            if (File.Exists($"{EnemyArt}/{s.art}/layout.json")) EnemyPartsMenu.Apply(s.art, s.name);
            else Debug.LogWarning($"{s.name}：部品の配置（layout.json）が無いので1枚絵のまま");
            made++;
        }

        // ステージの Wave に足す（既にあるデータに足すだけ）
        List<StageData> stages = new List<StageData>();
        for (int i = 1; i <= 12; i++)
            stages.Add(AssetDatabase.LoadAssetAtPath<StageData>($"{StageFolder}/C1_Stage{i:00}_Data.asset"));
        int added = AddToWaves(stages);

        AssetDatabase.SaveAssets();
        Debug.Log($"1章の羊飼い・見張り番：敵 {made} 体を作り、Wave に {added} か所足しました（値は【仮】）");
    }

    // 1章の12ステージ（並び順）の Wave に、羊飼い・見張り番を足す。Prefab が無い・既にいる所は飛ばす。足した数を返す
    internal static int AddToWaves(List<StageData> stages)
    {
        int added = 0;
        foreach (var p in Places)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefab/Enemy/{p.enemy}.prefab");
            if (prefab == null || p.stage - 1 >= stages.Count) continue;
            StageData stage = stages[p.stage - 1];
            if (stage == null || stage.waves == null || stage.waves.Count == 0) continue;
            WaveData wave = stage.waves.Find(w => w.waveName != null && w.waveName.Replace("【仮：漁師】", "").Replace("【仮：狩人】", "") == p.wave)
                            ?? stage.waves[Mathf.Min(1, stage.waves.Count - 1)];
            if (wave.enemyEntries.Exists(e => e.enemyPrefab == prefab)) continue;
            wave.enemyEntries.Add(new EnemySpawnEntry { enemyPrefab = prefab, count = p.count });
            stage.enemies.Clear();
            Chapter0SetupMenu.FillEnemyList(stage);
            EditorUtility.SetDirty(stage);
            added++;
        }
        return added;
    }

    // プロフィール：農民の物を写して名前だけ変える（無い時だけ）
    static string EnsureProfile(string file, string jobName)
    {
        string path = $"{StoryData}/{file}.asset";
        if (AssetDatabase.LoadAssetAtPath<EnemyProfile>(path) == null)
        {
            if (!AssetDatabase.CopyAsset($"{StoryData}/Profile_Farmer.asset", path)) return path;
            EnemyProfile p = AssetDatabase.LoadAssetAtPath<EnemyProfile>(path);
            p.jobName = jobName;
            p.portrait = null;
            p.memos = new List<EnemyMemo> { new EnemyMemo { fromChapter = 1, text = "【仮】" } };
            EditorUtility.SetDirty(p);
        }
        return path;
    }
}

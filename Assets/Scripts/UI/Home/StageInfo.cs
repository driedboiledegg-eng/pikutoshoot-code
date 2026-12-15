using System.Collections.Generic;
using UnityEngine;

// ★ ステージの情報をまとめて読む（2026-11-04。討伐タブ・討伐依頼・ステージの詳細が共通で使う）
public static class StageInfo
{
    static List<ContinentData> continents;

    public static List<ContinentData> Continents
    {
        get
        {
            if (continents != null && continents.Count > 0) return continents;
            continents = new List<ContinentData>(Resources.LoadAll<ContinentData>("StageData"));
            continents.Sort((a, b) => a.continentNumber != b.continentNumber
                ? a.continentNumber.CompareTo(b.continentNumber) : string.CompareOrdinal(a.name, b.name));
            return continents;
        }
    }

    public static ContinentData ContinentOf(StageData stage)
    {
        if (stage == null) return null;
        foreach (ContinentData c in Continents)
            if (c != null && c.stages != null && c.stages.Contains(stage)) return c;
        return null;
    }

    public static int IndexIn(ContinentData c, StageData stage) => c != null && c.stages != null ? c.stages.IndexOf(stage) : -1;

    public static bool IsContinentUnlocked(ContinentData c) => ContinentData.IsUnlocked(Continents, Continents.IndexOf(c));

    // 次に挑むステージ：前回挑んだ物 → 解放済みで未クリアの最初 → 最後
    public static StageData Suggested()
    {
        if (GameManager.Instance != null && GameManager.Instance.currentStageData != null) return GameManager.Instance.currentStageData;
        StageData last = null;
        foreach (ContinentData c in Continents)
        {
            if (c == null || c.stages == null) continue;
            foreach (StageData s in c.stages)
            {
                if (s == null) continue;
                last = s;
                if (!StageProgress.IsCleared(s) && StageProgress.IsUnlocked(s)) return s;
            }
        }
        return last;
    }

    public static (int cleared, int total) Progress(ContinentData c)
    {
        int n = 0, t = 0;
        if (c == null || c.stages == null) return (0, 0);
        foreach (StageData s in c.stages) { if (s == null) continue; t++; if (StageProgress.IsCleared(s)) n++; }
        return (n, t);
    }

    public static string Status(StageData s) =>
        s == null ? "" : StageProgress.IsCleared(s) ? "討伐済" : StageProgress.IsUnlocked(s) ? "挑戦中" : "未踏";

    // 出現する敵（脅威の高い順）と数
    public static List<(EncyclopediaDatabase.EnemyEntry entry, int count)> Enemies(StageData stage)
    {
        List<(EncyclopediaDatabase.EnemyEntry, int)> result = new List<(EncyclopediaDatabase.EnemyEntry, int)>();
        if (stage == null || stage.waves == null) return result;
        EncyclopediaDatabase.Build();
        Dictionary<string, int> total = new Dictionary<string, int>();
        List<string> order = new List<string>();
        foreach (WaveData wave in stage.waves)
        {
            if (wave == null || wave.enemyEntries == null) continue;
            foreach (EnemySpawnEntry e in wave.enemyEntries)
            {
                if (e == null || e.enemyPrefab == null) continue;
                string id = e.enemyPrefab.name;
                if (!total.ContainsKey(id)) { total[id] = 0; order.Add(id); }
                total[id] += Mathf.Max(1, e.count);
            }
        }
        List<(EncyclopediaDatabase.EnemyEntry e, int n, int rank, int at)> list = new List<(EncyclopediaDatabase.EnemyEntry, int, int, int)>();
        foreach (string id in order)
        {
            EncyclopediaDatabase.EnemyEntry en = EncyclopediaDatabase.GetEnemy(id);
            if (en == null) continue;
            int rank = en.profile != null ? (int)en.profile.enemyClass : en.isBoss ? (int)EnemyClass.A : (int)EnemyClass.C;
            list.Add((en, total[id], rank, list.Count));
        }
        list.Sort((a, b) => a.rank != b.rank ? a.rank.CompareTo(b.rank) : a.at.CompareTo(b.at));
        foreach (var x in list) result.Add((x.e, x.n));
        return result;
    }

    // 手に入る物：奪える武器・スキル・アクセサリ、落とす物、落ちている武器
    public static void Drops(StageData stage, out List<WeaponData> weapons, out List<SkillData> skills, out List<AccessoryData> accessories)
    {
        weapons = new List<WeaponData>(); skills = new List<SkillData>(); accessories = new List<AccessoryData>();
        if (stage == null) return;
        if (stage.waves != null)
            foreach (WaveData wave in stage.waves)
            {
                if (wave == null || wave.enemyEntries == null) continue;
                foreach (EnemySpawnEntry e in wave.enemyEntries)
                {
                    if (e == null || e.enemyPrefab == null) continue;
                    GameObject prefab = e.enemyPrefab;
                    foreach (EnemyWeapon w in prefab.GetComponentsInChildren<EnemyWeapon>(true))
                        if (w.weaponData != null && w.weaponData.stealResult != null && !weapons.Contains(w.weaponData.stealResult)) weapons.Add(w.weaponData.stealResult);
                    foreach (EnemyMeleeWeapon w in prefab.GetComponentsInChildren<EnemyMeleeWeapon>(true))
                        if (w.weaponData != null && w.weaponData.stealResult != null && !weapons.Contains(w.weaponData.stealResult)) weapons.Add(w.weaponData.stealResult);
                    EnemySkillController sc = prefab.GetComponent<EnemySkillController>();
                    if (sc != null && sc.skillSlots != null)
                        foreach (EnemySkillSlot slot in sc.skillSlots)
                            if (slot != null && slot.skillData != null && slot.stealChance > 0f && !skills.Contains(slot.skillData)) skills.Add(slot.skillData);
                    EnemyController ec = prefab.GetComponent<EnemyController>();
                    if (ec != null)
                    {
                        foreach (WeaponData w in ec.dropItems) if (w != null && !weapons.Contains(w)) weapons.Add(w);
                        foreach (SkillData sk in ec.dropSkills) if (sk != null && !skills.Contains(sk)) skills.Add(sk);
                        if (ec.heldAccessory != null && ec.accessoryStealChance > 0f && !accessories.Contains(ec.heldAccessory)) accessories.Add(ec.heldAccessory);
                    }
                }
            }
        if (stage.weaponPickups != null)
            foreach (StageWeaponPickup p in stage.weaponPickups)
                if (p != null && p.weapon != null && !weapons.Contains(p.weapon)) weapons.Add(p.weapon);
    }

    // ★ 2026-11-22：奪い損ねて上がっている確率（StealPity の上乗せ。0〜0.3）。手に入る物ごと。上がっていない物は入らない
    //   見せるだけ（数え方は EnemyController と同じ名前：武器は敵が持つ武器のデータ名、スキル・アクセサリはその物の名前）
    public static Dictionary<Object, float> PityBonuses(StageData stage)
    {
        var map = new Dictionary<Object, float>();
        if (stage == null || stage.waves == null) return map;
        void Put(Object item, string key)
        {
            float b = StealPity.Bonus(key);
            if (b <= 0f) return;
            if (!map.TryGetValue(item, out float old) || b > old) map[item] = b;
        }
        foreach (WaveData wave in stage.waves)
        {
            if (wave == null || wave.enemyEntries == null) continue;
            foreach (EnemySpawnEntry e in wave.enemyEntries)
            {
                if (e == null || e.enemyPrefab == null) continue;
                GameObject prefab = e.enemyPrefab;
                foreach (EnemyWeapon w in prefab.GetComponentsInChildren<EnemyWeapon>(true))
                    if (w.weaponData != null && w.weaponData.stealResult != null) Put(w.weaponData.stealResult, w.weaponData.name);
                foreach (EnemyMeleeWeapon w in prefab.GetComponentsInChildren<EnemyMeleeWeapon>(true))
                    if (w.weaponData != null && w.weaponData.stealResult != null) Put(w.weaponData.stealResult, w.weaponData.name);
                EnemySkillController sc = prefab.GetComponent<EnemySkillController>();
                if (sc != null && sc.skillSlots != null)
                    foreach (EnemySkillSlot slot in sc.skillSlots)
                        if (slot != null && slot.skillData != null && slot.stealChance > 0f) Put(slot.skillData, slot.skillData.name);
                EnemyController ec = prefab.GetComponent<EnemyController>();
                if (ec != null && ec.heldAccessory != null && ec.accessoryStealChance > 0f) Put(ec.heldAccessory, ec.heldAccessory.name);
            }
        }
        return map;
    }

    public static string ThreatLabel(EncyclopediaDatabase.EnemyEntry e)
    {
        if (e == null) return "";
        if (e.profile != null) return e.profile.enemyClass.ToString();
        return e.isBoss ? "A" : "C";
    }

    public static Color ThreatColor(EncyclopediaDatabase.EnemyEntry e)
    {
        EnemyClass c = e != null && e.profile != null ? e.profile.enemyClass : (e != null && e.isBoss ? EnemyClass.A : EnemyClass.C);
        return FocusPanel.ThreatColor(c);
    }

    // ステージへ出る（解放の確認・保存・読み込み）
    public static bool Launch(StageData stage)
    {
        if (stage == null) return false;
        if (!StageProgress.IsUnlocked(stage))
        {
            StoryUI.Ensure();
            StoryUI.Whisper("まだ行けない場所だ");
            return false;
        }
        if (GameManager.Instance != null) GameManager.Instance.currentStageData = stage;
        HomeMenuView.NoteStageStart(stage);   // ★ 2026-12-15 周回の印
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        UnityEngine.SceneManagement.SceneManager.LoadScene(stage.sceneName);
        return true;
    }

    // ★ 2026-11-28 そのステージのボス（無ければ null）。
    //   戦闘でボスの曲に切り替わる敵と同じ決まり（StageScrollManager.IsBossWave）：
    //   ボスの印（BossController・図鑑の isBoss）、格 S・A、または格 B で HP 200 以上。何体か居れば一番強い物。
    //   前は印だけを見ていて、印の無いボス（1-12・2-12 など）がボスと分からなかった
    public static EncyclopediaDatabase.EnemyEntry BossOf(StageData stage)
    {
        if (stage == null || stage.waves == null) return null;
        EncyclopediaDatabase.EnemyEntry best = null;
        float bestScore = float.MinValue;
        foreach (WaveData w in stage.waves)
        {
            if (w == null || w.enemyEntries == null) continue;
            foreach (EnemySpawnEntry e in w.enemyEntries)
            {
                if (e == null || e.enemyPrefab == null) continue;
                EncyclopediaDatabase.EnemyEntry entry = EncyclopediaDatabase.GetEnemy(e.enemyPrefab.name);
                if (entry == null) continue;
                EnemyController ec = e.enemyPrefab.GetComponent<EnemyController>();
                float hp = ec != null ? ec.maxHP : 0f;
                EnemyClass c = ec != null && ec.profile != null ? ec.profile.enemyClass : EnemyClass.C;
                bool boss = entry.isBoss || c == EnemyClass.S || c == EnemyClass.A || (c == EnemyClass.B && hp >= 200f);
                if (!boss) continue;
                float score = (entry.isBoss ? 10000f : 0f) + (3 - Mathf.Min(3, (int)c)) * 1000f + Mathf.Min(hp, 999f);
                if (score > bestScore) { bestScore = score; best = entry; }
            }
        }
        return best;
    }
}

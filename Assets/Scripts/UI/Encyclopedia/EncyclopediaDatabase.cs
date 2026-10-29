using UnityEngine;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 図鑑のデータベース
//
// 手作業でリンクを書かなくていいように、既存のデータから
// 「ステージ ⇔ 敵 ⇔ 武器・スキル」のつながりを自動で集計する。
//   ・ステージ → 敵 ：StageDataのWave設定（enemyPrefab）
//   ・敵 → 落とすもの：EnemyControllerのdropItems / dropSkills
//   ・敵 → 使うもの ：EnemyWeapon / EnemyMeleeWeapon / EnemySkillController
//   ・敵 → 召喚する敵：EnemySkillControllerのsummonPrefab
// 敵や武器を追加するだけで、図鑑にも自動で反映される。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class EncyclopediaDatabase
{
    public class EnemyEntry
    {
        public string id;
        public int order;
        public GameObject prefab;
        public EnemyController controller;
        public EnemyEncyclopediaInfo info;
        public EnemyProfile profile;          // ★ 物語データ（無ければ従来の表示）
        public string baseName;               // 物語データが無い時の名前（Prefab名・図鑑名）
        public string displayName;            // 今の知覚の状態での呼び名（Build のたびに作り直す）
        // ★ 名もなき民（Dクラス）は図鑑で1項目にまとめる。まとめた敵のID（撃破数・遭遇の合算に使う）
        public List<string> memberIds = new List<string>();
        public Sprite icon;
        public bool isBoss;
        public List<StageData> stages = new List<StageData>();
        public List<WeaponData> dropWeapons = new List<WeaponData>();
        public List<SkillData> dropSkills = new List<SkillData>();
        public List<WeaponData> useWeapons = new List<WeaponData>();
        public List<SkillData> useSkills = new List<SkillData>();
    }

    public class WeaponEntry
    {
        public int order;
        public WeaponData data;
        public List<EnemyEntry> droppedBy = new List<EnemyEntry>();
        public List<EnemyEntry> usedBy = new List<EnemyEntry>();
        public List<StageData> dropStages = new List<StageData>();
        public bool inShop;
    }

    public class SkillEntry
    {
        public int order;
        public SkillData data;
        public List<EnemyEntry> droppedBy = new List<EnemyEntry>();
        public List<EnemyEntry> usedBy = new List<EnemyEntry>();
        public List<StageData> dropStages = new List<StageData>();
        public bool inShop;
    }

    public static List<EnemyEntry> Enemies { get; private set; } = new List<EnemyEntry>();
    public static List<WeaponEntry> Weapons { get; private set; } = new List<WeaponEntry>();
    public static List<SkillEntry> Skills { get; private set; } = new List<SkillEntry>();

    private static Dictionary<string, EnemyEntry> enemyById = new Dictionary<string, EnemyEntry>();
    private static Dictionary<WeaponData, WeaponEntry> weaponByData = new Dictionary<WeaponData, WeaponEntry>();
    private static Dictionary<SkillData, SkillEntry> skillByData = new Dictionary<SkillData, SkillEntry>();

    // 敵の識別子（Prefab名）。生成された敵は「(Clone)」が付くので取り除く
    public static string GetEnemyId(GameObject obj)
    {
        if (obj == null) return null;
        return obj.name.Replace("(Clone)", "").Trim();
    }

    // 名もなき民（Dクラス）をまとめた図鑑の項目のID
    public const string NamelessId = "__nameless";

    public static EnemyEntry GetEnemy(string id)
        => id != null && enemyById.TryGetValue(id, out EnemyEntry e) ? e : null;

    // 図鑑に並べる武器：プレイヤーが手に入れられる物だけ（敵用 E_～・Enemy～、使わない試作・退役した物は除く）
    public static bool ShowInCodex(WeaponData w)
    {
        if (w == null || RetiredContent.IsRetired(w)) return false;
        if (w.name.StartsWith("E_") || w.name.StartsWith("Enemy")) return false;
        if (w.stealResult != null && w.stealResult != w) return false;   // ★ 2026-10-29 敵用の写し（奪うと別の武器になる。2章の E2_～ など）
        return true;
    }

    public static WeaponEntry GetWeapon(WeaponData data)
        => data != null && weaponByData.TryGetValue(data, out WeaponEntry e) ? e : null;

    public static SkillEntry GetSkill(SkillData data)
        => data != null && skillByData.TryGetValue(data, out SkillEntry e) ? e : null;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // データを集計し直す（図鑑を開くたびに呼ぶ）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public static void Build()
    {
        Enemies = new List<EnemyEntry>();
        Weapons = new List<WeaponEntry>();
        Skills = new List<SkillEntry>();
        enemyById.Clear();
        weaponByData.Clear();
        skillByData.Clear();

        // ① 武器・スキルの一覧
        WeaponData[] allWeapons = Resources.LoadAll<WeaponData>("");
        foreach (WeaponData w in allWeapons)
        {
            if (w == null || weaponByData.ContainsKey(w)) continue;
            if (!ShowInCodex(w)) continue;   // ★ 敵用の武器・手に入らない武器は並べない（2026-10-25）
            WeaponEntry entry = new WeaponEntry { data = w };
            weaponByData[w] = entry;
            Weapons.Add(entry);
        }

        SkillData[] allSkills = Resources.LoadAll<SkillData>("");
        foreach (SkillData s in allSkills)
        {
            if (s == null || skillByData.ContainsKey(s)) continue;
            if (RetiredContent.IsRetired(s)) continue;   // ★ 使わないスキル（仮の物）は並べない
            SkillEntry entry = new SkillEntry { data = s };
            skillByData[s] = entry;
            Skills.Add(entry);
        }

        // ② ステージを順番に辿って、出現する敵を集める
        foreach (StageData stage in GetOrderedStages())
        {
            if (stage.waves == null) continue;

            foreach (WaveData wave in stage.waves)
            {
                if (wave == null || wave.enemyEntries == null) continue;

                foreach (EnemySpawnEntry spawn in wave.enemyEntries)
                    if (spawn != null)
                        RegisterEnemy(spawn.enemyPrefab, stage, 0);
            }
        }

        // ★ 呼び名は知覚の状態・撃破数で変わるので、図鑑を開くたびに作り直す
        foreach (EnemyEntry enemy in Enemies)
            enemy.displayName = MakeDisplayName(enemy);

        // ③ 武器・スキル側から見たつながりを作る
        foreach (EnemyEntry enemy in Enemies)
        {
            foreach (WeaponData w in enemy.dropWeapons)
            {
                WeaponEntry we = GetWeapon(w);
                if (we == null) continue;
                AddUnique(we.droppedBy, enemy);
                foreach (StageData st in enemy.stages)
                    AddUnique(we.dropStages, st);
            }
            foreach (WeaponData w in enemy.useWeapons)
            {
                // 敵が使うのは敵用の武器。図鑑には、奪うと手に入るプレイヤー用の武器の方に書く
                WeaponData shown = w != null && w.stealResult != null ? w.stealResult : w;
                WeaponEntry we = GetWeapon(shown);
                if (we == null) continue;
                AddUnique(we.usedBy, enemy);
                if (shown != w)
                {
                    AddUnique(we.droppedBy, enemy);   // 倒して奪える
                    foreach (StageData st in enemy.stages)
                        AddUnique(we.dropStages, st);
                }
            }
            foreach (SkillData s in enemy.dropSkills)
            {
                SkillEntry se = GetSkill(s);
                if (se == null) continue;
                AddUnique(se.droppedBy, enemy);
                foreach (StageData st in enemy.stages)
                    AddUnique(se.dropStages, st);
            }
            foreach (SkillData s in enemy.useSkills)
            {
                SkillEntry se = GetSkill(s);
                if (se != null) AddUnique(se.usedBy, enemy);
            }
        }

        // ④ ショップで売られることがあるか
        if (ShopManager.Instance != null)
        {
            foreach (WeaponData w in ShopManager.Instance.weaponPool)
            {
                WeaponEntry we = GetWeapon(w);
                if (we != null) we.inShop = true;
            }
            foreach (SkillData s in ShopManager.Instance.skillPool)
            {
                SkillEntry se = GetSkill(s);
                if (se != null) se.inShop = true;
            }
        }

        // ⑤ 図鑑番号：敵に関係するものを先に、あとはレア度順
        Weapons.Sort((a, b) => CompareItemOrder(
            a.droppedBy.Count + a.usedBy.Count > 0, (int)a.data.rarity, a.data.weaponName,
            b.droppedBy.Count + b.usedBy.Count > 0, (int)b.data.rarity, b.data.weaponName));
        for (int i = 0; i < Weapons.Count; i++) Weapons[i].order = i + 1;

        Skills.Sort((a, b) => CompareItemOrder(
            a.droppedBy.Count + a.usedBy.Count > 0, a.data.rarity, a.data.skillName,
            b.droppedBy.Count + b.usedBy.Count > 0, b.data.rarity, b.data.skillName));
        for (int i = 0; i < Skills.Count; i++) Skills[i].order = i + 1;
    }

    static int CompareItemOrder(bool aLinked, int aRarity, string aName,
                                bool bLinked, int bRarity, string bName)
    {
        if (aLinked != bLinked) return aLinked ? -1 : 1;
        if (aRarity != bRarity) return aRarity.CompareTo(bRarity);
        return string.CompareOrdinal(aName, bName);
    }

    // 大陸の順番 → 大陸内のステージの順番 で並べたステージ一覧
    public static List<StageData> GetOrderedStages()
    {
        List<StageData> result = new List<StageData>();

        ContinentData[] continents = Resources.LoadAll<ContinentData>("StageData");
        System.Array.Sort(continents, (a, b) => string.CompareOrdinal(a.name, b.name));

        // ★ 0章の大陸は Resources/StageData の外にあるので、別に先頭へ加える
        if (Chapter0.Continent != null)
            foreach (StageData s in Chapter0.Continent.stages)
                if (s != null && !result.Contains(s))
                    result.Add(s);

        foreach (ContinentData c in continents)
            foreach (StageData s in c.stages)
                if (s != null && !result.Contains(s))
                    result.Add(s);

        // どの大陸にも入っていないステージも最後に加える
        foreach (StageData s in Resources.LoadAll<StageData>("StageData"))
            if (s != null && !result.Contains(s))
                result.Add(s);

        return result;
    }

    // 敵を1体登録する（召喚する敵もたどって登録する）
    static void RegisterEnemy(GameObject prefab, StageData stage, int depth)
    {
        if (prefab == null || depth > 3) return;

        EnemyController ec = prefab.GetComponent<EnemyController>();
        if (ec == null) return;

        string prefabId = GetEnemyId(prefab);
        // ★ 名もなき民（Dクラス）は、種類が違っても1項目にまとめる
        bool nameless = ec.profile != null && ec.profile.IsNameless;
        string id = nameless ? NamelessId : prefabId;
        EnemyEntry entry = GetEnemy(id);

        if (entry != null && nameless && !entry.memberIds.Contains(prefabId))
            entry.memberIds.Add(prefabId);

        if (entry == null)
        {
            entry = new EnemyEntry
            {
                id = id,
                order = Enemies.Count + 1,
                prefab = prefab,
                controller = ec,
                info = ec.encyclopedia ?? new EnemyEncyclopediaInfo(),
                profile = ec.profile,
            };
            entry.memberIds.Add(prefabId);

            entry.baseName = !string.IsNullOrEmpty(entry.info.displayName)
                ? entry.info.displayName : prefabId;
            entry.displayName = entry.baseName;

            entry.icon = entry.info.icon;
            if (entry.icon == null)
            {
                SpriteRenderer sr = prefab.GetComponentInChildren<SpriteRenderer>(true);
                if (sr != null) entry.icon = sr.sprite;
            }

            entry.isBoss = entry.info.isBoss ||
                           prefab.GetComponent<BossController>() != null;

            foreach (WeaponData w in ec.dropItems)
                if (w != null) AddUnique(entry.dropWeapons, w);
            foreach (SkillData s in ec.dropSkills)
                if (s != null) AddUnique(entry.dropSkills, s);

            foreach (EnemyWeapon w in prefab.GetComponentsInChildren<EnemyWeapon>(true))
                if (w.weaponData != null) AddUnique(entry.useWeapons, w.weaponData);
            foreach (EnemyMeleeWeapon w in prefab.GetComponentsInChildren<EnemyMeleeWeapon>(true))
                if (w.weaponData != null) AddUnique(entry.useWeapons, w.weaponData);

            enemyById[id] = entry;
            Enemies.Add(entry);

            // スキルと、スキルで召喚する敵
            EnemySkillController skills = prefab.GetComponent<EnemySkillController>();
            if (skills != null && skills.skillSlots != null)
            {
                foreach (EnemySkillSlot slot in skills.skillSlots)
                {
                    if (slot == null) continue;
                    if (slot.skillData != null) AddUnique(entry.useSkills, slot.skillData);
                }
            }
        }

        if (stage != null) AddUnique(entry.stages, stage);
    }

    static void AddUnique<T>(List<T> list, T item)
    {
        if (item != null && !list.Contains(item)) list.Add(item);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 表示できるか（発見済みか）の判定
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    public static bool IsKnown(EnemyEntry e)
    {
        if (e == null) return false;
        foreach (string id in e.memberIds)
            if (EncyclopediaProgress.IsEncountered(id)) return true;
        return false;
    }

    // ★ 撃破数（名もなき民は、まとめた敵の撃破数の合計）
    public static int GetKills(EnemyEntry e)
    {
        if (e == null) return 0;
        int total = 0;
        foreach (string id in e.memberIds)
            total += EncyclopediaProgress.GetKills(id);
        return total;
    }

    // ★ 今の知覚の状態での呼び名（「脅威C 狩人」「名もなき民」など）
    static string MakeDisplayName(EnemyEntry e)
        => StoryText.GetDisplayName(e.profile, e.baseName, GetKills(e));

    // 武器・スキルは「それを落とす／使う敵と遭遇したら」表示する
    // （既に手に入れているものも表示する）
    public static bool IsKnown(WeaponEntry w)
    {
        if (w == null) return false;
        if (IsOwned(w.data)) return true;
        foreach (EnemyEntry e in w.droppedBy) if (IsKnown(e)) return true;
        foreach (EnemyEntry e in w.usedBy) if (IsKnown(e)) return true;
        return false;
    }

    public static bool IsKnown(SkillEntry s)
    {
        if (s == null) return false;
        if (IsOwned(s.data)) return true;
        foreach (EnemyEntry e in s.droppedBy) if (IsKnown(e)) return true;
        foreach (EnemyEntry e in s.usedBy) if (IsKnown(e)) return true;
        return false;
    }

    public static bool IsOwned(WeaponData data)
    {
        if (data == null || InventoryManager.Instance == null) return false;
        foreach (InventoryItem item in InventoryManager.Instance.WeaponInventory)
            if (item != null && item.weaponData == data) return true;
        return false;
    }

    public static bool IsOwned(SkillData data)
    {
        if (data == null || InventoryManager.Instance == null) return false;
        foreach (SkillInventoryItem item in InventoryManager.Instance.SkillInventory)
            if (item != null && item.skillData == data) return true;
        return false;
    }

    // ─── ストーリーの解放状況 ───
    public static int GetUnlockedStoryCount(EnemyEntry e)
    {
        if (e == null || e.info.stories == null) return 0;
        int kills = GetKills(e);
        int count = 0;
        foreach (EnemyStoryEntry story in e.info.stories)
            if (story != null && kills >= story.requiredKills) count++;
        return count;
    }

    public static bool HasUnreadStory(EnemyEntry e)
        => IsKnown(e) &&
           GetUnlockedStoryCount(e) > EncyclopediaProgress.GetReadStoryCount(e.id);
}

using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 戦いの記録（2026-12-01。ユニークの実績のため。docs/ACHIEVEMENT_PLAN.md §5）
//   1 回の戦い（1 ステージ）の間だけ覚えておく物：
//     付けて持ち込んだスキル（始めた時に写す）、倒した敵の順番（プレハブの名前）、
//     敵がスキルを本当に出した回数（ための後。すくませて取りやめさせた分は数えない）。
//   装備している武器は、倒した瞬間の物を見る（戦いの途中で拾った武器も入る）。
//   敵が倒れた時に Achievements.OnKill で、その敵が相手のユニークの実績を調べる。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class BattleRecord
{
    public static readonly List<string> Kills = new List<string>();
    static readonly HashSet<string> skills = new HashSet<string>();
    static readonly Dictionary<string, int> casts = new Dictionary<string, int>();

    // 戦いの始め（StageScrollManager.Start）
    public static void Begin()
    {
        Kills.Clear();
        skills.Clear();
        casts.Clear();
        if (InventoryManager.Instance != null)
            foreach (SkillInventoryItem i in InventoryManager.Instance.SkillInventory)
                if (i != null && i.isEquipped && i.skillData != null) skills.Add(i.skillData.name);

        EnemyController.AnyDied -= OnDied;
        EnemyController.AnyDied += OnDied;
        SkillBase.EnemySkillActivated -= OnEnemySkill;
        SkillBase.EnemySkillActivated += OnEnemySkill;
    }

    public static bool HasSkill(string dataName) => skills.Contains(dataName);

    public static bool HasWeapon(string dataName)
    {
        WeaponSlotManager sm = WeaponSlotManager.Instance;
        if (sm == null) return false;
        foreach (WeaponData d in sm.equippedWeaponData) if (d != null && d.name == dataName) return true;
        return false;
    }

    public static bool Killed(string enemyId) => Kills.Contains(enemyId);

    // その敵が今、場に立っているか
    public static bool AliveNow(string enemyId)
    {
        foreach (EnemyController e in EnemyController.Active)
            if (e != null && !e.IsDeadNow && EncyclopediaDatabase.GetEnemyId(e.gameObject) == enemyId) return true;
        return false;
    }

    // その敵がそのスキルを出した回数
    public static int Casts(string enemyId, string skillDataName)
        => casts.TryGetValue(enemyId + "|" + skillDataName, out int n) ? n : 0;

    static void OnDied(EnemyController e)
    {
        if (e == null) return;
        string id = EncyclopediaDatabase.GetEnemyId(e.gameObject);
        Achievements.OnKill(id);
        Kills.Add(id);
    }

    static void OnEnemySkill(SkillBase s)
    {
        if (s == null || s.skillData == null || !(s.Caster is EnemySkillCaster ec) || ec.Enemy == null) return;
        string key = EncyclopediaDatabase.GetEnemyId(ec.Enemy.gameObject) + "|" + s.skillData.name;
        casts[key] = Casts(EncyclopediaDatabase.GetEnemyId(ec.Enemy.gameObject), s.skillData.name) + 1;
    }
}

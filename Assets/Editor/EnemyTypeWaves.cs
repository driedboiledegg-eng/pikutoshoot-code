using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-15 敵のタイプを波に当てはめる（docs/WEAPON_ENEMY_TYPES_PLAN.md §7。1〜2 章のメニューの Wave から呼ぶ）
//   ・群れ：弱い敵（名もなき民・鴉・蛙・野うさぎ）を 1.5 倍に増やし、1 体の取り分（share）を 0.67 に。
//           取り分は HP・落とすゴールド・落とす確率・奪える確率・スキルを使う確率に掛かる（EnemyController.ApplySwarmShare）
//   ・盾の列＋後衛：盾を持つ敵と後ろから撃つ敵が同じ波にいたら、陣形（前衛・後衛）で並べて出す。盾 1 体ごとに 1 隊
//   ボス（登場の芝居がある敵）がいる波は陣形にしない
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class EnemyTypeWaves
{
    const float SwarmMore = 1.5f, SwarmShare = 0.67f;
    static readonly HashSet<string> Swarm = new HashSet<string> { "名もなき民", "鴉", "蛙", "野うさぎ" };
    static readonly HashSet<string> Front = new HashSet<string> { "盾兵", "エルフの盾持ち", "エルフの障壁番" };
    static readonly HashSet<string> Back = new HashSet<string> { "狩人", "羊飼い", "見張り番", "聖職者", "見回り兵_弓", "エルフの弓兵", "エルフの見習い術士", "エルフの癒し手" };

    public static void Apply(WaveData w)
    {
        if (w == null || w.enemyEntries == null) return;
        bool boss = false;
        int fronts = 0; bool backs = false;
        foreach (EnemySpawnEntry e in w.enemyEntries)
        {
            if (e.enemyPrefab == null) continue;
            EnemyController ec = e.enemyPrefab.GetComponent<EnemyController>();
            if (ec != null && ec.profile != null && ec.profile.entranceAct != BossEntranceActKind.None) boss = true;
            string n = e.enemyPrefab.name;
            if (Swarm.Contains(n)) { e.count = Mathf.CeilToInt(e.count * SwarmMore); e.share = SwarmShare; }
            if (Front.Contains(n)) fronts += e.count;
            if (Back.Contains(n)) backs = true;
        }
        if (boss || fronts == 0 || !backs) return;
        foreach (EnemySpawnEntry e in w.enemyEntries)
        {
            if (e.enemyPrefab == null) continue;
            string n = e.enemyPrefab.name;
            if (Front.Contains(n)) e.rank = FormationRank.Front;
            else if (Back.Contains(n)) e.rank = FormationRank.Back;
        }
        w.formationSquads = Mathf.Max(1, fronts);
    }
}

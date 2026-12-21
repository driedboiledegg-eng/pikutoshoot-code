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
    static readonly HashSet<string> Front = new HashSet<string> { "盾兵", "エルフの盾持ち", "エルフの障壁番", "坑道の衛兵", "古参の盾持ち" };
    // ★ 隊列（縦一列）：同じ波に 2 体以上いれば 1 本の列にまとめ、3 体に足りなければ 3 体に増やして、増えた分は取り分で下げる
    static readonly HashSet<string> Column = new HashSet<string> { "見回り兵_槍", "農民", "ドワーフの鉱夫" };
    const int ColumnMin = 3, ColumnMax = 4;
    static readonly HashSet<string> Back = new HashSet<string> { "狩人", "羊飼い", "見張り番", "聖職者", "見回り兵_弓", "エルフの弓兵", "エルフの見習い術士", "エルフの癒し手",
        "ルーン刻み", "鉱山の呪い師", "炉の番人", "坑道の案内人", "発破頭", "ドワーフの石弓兵", "ドワーフの発破師" };   // ★ 2026-12-21 3 章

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
        if (!boss) MakeColumns(w);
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

    static void MakeColumns(WaveData w)
    {
        foreach (string name in Column)
        {
            int total = 0, first = -1;
            for (int i = 0; i < w.enemyEntries.Count; i++)
            {
                EnemySpawnEntry e = w.enemyEntries[i];
                if (e.enemyPrefab == null || e.enemyPrefab.name != name) continue;
                total += e.count;
                if (first < 0) first = i;
            }
            if (total < 2) continue;
            GameObject prefab = w.enemyEntries[first].enemyPrefab;
            w.enemyEntries.RemoveAll(e => e.enemyPrefab == prefab);
            int n = Mathf.Max(ColumnMin, total);
            float share = Mathf.Max(0.6f, total / (float)n);
            // 4 体を超える分は 2 本目の列に
            for (int left = n; left > 0; left -= ColumnMax)
            {
                int c = Mathf.Min(ColumnMax, left);
                w.enemyEntries.Insert(Mathf.Min(first, w.enemyEntries.Count), new EnemySpawnEntry { enemyPrefab = prefab, count = c, column = true, share = share });
            }
        }
    }
}

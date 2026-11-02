using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-11-01 4章〜：陣形（docs/CHAPTER4_PLAN.md）
//   EnemySpawner が隊（前衛・中衛・後衛）を並べて出し、ここで動きをそろえる。
//   ・後ろの列は、前の列より前へ出ない（前の列のいちばん前の敵から rowGap 分うしろで止まる）
//   ・前衛が止まれば後ろも止まる。前衛が倒れれば、中衛が前へ詰める
//   止めるのは移動だけ。武器・スキルの攻撃はそのまま続く
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class FormationSquad
{
    readonly List<EnemyController> members = new List<EnemyController>();
    readonly float rowGap;

    public FormationSquad(float rowGap) { this.rowGap = Mathf.Max(0.5f, rowGap); }

    public void Add(EnemyController e, FormationRank rank)
    {
        if (e == null) return;
        e.formation = this;
        e.formationRank = (int)rank;
        members.Add(e);
    }

    // この敵がもう前へ出てはいけないか（target はプレイヤーなど、向かっている所）
    public bool Holds(EnemyController e, Vector3 target)
    {
        float floor = float.MaxValue;
        for (int i = members.Count - 1; i >= 0; i--)
        {
            EnemyController m = members[i];
            if (m == null || m.IsDeadNow) { members.RemoveAt(i); continue; }
            if (m == e || m.formationRank >= e.formationRank || m.IsCharmed) continue;
            float d = Vector2.Distance(m.transform.position, target) + rowGap * (e.formationRank - m.formationRank);
            if (d < floor) floor = d;
        }
        if (floor == float.MaxValue) return false;   // 前の列がもういない
        return Vector2.Distance(e.transform.position, target) <= floor;
    }
}

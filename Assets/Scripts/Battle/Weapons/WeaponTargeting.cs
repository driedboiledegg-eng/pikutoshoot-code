using UnityEngine;
using System.Collections.Generic;

// ★ 武器ごとに選べる「狙う敵」（2026-10-25）
//   狙う相手（目標）が変わるだけ。弾や斬撃は、途中に別の敵がいればそちらに当たる。
//   射程の中の敵から選ぶ（射程の中に誰もいなければ狙わない）。
public enum TargetPriority
{
    Nearest,        // 近い敵（いつもの）
    Farthest,       // 遠い敵（射程の中で）
    MostHP,         // HPが多い敵
    LeastHP,        // HPが少ない敵（とどめを刺す）
    HighestThreat,  // 脅威が高い敵（S＞A＞B＞C＞D。同じなら近い方）
    NearPlayer,     // プレイヤーに近い敵（武器ではなく自分に近い。身を守る）
    RangedFirst,    // 遠くから撃つ敵（弓・投げる武器を持つ敵）を先に
}

public static class WeaponTargeting
{
    public static readonly string[] Names =
    {
        "近い敵", "遠い敵", "HPが多い", "HPが少ない", "脅威が高い", "自分に近い", "撃ってくる敵",
    };

    public static readonly string[] Notes =
    {
        "武器にいちばん近い敵（いつもの狙い方）",
        "射程の中で、いちばん遠い敵",
        "射程の中で、HPがいちばん多い敵",
        "射程の中で、HPがいちばん少ない敵（とどめを刺す）",
        "射程の中で、脅威（S＞A＞B＞C＞D）がいちばん高い敵",
        "射程の中で、プレイヤーにいちばん近い敵（身を守る）",
        "射程の中の、遠くから撃ってくる敵（弓・投げる武器を持つ敵）を先に",
    };

    // 候補から1つ選ぶ。from＝武器の位置、player＝プレイヤーの位置
    public static GameObject Choose(List<GameObject> candidates, TargetPriority p, Vector3 from, Vector3 player)
    {
        GameObject best = null;
        float bestScore = float.MaxValue;
        foreach (GameObject g in candidates)
        {
            if (g == null) continue;
            float dist = Vector2.Distance(from, g.transform.position);
            float score;
            switch (p)
            {
                case TargetPriority.Farthest: score = -dist; break;
                case TargetPriority.MostHP: score = -HP(g) * 1000f + dist; break;
                case TargetPriority.LeastHP: score = HP(g) * 1000f + dist; break;
                case TargetPriority.HighestThreat: score = -Threat(g) * 100000f + dist; break;
                case TargetPriority.NearPlayer: score = Vector2.Distance(player, g.transform.position); break;
                case TargetPriority.RangedFirst: score = (ShootsFromAfar(g) ? 0f : 100000f) + dist; break;
                default: score = dist; break;
            }
            if (score < bestScore) { bestScore = score; best = g; }
        }
        return best;
    }

    static float HP(GameObject g)
    {
        EnemyController e = g.GetComponent<EnemyController>();
        return e != null ? e.GetCurrentHP() : 0f;
    }

    static int Threat(GameObject g)
    {
        EnemyController e = g.GetComponent<EnemyController>();
        if (e == null || e.profile == null) return 0;
        return global::Threat.Rank(e.profile.enemyClass);   // SSS=5 S=4 … D=0
    }

    // 遠くから撃つ敵：遠距離の攻撃の武器（弓・投げる鍬や槍など）を持つ敵
    public static bool ShootsFromAfar(GameObject g)
    {
        foreach (EnemyWeapon w in g.GetComponentsInChildren<EnemyWeapon>())
            if (w.weaponData != null && w.weaponData.weaponType == WeaponType.Attack) return true;
        return false;
    }
}

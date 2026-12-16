using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 敵ごとの手直し（2026-11-13）。Prefab は開発者の手元で変わっているので触らず、出現時（EnemyController.Awake。ステージの倍率を掛ける前）にコードで当てる
//   聖職者：祈りの灯の輪に自分も入って回復・被ダメージ軽減を受け、村長と離れて戦う今は削りにくかった
//     → 回復と軽減を受けない（healImmune）、HP 35→24、防御 6→2
//   狼・熊：遠吠え・荒熊の怒りを奪える確率が 0.2 で、ほかのスキル（0.1）よりかなり高かった → 0.1
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class EnemyTuning
{
    public static void Apply(EnemyController e)
    {
        if (e == null) return;
        string n = e.gameObject.name;
        int k = n.IndexOf("(Clone)"); if (k >= 0) n = n.Substring(0, k);
        n = n.Trim();
        switch (n)
        {
            case "聖職者":
            case "聖職者_礼拝堂":   // ★ 2026-11-15 8 面の村長戦の個体（ルチア）。強さは聖職者と同じ
                e.healImmune = true;
                e.maxHP = 24f;
                e.defensePower = 2f;
                break;
            case "狼":
            case "熊":
                SetSkillSteal(e, 0.1f);
                break;
        }
        // ★ 2026-12-15 敵のタイプ（docs/WEAPON_ENEMY_TYPES_PLAN.md §7）。0 章（チュートリアル）には掛けない
        if (Chapter0.IsPlaying) return;
        switch (n)
        {
            // 装甲の大物：1 発ごとに引く。小さな弾・連射は効きにくく、重い一撃が効く
            case "熊": e.defensePower = Mathf.Max(e.defensePower, 4f); break;
            case "木こり": e.defensePower = Mathf.Max(e.defensePower, 3f); break;
            case "エルフの騎士": e.defensePower = Mathf.Max(e.defensePower, 6f); break;
            case "大鹿": e.defensePower = Mathf.Max(e.defensePower, 5f); break;
            // 大きく揺れる：遅い弾は外れる。速い弾・近接が効く
            case "野うさぎ":
            case "狐":
            case "エルフの剣士":
                e.zigzagAmplitude *= 1.8f;
                break;
        }
    }

    static void SetSkillSteal(EnemyController e, float chance)
    {
        EnemySkillController sc = e.GetComponent<EnemySkillController>();
        if (sc == null) return;
        foreach (EnemySkillSlot s in sc.skillSlots)
            if (s != null && s.stealChance > chance) s.stealChance = chance;
    }
}

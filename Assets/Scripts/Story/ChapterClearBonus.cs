using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 章をクリアするごとの強化（2026-10-31。死神ショップとは別。docs/MASTER_PLAN.md「敵の強さの伸び方」）
//   クリアした章（大陸のステージを全部クリア）1つごとに、最大HP・最大MP・スキルコストの上限・攻撃力が上がる。
//   保存はせず、クリアした章の数から毎回計算する（以前の保存データでも、クリア済みの章の分が入る）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class ChapterClearBonus
{
    public const int HpPerChapter = 40;   // 2026-10-31 プレイヤーのHPを2倍（200→400）にしたので +20 → +40
    public const int MpPerChapter = 5;
    public const int SkillCostPerChapter = 4;
    public const float AttackRatePerChapter = 0.04f;   // 攻撃力 +4%（足し算。12章の前で +44%）

    public static int Chapters => StoryProgress.ClearedChapters;

    public static int Hp => HpPerChapter * Chapters;
    public static int Mp => MpPerChapter * Chapters;
    public static int SkillCost => SkillCostPerChapter * Chapters;
    public static float AttackMultiplier => 1f + AttackRatePerChapter * Chapters;

    // 知らせのカードの本文（n 章分）
    public static string Describe(int n)
    {
        return $"最大HP +{HpPerChapter * n}\n最大MP +{MpPerChapter * n}\n" +
               $"スキルコストの上限 +{SkillCostPerChapter * n}\n攻撃力 +{Mathf.RoundToInt(AttackRatePerChapter * 100f * n)}%";
    }
}
